// M3's checks of reference counting (Plan §13, §14; TO-DO "M3: Strings in HNIR and the Backend"): strings and their
// lifetimes, written as HNIR modules whose retains and releases are already explicit, as the lifetime lowering will
// write them (Documents/architecture/strings-and-lifetime-v1-draft.md). Each module is lowered by NativeCompiler.LLVM,
// linked, and run at -O0 and -O2; a program returns 42 when its checks pass, or the number of the first that fails.
// Most end by checking that no reference-counted object is left alive. Returns 1 if any check fails.
using System.Collections.Immutable;
using System.Diagnostics;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Llvm;
using static Build;
using HConvert = NativeCompiler.Hnir.Convert;

int checks = 0, failures = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok) { failures++; Console.Error.WriteLine("CHECK failed: " + what); }
}

var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "programs")).FullName;
const int StatusIllegalInstruction = unchecked((int)0xC000001D);

(int? Code, ImmutableArray<string> Messages) Run(Module module, bool optimize, bool trace = false)
{
    var exe = Path.Combine(work, $"{module.Name}-{(optimize ? "O2" : "O0")}{(trace ? "-trace" : "")}.exe");
    var result = Driver.BuildExecutable(new PassThrough(module), new SourceModule(module.Name, [new SourceDocument(module.Name + ".hnir", "")]), exe,
        new DriverOptions { Optimize = optimize, Trace = trace });
    if (!result.Succeeded) return (null, result.Messages);
    using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false })!;
    if (!process.WaitForExit(10_000)) { process.Kill(); return (null, ["timed out"]); }
    return (process.ExitCode, result.Messages);
}

void Expect(string name, int expected, string what, ImmutableArray<Function> functions, ImmutableArray<ClassDef> classes = default,
    ImmutableArray<Global> globals = default)
{
    var module = MakeModule(name, functions, classes.IsDefault ? [] : classes) with { Globals = globals.IsDefault ? [] : globals };
    foreach (var optimize in new[] { false, true })
    {
        var (code, messages) = Run(module, optimize);
        Check(code == expected, $"{name} {(optimize ? "-O2" : "-O0")}: {what}: exit code {code?.ToString() ?? "(none)"}, expected {expected}"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

var s = L("s");
var t = L("t");

// 1. A literal is immortal: its length and code units are read, and it is never counted or freed.
Expect("literal", 42, "a literal's length and code units", [MainOf([Var("s", HType.String)],
    Set(s, Str("hello")),
    Fails(1, Ne(new StringLength(s), I(5))),
    Fails(2, Ne(new StringChar(s, I(1)), Ch('e'))),
    Do(new Retain(s)),
    new Release(s), new Release(s),
    Fails(3, Ne(Live, I(0))),
    Fails(4, Ne(new StringLength(s), I(5))),
    Ret(I(42)))]);

// 2. Concatenation makes a counted string; equality compares the code units; the release frees it.
Expect("concat", 42, "concatenation, equality and release", [MainOf([Var("s", HType.String)],
    Set(s, Add(Str("ab"), Str("cde"))),
    Fails(1, Ne(new StringLength(s), I(5))),
    Fails(2, Ne(new StringChar(s, I(4)), Ch('e'))),
    Fails(3, Ne(s, Str("abcde"))),
    Fails(4, Eq(s, Str("abcdf"))),
    Fails(5, Eq(s, Str("abcd"))),
    Fails(6, Ne(Live, I(1))),
    new Release(s),
    Fails(7, Ne(Live, I(0))),
    Ret(I(42)))]);

// 3. Null and empty: null counts as empty in +, the empty result is the immortal "", and null equals only null.
Expect("null-and-empty", 42, "C#'s rules for null and empty strings", [MainOf([Var("s", HType.String), Var("t", HType.String), Var("n", HType.String)],
    Set(s, Add(Null, Str(""))),
    Fails(1, Ne(new StringLength(s), I(0))),
    Fails(2, Ne(s, Str(""))),
    Fails(3, Ne(L("n"), Null)),
    Fails(4, Eq(L("n"), Str(""))),
    Fails(5, Eq(Str(""), L("n"))),
    Set(t, Add(Str("x"), L("n"))),
    Fails(6, Ne(t, Str("x"))),
    Fails(7, Ne(Live, I(0))),
    new Release(s), new Release(t), new Release(L("n")),
    Ret(I(42)))]);

// 4. A retained string survives one release and dies at the second.
Expect("retain-release", 42, "the count follows retain and release", [MainOf([Var("s", HType.String), Var("t", HType.String)],
    Set(s, Add(Str("ab"), Str("cd"))),
    Set(t, new Retain(s)),
    new Release(s),
    Fails(1, Ne(Live, I(1))),
    Fails(2, Ne(t, Str("abcd"))),
    new Release(t),
    Fails(3, Ne(Live, I(0))),
    Ret(I(42)))]);

// 5. Growing a string in a loop copies it each time: the old one is released, and the last is the only one alive.
Expect("loop", 42, "200 code units built two at a time", [MainOf([Var("s", HType.String), Var("t", HType.String), Var("i", HType.I32)],
    Set(s, Str("")),
    new While(Lt(L("i"), I(100)), Block.Of(
        Set(t, Add(s, Str("ab"))),
        new Release(s),
        Set(s, t),
        Set(L("i"), new Binary(BinaryOp.Add, L("i"), I(1))))),
    Fails(1, Ne(new StringLength(s), I(200))),
    Fails(2, Ne(new StringChar(s, I(199)), Ch('b'))),
    Fails(3, Ne(Live, I(1))),
    new Release(s),
    Fails(4, Ne(Live, I(0))),
    Ret(I(42)))]);

// 6. A class's string field is released when the object is freed, after its destructor, which can still read it.
var holder = new ClassType("Holder");
Expect("field", 42, "Free releases a string field after the destructor", [
    new Function("Holder.ctor", FunctionKind.Constructor, "Holder", [Param("this", holder)], HType.Void, [], Block.Of()),
    new Function("Holder.Finalize", FunctionKind.Destructor, "Holder", [Param("this", holder)], HType.Void, [],
        Block.Of(Set(new GlobalRef("seen"), new StringLength(new FieldRef(P("this"), "Holder", "name"))))),
    MainOf([Var("h", holder)],
        Set(L("h"), new New("Holder", "Holder.ctor", [])),
        Set(new FieldRef(L("h"), "Holder", "name"), Add(Str("abc"), Str("d"))),
        Fails(1, Ne(Live, I(1))),
        new Free(L("h")),
        Fails(2, Ne(new GlobalRef("seen"), I(4))),
        Fails(3, Ne(Live, I(0))),
        Ret(I(42)))],
    [new ClassDef("Holder", null, [new Field("name", HType.String)], [])],
    [new Global("seen", HType.I32)]);

// 7. A string released in a finally while an exception unwinds.
var error = new ClassType("Error");
Expect("unwinding", 42, "a finally releases a string while an exception passes", [
    new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", error)], HType.Void, [], Block.Of()),
    Static("Throws", [], HType.Void, [Var("s", HType.String)],
        new Try(Block.Of(Set(s, Add(Str("ab"), Str("cd"))), new Throw(new New("Error", "Error.ctor", []))), [], Block.Of(new Release(s)))),
    MainOf([Var("e", error)],
        new Try(Block.Of(Do(new Call("Throws", []))), [new Catch("Error", "e", null, Block.Of())], null),
        Fails(1, Ne(Live, I(0))),
        Ret(I(42)))],
    [new ClassDef("Error", null, [], [])]);

// 8. Chars are unsigned code units: they compare and widen without a sign, and an int narrows to its low 16 bits.
Expect("chars", 42, "char comparisons and conversions", [MainOf([Var("c", HType.Char)],
    Set(L("c"), Ch('￿')),
    Fails(1, new Binary(BinaryOp.Lt, L("c"), Ch('a'))),
    Fails(2, Ne(new HConvert(L("c"), HType.I32), I(65535))),
    Fails(3, Ne(new HConvert(I(65601), HType.Char), Ch('A'))),
    Fails(4, Ne(new HConvert(Ch('z'), HType.I64), new Const(122L, HType.I64))),
    Ret(I(42)))]);

// 9. Failures trap until the native core has the exceptions C# throws.
foreach (var (name, body) in new (string, Expr)[]
{
    ("index-past-end", new StringChar(Str("abc"), I(3))),
    ("index-negative", new StringChar(Str("abc"), I(-1))),
    ("length-of-null", new StringLength(Null)),
})
    Expect(name, StatusIllegalInstruction, "traps", [MainOf([], Ret(body is StringChar ? new HConvert(body, HType.I32) : body))]);

// 10. The backend refuses strings in a module whose lifetimes are implicit (the driver lowers them first), and the
//     verifier refuses explicit operations in one.
var implicitModule = MakeModule("implicit", [MainOf([], Ret(new StringLength(Str("x"))))], []) with { LifetimesExplicit = false };
var implicitErrors = Backend.EmitObject(implicitModule, Path.Combine(work, "implicit.obj"), new BackendOptions());
Check(implicitErrors.Any(e => e.Code == "NCP1001" && e.Message.Contains("implicit")),
    "the backend refuses strings in a module with implicit lifetimes with NCP1001: " + string.Join(" | ", implicitErrors));
var stray = MakeModule("stray", [MainOf([Var("s", HType.String)], new Release(s), Ret(I(0)))], []) with { LifetimesExplicit = false };
Check(Verifier.Verify(stray).Any(e => e.Code == "NCP0020"), "a Release in a module with implicit lifetimes is NCP0020");

// ----- The lifetime lowering (TO-DO "M3: Lifetime Lowering") -----
// The same kind of programs with implicit lifetimes, as a frontend writes them: the driver lowers them. Work() does
// the string work and returns 0 or the number of a failed check; Main then checks how many RC objects are alive.

// With trace, a traced build at -O0 too (DriverOptions.Trace), whose checks of frees end a program that retains or releases a
// freed counted object (exit code 0xDF).
void ExpectLowered(string name, string what, ImmutableArray<Function> functions, ImmutableArray<ClassDef> classes = default,
    ImmutableArray<Global> globals = default, int alive = 0, bool trace = false, ImmutableArray<StructDef> structs = default, params string[] capabilities)
{
    var main = MainOf([Var("r", HType.I32)],
        Set(L("r"), new Call("Work", [])),
        new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null),
        Fails(99, Ne(Live, I(alive))),
        Ret(I(42)));
    var module = MakeModule(name, [.. functions, main], classes.IsDefault ? [] : classes) with
    {
        Globals = globals.IsDefault ? [] : globals,
        Structs = structs.IsDefault ? [] : structs,
        LifetimesExplicit = false,
    };
    if (capabilities.Length > 0) module = module with { Capabilities = module.Capabilities.Union(capabilities) };
    foreach (var (optimize, traced) in trace ? new[] { (false, false), (true, false), (false, true) } : [(false, false), (true, false)])
    {
        var (code, messages) = Run(module, optimize, traced);
        Check(code == 42, $"{name} {(optimize ? "-O2" : "-O0")}{(traced ? " traced" : "")}: {what}: exit code {code?.ToString() ?? "(none)"}, expected 42"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

Function Work(ImmutableArray<Local> locals, params Stmt[] body) => Static("Work", [], HType.I32, locals, [.. body, Ret(I(0))]);
var str = HType.String;
var a = P("a");

// 11. Locals: a string grown in a loop, a copy that keeps the old value alive, and a reassignment.
ExpectLowered("lowered-locals", "locals retain on copy and release on reassignment", [Work([Var("s", str), Var("t", str), Var("i", HType.I32)],
    Set(s, Str("")),
    new While(Lt(L("i"), I(50)), Block.Of(Set(s, Add(s, Str("ab"))), Set(L("i"), new Binary(BinaryOp.Add, L("i"), I(1))))),
    Fails(1, Ne(new StringLength(s), I(100))),
    Set(t, s),
    Set(s, Str("x")),
    Fails(2, Ne(new StringLength(t), I(100))),
    Set(s, s))]);

// 12. Calls: borrowed parameters, owned results, an assigned parameter, temporaries as arguments and operands, and
//     a result nobody keeps.
ExpectLowered("lowered-calls", "results are owned and temporaries released", [
    Static("Twice", [Param("a", str)], str, [], Ret(Add(a, a))),
    Static("Same", [Param("a", str)], str, [], Ret(a)),
    Static("Pad", [Param("a", str), Param("n", HType.I32)], str, [],
        new While(new Binary(BinaryOp.Gt, P("n"), I(0)), Block.Of(Set(a, Add(a, Str("."))), Set(P("n"), new Binary(BinaryOp.Sub, P("n"), I(1))))),
        Ret(a)),
    Work([Var("s", str)],
        Fails(1, Ne(new StringLength(new Call("Twice", [new Call("Twice", [Str("ab")])])), I(8))),
        Fails(2, Ne(new Call("Pad", [Add(Str("x"), Str("y")), I(3)]), Str("xy..."))),
        Set(s, new Call("Same", [new Call("Twice", [Str("cd")])])),
        Fails(3, Ne(s, Str("cdcd"))),
        Do(new Call("Twice", [Str("zz")])),
        Fails(4, Ne(new StringChar(new Call("Twice", [Str("pq")]), I(3)), Ch('q'))))]);

// 13. Fields and globals: a field read is retained, a store releases the old value, Free releases the field, and a
//     global keeps its value (one string alive at the end).
var holderClass = new ClassDef("Holder", null, [new Field("name", str)], []);
var holderType = new ClassType("Holder");
var holderName = new FieldRef(L("h"), "Holder", "name");
var last = new GlobalRef("last");
var holderConstructor = new Function("Holder.ctor", FunctionKind.Constructor, "Holder", [Param("this", holderType)], HType.Void, [], Block.Of());
ExpectLowered("lowered-fields", "fields and globals own their strings", [holderConstructor,
    Work([Var("h", holderType)],
        Set(L("h"), new New("Holder", "Holder.ctor", [])),
        Set(holderName, Add(Str("a"), Str("b"))),
        Set(holderName, Add(holderName, Str("c"))),
        Set(last, holderName),
        Set(last, Add(last, Str("d"))),
        Fails(1, new Binary(BinaryOp.LogicalOr, Ne(holderName, Str("abc")), Ne(last, Str("abcd")))),
        new Free(L("h")))],
    [holderClass], [new Global("last", str)], alive: 1);

// 14. Exceptions: a callee's owned local is released while the exception leaves it; an argument temporary the
//     exception skipped is released as the clause that catches it begins, so that only s is alive after each catch
//     (TO-DO "Native C#: Temporaries of an Expression That Throws"), a nested try's too, which an outer clause catches;
//     a filter's temporaries are released in the filter, and one that an exception inside the filter skipped, as the
//     next clause, which catches, begins.
ExpectLowered("lowered-exceptions", "nothing leaks when exceptions pass", [
    new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", error)], HType.Void, [], Block.Of()),
    Static("Twice", [Param("a", str)], str, [], Ret(Add(a, a))),
    Static("Throws", [Param("a", str)], HType.Void, [Var("t", str)], Set(t, Add(a, Str("!"))), new Throw(new New("Error", "Error.ctor", []))),
    Static("Declines", [Param("a", str)], HType.Bool, [],
        new If(Ne(new StringLength(a), I(0)), Block.Of(new Throw(new New("Error", "Error.ctor", []))), null), Ret(new Const(true, HType.Bool))),
    Work([Var("s", str), Var("e", error), Var("caught", HType.I32)],
        Set(s, Add(Str("x"), Str("y"))),
        new While(Lt(L("caught"), I(3)), Block.Of(
            new Try(Block.Of(Do(new Call("Throws", [Add(s, Str("z"))]))), [new Catch("Error", "e", null, Block.Of())], null),
            Fails(2, Ne(Live, I(1))),
            new Try(Block.Of(new Try(Block.Of(Do(new Call("Throws", [Add(new Call("Twice", [s]), Str("w"))]))), [], Block.Of())),
                [new Catch("Error", "e", null, Block.Of(Fails(3, Ne(Live, I(1)))))], null),
            Set(L("caught"), new Binary(BinaryOp.Add, L("caught"), I(1))))),
        Set(L("caught"), I(0)),
        new Try(Block.Of(new Throw(new New("Error", "Error.ctor", []))),
            [new Catch("Error", "e", Eq(new Call("Twice", [Str("a")]), Str("aa")), Block.Of(Set(L("caught"), I(1))))], null),
        Fails(1, Ne(L("caught"), I(1))),
        Set(L("caught"), I(0)),
        new While(Lt(L("caught"), I(3)), Block.Of(
            new Try(Block.Of(new Throw(new New("Error", "Error.ctor", []))),
                [new Catch("Error", "e", new Call("Declines", [Add(s, Str("f"))]), Block.Of()), new Catch("Error", "e", null, Block.Of())], null),
            Set(L("caught"), new Binary(BinaryOp.Add, L("caught"), I(1))))),
        Fails(4, Ne(Live, I(1))))],
    [new ClassDef("Error", null, [], [])]);

// 15. ?: yields an owned value from either branch; an object initializer stores a string field.
ExpectLowered("lowered-expressions", "conditionals and sequences", [holderConstructor,
    Work([Var("s", str), Var("c", str), Var("d", str), Var("flag", HType.Bool), Var("h", holderType), Var("$new", holderType)],
        Set(s, Add(Str("ab"), Str("c"))),
        Set(L("flag"), new Const(true, HType.Bool)),
        Set(L("c"), new Conditional(L("flag"), Add(s, Str("x")), s)),
        Set(L("d"), new Conditional(new Unary(UnaryOp.Not, L("flag")), Add(s, Str("x")), s)),
        Fails(1, new Binary(BinaryOp.LogicalOr, Ne(L("c"), Str("abcx")), Ne(L("d"), Str("abc")))),
        Set(L("h"), new Sequence([Set(L("$new"), new New("Holder", "Holder.ctor", [])), Set(new FieldRef(L("$new"), "Holder", "name"), Add(Str("p"), Str("q")))], L("$new"))),
        Fails(2, Ne(new FieldRef(L("h"), "Holder", "name"), Str("pq"))),
        new Free(L("h")))],
    [holderClass]);

// ----- Arrays (TO-DO "M3: Arrays in the Backend and the Lifetime Lowering") -----

var ints = new ArrayType(HType.I32);
var strings = new ArrayType(str);
var arr = L("a");
Expr At(Expr array, Expr index) => new ArrayElement(array, index);

// 16. An array of ints: zeroed elements, stores, reads and its length; one RC object until it is released.
Expect("array-basics", 42, "an int array", [MainOf([Var("a", ints), Var("i", HType.I32), Var("sum", HType.I32)],
    Set(arr, new NewArray(HType.I32, I(5))),
    Fails(1, Ne(At(arr, I(4)), I(0))),
    new While(Lt(L("i"), I(5)), Block.Of(
        Set(At(arr, L("i")), new Binary(BinaryOp.Mul, L("i"), L("i"))),
        Set(L("i"), new Binary(BinaryOp.Add, L("i"), I(1))))),
    Set(L("i"), I(0)),
    new While(Lt(L("i"), new ArrayLength(arr)), Block.Of(
        Set(L("sum"), new Binary(BinaryOp.Add, L("sum"), At(arr, L("i")))),
        Set(L("i"), new Binary(BinaryOp.Add, L("i"), I(1))))),
    Fails(2, Ne(L("sum"), I(30))),
    Fails(3, Ne(Live, I(1))),
    new Release(arr),
    Fails(4, Ne(Live, I(0))),
    Ret(I(42)))]);

// 17. An array of strings releases its elements when its last reference goes, through its descriptor.
Expect("array-of-strings", 42, "the last release of an array releases its strings", [MainOf([Var("a", strings)],
    Set(arr, new NewArray(str, I(3))),
    Set(At(arr, I(0)), Add(Str("a"), Str("b"))),
    Set(At(arr, I(1)), Str("literal")),
    Fails(1, Ne(At(arr, I(0)), Str("ab"))),
    Fails(2, Ne(At(arr, I(2)), Null)),
    Fails(3, Ne(Live, I(2))),
    new Release(arr),
    Fails(4, Ne(Live, I(0))),
    Ret(I(42)))]);

// 18. A bad index, a negative length and the length of null fail; without failure classes, they trap.
foreach (var (name, body) in new (string, Expr)[]
{
    ("array-index-past-end", At(new NewArray(HType.I32, I(2)), I(2))),
    ("array-negative-length", new ArrayLength(new NewArray(HType.I32, I(-1)))),
    ("array-length-of-null", new ArrayLength(new HConvert(Null, ints))),
})
    Expect(name, StatusIllegalInstruction, "traps", [MainOf([], Ret(body))]);

// 19. Lowered: element stores release the old element, an alias shares the storage, jagged arrays hold arrays, and
//     a self-assignment keeps its element; nothing is left alive.
var rows = L("rows");
ExpectLowered("lowered-arrays", "arrays of strings and of arrays", [Work([Var("a", strings), Var("alias", strings), Var("rows", new ArrayType(ints))],
    Set(arr, new NewArray(str, I(3))),
    Set(At(arr, I(0)), Add(Str("a"), Str("b"))),
    Set(At(arr, I(1)), Add(At(arr, I(0)), Str("c"))),
    Set(At(arr, I(0)), Str("x")),
    Set(L("alias"), arr),
    Set(At(L("alias"), I(2)), Add(Str("z"), Str("z"))),
    Fails(1, new Binary(BinaryOp.LogicalOr, Ne(At(arr, I(2)), Str("zz")), new Binary(BinaryOp.LogicalOr, Ne(At(arr, I(1)), Str("abc")), Ne(At(arr, I(0)), Str("x"))))),
    Set(rows, new NewArray(ints, I(2))),
    Set(At(rows, I(0)), new NewArray(HType.I32, I(3))),
    Set(At(At(rows, I(0)), I(1)), I(7)),
    Set(At(rows, I(1)), At(rows, I(0))),
    Set(At(At(rows, I(1)), I(2)), I(5)),
    Fails(2, Ne(At(At(rows, I(0)), I(2)), I(5))),
    Fails(3, Ne(new ArrayLength(At(rows, I(1))), I(3))),
    Set(At(arr, I(1)), At(arr, I(1))),
    Fails(4, Ne(At(L("alias"), I(1)), Str("abc"))))]);

// 19a. Operands read where they are (TO-DO-PAS "Native Pascal: System.RegularExpressions' Backtracking Speed"): a field's and
//      a global's string compared with null and with each other and concatenated without a retain, where the other operand
//      can neither call nor store; a call on the right that clears the field keeps the left one retained, so the old string
//      is still alive as the call counts the live objects (two: it and the global's), and the comparison sees it.
var holderOf = new FieldRef(P("h"), "Holder", "name");
var seen = new GlobalRef("seen");
ExpectLowered("lowered-operands", "operands read where they are, and kept where the other calls", [holderConstructor,
    Static("Replace", [Param("h", holderType)], str, [], Set(holderOf, new Default(str)), Set(seen, Live), Set(holderOf, Add(Str("x"), Str("yz"))), Ret(holderOf)),
    Work([Var("h", holderType)],
        Set(L("h"), new New("Holder", "Holder.ctor", [])),
        Fails(1, Ne(holderName, Null)),
        Set(holderName, Add(Str("o"), Str("ld"))),
        Fails(2, Eq(holderName, Null)),
        Set(last, Add(holderName, holderName)),
        Fails(3, new Binary(BinaryOp.LogicalOr, Ne(last, Str("oldold")), Eq(last, holderName))),
        Fails(4, Eq(holderName, new Call("Replace", [L("h")]))),
        Fails(5, Ne(seen, I(2))),
        Fails(6, Ne(holderName, Str("xyz"))),
        Fails(7, Ne(Add(last, holderName), Str("oldoldxyz"))),
        new Free(L("h")))],
    [holderClass], [new Global("last", str), new Global("seen", HType.I32)], alive: 1);

// 19b. Borrowed arguments (TO-DO "Native C#: A Borrowed Reference Neither Retained Nor Released"): a counted value read where it
//      is, a field's, a global's or an element's, and passed to a call without a retain where neither the call nor the arguments
//      after it may write what it depends on (LNIR's Borrowing). Each callee below writes what its argument came from (the field,
//      the global, the element, the array, the object that holds it, through a reference, through a lambda, in an override), then
//      counts the live objects into `seen` and stores the argument into `keep`, a retain: had the argument not been retained, it
//      would be freed by then, `seen` one less and `keep` a reused block, or, traced, the program ended (0xDF). A callee that keeps
//      its argument keeps it alive; one that throws through a finally that reads its argument, after a filter cleared the field,
//      finds it alive; a variable passed by value and by reference to one call is held. Lowered alone, the reads a call cannot
//      write have no retain (the counts after them).
{
    var bag = new ClassType("Bag");
    var bagClass = new ClassDef("Bag", null, [new Field("name", str), new Field("items", strings)], []);
    var bagConstructor = new Function("Bag.ctor", FunctionKind.Constructor, "Bag", [Param("this", bag)], HType.Void, [], Block.Of());
    Expr NameOf(Expr instance) => new FieldRef(instance, "Bag", "name");
    Expr ItemsOf(Expr instance) => new FieldRef(instance, "Bag", "items");
    Expr NewBag() => new New("Bag", "Bag.ctor", []);
    var b = L("b");
    var pb = P("b");
    var keep = new GlobalRef("keep");
    var counted = new GlobalRef("seen");
    var lastString = new GlobalRef("last");
    ImmutableArray<Global> bagGlobals = [new Global("keep", str), new Global("seen", HType.I32), new Global("last", str)];
    var old = Add(Str("o"), Str("ld"));
    var none = new Default(str);
    var count = Set(counted, Live);

    ExpectLowered("borrowed-kept", "a callee keeps its borrowed argument", [bagConstructor,
        Static("Keeps", [Param("a", str)], HType.I32, [], Set(keep, a), Ret(I(0))),
        Work([Var("b", bag)],
            Set(b, NewBag()),
            Set(NameOf(b), old),
            Fails(1, Ne(new Call("Keeps", [NameOf(b)]), I(0))),
            Set(NameOf(b), Add(Str("n"), Str("ew"))),
            Fails(2, Ne(keep, Str("old"))),
            Fails(3, Ne(Live, I(2))),
            Set(keep, none),
            new Free(b))],
        [bagClass], bagGlobals, trace: true);

    ExpectLowered("borrowed-cleared", "a callee clears the field its argument came from", [bagConstructor,
        Static("Clears", [Param("b", bag), Param("a", str)], HType.I32, [],
            Set(NameOf(pb), none), count, Set(NameOf(pb), Add(Str("x"), Str("yz"))), Set(keep, a), Ret(new StringLength(a))),
        Work([Var("b", bag)],
            Set(b, NewBag()),
            Set(NameOf(b), old),
            Fails(1, Ne(new Call("Clears", [b, NameOf(b)]), I(3))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Fails(4, Ne(NameOf(b), Str("xyz"))),
            Set(keep, none),
            new Free(b))],
        [bagClass], bagGlobals, trace: true);

    ExpectLowered("borrowed-freed-owner", "a callee frees the object its argument's field is in", [bagConstructor,
        Static("Frees", [Param("b", bag), Param("a", str)], HType.I32, [], new Free(pb), count, Set(keep, a), Ret(I(0))),
        Work([Var("b", bag)],
            Set(b, NewBag()),
            Set(NameOf(b), old),
            Fails(1, Ne(new Call("Frees", [b, NameOf(b)]), I(0))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Set(keep, none))],
        [bagClass], bagGlobals, trace: true);

    ExpectLowered("borrowed-global", "a callee clears the global its argument came from", [
        Static("ClearsLast", [Param("a", str)], HType.I32, [], Set(lastString, none), count, Set(keep, a), Ret(I(0))),
        Work([],
            Set(lastString, old),
            Fails(1, Ne(new Call("ClearsLast", [lastString]), I(0))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Set(keep, none))],
        [], bagGlobals, trace: true);

    ExpectLowered("borrowed-elements", "a callee clears the element its argument came from, or the array", [bagConstructor,
        Static("ClearsElement", [Param("b", bag), Param("a", str)], HType.I32, [], Set(At(ItemsOf(pb), I(0)), none), count, Set(keep, a), Ret(I(0))),
        Static("ClearsItems", [Param("b", bag), Param("a", str)], HType.I32, [], Set(ItemsOf(pb), new Default(strings)), count, Set(keep, a), Ret(I(0))),
        Work([Var("b", bag)],
            Set(b, NewBag()),
            Set(ItemsOf(b), new NewArray(str, I(1))),
            Set(At(ItemsOf(b), I(0)), old),
            Fails(1, Ne(new Call("ClearsElement", [b, At(ItemsOf(b), I(0))]), I(0))),
            Fails(2, Ne(counted, I(2))),
            Fails(3, Ne(keep, Str("old"))),
            Set(keep, none),
            Set(At(ItemsOf(b), I(0)), old),
            Fails(4, Ne(new Call("ClearsItems", [b, At(ItemsOf(b), I(0))]), I(0))),
            Fails(5, Ne(counted, I(1))),
            Fails(6, Ne(keep, Str("old"))),
            Set(keep, none),
            new Free(b))],
        [bagClass], bagGlobals, trace: true);

    var throwing = new New("Error", "Error.ctor", []);
    ExpectLowered("borrowed-throws", "a callee throws, a filter clears the field, a finally reads the argument", [bagConstructor,
        new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", error)], HType.Void, [], Block.Of()),
        Static("Throws", [Param("a", str)], HType.Void, [], new Throw(throwing)),
        Static("ThrowsThroughFinally", [Param("a", str)], HType.Void, [], new Try(Block.Of(new Throw(throwing)), [], Block.Of(count, Set(keep, a)))),
        Static("ClearsIn", [Param("b", bag)], HType.Bool, [], Set(NameOf(pb), none), Set(NameOf(pb), Add(Str("x"), Str("yz"))), Ret(new Const(true, HType.Bool))),
        Work([Var("b", bag), Var("e", error)],
            Set(b, NewBag()),
            Set(NameOf(b), old),
            new Try(Block.Of(Do(new Call("Throws", [NameOf(b)]))), [new Catch("Error", "e", new Call("ClearsIn", [b]), Block.Of())], null),
            Fails(1, Ne(NameOf(b), Str("xyz"))),
            Fails(2, Ne(Live, I(1))),
            Set(NameOf(b), old),
            new Try(Block.Of(Do(new Call("ThrowsThroughFinally", [NameOf(b)]))), [new Catch("Error", "e", new Call("ClearsIn", [b]), Block.Of())], null),
            Fails(3, Ne(counted, I(2))),
            Fails(4, Ne(keep, Str("old"))),
            Set(keep, none),
            Fails(5, Ne(Live, I(1))),
            new Free(b))],
        [bagClass, new ClassDef("Error", null, [], [])], bagGlobals, trace: true);

    var reference = new Parameter("r", str) { ByRef = true };
    ExpectLowered("borrowed-by-reference", "a callee writes through a reference to its argument's place", [bagConstructor,
        Static("Replaces", [Param("a", str), reference], HType.I32, [], Set(P("r"), none), count, Set(keep, a), Ret(I(0))),
        Work([Var("s", str), Var("b", bag)],
            Set(s, old),
            Fails(1, Ne(new Call("Replaces", [s, s]), I(0))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Fails(4, Ne(s, Null)),
            Set(keep, none),
            Set(b, NewBag()),
            Set(NameOf(b), old),
            Fails(5, Ne(new Call("Replaces", [NameOf(b), NameOf(b)]), I(0))),
            Fails(6, Ne(counted, I(1))),
            Fails(7, Ne(keep, Str("old"))),
            Set(keep, none),
            new Free(b))],
        [bagClass], bagGlobals, trace: true);

    // A parameter passed by reference is owned (retained on entry) only where the callee writes a counted part of it through the
    // reference: a string renewed, a struct's string cleared; one only read, a struct's receiver mostly, stays borrowed.
    var pair = new StructType("Pair");
    var pairStruct = new StructDef("Pair", [new Field("text", str)]);
    Expr TextOf(Expr instance) => new FieldRef(instance, "Pair", "text");
    var q = L("q");
    var byReferencePair = new Parameter("q", pair) { ByRef = true };
    ImmutableArray<Function> referenceParameters = [
        Static("Peeks", [reference], HType.I32, [], Ret(new StringLength(P("r")))),
        Static("Renews", [reference], HType.I32, [], Set(P("r"), Add(Str("n"), Str("ew"))), Ret(I(0))),
        Static("PeeksAt", [Param("p", str)], HType.I32, [], Ret(new Call("Peeks", [P("p")]))),
        Static("RenewsAt", [Param("p", str)], HType.I32, [], Do(new Call("Renews", [P("p")])), Ret(new StringLength(P("p")))),
        Static("Measures", [byReferencePair], HType.I32, [], Ret(new StringLength(TextOf(P("q"))))),
        Static("Empties", [byReferencePair], HType.Void, [], Set(TextOf(P("q")), none)),
        Static("MeasuresPair", [Param("p", pair)], HType.I32, [], Ret(new Call("Measures", [P("p")]))),
        Static("EmptiesPair", [Param("p", pair)], HType.I32, [], Do(new Call("Empties", [P("p")])), Ret(I(0)))];
    ExpectLowered("borrowed-reference-parameters", "a parameter passed by reference is owned where the callee writes through it", [.. referenceParameters,
        Work([Var("s", str), Var("q", pair)],
            Set(s, old),
            Fails(1, Ne(new Call("PeeksAt", [s]), I(3))),
            Fails(2, Ne(new Call("RenewsAt", [s]), I(3))),
            Fails(3, Ne(s, Str("old"))),
            Fails(4, Ne(Live, I(1))),
            Set(TextOf(q), old),
            Fails(5, Ne(new Call("MeasuresPair", [q]), I(3))),
            Fails(6, Ne(new Call("EmptiesPair", [q]), I(0))),
            Fails(7, Ne(TextOf(q), Str("old"))),
            Fails(8, Ne(Live, I(2))))],
        [], bagGlobals, trace: true, structs: [pairStruct]);

    var frame = new ClassType("Frame");
    var action = new DelegateType([], HType.Void);
    Expr CapturedOf(Expr instance) => new FieldRef(instance, "Frame", "s");
    var f = L("f");
    var d = L("d");
    ExpectLowered("borrowed-closures", "a lambda clears the captured variable its argument came from", [
        new Function("Frame.ctor", FunctionKind.Constructor, "Frame", [Param("this", frame)], HType.Void, [], Block.Of()),
        new Function("Frame.Clear", FunctionKind.Instance, "Frame", [Param("this", frame)], HType.Void, [], Block.Of(Set(CapturedOf(P("this")), none))),
        Static("CallsBack", [Param("d", action), Param("a", str)], HType.I32, [], Do(new Invoke(P("d"), [])), count, Set(keep, a), Ret(I(0))),
        Static("ClearsFrame", [Param("f", frame), Param("a", str)], HType.I32, [], Do(new Call("Frame.Clear", [P("f")])), count, Set(keep, a), Ret(I(0))),
        Work([Var("f", frame), Var("d", action)],
            Set(f, new New("Frame", "Frame.ctor", [])),
            Set(d, new MakeDelegate("Frame.Clear", f, action)),
            Set(CapturedOf(f), old),
            Fails(1, Ne(new Call("CallsBack", [d, CapturedOf(f)]), I(0))),
            Fails(2, Ne(counted, I(2))),
            Fails(3, Ne(keep, Str("old"))),
            Set(keep, none),
            Set(CapturedOf(f), old),
            Fails(4, Ne(new Call("ClearsFrame", [f, CapturedOf(f)]), I(0))),
            Fails(5, Ne(counted, I(2))),
            Fails(6, Ne(keep, Str("old"))),
            Set(keep, none),
            Set(d, new Default(action)),
            new Free(f))],
        [new ClassDef("Frame", null, [new Field("s", str)], [])], bagGlobals, trace: true, capabilities: [Capabilities.Delegates]);

    var user = new ClassType("User");
    var clearer = new ClassType("Clearer");
    ImmutableArray<Function> users = [
        new Function("User.ctor", FunctionKind.Constructor, "User", [Param("this", user)], HType.Void, [], Block.Of()),
        new Function("Clearer.ctor", FunctionKind.Constructor, "Clearer", [Param("this", clearer)], HType.Void, [], Block.Of()),
        new Function("User.Use", FunctionKind.Virtual, "User", [Param("this", user), Param("b", bag), Param("a", str)], HType.I32, [], Block.Of(Ret(new StringLength(a))))];
    var clearing = new Function("Clearer.Use", FunctionKind.Virtual, "Clearer", [Param("this", clearer), Param("b", bag), Param("a", str)], HType.I32, [],
        Block.Of(Set(NameOf(pb), none), count, Set(keep, a), Ret(I(0)))) { Overrides = "User.Use" };
    ImmutableArray<ClassDef> userClasses = [bagClass, new ClassDef("User", null, [], []), new ClassDef("Clearer", "User", [], [])];
    ExpectLowered("borrowed-virtual", "an override clears the field its argument came from", [bagConstructor, .. users, clearing,
        Work([Var("b", bag), Var("u", user)],
            Set(b, NewBag()),
            Set(NameOf(b), old),
            Set(L("u"), new HConvert(new New("Clearer", "Clearer.ctor", []), user)),
            Fails(1, Ne(new VirtualCall("User.Use", [L("u"), b, NameOf(b)]), I(0))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Set(keep, none),
            new Free(L("u")),
            new Free(b))],
        userClasses, bagGlobals, trace: true, capabilities: [Capabilities.VirtualDispatch]);

    // Lowered alone: the retains left in a function. A field passed to a call that only reads it, or to an override or an interface's
    // implementation none of which writes it, an array indexed by a call that cannot write it, and a parameter passed by reference to
    // a callee that only reads through it, have none; where the callee, an override or an implementation writes it, or the module is a
    // library (no entry point), whose classes others may derive from, the read is retained.
    int RetainsIn(Module module, string function, bool closed = false)
    {
        var lowered = NativeCompiler.Lnir.LifetimeLowering.Lower(module with { LifetimesExplicit = false }, closed);
        var retains = 0;
        var stack = new List<object> { lowered.Functions.First(fn => fn.Name == function).Body };
        var children = new List<object>();
        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            if (node is Retain) retains++;
            children.Clear();
            Nodes.AddChildren(node, children);
            stack.AddRange(children);
        }
        return retains;
    }
    var reads = Static("Reads", [Param("a", str)], HType.I32, [], Ret(new StringLength(a)));
    var clears = Static("ClearsName", [Param("b", bag), Param("a", str)], HType.I32, [], Set(NameOf(pb), none), Ret(I(0)));
    Module Lone(ImmutableArray<Function> functions, ImmutableArray<ClassDef> classes) => MakeModule("lone", functions, classes) with { Globals = bagGlobals };
    Check(RetainsIn(Lone([reads, Static("Work", [Param("b", bag)], HType.I32, [], Ret(new Call("Reads", [NameOf(pb)])))], [bagClass]), "Work") == 0,
        "lowered: a field passed to a callee that only reads it is not retained");
    Check(RetainsIn(Lone([clears, Static("Work", [Param("b", bag)], HType.I32, [], Ret(new Call("ClearsName", [pb, NameOf(pb)])))], [bagClass]), "Work") == 1,
        "lowered: a field passed to a callee that clears it is retained");
    var index = Static("Index", [Param("b", bag)], HType.I32, [], Ret(I(0)));
    var clearsIndex = Static("Index", [Param("b", bag)], HType.I32, [], Set(ItemsOf(pb), new Default(strings)), Ret(I(0)));
    var indexed = Static("Work", [Param("b", bag)], HType.I32, [], Ret(new StringLength(At(ItemsOf(pb), new Call("Index", [pb])))));
    Check(RetainsIn(Lone([index, indexed], [bagClass]), "Work") == 1,
        "lowered: an array indexed by a call that cannot write it is read where it is (its element retained)");
    Check(RetainsIn(Lone([clearsIndex, indexed], [bagClass]), "Work") == 2,
        "lowered: an array indexed by a call that clears it is retained");
    var virtualWork = Static("Work", [Param("u", user), Param("b", bag)], HType.I32, [], Ret(new VirtualCall("User.Use", [P("u"), pb, NameOf(pb)])));
    var readingOverride = clearing with { Body = Block.Of(Ret(I(1))) };
    Check(RetainsIn(Lone([.. users, readingOverride, virtualWork], userClasses), "Work") == 0,
        "lowered: a field passed to a virtual function none of whose overrides writes it is not retained");
    Check(RetainsIn(Lone([.. users, clearing, virtualWork], userClasses), "Work") == 1,
        "lowered: a field passed to a virtual function an override of which clears it is retained");
    Check(RetainsIn(Lone([.. users, readingOverride, virtualWork], userClasses) with { EntryPoint = null }, "Work") == 1,
        "lowered: a field passed to a virtual function of a library's module is retained");
    // A virtual call writes through a reference what its overrides write through it: the field passed by reference and by value, and
    // a parameter passed by reference (owned, retained on entry), where an override renews the reference's string.
    var renew = new Function("User.Renew", FunctionKind.Virtual, "User", [Param("this", user), reference, Param("a", str)], HType.I32, [], Block.Of(Ret(I(0))));
    var renewing = new Function("Clearer.Renew", FunctionKind.Virtual, "Clearer", [Param("this", clearer), reference, Param("a", str)], HType.I32, [],
        Block.Of(Set(P("r"), none), Ret(new StringLength(a)))) { Overrides = "User.Renew" };
    var reading = renewing with { Body = Block.Of(Ret(new StringLength(a))) };
    ImmutableArray<Function> renewWork = [
        Static("Work", [Param("u", user), Param("b", bag)], HType.I32, [], Ret(new VirtualCall("User.Renew", [P("u"), NameOf(pb), NameOf(pb)]))),
        Static("RenewsVirtually", [Param("u", user), Param("p", str)], HType.I32, [], Do(new VirtualCall("User.Renew", [P("u"), P("p"), Str("x")])), Ret(new StringLength(P("p"))))];
    var renewed = Lone([.. users, renew, renewing, .. renewWork], userClasses);
    var read = Lone([.. users, renew, reading, .. renewWork], userClasses);
    Check(RetainsIn(renewed, "Work") == 1 && RetainsIn(read, "Work") == 0,
        "lowered: a field passed by reference and by value to a virtual function is retained where an override writes through the reference");
    Check(RetainsIn(renewed, "RenewsVirtually") == 1 && RetainsIn(read, "RenewsVirtually") == 0,
        "lowered: a parameter passed by reference to a virtual function is owned where an override writes through the reference");
    var readerType = new InterfaceType("IReader");
    var reader = new InterfaceDef("IReader", ["IReader.Read"]);
    var implementation = new ClassType("Impl");
    Module WithReader(Stmt body) => Lone([
        new Function("IReader.Read", FunctionKind.Virtual, "IReader", [Param("this", readerType), Param("b", bag), Param("a", str)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("Impl.Read", FunctionKind.Instance, "Impl", [Param("this", implementation), Param("b", bag), Param("a", str)], HType.I32, [], Block.Of(body, Ret(I(0)))),
        Static("Work", [Param("r", readerType), Param("b", bag)], HType.I32, [], Ret(new VirtualCall("IReader.Read", [P("r"), pb, NameOf(pb)])))],
        [bagClass, new ClassDef("Impl", null, [], ["IReader"]) { Implementations = [new Implementation("IReader.Read", "Impl.Read")] }]) with { Interfaces = [reader] };
    Check(RetainsIn(WithReader(Set(counted, new StringLength(a))), "Work") == 0,
        "lowered: a field passed to an interface's method no implementation of which writes it is not retained");
    Check(RetainsIn(WithReader(Set(NameOf(pb), none)), "Work") == 1,
        "lowered: a field passed to an interface's method an implementation of which clears it is retained");
    var lowerAt = MakeModule("lone", [.. referenceParameters], []) with { Structs = [pairStruct] };
    Check(RetainsIn(lowerAt, "PeeksAt") == 0 && RetainsIn(lowerAt, "MeasuresPair") == 0,
        "lowered: a parameter passed by reference to a callee that only reads through it is not owned");
    Check(RetainsIn(lowerAt, "RenewsAt") == 1 && RetainsIn(lowerAt, "EmptiesPair") == 1,
        "lowered: a parameter passed by reference to a callee that writes through it is owned, retained on entry");
    // One that lets the reference's address go is owned too: a write through the address later releases what it holds.
    var lowerEscaping = MakeModule("lone", [Static("Keeps", [reference], HType.Void, [], Do(new AddressOf(P("r")))),
        Static("KeepsAt", [Param("p", str)], HType.I32, [], Do(new Call("Keeps", [P("p")])), Ret(new StringLength(P("p"))))], []);
    Check(RetainsIn(lowerEscaping, "KeepsAt") == 1, "lowered: a parameter passed by reference to a callee that lets its address go is owned");
    // A parameter whose address is taken is owned only where something may write through the address (TO-DO "Platform: A Parameter's
    // Address Taken Without Holding It"; the LNIR implementation.md, "A parameter's address"). A frame that holds the address for a
    // nested routine, as Native Pascal's holds an outer routine's const parameter, a pointer local, an address given to callees and
    // read through or compared leave it borrowed; a store through the frame's field or the local, a callee that stores through the
    // address or keeps it, native code given it, and a frame in a module that is not closed (a library's, whose fields other modules'
    // code may read) have it owned. Run, the nested routine that clears the frame's field finds the caller's string alive.
    var frameType = new ClassType("Frame");
    var stringPointer = new PointerType(str);
    var voidPointerType = new PointerType(HType.Void);
    ImmutableArray<ClassDef> frameClasses = [new ClassDef("FrameRoot", null, [], []), new ClassDef("Frame", "FrameRoot", [new Field("a", stringPointer)], []) { Counted = true }];
    var frameConstructor = new Function("Frame.ctor", FunctionKind.Constructor, "Frame", [Param("this", frameType)], HType.Void, [], Block.Of());
    Expr AddressIn(Expr frame) => new FieldRef(frame, "Frame", "a");
    Function Outer(string name, string nested) => Static(name, [Param("a", str)], HType.I32, [Var("f", frameType)],
        Set(L("f"), new New("Frame", "Frame.ctor", [])), Set(AddressIn(L("f")), new AddressOf(a)), Ret(new Call(nested, [L("f")])));
    var readsFrame = Static("Nested", [Param("given", frameType)], HType.I32, [], Ret(new StringLength(new Deref(AddressIn(P("given"))))));
    var clearsFrame = Static("Nested", [Param("given", frameType)], HType.I32, [], Set(new Deref(AddressIn(P("given"))), none), Ret(I(0)));
    Module Framed(Function nested) => Lone([frameConstructor, Outer("Outer", "Nested"), nested], frameClasses);
    Check(RetainsIn(Framed(readsFrame), "Outer", closed: true) == 0,
        "lowered: a parameter whose address a frame holds for a nested routine that only reads through it is not owned");
    Check(RetainsIn(Framed(clearsFrame), "Outer", closed: true) == 1,
        "lowered: a parameter whose address a frame holds for a nested routine that stores through it is owned, retained on entry");
    Check(RetainsIn(Framed(readsFrame), "Outer") == 1,
        "lowered: a parameter whose address a frame holds in a module that is not closed is owned: other modules' code may read the field");
    Check(RetainsIn(Lone([Static("Local", [Param("a", str)], HType.I32, [Var("p", stringPointer)], Set(L("p"), new AddressOf(a)),
        Ret(new StringLength(new Deref(L("p")))))], []), "Local", closed: true) == 0, "lowered: a parameter whose address a pointer local holds and reads through is not owned");
    Check(RetainsIn(Lone([Static("Local", [Param("a", str)], HType.I32, [Var("p", stringPointer)], Set(L("p"), new AddressOf(a)),
        Set(new Deref(L("p")), Add(Str("n"), Str("ew"))), Ret(I(0)))], []), "Local", closed: true) == 1, "lowered: a parameter whose address a pointer local holds and stores through is owned");
    var pointerReader = Static("Reader", [Param("p", stringPointer)], HType.I32, [], Ret(new StringLength(new Deref(P("p")))));
    var pointerWriter = Static("Writer", [Param("p", stringPointer)], HType.I32, [], Set(new Deref(P("p")), none), Ret(I(0)));
    var pointerKeeper = Static("Keeper", [Param("p", stringPointer)], HType.I32, [], Set(new GlobalRef("kept"), P("p")), Ret(I(0)));
    Module GivesTo(string callee, params Function[] functions) => Lone([.. functions,
        Static("PassesOn", [Param("p", stringPointer)], HType.I32, [], Ret(new Call(callee, [new HConvert(new HConvert(P("p"), voidPointerType), stringPointer)]))),
        Static("Gives", [Param("a", str)], HType.I32, [], Ret(new Call("PassesOn", [new AddressOf(a)])))], []) with { Globals = [.. bagGlobals, new Global("kept", stringPointer)] };
    Check(RetainsIn(GivesTo("Reader", pointerReader), "Gives", closed: true) == 0,
        "lowered: a parameter whose address goes, through a callee and conversions, to a callee that only reads through it is not owned");
    Check(RetainsIn(GivesTo("Writer", pointerWriter), "Gives", closed: true) == 1,
        "lowered: a parameter whose address goes, through a callee, to a callee that stores through it is owned");
    Check(RetainsIn(GivesTo("Keeper", pointerKeeper), "Gives", closed: true) == 1,
        "lowered: a parameter whose address goes, through a callee, to a callee that keeps it in a global is owned");
    var pointerImport = new Function("Peek", FunctionKind.Static, null, [Param("p", voidPointerType)], HType.Void, [], Block.Of()) { ImportLibrary = "kernel32", ImportName = "Peek" };
    Check(RetainsIn(Lone([pointerImport, Static("Native", [Param("a", str)], HType.I32, [], Do(new Call("Peek", [new HConvert(new AddressOf(a), voidPointerType)])),
        Ret(I(0)))], []), "Native", closed: true) == 1, "lowered: a parameter whose address goes to native code is owned");
    Expr Reinterpreted() => new Deref(new HConvert(new AddressOf(a), stringPointer));
    Check(RetainsIn(Lone([Static("Reads", [Param("a", str)], HType.I32, [], Fails(1, Eq(new AddressOf(a), new AddressOf(a))),
        Ret(new StringLength(Reinterpreted())))], []), "Reads", closed: true) == 0,
        "lowered: a parameter whose address is read through at once, as C#'s Unsafe.As reads, or compared is not owned");
    Check(RetainsIn(Lone([Static("Writes", [Param("a", str)], HType.I32, [], Set(Reinterpreted(), Add(Str("n"), Str("ew"))), Ret(I(0)))], []), "Writes", closed: true) == 1,
        "lowered: a parameter whose address is stored through at once, as C#'s Unsafe.As writes, is owned");
    ExpectLowered("address-frame", "a nested routine reads its outer routine's parameter through the frame, or clears it there", [frameConstructor,
        readsFrame with { Name = "ReadsFrame" }, clearsFrame with { Name = "ClearsFrame" }, Outer("OuterReading", "ReadsFrame"), Outer("OuterClearing", "ClearsFrame"),
        Work([Var("s", str)],
            Set(s, old),
            Fails(1, Ne(new Call("OuterReading", [s]), I(3))),
            Fails(2, Ne(s, Str("old"))),
            Fails(3, Ne(new Call("OuterClearing", [s]), I(0))),
            Fails(4, Ne(s, Str("old"))),
            Fails(5, Ne(Live, I(1))))],
        frameClasses, bagGlobals, trace: true);
    // An import writes nothing of the program's but through what native code may call back: the functions whose addresses the program
    // gives it. A callee that calls one reads the field where it is, until the program gives native code a function that clears it.
    var import = new Function("Ticks", FunctionKind.Static, null, [], HType.U32, [], Block.Of()) { ImportLibrary = "kernel32", ImportName = "GetTickCount" };
    var callsNative = Static("Native", [Param("a", str)], HType.I32, [], Do(new Call("Ticks", [])), Ret(new StringLength(a)));
    var nativeWork = Static("Work", [Param("b", bag)], HType.I32, [], Ret(new Call("Native", [NameOf(pb)])));
    var clearsBags = Static("ClearsBags", [], HType.Void, [], Set(lastString, none));
    Check(RetainsIn(Lone([import, callsNative, nativeWork, clearsBags], [bagClass]), "Work") == 0,
        "lowered: a field passed to a callee that calls an import is not retained");
    var givesAddress = Static("Gives", [], HType.Void, [Var("code", new PointerType(HType.Void))], Set(L("code"), new FunctionAddress("ClearsBags")));
    var nativeLast = Static("Work", [], HType.I32, [], Ret(new Call("Native", [lastString])));
    Check(RetainsIn(Lone([import, callsNative, nativeLast, clearsBags, givesAddress], []), "Work") == 1,
        "lowered: a global passed to a callee that calls an import is retained where native code may call back a function that clears it");
    // A counted class's destructor runs where its object's last reference goes: in a callee that ends one, not in one that only reads.
    ImmutableArray<ClassDef> resource = [new ClassDef("Root", null, [], []), new ClassDef("Res", "Root", [], []) { Counted = true }];
    ImmutableArray<Function> resourceFunctions = [
        new Function("Res.ctor", FunctionKind.Constructor, "Res", [Param("this", new ClassType("Res"))], HType.Void, [], Block.Of()),
        new Function("Res.Finalize", FunctionKind.Destructor, "Res", [Param("this", new ClassType("Res"))], HType.Void, [], Block.Of(Set(lastString, none))),
        Static("Drops", [Param("a", str)], HType.I32, [], Do(new New("Res", "Res.ctor", [])), count, Set(keep, a), Ret(I(0)))];
    Check(RetainsIn(Lone([.. resourceFunctions, reads, Static("Work", [], HType.I32, [], Ret(new Call("Reads", [lastString])))], resource), "Work") == 0,
        "lowered: a global passed to a callee that ends no object is not retained, though a destructor clears it");
    Check(RetainsIn(Lone([.. resourceFunctions, Static("Work", [], HType.I32, [], Ret(new Call("Drops", [lastString])))], resource), "Work") == 1,
        "lowered: a global passed to a callee that ends an object whose destructor clears it is retained");
    ExpectLowered("borrowed-destructor", "a callee ends an object whose destructor clears the global its argument came from", [.. resourceFunctions,
        Work([],
            Set(lastString, old),
            Fails(1, Ne(new Call("Drops", [lastString]), I(0))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Fails(4, Ne(lastString, Null)),
            Set(keep, none))],
        resource, bagGlobals, trace: true);
    // A Free with InstanceOnly runs no root's Free role, only the destructors and the releases HNIR's own Free runs (TO-DO "LNIR: Borrowing's
    // Summary of a Free With InstanceOnly"; Documents/architecture/pascal-csharp-across-draft.md, section 7.5): a global passed to a callee
    // that frees so is not retained, though the root's role clears it; one passed to a callee whose plain Free runs the role is. Run, the
    // first callee finds the global's string where it was, and the second its argument alive after the role cleared the global.
    var thing = new ClassType("Thing");
    ImmutableArray<ClassDef> rooted = [new ClassDef("Root", null, [], []), new ClassDef("Thing", "Root", [], [])];
    ImmutableArray<RootMethod> freeRole = [new RootMethod("Root", RootRoles.Free, "Root.Free")];
    ImmutableArray<Function> rootedFunctions = [
        new Function("Root.Free", FunctionKind.Instance, "Root", [Param("Self", new ClassType("Root"))], HType.Void, [],
            Block.Of(Set(lastString, none), new Free(P("Self")) { InstanceOnly = true }, new Return(null))),
        new Function("Thing.ctor", FunctionKind.Constructor, "Thing", [Param("this", thing)], HType.Void, [], Block.Of()),
        Static("EndsInstance", [Param("t", thing), Param("a", str)], HType.I32, [], new Free(P("t")) { InstanceOnly = true }, count, Set(keep, a), Ret(I(0))),
        Static("Ends", [Param("t", thing), Param("a", str)], HType.I32, [], new Free(P("t")), count, Set(keep, a), Ret(I(0)))];
    Module Rooted(string callee) =>
        Lone([.. rootedFunctions, Static("Work", [Param("t", thing)], HType.I32, [], Ret(new Call(callee, [P("t"), lastString])))], rooted) with { RootMethods = freeRole };
    Check(RetainsIn(Rooted("EndsInstance"), "Work") == 0,
        "lowered: a global passed to a callee that frees an object with InstanceOnly is not retained, though the root's Free role clears it");
    Check(RetainsIn(Rooted("Ends"), "Work") == 1,
        "lowered: a global passed to a callee that frees an object through the root's Free role, which clears it, is retained");
    var freeingInstance = MakeModule("borrowed-free-instance", [.. rootedFunctions,
        Work([Var("t", thing)],
            Set(lastString, old),
            Set(L("t"), new New("Thing", "Thing.ctor", [])),
            Fails(1, Ne(new Call("EndsInstance", [L("t"), lastString]), I(0))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Fails(4, Ne(lastString, Str("old"))),
            Set(keep, none),
            Set(L("t"), new New("Thing", "Thing.ctor", [])),
            Fails(5, Ne(new Call("Ends", [L("t"), lastString]), I(0))),
            Fails(6, Ne(counted, I(1))),
            Fails(7, Ne(keep, Str("old"))),
            Fails(8, Ne(lastString, Null)),
            Set(keep, none)),
        MainOf([Var("r", HType.I32)], Set(L("r"), new Call("Work", [])), new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null), Fails(99, Ne(Live, I(0))), Ret(I(42)))], rooted)
        with { Globals = bagGlobals, LifetimesExplicit = false, RootMethods = freeRole };
    foreach (var (optimize, traced) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(freeingInstance, optimize, traced);
        Check(code == 42, $"borrowed-free-instance {(optimize ? "-O2" : "-O0")}{(traced ? " traced" : "")}: a callee frees with InstanceOnly, then through the root's Free role, which clears the global its argument came from:"
            + $" exit code {code?.ToString() ?? "(none)"}, expected 42" + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
    // A NewThrough with InstanceOnly runs none of the root's construction roles, as New's (TO-DO-PAS "Native Pascal: TObject.NewInstance, an
    // Object Made Without Its Constructor, as Delphi"; the object model draft, section 4.4): a global passed to a callee that makes an object
    // so is not retained, though the root's Constructing role clears it; one passed to a callee whose plain NewThrough runs the role is.
    var thingHandle = new ClassHandleType("Thing");
    ImmutableArray<Function> makingFunctions = [
        Static("Root.Constructing", [Param("Self", new ClassType("Root"))], HType.Void, [], Set(lastString, none), new Return(null)),
        new Function("Thing.ctor", FunctionKind.Constructor, "Thing", [Param("this", thing)], HType.Void, [], Block.Of()),
        Static("MakesInstance", [Param("h", thingHandle), Param("a", str)], HType.I32, [Var("t", thing)],
            Set(L("t"), new NewThrough(P("h"), "Thing.ctor", []) { InstanceOnly = true }), new Free(L("t")), count, Set(keep, a), Ret(I(0))),
        Static("Makes", [Param("h", thingHandle), Param("a", str)], HType.I32, [Var("t", thing)],
            Set(L("t"), new NewThrough(P("h"), "Thing.ctor", [])), new Free(L("t")), count, Set(keep, a), Ret(I(0)))];
    Module Making(string callee) =>
        Lone([.. makingFunctions, Static("Work", [Param("h", thingHandle)], HType.I32, [], Ret(new Call(callee, [P("h"), lastString])))], rooted)
        with { RootMethods = [new RootMethod("Root", RootRoles.Constructing, "Root.Constructing")] };
    Check(RetainsIn(Making("MakesInstance"), "Work") == 0,
        "lowered: a global passed to a callee that makes an object by NewThrough with InstanceOnly is not retained, though the root's Constructing role clears it");
    Check(RetainsIn(Making("Makes"), "Work") == 1,
        "lowered: a global passed to a callee that makes an object by NewThrough, whose root's Constructing role clears it, is retained");
    // The roots' NewInstance (the object model draft, section 6.5, part B): New of a class whose slot holds an override calls it, and NewThrough
    // under a root that names the role calls the slot, so a global passed to a callee that makes such an object, where the override clears the
    // global, is retained, and one given to such a New's constructor is too, the override running while it is in use; a global passed to a callee
    // whose New finds the root's own function in the slot is not, though that function clears it, since the platform makes the object in its
    // place. Run at -O0, -O2 and traced, each callee finds its argument alive after the override cleared the global, and the root's own is not
    // called; without the summaries the argument was freed by the global's release (exit 4).
    var pooledHandle = new ClassHandleType("Root");
    Function PooledNewInstance(string owner, string? overrides) =>
        new(owner + ".NewInstance", FunctionKind.Virtual, owner, [Param("Self", new ClassHandleType(owner))], new ClassType("Root"), [],
            Block.Of(Set(lastString, none), Ret(new BeginInstance(P("Self"), null)))) { Overrides = overrides };
    Function PooledRoot(string name, FunctionKind kind, Stmt body) => new("Root." + name, kind, "Root", [Param("Self", new ClassType("Root"))], HType.Void, [], Block.Of(body, new Return(null)));
    var freesInstance = Do(new VirtualCall("Root.FreeInstance", [P("Self")]));
    ImmutableArray<ClassDef> pooledClasses = [new ClassDef("Root", null, [], []), new ClassDef("Thing", "Root", [], []), new ClassDef("Pooled", "Root", [], []),
        new ClassDef("Keeper", "Pooled", [], [])];
    ImmutableArray<Function> poolingFunctions = [
        PooledNewInstance("Root", null), PooledNewInstance("Pooled", "Root.NewInstance"),
        PooledRoot("FreeInstance", FunctionKind.Virtual, new Free(P("Self")) { InstanceOnly = true }), PooledRoot("Free", FunctionKind.Instance, freesInstance),
        PooledRoot("Unconstructed", FunctionKind.Instance, freesInstance),
        new Function("Root.ctor", FunctionKind.Constructor, "Root", [Param("this", new ClassType("Root"))], HType.Void, [], Block.Of()),
        new Function("Thing.ctor", FunctionKind.Constructor, "Thing", [Param("this", thing)], HType.Void, [], Block.Of()),
        new Function("Pooled.ctor", FunctionKind.Constructor, "Pooled", [Param("this", new ClassType("Pooled"))], HType.Void, [], Block.Of()),
        // Each reads its argument only, so that no caller hands it over: it is retained only where the callee may write the global (the
        // live objects counted after the override ran: 1 where the argument was kept alive, 0 where the global's release freed it).
        new Function("Keeper.ctor", FunctionKind.Constructor, "Keeper", [Param("this", new ClassType("Keeper")), Param("a", str)], HType.Void, [],
            Block.Of(count, Set(new GlobalRef("length"), new StringLength(P("a"))))),
        Static("MakesThing", [Param("a", str)], HType.I32, [Var("t", thing)], Set(L("t"), new New("Thing", "Thing.ctor", [])), new Free(L("t")), count, Ret(new StringLength(a))),
        Static("MakesPooled", [Param("a", str)], HType.I32, [Var("t", new ClassType("Pooled"))], Set(L("t"), new New("Pooled", "Pooled.ctor", [])), new Free(L("t")), count,
            Ret(new StringLength(a))),
        Static("MakesThrough", [Param("h", pooledHandle), Param("a", str)], HType.I32, [Var("t", new ClassType("Root"))], Set(L("t"), new NewThrough(P("h"), "Root.ctor", [])),
            new Free(L("t")), count, Ret(new StringLength(a))),
        Static("GivesKeeper", [], HType.I32, [Var("t", new ClassType("Keeper"))], Set(L("t"), new New("Keeper", "Keeper.ctor", [lastString])), new Free(L("t")),
            Ret(new GlobalRef("length")))];
    ImmutableArray<RootMethod> poolingRoles = [new RootMethod("Root", RootRoles.NewInstance, "Root.NewInstance"), new RootMethod("Root", RootRoles.FreeInstance, "Root.FreeInstance"),
        new RootMethod("Root", RootRoles.Free, "Root.Free"), new RootMethod("Root", RootRoles.Unconstructed, "Root.Unconstructed")];
    Module Pooling(params Function[] more) => Lone([.. poolingFunctions, .. more], pooledClasses) with
    {
        Globals = [.. bagGlobals, new Global("length", HType.I32)], RootMethods = poolingRoles,
        Capabilities = [.. MakeModule("", [], []).Capabilities, Capabilities.ClassHandles, Capabilities.VirtualDispatch],
    };
    Check(RetainsIn(Pooling(Static("Work", [], HType.I32, [], Ret(new Call("MakesPooled", [lastString])))), "Work") == 1,
        "lowered: a global passed to a callee whose New runs the override of its class's NewInstance, which clears it, is retained");
    Check(RetainsIn(Pooling(Static("Work", [Param("h", pooledHandle)], HType.I32, [], Ret(new Call("MakesThrough", [P("h"), lastString])))), "Work") == 1,
        "lowered: a global passed to a callee whose NewThrough calls the NewInstance slot, an override of which clears it, is retained");
    Check(RetainsIn(Pooling(Static("Work", [], HType.I32, [], Ret(new Call("MakesThing", [lastString])))), "Work") == 0,
        "lowered: a global passed to a callee whose New finds the root's own NewInstance in the slot is not retained, though that function clears it");
    Check(RetainsIn(Pooling(), "GivesKeeper") == 1,
        "lowered: a global given to New's constructor is retained where the override of its class's NewInstance clears it before the constructor runs");
    var newInstanceBorrowed = MakeModule("borrowed-new-instance", [.. poolingFunctions,
        Work([Var("n", HType.I32)],
            Set(lastString, old),
            Set(L("n"), new Call("MakesThing", [lastString])),
            Fails(1, Ne(L("n"), I(3))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(lastString, Str("old"))),
            Set(L("n"), new Call("MakesPooled", [lastString])),
            Fails(4, Ne(counted, I(1))),
            Fails(5, Ne(L("n"), I(3))),
            Fails(6, Ne(lastString, Null)),
            Set(lastString, old),
            Set(L("n"), new Call("MakesThrough", [new ClassHandle("Pooled"), lastString])),
            Fails(7, Ne(counted, I(1))),
            Fails(8, Ne(L("n"), I(3))),
            Fails(9, Ne(lastString, Null)),
            Set(lastString, old),
            Set(L("n"), new Call("GivesKeeper", [])),
            Fails(10, Ne(counted, I(1))),
            Fails(11, Ne(L("n"), I(3))),
            Fails(12, Ne(lastString, Null))),
        MainOf([Var("r", HType.I32)], Set(L("r"), new Call("Work", [])), new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null), Fails(99, Ne(Live, I(0))), Ret(I(42)))], pooledClasses)
        with
        {
            Globals = [.. bagGlobals, new Global("length", HType.I32)], LifetimesExplicit = false, RootMethods = poolingRoles,
            Capabilities = [.. MakeModule("", [], []).Capabilities, Capabilities.ClassHandles, Capabilities.VirtualDispatch],
        };
    foreach (var (optimize, traced) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(newInstanceBorrowed, optimize, traced);
        Check(code == 42, $"borrowed-new-instance {(optimize ? "-O2" : "-O0")}{(traced ? " traced" : "")}: callees make objects by New and NewThrough through the override of NewInstance,"
            + $" which clears the global their arguments came from, and by New of a class whose slot holds the root's own: exit code {code?.ToString() ?? "(none)"}, expected 42"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
    // Run (the object model draft, sections 4.2 and 4.4): NewThrough with InstanceOnly of the root's empty constructor, through a handle of the
    // root holding Made, makes an object of Made, its fields zero, no role run (Native Pascal's TObject.NewInstance); a method then called on it,
    // as Native Pascal runs a constructor called on an object, sets its fields, still no role, and Free ends it (exit codes 1 to 6). Of a
    // Constructs function, Made's override runs through the object's VMT, no role either (7, 8). A plain NewThrough runs the Constructing and
    // Constructed roles (9). Without the backend's InstanceOnly the roles ran (4).
    var rootType = new ClassType("Root");
    var madeType = new ClassType("Made");
    var o = L("o");
    Expr Roles() => new GlobalRef("roles");
    Stmt AddRoles(int value) => Set(Roles(), Add(Roles(), I(value)));
    Expr MadeField(string field) => new FieldRef(new HConvert(o, madeType), "Made", field);
    var instanceThrough = MakeModule("new-through-instance", [
        new Function("Root.ctor", FunctionKind.Constructor, "Root", [Param("this", rootType)], HType.Void, [], Block.Of()),
        new Function("Root.Make", FunctionKind.Virtual, "Root", [Param("this", rootType)], HType.Void, [], Block.Of()) { Constructs = true },
        new Function("Made.Make", FunctionKind.Virtual, "Made", [Param("this", madeType)], HType.Void, [], Block.Of(Set(new FieldRef(P("this"), "Made", "n"), I(5))))
            { Constructs = true, Overrides = "Root.Make" },
        new Function("Made.Init", FunctionKind.Instance, "Made", [Param("this", madeType)], HType.Void, [],
            Block.Of(Set(new FieldRef(P("this"), "Made", "n"), I(7)), Set(new FieldRef(P("this"), "Made", "s"), Add(Str("ab"), Str("c"))))),
        Static("Root.Constructing", [Param("Self", rootType)], HType.Void, [], AddRoles(1), new Return(null)),
        Static("Root.Constructed", [Param("Self", rootType)], HType.Void, [], AddRoles(10), new Return(null)),
        Work([Var("h", new ClassHandleType("Root")), Var("o", rootType)],
            Set(Roles(), I(0)),
            Set(L("h"), new ClassHandle("Made")),
            Set(o, new NewThrough(L("h"), "Root.ctor", []) { InstanceOnly = true }),
            Fails(1, Ne(new ClassOf(o), new ClassHandle("Made"))),
            Fails(2, Ne(MadeField("n"), I(0))),
            Fails(3, Ne(MadeField("s"), Null)),
            Fails(4, Ne(Roles(), I(0))),
            Do(new Call("Made.Init", [new HConvert(o, madeType)])),
            Fails(5, new Binary(BinaryOp.LogicalOr, Ne(MadeField("n"), I(7)), Ne(MadeField("s"), Str("abc")))),
            Fails(6, Ne(Roles(), I(0))),
            new Free(o),
            Set(o, new NewThrough(L("h"), "Root.Make", []) { InstanceOnly = true }),
            Fails(7, Ne(MadeField("n"), I(5))),
            Fails(8, Ne(Roles(), I(0))),
            new Free(o),
            Set(o, new NewThrough(L("h"), "Root.ctor", [])),
            Fails(9, Ne(Roles(), I(11))),
            new Free(o)),
        MainOf([Var("r", HType.I32)], Set(L("r"), new Call("Work", [])), new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null), Fails(99, Ne(Live, I(0))), Ret(I(42)))],
        [new ClassDef("Root", null, [], []), new ClassDef("Made", "Root", [new Field("n", HType.I32), new Field("s", str)], [])]) with
    {
        Globals = [new Global("roles", HType.I32)],
        LifetimesExplicit = false,
        RootMethods = [new RootMethod("Root", RootRoles.Constructing, "Root.Constructing"), new RootMethod("Root", RootRoles.Constructed, "Root.Constructed")],
    };
    instanceThrough = instanceThrough with
    {
        Capabilities = instanceThrough.Capabilities.Union([Capabilities.ClassHandles, Capabilities.VirtualConstructors, Capabilities.VirtualDispatch]),
    };
    foreach (var (optimize, traced) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(instanceThrough, optimize, traced);
        Check(code == 42, $"new-through-instance {(optimize ? "-O2" : "-O0")}{(traced ? " traced" : "")}: NewThrough with InstanceOnly makes an object of the handle's class,"
            + $" its fields zero, no role run, then a method sets them: exit code {code?.ToString() ?? "(none)"}, expected 42" + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
    // BeginInstance and EndInstance (the object model draft, section 6.5, part A): a BeginInstance writes what its class's allocator does, the
    // value initializers of its fields among it, as NewThrough's allocation does, and an EndInstance what a Free with InstanceOnly does, the
    // destructors and the fields' releases, no root's Free role. A global passed to a callee that begins an object whose field's value
    // initializer clears it is retained, one passed to a callee that begins an object with no field to begin is not; one passed to a callee that
    // ends an object whose destructor clears it is retained, one passed to a callee that ends an object whose root's Free role clears it is not.
    var clearingType = new StructType("Clearing");
    Module Beginning(string className) => Lone([
        Static("Clearing.Begin", [new Parameter("value", clearingType) { ByRef = true }], HType.Void, [], Set(lastString, none)),
        Static("Begins", [Param("h", new ClassHandleType(className)), Param("a", str)], HType.I32, [Var("t", new ClassType(className))],
            Set(L("t"), new BeginInstance(P("h"), null)), new Free(L("t")), count, Set(keep, a), Ret(I(0))),
        Static("Work", [Param("h", new ClassHandleType(className))], HType.I32, [], Ret(new Call("Begins", [P("h"), lastString])))],
        [new ClassDef("Cleared", null, [new Field("c", clearingType)], []), new ClassDef("Bare", null, [new Field("n", HType.I32)], [])])
        with { Structs = [new StructDef("Clearing", [new Field("tag", HType.I32)]) { ValueInitializer = "Clearing.Begin" }] };
    Check(RetainsIn(Beginning("Cleared"), "Work") == 1,
        "lowered: a global passed to a callee that begins an object by BeginInstance, whose field's value initializer clears it, is retained");
    Check(RetainsIn(Beginning("Bare"), "Work") == 0,
        "lowered: a global passed to a callee that begins an object by BeginInstance, with no field to begin, is not retained");
    var kept = new ClassType("Kept");
    Module Ending(string callee, HType type) => Lone([.. rootedFunctions,
        new Function("Kept.Finalize", FunctionKind.Destructor, "Kept", [Param("this", kept)], HType.Void, [], Block.Of(Set(lastString, none))),
        Static("EndsKept", [Param("k", kept), Param("a", str)], HType.I32, [], new EndInstance(P("k")), count, Set(keep, a), Ret(I(0))),
        Static("EndsThing", [Param("t", thing), Param("a", str)], HType.I32, [], new EndInstance(P("t")), count, Set(keep, a), Ret(I(0))),
        Static("Work", [Param("o", type)], HType.I32, [], Ret(new Call(callee, [P("o"), lastString])))], [.. rooted, new ClassDef("Kept", "Root", [], [])])
        with { RootMethods = freeRole };
    Check(RetainsIn(Ending("EndsKept", kept), "Work") == 1,
        "lowered: a global passed to a callee that ends an object by EndInstance, whose destructor clears it, is retained");
    Check(RetainsIn(Ending("EndsThing", thing), "Work") == 0,
        "lowered: a global passed to a callee that ends an object by EndInstance is not retained, though the root's Free role clears it");
    // RunFinalizers ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.2) calls the program's
    // finalizers: in a callee that runs it, a global one of them clears is retained, as for a call of it; in a library's module,
    // whose program has finalizers of its own, anything may be written. Run, the finalizer clears the global within the callee, and
    // runs no more at the program's end.
    var halts = Static("Halts", [Param("a", str)], HType.I32, [], new RunFinalizers(), count, Set(keep, a), Ret(I(0)));
    var clearsAtEnd = Static("ClearsLastAtEnd", [], HType.Void, [], Set(lastString, none));
    var haltsWork = Static("Work", [], HType.I32, [], Ret(new Call("Halts", [lastString])));
    Check(RetainsIn(Lone([halts, clearsAtEnd, haltsWork], []) with { Finalizers = ["ClearsLastAtEnd"] }, "Work") == 1,
        "lowered: a global passed to a callee that runs the finalizers, one of which clears it, is retained");
    Check(RetainsIn(Lone([halts, clearsAtEnd, haltsWork], []), "Work") == 0,
        "lowered: a global passed to a callee that runs the finalizers, none of which writes it, is not retained");
    Check(RetainsIn(Lone([halts, clearsAtEnd, haltsWork], []) with { EntryPoint = null }, "Work") == 1,
        "lowered: a global passed to a callee that runs the finalizers in a library's module is retained");
    var finalizing = MakeModule("borrowed-finalizers", [halts, clearsAtEnd,
        Work([],
            Set(lastString, old),
            Fails(1, Ne(new Call("Halts", [lastString]), I(0))),
            Fails(2, Ne(counted, I(1))),
            Fails(3, Ne(keep, Str("old"))),
            Fails(4, Ne(lastString, Null)),
            Set(keep, none)),
        MainOf([Var("r", HType.I32)], Set(L("r"), new Call("Work", [])), new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null), Fails(99, Ne(Live, I(0))), Ret(I(42)))], [])
        with { Globals = bagGlobals, LifetimesExplicit = false, Finalizers = ["ClearsLastAtEnd"] };
    foreach (var (optimize, traced) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(finalizing, optimize, traced);
        Check(code == 42, $"borrowed-finalizers {(optimize ? "-O2" : "-O0")}{(traced ? " traced" : "")}: a callee runs the finalizers, one of which clears the global its argument came from: exit code {code?.ToString() ?? "(none)"}, expected 42"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }

    // Imports that call back, and one that never does (TO-DO "Native C#: Imports That Never Call Back, for Borrowed Arguments"). A
    // program's own imports may call back what native code may reach, on the calling thread: here a window procedure, through
    // SendMessageW and through PeekMessageW and DispatchMessageW, and an EnumWindows callback, each clearing the field its caller's
    // argument came from and counting the live objects into `seen`. The argument is retained, so it is alive after the call (`seen` 1,
    // `keep` the old string; traced, no freed string read). Lowered alone, an import marked as never calling back (Function.NeverCallsBack,
    // kernel32's WriteFile, as the core marks it) lets a global's argument go without a retain, though native code may call back a
    // function that clears it; the same import unmarked keeps the retain.
    var voidPointer = new PointerType(HType.Void);
    var slots = new PointerType(voidPointer);
    var chars = new PointerType(HType.Char);
    Function Imported(string library, string entry, HType result, params (string Name, HType Type)[] parameters) =>
        new Function("Native." + entry, FunctionKind.Static, null, [.. parameters.Select(p => Param(p.Name, p.Type))], result, [], Block.Of())
            { ImportLibrary = library, ImportName = entry };
    Expr Native(string function, params Expr[] arguments) => new Call(function, [.. arguments]);
    Expr Pointer(long value) => new HConvert(new Const(value, HType.I64), voidPointer);
    Expr U32(uint value) => new Const(value, HType.U32);
    Expr U64(ulong value) => new Const(value, HType.U64);
    Expr I64(long value) => new Const(value, HType.I64);
    var instance = new HConvert(new SystemValue(SystemValueKind.ImageBase), voidPointer);
    (string, HType) window = ("window", voidPointer), message = ("message", HType.U32), wParam = ("wParam", HType.U64), lParam = ("lParam", HType.I64);
    ImmutableArray<Function> user32 = [
        Imported("user32", "RegisterClassW", HType.U16, ("windowClass", voidPointer)),
        Imported("user32", "UnregisterClassW", HType.I32, ("className", voidPointer), ("instance", voidPointer)),
        Imported("user32", "CreateWindowExW", voidPointer, ("exStyle", HType.U32), ("className", voidPointer), ("windowName", voidPointer), ("style", HType.U32),
            ("x", HType.I32), ("y", HType.I32), ("width", HType.I32), ("height", HType.I32), ("parent", voidPointer), ("menu", voidPointer), ("instance", voidPointer), ("parameter", voidPointer)),
        Imported("user32", "DestroyWindow", HType.I32, window),
        Imported("user32", "DefWindowProcW", HType.I64, window, message, wParam, lParam),
        Imported("user32", "SendMessageW", HType.I64, window, message, wParam, lParam),
        Imported("user32", "PostMessageW", HType.I32, window, message, wParam, lParam),
        Imported("user32", "PeekMessageW", HType.I32, ("message", voidPointer), window, ("first", HType.U32), ("last", HType.U32), ("remove", HType.U32)),
        Imported("user32", "DispatchMessageW", HType.I64, ("message", voidPointer)),
        Imported("user32", "EnumWindows", HType.I32, ("callback", voidPointer), lParam),
        Imported("kernel32", "LocalAlloc", voidPointer, ("flags", HType.U32), ("bytes", HType.U64)),
        Imported("kernel32", "LocalFree", voidPointer, ("memory", voidPointer))];
    const uint Clearing = 0x8001;   // WM_APP + 1
    var current = new GlobalRef("current");
    var calls = new GlobalRef("calls");
    var (cls, name, w, top, msg) = (L("cls"), L("name"), L("w"), L("top"), L("msg"));
    // The window procedure clears the field on the program's own message and leaves the others to DefWindowProcW; the enumeration's
    // callback clears it at its first window and stops.
    var procedure = Static("WindowProcedure", [Param(window.Item1, window.Item2), Param(message.Item1, message.Item2), Param(wParam.Item1, wParam.Item2), Param(lParam.Item1, lParam.Item2)], HType.I64, [],
        new If(Eq(P("message"), U32(Clearing)), Block.Of(Set(NameOf(current), none), count, Ret(I64(0))), null),
        Ret(Native("Native.DefWindowProcW", P("window"), P("message"), P("wParam"), P("lParam"))));
    var enumerated = Static("EnumerateWindow", [Param(window.Item1, window.Item2), Param(lParam.Item1, lParam.Item2)], HType.I32, [],
        new If(Eq(calls, I(0)), Block.Of(Set(NameOf(current), none), count), null),
        Set(calls, Add(calls, I(1))),
        Ret(I(0)));
    var sends = Static("Sends", [Param("w", voidPointer), Param("a", str)], HType.I32, [],
        Do(Native("Native.SendMessageW", P("w"), U32(Clearing), U64(0), I64(0))), Set(keep, a), Ret(new StringLength(a)));
    // Each callee calls only the imports it checks: the message is posted and its buffer made by the caller.
    var dispatches = Static("Dispatches", [Param("w", voidPointer), Param("msg", voidPointer), Param("a", str)], HType.I32, [],
        Do(Native("Native.PeekMessageW", P("msg"), P("w"), U32(0), U32(0), U32(1))),
        Do(Native("Native.DispatchMessageW", P("msg"))),
        Set(keep, a), Ret(new StringLength(a)));
    var enumerates = Static("Enumerates", [Param("a", str)], HType.I32, [],
        Do(Native("Native.EnumWindows", new FunctionAddress("EnumerateWindow"), I64(0))), Set(keep, a), Ret(new StringLength(a)));
    // A window class of its own (the procedure, the instance, a name), a window only for messages (HWND_MESSAGE's parent) and a hidden
    // top-level one, which EnumWindows finds at least.
    Stmt Slot(int index, Expr value) => Set(new Deref(new Binary(BinaryOp.Add, new HConvert(cls, slots), I64(index))), value);
    Stmt Letter(int index, char c) => Set(new Deref(new Binary(BinaryOp.Add, name, I64(index))), Ch(c));
    Expr Window(uint style, Expr parent) => Native("Native.CreateWindowExW", U32(0), new HConvert(name, voidPointer), Pointer(0), U32(style), I(0), I(0), I(0), I(0),
        parent, Pointer(0), instance, Pointer(0));
    ExpectLowered("callbacks-retained", "a window procedure through SendMessageW and DispatchMessageW, and an EnumWindows callback, clear the field their caller's argument came from",
        [bagConstructor, .. user32, procedure, enumerated, sends, dispatches, enumerates,
        Work([Var("b", bag), Var("cls", voidPointer), Var("name", chars), Var("w", voidPointer), Var("top", voidPointer), Var("msg", voidPointer)],
            Set(cls, Native("Native.LocalAlloc", U32(0x40), U64(72))),
            Set(name, new HConvert(Native("Native.LocalAlloc", U32(0x40), U64(32)), chars)),
            Letter(0, 'N'), Letter(1, 'c'), Letter(2, 'B'), Letter(3, 'o'), Letter(4, 'r'), Letter(5, 'r'), Letter(6, 'o'), Letter(7, 'w'),
            Slot(1, new FunctionAddress("WindowProcedure")),
            Slot(3, instance),
            Slot(8, new HConvert(name, voidPointer)),
            Fails(1, Eq(Native("Native.RegisterClassW", cls), new Const((ushort)0, HType.U16))),
            Set(w, Window(0, Pointer(-3))),
            Fails(2, Eq(w, Pointer(0))),
            Set(b, NewBag()),
            Set(current, b),
            Set(NameOf(b), old),
            Fails(3, Ne(Native("Sends", w, NameOf(b)), I(3))),
            Fails(4, Ne(counted, I(1))),
            Fails(5, Ne(keep, Str("old"))),
            Fails(6, Ne(NameOf(b), Null)),
            Set(keep, none),
            Set(NameOf(b), old),
            Set(msg, Native("Native.LocalAlloc", U32(0x40), U64(48))),
            Do(Native("Native.PostMessageW", w, U32(Clearing), U64(0), I64(0))),
            Fails(7, Ne(Native("Dispatches", w, msg, NameOf(b)), I(3))),
            Do(Native("Native.LocalFree", msg)),
            Fails(8, Ne(counted, I(1))),
            Fails(9, Ne(keep, Str("old"))),
            Set(keep, none),
            Set(top, Window(0x80000000, Pointer(0))),
            Fails(10, Eq(top, Pointer(0))),
            Set(NameOf(b), old),
            Fails(11, Ne(Native("Enumerates", NameOf(b)), I(3))),
            Fails(12, Ne(calls, I(1))),
            Fails(13, Ne(counted, I(1))),
            Fails(14, Ne(keep, Str("old"))),
            Set(keep, none),
            Do(Native("Native.DestroyWindow", top)),
            Do(Native("Native.DestroyWindow", w)),
            Do(Native("Native.UnregisterClassW", new HConvert(name, voidPointer), instance)),
            Do(Native("Native.LocalFree", new HConvert(name, voidPointer))),
            Do(Native("Native.LocalFree", cls)),
            Set(current, new Default(bag)),
            new Free(b))],
        [bagClass], [.. bagGlobals, new Global("current", bag), new Global("calls", HType.I32)], trace: true);

    var writeFile = Imported("kernel32", "WriteFile", HType.I32, ("file", voidPointer), ("buffer", voidPointer), ("count", HType.U32), ("written", voidPointer), ("overlapped", voidPointer));
    var writes = Static("Writes", [Param("a", str)], HType.I32, [],
        Do(Native("Native.WriteFile", Pointer(0), Pointer(0), U32(0), Pointer(0), Pointer(0))), Ret(new StringLength(a)));
    var writesLast = Static("Work", [], HType.I32, [], Ret(new Call("Writes", [lastString])));
    Check(RetainsIn(Lone([writeFile with { NeverCallsBack = true }, writes, writesLast, clearsBags, givesAddress], []), "Work") == 0,
        "lowered: a global passed to a callee that calls an import that never calls back (kernel32's WriteFile, as the core marks it) is not retained, though native code may call back a function that clears it");
    Check(RetainsIn(Lone([writeFile, writes, writesLast, clearsBags, givesAddress], []), "Work") == 1,
        "lowered: a global passed to a callee that calls the same import unmarked is retained, since native code may call back a function that clears it");
}

// nint[] and long[] one array (TO-DO "Platform: nint[] and long[] One Array on the 64-bit Target"; ArrayType.ConvertKind): a long[]
// converted to an nint[] is the same array, written through one and read through the other, both ways, a ulong[] as an nuint[] too;
// nested, an element of a long[][]'s array written through the nint[][], and an array made as an nint[] stored through the nint[][]
// into the long[][], which the backend does not check against the long[][]'s elements (StoresAlike), and a long[] into an nint[][]
// so; the runtime's type tests stay .NET's, where an array made as an nint[] is no long[]. Nothing is left alive.
{
    var nint = HType.Primitive(PrimitiveKind.NInt);
    var nuint = HType.Primitive(PrimitiveKind.NUInt);
    var nints = new ArrayType(nint);
    var longs = new ArrayType(HType.I64);
    var nintRows = new ArrayType(nints);
    var longRows = new ArrayType(longs);
    Const Long(long value) => new(value, HType.I64);
    Const NInt(long value) => new(value, nint);
    var longsA = L("longsA");
    var nintsB = L("nintsB");
    var rowsA = L("rowsA");
    var rowsB = L("rowsB");
    var madeRows = L("madeRows");
    var seenRows = L("seenRows");
    var ulongs = L("ulongs");
    var nuints = L("nuints");
    var made = L("made");
    ExpectLowered("nint-long-arrays", "an nint[] and a long[] one array, nested too", [Work([Var("longsA", longs), Var("nintsB", nints),
            Var("rowsA", longRows), Var("rowsB", nintRows), Var("madeRows", nintRows), Var("seenRows", longRows),
            Var("ulongs", new ArrayType(HType.U64)), Var("nuints", new ArrayType(nuint)), Var("made", nints)],
        Set(longsA, new NewArray(HType.I64, I(2))),
        Set(nintsB, new HConvert(longsA, nints)),
        Set(At(nintsB, I(0)), NInt(-1)),
        Fails(1, Ne(At(longsA, I(0)), Long(-1))),
        Set(At(longsA, I(1)), Long(0x123456789AB)),
        Fails(2, Ne(At(nintsB, I(1)), NInt(0x123456789AB))),
        Fails(3, Ne(new ArrayLength(nintsB), I(2))),
        Fails(4, Ne(new HConvert(nintsB, longs), longsA)),
        Set(ulongs, new NewArray(HType.U64, I(1))),
        Set(nuints, new HConvert(ulongs, new ArrayType(nuint))),
        Set(At(nuints, I(0)), new Const(ulong.MaxValue, nuint)),
        Fails(5, Ne(At(ulongs, I(0)), new Const(ulong.MaxValue, HType.U64))),
        Set(rowsA, new NewArray(longs, I(2))),
        Set(At(rowsA, I(0)), new NewArray(HType.I64, I(1))),
        Set(rowsB, new HConvert(rowsA, nintRows)),
        Set(At(At(rowsB, I(0)), I(0)), NInt(-2)),
        Fails(6, Ne(At(At(rowsA, I(0)), I(0)), Long(-2))),
        Set(At(rowsB, I(1)), new NewArray(nint, I(3))),
        Set(At(At(rowsB, I(1)), I(2)), NInt(7)),
        Fails(7, Ne(At(At(rowsA, I(1)), I(2)), Long(7))),
        Fails(8, Ne(new ArrayLength(At(rowsA, I(1))), I(3))),
        Fails(9, Ne(new HConvert(rowsB, longRows), rowsA)),
        Set(madeRows, new NewArray(nints, I(1))),
        Set(seenRows, new HConvert(madeRows, longRows)),
        Set(At(seenRows, I(0)), new NewArray(HType.I64, I(1))),
        Set(At(At(seenRows, I(0)), I(0)), Long(5)),
        Fails(10, Ne(At(At(madeRows, I(0)), I(0)), NInt(5))),
        Set(made, new NewArray(nint, I(1))),
        Fails(11, new TypeTest(new HConvert(made, HType.Object), longs)),
        Fails(12, new Unary(UnaryOp.Not, new TypeTest(new HConvert(made, HType.Object), nints))),
        Fails(13, new TypeTest(new HConvert(longsA, HType.Object), nints)),
        Fails(14, new TypeTest(new HConvert(madeRows, HType.Object), longRows)))],
        trace: true);
}

// A delegate over nint taken as one over long (TO-DO "Platform: A Delegate Over nint Taken as One Over long on the 64-bit Target";
// DelegateType.PassesAlike): a delegate made over long and converted to the nint one is the same delegate, invoked through both, by
// value and with a parameter by reference, and converted back; a long function made as an nint delegate and an nint one as a long one,
// by reference too; an nuint one's as a ulong one; a method's on its object; an array made as an nint[] given to a function over long[]
// through a delegate over nint[] and returned as it is. Nothing is left alive. The backend still refuses a delegate over nint as one
// over int, by value and by reference, which the verifier takes as any Convert between references.
{
    var nint = HType.Primitive(PrimitiveKind.NInt);
    var nuint = HType.Primitive(PrimitiveKind.NUInt);
    var nints = new ArrayType(nint);
    var longs = new ArrayType(HType.I64);
    var acc = new ClassType("Acc");
    var longFn = new DelegateType([HType.I64], HType.I64);
    var nintFn = new DelegateType([nint], nint);
    var longRef = new DelegateType([HType.I64], HType.Void) { ByRef = [true] };
    var nintRef = new DelegateType([nint], HType.Void) { ByRef = [true] };
    var ulongFn = new DelegateType([HType.U64], HType.U64);
    var nuintFn = new DelegateType([nuint], nuint);
    var nintFill = new DelegateType([nints, nint], nints);
    Const Long(long value) => new(value, HType.I64);
    Const NInt(long value) => new(value, nint);
    Expr Total(Expr instance) => new FieldRef(instance, "Acc", "total");
    var (f, g, r, q, u, v, fill, made, back, n, l, o) = (L("f"), L("g"), L("r"), L("q"), L("u"), L("v"), L("fill"), L("made"), L("back"), L("n"), L("l"), L("o"));
    ExpectLowered("nint-long-delegates", "a delegate over nint and one over long one delegate", [
        Static("Triple", [Param("x", HType.I64)], HType.I64, [], Ret(new Binary(BinaryOp.Mul, P("x"), Long(3)))),
        Static("Halve", [Param("x", nint)], nint, [], Ret(new Binary(BinaryOp.Div, P("x"), NInt(2)))),
        Static("Bump", [new Parameter("x", HType.I64) { ByRef = true }], HType.Void, [], Set(P("x"), Add(P("x"), Long(0x100000000))), new Return(null)),
        Static("Flip", [Param("x", HType.U64)], HType.U64, [], Ret(new Unary(UnaryOp.BitNot, P("x")))),
        Static("Fill", [Param("a", longs), Param("value", HType.I64)], longs, [], Set(At(P("a"), I(0)), P("value")), Ret(P("a"))),
        new Function("Acc.ctor", FunctionKind.Constructor, "Acc", [Param("this", acc)], HType.Void, [], Block.Of()),
        new Function("Acc.Add", FunctionKind.Instance, "Acc", [Param("this", acc), Param("by", HType.I64)], HType.I64, [],
            Block.Of(Set(Total(P("this")), Add(Total(P("this")), P("by"))), Ret(Total(P("this"))))),
        Work([Var("f", longFn), Var("g", nintFn), Var("r", longRef), Var("q", nintRef), Var("u", nuintFn), Var("v", ulongFn), Var("fill", nintFill),
                Var("made", nints), Var("back", nints), Var("n", nint), Var("l", HType.I64), Var("o", acc)],
            Set(f, new MakeDelegate("Triple", null, longFn)),
            Set(g, new HConvert(f, nintFn)),
            Fails(1, Ne(new Invoke(g, [NInt(0x123456789)]), NInt(0x369D0369B))),
            Fails(2, Ne(new Invoke(f, [Long(-5)]), Long(-15))),
            Fails(3, Ne(new HConvert(g, longFn), f)),
            Set(r, new MakeDelegate("Bump", null, longRef)),
            Set(q, new HConvert(r, nintRef)),
            Set(n, NInt(7)),
            Do(new Invoke(q, [n])),
            Fails(4, Ne(n, NInt(0x100000007))),
            Set(l, Long(-1)),
            Do(new Invoke(r, [l])),
            Fails(5, Ne(l, Long(0xFFFFFFFF))),
            Do(new Invoke(new HConvert(q, longRef), [l])),
            Fails(6, Ne(l, Long(0x1FFFFFFFF))),
            Set(g, new MakeDelegate("Triple", null, nintFn)),
            Fails(7, Ne(new Invoke(g, [NInt(-7)]), NInt(-21))),
            Set(f, new MakeDelegate("Halve", null, longFn)),
            Fails(8, Ne(new Invoke(f, [Long(0x7FFFFFFFFFFFFFFE)]), Long(0x3FFFFFFFFFFFFFFF))),
            Set(q, new MakeDelegate("Bump", null, nintRef)),
            Do(new Invoke(q, [n])),
            Fails(9, Ne(n, NInt(0x200000007))),
            Set(u, new MakeDelegate("Flip", null, nuintFn)),
            Set(v, new HConvert(u, ulongFn)),
            Fails(10, Ne(new Invoke(v, [new Const(0UL, HType.U64)]), new Const(ulong.MaxValue, HType.U64))),
            Fails(11, Ne(new Invoke(u, [new Const(1UL, nuint)]), new Const(ulong.MaxValue - 1, nuint))),
            Set(o, new New("Acc", "Acc.ctor", [])),
            Set(g, new MakeDelegate("Acc.Add", o, nintFn)),
            Fails(12, Ne(new Invoke(g, [NInt(5)]), NInt(5))),
            Fails(13, Ne(new Invoke(new HConvert(g, longFn), [Long(0x100000000)]), Long(0x100000005))),
            new Free(o),
            Set(fill, new MakeDelegate("Fill", null, nintFill)),
            Set(made, new NewArray(nint, I(2))),
            Set(back, new Invoke(fill, [made, NInt(-9)])),
            Fails(14, Ne(At(made, I(0)), NInt(-9))),
            Fails(15, Ne(back, made)))],
        [new ClassDef("Acc", null, [new Field("total", HType.I64)], [])], trace: true, capabilities: [Capabilities.Delegates]);
    foreach (var (from, to, what) in new (DelegateType, DelegateType, string)[]
    {
        (nintFn, new DelegateType([HType.I32], HType.I32), "by value"),
        (nintRef, new DelegateType([HType.I32], HType.Void) { ByRef = [true] }, "by reference"),
    })
    {
        var refused = MakeModule("nint-int-delegates", [MainOf([Var("d", from), Var("e", to)], Set(L("e"), new HConvert(L("d"), to)), Ret(I(0)))], [])
            with { Capabilities = [Capabilities.Strings, Capabilities.Arrays, Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.OwnershipFree, Capabilities.Delegates] };
        var errors = Backend.EmitObject(refused, Path.Combine(work, "nint-int-delegates.obj"), new BackendOptions());
        Check(errors.Any(e => e.Code == "NCP1001" && e.Message.Contains("a conversion from")),
            $"the backend refuses a delegate over nint as one over int {what} with NCP1001: " + string.Join(" | ", errors));
    }
}

// UniqueString (TO-DO-PAS "Platform: A String's Characters Written in Place"): a string whose count is one written where it
// is, a shared one and a literal copied first, the other holder unchanged; a shorter length cut where it is, a longer one
// copied with zeros; null an empty string; a negative length traps. Explicit lifetimes, then a lowered value parameter.
{
    var chars = new PointerType(HType.Char);
    var at = L("p");
    Stmt Unique(Expr place, Expr? length = null) => Set(at, new UniqueString(place, length));
    Stmt Put(int index, char c) => Set(new Deref(new Binary(BinaryOp.Add, at, new Const((long)index, HType.I64))), Ch(c));
    Expect("unique-string", 42, "a string made its own and written through its characters", [MainOf([Var("s", HType.String), Var("t", HType.String), Var("p", chars)],
        Set(s, Add(Str("ab"), Str("cd"))),
        Unique(s), Put(0, 'X'),
        Fails(1, Ne(s, Str("Xbcd"))),
        Fails(2, Ne(Live, I(1))),
        Set(t, new Retain(s)),
        Unique(s), Put(1, 'Y'),
        Fails(3, Ne(s, Str("XYcd"))),
        Fails(4, Ne(t, Str("Xbcd"))),
        Fails(5, Ne(Live, I(2))),
        new Release(t),
        Unique(s, I(2)),
        Fails(6, Ne(s, Str("XY"))),
        Fails(7, Ne(Live, I(1))),
        Unique(s, I(4)), Put(3, 'Z'),
        Fails(8, Ne(s, Str("XY" + (char)0 + "Z"))),
        Fails(9, Ne(Live, I(1))),
        Set(t, Str("lit")),
        Unique(t), Put(0, 'L'),
        Fails(10, Ne(t, Str("Lit"))),
        Fails(11, Ne(new StringChar(Str("lit"), I(0)), Ch('l'))),
        Fails(12, Ne(Live, I(2))),
        new Release(t),
        Set(t, Null),
        Unique(t),
        Fails(13, Ne(new StringLength(t), I(0))),
        Unique(t, I(3)), Put(2, 'n'),
        Fails(14, Ne(t, Str((char)0 + "" + (char)0 + "n"))),
        new Release(s), new Release(t),
        Fails(15, Ne(Live, I(0))),
        Ret(I(42)))]);
    Expect("unique-string-negative", StatusIllegalInstruction, "a negative length traps", [MainOf([Var("s", HType.String), Var("p", chars)],
        Set(s, Str("x")), Unique(s, I(-1)), Ret(I(0)))]);

    // A value parameter made its own is retained on entry: the caller's string is copied, not written.
    ExpectLowered("unique-string-parameter", "a value parameter made its own leaves the caller's string", [
        Static("Change", [Param("a", HType.String)], HType.I32, [Var("p", chars)],
            Unique(a), Put(0, 'Z'),
            Fails(1, Ne(a, Str("Zbc"))),
            Ret(I(0))),
        Static("ChangeVar", [new Parameter("a", HType.String) { ByRef = true }], HType.I32, [Var("p", chars)],
            Unique(a), Put(1, 'Q'),
            Ret(I(0))),
        Work([Var("s", HType.String), Var("p", chars)],
            Set(s, Add(Str("ab"), Str("c"))),
            Fails(2, Ne(new Call("Change", [s]), I(0))),
            Fails(3, Ne(s, Str("abc"))),
            Fails(4, Ne(new Call("ChangeVar", [s]), I(0))),
            Fails(5, Ne(s, Str("aQc"))),
            Fails(6, Ne(Live, I(1))))]);
}

// DelegatesEqual (TO-DO-PAS "Platform: Delegates Compared"): delegates of one function made twice equal, of two not; null
// equals only null; combined delegates equal where they invoke the same delegates in the same order, however combined.
{
    var action = new DelegateType([], HType.Void);
    Expr Made(string function) => new MakeDelegate(function, null, action);
    Expr Same(Expr left, Expr right) => new DelegatesEqual(left, right);
    Expr Differ(Expr left, Expr right) => new Unary(UnaryOp.Not, new DelegatesEqual(left, right));
    Expr Joined(Expr left, Expr right) => new CombineDelegates(left, right);
    var (d1, d2, d3, c1, c2, none) = (L("d1"), L("d2"), L("d3"), L("c1"), L("c2"), L("none"));
    var compare = Work([Var("d1", action), Var("d2", action), Var("d3", action), Var("c1", action), Var("c2", action), Var("none", action)],
        Set(d1, Made("First")), Set(d2, Made("First")), Set(d3, Made("Second")),
        Fails(1, Differ(d1, d2)),
        Fails(2, Same(d1, d3)),
        Fails(3, Differ(d1, d1)),
        Fails(4, Differ(none, none)),
        Fails(5, Same(d1, none)),
        Fails(6, Same(none, d1)),
        Fails(7, Same(d1, Null)),
        Set(c1, Joined(d1, d3)), Set(c2, Joined(d2, d3)),
        Fails(8, Differ(c1, c2)),
        Fails(9, Same(c1, Joined(d3, d1))),
        Fails(10, Same(c1, d1)),
        Fails(11, Same(d1, c1)),
        Fails(12, Same(c1, Joined(c1, d1))),
        Fails(13, Differ(Joined(c1, d2), Joined(d2, Joined(d3, d1)))),
        Fails(14, Same(Joined(c1, d1), Joined(c1, d3))));
    var main = MainOf([Var("r", HType.I32)],
        Set(L("r"), new Call("Work", [])),
        new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null),
        Fails(99, Ne(Live, I(0))),
        Ret(I(42)));
    var module = MakeModule("delegates-equal", [Static("First", [], HType.Void, [], new Return(null)), Static("Second", [], HType.Void, [], new Return(null)), compare, main], [])
        with { LifetimesExplicit = false, Capabilities = [Capabilities.Strings, Capabilities.Arrays, Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.OwnershipFree, Capabilities.Delegates] };
    foreach (var optimize in new[] { false, true })
    {
        var (code, messages) = Run(module, optimize);
        Check(code == 42, $"delegates-equal {(optimize ? "-O2" : "-O0")}: delegates compared: exit code {code?.ToString() ?? "(none)"}, expected 42"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

// A delegate's parts (TO-DO-PAS "Platform: A Delegate's Code"): two delegates of one method on two objects have one code,
// FunctionCode's, and their own targets; a null delegate's parts are null; a delegate made of one's code and the other's
// target calls the method on that target and equals one made of the method on it; null code makes a null delegate; the
// objects freed, nothing is left.
{
    var tally = new ClassType("Tally");
    var bump = new DelegateType([HType.I32], HType.Void);
    var voidPointer = new PointerType(HType.Void);
    var nothing = new HConvert(Null, voidPointer);
    Expr Count(Expr instance) => new FieldRef(instance, "Tally", "count");
    // An object's reference as a void*, read through the address of the local that holds it, as Native Pascal reinterprets one.
    Expr AsPointer(LocalRef local) => new Deref(new HConvert(new AddressOf(local), new PointerType(voidPointer)));
    var (t1, t2, d, e, made, none, code, target) = (L("t1"), L("t2"), L("d"), L("e"), L("made"), L("none"), L("code"), L("target"));
    var parts = Work([Var("t1", tally), Var("t2", tally), Var("d", bump), Var("e", bump), Var("made", bump), Var("none", bump), Var("code", voidPointer), Var("target", voidPointer)],
        Set(t1, new New("Tally", "Tally.ctor", [])), Set(t2, new New("Tally", "Tally.ctor", [])),
        Set(d, new MakeDelegate("Tally.Bump", t1, bump)), Set(e, new MakeDelegate("Tally.Bump", t2, bump)),
        Fails(1, Ne(new DelegateCode(d), new DelegateCode(e))),
        Fails(2, Ne(new DelegateCode(d), new FunctionCode("Tally.Bump"))),
        Fails(3, Eq(new DelegateTarget(d), new DelegateTarget(e))),
        Fails(4, Ne(new DelegateTarget(d), AsPointer(t1))),
        Fails(5, Ne(new DelegateCode(none), nothing)),
        Fails(6, Ne(new DelegateTarget(none), nothing)),
        Set(code, new DelegateCode(d)), Set(target, new DelegateTarget(e)),
        Set(made, new DelegateOf(code, target, bump)),
        Do(new Invoke(made, [I(5)])),
        Fails(7, Ne(Count(t2), I(5))),
        Fails(8, Ne(Count(t1), I(0))),
        Fails(9, new Unary(UnaryOp.Not, new DelegatesEqual(made, e))),
        Fails(10, new DelegatesEqual(made, d)),
        Fails(11, Ne(new DelegateOf(nothing, target, bump), Null)),
        Do(new Invoke(new DelegateOf(new FunctionCode("Tally.Bump"), AsPointer(t1), bump), [I(2)])),
        Fails(12, Ne(Count(t1), I(2))),
        new Free(t1), new Free(t2));
    var main = MainOf([Var("r", HType.I32)],
        Set(L("r"), new Call("Work", [])),
        new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null),
        Fails(99, Ne(Live, I(0))),
        Ret(I(42)));
    var functions = ImmutableArray.Create(
        new Function("Tally.ctor", FunctionKind.Constructor, "Tally", [Param("this", tally)], HType.Void, [], Block.Of()),
        new Function("Tally.Bump", FunctionKind.Instance, "Tally", [Param("this", tally), Param("by", HType.I32)], HType.Void, [],
            Block.Of(Set(Count(P("this")), Add(Count(P("this")), P("by"))), new Return(null))),
        parts, main);
    var module = MakeModule("delegate-parts", functions, [new ClassDef("Tally", null, [new Field("count", HType.I32)], [])])
        with { LifetimesExplicit = false, Capabilities = [Capabilities.Strings, Capabilities.Arrays, Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.OwnershipFree, Capabilities.Delegates, Capabilities.DelegateParts] };
    foreach (var optimize in new[] { false, true })
    {
        var (code2, messages) = Run(module, optimize);
        Check(code2 == 42, $"delegate-parts {(optimize ? "-O2" : "-O0")}: a delegate's code and target: exit code {code2?.ToString() ?? "(none)"}, expected 42"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

// A switch's temporaries shared (TO-DO "Native C#: A Switch's Slots Cleared Once"): a switch statement as the C# frontend lowers
// one, an if chain of six cases, each with temporaries of its own, run in a loop, one case's callee throwing to a clause outside the
// switch, one case's test (a when clause) with temporaries of its own; and a switch expression's chain of ?:, whose arms make
// temporaries too, one an operand's after it; and a ?: whose else branch takes the temporary its then branch's statement used.
// Only s is alive after each run round the switch, and nothing at the end. Lowered alone, the function has as
// many owned temporaries as one statement needs, not those of every case: each case's were released after its statement, and the
// end of a switch expression's full expression released those of every arm, whichever ran, and a call that may throw stored all of
// them at -O2 for the finally around the body.
{
    var tested = L("k");
    Expr Case(int value) => Eq(new Binary(BinaryOp.Rem, tested, I(6)), I(value));
    Expr Twice(Expr value) => new Call("Twice", [value]);
    Expr Length(Expr value) => new StringLength(value);
    Stmt Total(Expr value) => Set(L("total"), Add(L("total"), value));
    var chain = new If(Case(0), Block.Of(Total(Length(Twice(Add(s, Str("a")))))),
        Block.Of(new If(Case(1), Block.Of(Total(Length(Twice(Twice(Add(s, Str("b"))))))),
        Block.Of(new If(Case(2), Block.Of(Do(new Call("Throws", [Twice(Add(s, Str("c")))]))),
        Block.Of(new If(new Binary(BinaryOp.LogicalAnd, Case(3), Eq(Twice(Add(s, Str("d"))), Str("xydxyd"))),
            Block.Of(Set(t, Add(Twice(s), Str("e"))), Total(Length(t)), Set(t, Null)),
        Block.Of(new If(Case(4), Block.Of(Total(Length(new Conditional(Eq(new Binary(BinaryOp.Rem, tested, I(4)), I(0)), Twice(Add(s, Str("f"))),
                new Conditional(Eq(new Binary(BinaryOp.Rem, tested, I(5)), I(0)), Twice(Twice(Add(s, Str("g")))), Add(s, Str("h"))))))),
            Block.Of(Total(Length(Add(Twice(Add(s, Str("i"))), Twice(Add(s, Str("j"))))))))))))))));
    var functions = ImmutableArray.Create(
        new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", error)], HType.Void, [], Block.Of()),
        Static("Twice", [Param("a", str)], str, [], Ret(Add(a, a))),
        Static("Throws", [Param("a", str)], HType.Void, [Var("t", str)], Set(t, Add(a, Str("!"))), new Throw(new New("Error", "Error.ctor", []))),
        Work([Var("s", str), Var("t", str), Var("u", str), Var("k", HType.I32), Var("total", HType.I32), Var("e", error)],
            Set(s, Add(Str("x"), Str("y"))),
            // A ?: whose then branch's statement used the only temporary there is, which its else branch takes, then a statement
            // that takes two temporaries of its type: the temporary is free once, though both branches released it.
            Set(t, new Conditional(Ne(Length(s), I(0)), new Sequence([Set(L("u"), Add(Twice(s), Str("m")))], L("u")), Twice(Add(s, Str("n"))))),
            Fails(4, Ne(Length(Add(Twice(Add(s, Str("p"))), Str("q"))), I(7))),
            Fails(5, Ne(t, Str("xyxym"))),
            Set(t, Null), Set(L("u"), Null),
            Fails(6, Ne(Live, I(1))),
            new While(Lt(tested, I(30)), Block.Of(
                new Try(Block.Of(chain), [new Catch("Error", "e", null, Block.Of())], null),
                Fails(1, Ne(Live, I(1))),
                Set(tested, Add(tested, I(1))))),
            // Five runs of each case: 6, 12, nothing (it throws), 5, then k = 4, 10, 16, 22, 28 for 6, 12, 6, 3, 6, and 12.
            Fails(2, Ne(L("total"), I(5 * 6 + 5 * 12 + 5 * 5 + (6 + 12 + 6 + 3 + 6) + 5 * 12))),
            Fails(3, Ne(Live, I(1)))));
    ExpectLowered("lowered-switch", "a switch's cases and a switch expression's arms share their temporaries", functions, [new ClassDef("Error", null, [], [])]);
    var module = MakeModule("lowered-switch", functions, [new ClassDef("Error", null, [], [])]) with { LifetimesExplicit = false };
    var lowered = NativeCompiler.Lnir.LifetimeLowering.Lower(module).Functions.First(f => f.Name == "Work");
    var owned = lowered.Locals.Count(l => l.Name.StartsWith("$rc", StringComparison.Ordinal));
    Check(owned <= 5, $"lowered-switch: the lowered Work has {owned} owned temporaries, where the case that needs the most needs 5");
}

// Moves at a last use (TO-DO "Native C#: A Last Use Moved, Not Retained and Released"; LNIR's LastUses and HandedOver): where an owned
// variable's value goes into a store, a return or an argument its callee takes over, and the variable is not read again before it is
// written, the value is handed on and the variable cleared, where the copy was retained and the original released as the function
// ended. Each variable read is a node of its own, as a frontend makes them (a node shared by two reads is moved only where both are
// last). Each program runs at -O0, -O2 and traced (a retain or release of a freed object ends it with 0xDF), nothing left alive.
{
    Expr S() => L("s");
    Expr T() => L("t");
    Expr NameOfH() => new FieldRef(L("h"), "Holder", "name");
    var keep = new GlobalRef("keep");
    var first = new GlobalRef("first");
    var second = new GlobalRef("second");
    var kept = new GlobalRef("kept");
    var pair = new StructType("Pair");
    var pairStruct = new StructDef("Pair", [new Field("text", str)]);
    Expr TextOf(Expr instance) => new FieldRef(instance, "Pair", "text");
    Expr Or(Expr left, Expr right) => new Binary(BinaryOp.LogicalOr, left, right);
    var yes = new Const(true, HType.Bool);
    Function ErrorConstructor() => new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", error)], HType.Void, [], Block.Of());
    Stmt Raise() => new Throw(new New("Error", "Error.ctor", []));
    Catch Swallow(params Stmt[] body) => new Catch("Error", "e", null, Block.Of(body));
    ImmutableArray<Global> moveGlobals = [new Global("keep", str), new Global("first", str), new Global("second", str), new Global("kept", pair)];
    ImmutableArray<ClassDef> moveClasses = [holderClass, new ClassDef("Error", null, [], [])];
    var made = Static("Made", [], str, [Var("x", str)], Set(L("x"), Add(Str("ma"), Str("de"))), Ret(L("x")));

    // Locals: into a field, an element, a global, a return, a ?: and another struct, each followed by a new value; in a loop that writes
    // the variable before it reads it each round. Not where a loop's next round, a catch clause or a finally block reads it again: there
    // each store keeps a copy, and the variable its value; a finally block that a return or a throw goes through too.
    ExpectLowered("moved-locals", "a local's last use moved; not where a loop, a catch or a finally reads it again", [holderConstructor, ErrorConstructor(), made,
        Static("Throws", [], HType.Void, [], Raise()),
        Static("FinallyReturns", [], str, [Var("s", str)], Set(S(), Add(Str("re"), Str("t"))),
            new Try(Block.Of(Set(keep, S()), Ret(Str("r"))), [], Block.Of(Set(first, S()))), Ret(Null)),
        Static("FinallyThrows", [], HType.Void, [Var("s", str)], Set(S(), Add(Str("th"), Str("en"))),
            new Try(Block.Of(Set(second, S()), Raise()), [], Block.Of(Set(first, S())))),
        Work([Var("s", str), Var("t", str), Var("h", holderType), Var("a", strings), Var("i", HType.I32), Var("flag", HType.Bool), Var("e", error),
                Var("p", pair), Var("q", pair)],
            Set(L("h"), new New("Holder", "Holder.ctor", [])),
            Set(L("a"), new NewArray(str, I(2))),
            Set(S(), Add(Str("ab"), Str("c"))),
            Set(NameOfH(), S()),
            Set(S(), Add(Str("de"), Str("f"))),
            Set(At(L("a"), I(0)), S()),
            Set(S(), Add(Str("gh"), Str("i"))),
            Set(keep, S()),
            Set(S(), Add(Str("jk"), Str("l"))),
            Fails(1, Or(Ne(NameOfH(), Str("abc")), Ne(At(L("a"), I(0)), Str("def")))),
            Fails(2, Or(Ne(keep, Str("ghi")), Ne(S(), Str("jkl")))),
            Fails(3, Ne(Live, I(5))),
            Set(T(), Add(Str("lo"), Str("op"))),
            Set(L("i"), I(0)),
            new While(Lt(L("i"), I(3)), Block.Of(Set(At(L("a"), I(1)), T()), Set(L("i"), Add(L("i"), I(1))))),
            Fails(4, Or(Ne(At(L("a"), I(1)), Str("loop")), Ne(T(), Str("loop")))),
            Set(L("i"), I(0)),
            new While(Lt(L("i"), I(3)), Block.Of(Set(T(), Add(Str("ro"), Str("und"))), Set(At(L("a"), I(1)), T()), Set(L("i"), Add(L("i"), I(1))))),
            Fails(5, Ne(At(L("a"), I(1)), Str("round"))),
            Set(S(), Add(Str("tr"), Str("y"))),
            new Try(Block.Of(Set(NameOfH(), S()), Do(new Call("Throws", []))), [Swallow(Fails(6, Ne(S(), Str("try"))))], null),
            Set(S(), Add(Str("fi"), Str("n"))),
            new Try(Block.Of(Set(At(L("a"), I(0)), S())), [], Block.Of(Set(T(), S()))),
            Fails(7, Or(Ne(T(), Str("fin")), Ne(At(L("a"), I(0)), Str("fin")))),
            Fails(8, Ne(new Call("Made", []), Str("made"))),
            Set(L("flag"), yes),
            Set(S(), Add(Str("co"), Str("nd"))),
            Set(T(), new Conditional(L("flag"), S(), Add(Str("ot"), Str("her")))),
            Fails(9, Ne(T(), Str("cond"))),
            Set(TextOf(L("p")), Add(Str("pa"), Str("ir"))),
            Set(L("q"), L("p")),
            Fails(10, Ne(TextOf(L("q")), Str("pair"))),
            Fails(11, Or(Ne(new Call("FinallyReturns", []), Str("r")), Or(Ne(keep, Str("ret")), Ne(first, Str("ret"))))),
            new Try(Block.Of(Do(new Call("FinallyThrows", []))), [Swallow()], null),
            Fails(12, Or(Ne(second, Str("then")), Ne(first, Str("then")))),
            Set(keep, new Default(str)), Set(first, Null), Set(second, Null),
            new Free(L("h")))],
        moveClasses, moveGlobals, trace: true, structs: [pairStruct]);

    // Parameters handed over: a callee that stores its parameter at its top level and never reads it again takes the argument over. A
    // new value is passed as it is, a local at its last use moved (so that only the callee's copy is alive), one read again and a field
    // retained. Where an argument after one handed over throws, the first waits in a temporary, which the catching clause releases; a
    // callee that throws after its store keeps what it stored, one that throws before it releases what it took over; a variable both
    // handed over and passed again in one call is retained for the first and moved for the second; a struct is handed over whole. A
    // variable lent to one parameter is in use until the call returns, so a later argument that hands it over to a callee which lets it
    // go (and makes another string of its size) is given a copy.
    var consume = Static("Consume", [Param("a", str)], str, [], Set(keep, P("a")), Set(keep, Null),
        Set(first, Add(Str("zzzz"), Str("zzzz"))), Set(second, Add(Str("yyyy"), Str("yyyy"))), Ret(Str("c")));
    var echo = Static("Echo", [Param("a", str), Param("b", str)], str, [], Ret(Add(P("a"), P("b"))));
    ImmutableArray<Function> takers = [ErrorConstructor(), holderConstructor, consume, echo,
        Static("Keep", [Param("a", str)], HType.Void, [], Set(keep, P("a"))),
        Static("Both", [Param("a", str), Param("b", str)], HType.Void, [], Set(first, P("a")), Set(second, P("b"))),
        Static("KeepThenThrow", [Param("a", str)], HType.Void, [], Set(keep, P("a")), Raise()),
        Static("ThrowFirst", [Param("a", str), Param("now", HType.Bool)], HType.Void, [], new If(P("now"), Block.Of(Raise()), null), Set(keep, P("a"))),
        Static("KeepPair", [Param("p", pair)], HType.Void, [], Set(kept, P("p"))),
        Static("Raises", [], str, [], Raise(), Ret(Null))];
    ExpectLowered("moved-arguments", "arguments handed over to callees that store them", [.. takers,
        Work([Var("s", str), Var("t", str), Var("h", holderType), Var("e", error), Var("p", pair)],
            Do(new Call("Keep", [Add(Str("ow"), Str("ned"))])),
            Fails(1, Ne(keep, Str("owned"))),
            Set(S(), Add(Str("lo"), Str("cal"))),
            Do(new Call("Keep", [S()])),
            Set(T(), Add(Str("li"), Str("ve"))),
            Do(new Call("Keep", [T()])),
            Fails(2, Or(Ne(T(), Str("live")), Ne(keep, Str("live")))),
            Set(L("h"), new New("Holder", "Holder.ctor", [])),
            Set(NameOfH(), Add(Str("fi"), Str("eld"))),
            Do(new Call("Keep", [NameOfH()])),
            Set(NameOfH(), Null),
            Fails(3, Ne(keep, Str("field"))),
            Do(new Call("Both", [Add(Str("a"), Str("1")), Add(Str("b"), Str("2"))])),
            Fails(4, Or(Ne(first, Str("a1")), Ne(second, Str("b2")))),
            Set(keep, Null), Set(first, Null), Set(second, Null), Set(T(), Null),
            // s handed its value over: nothing is alive.
            Fails(5, Ne(Live, I(0))),
            new Try(Block.Of(Do(new Call("Both", [Add(Str("c"), Str("3")), new Call("Raises", [])]))), [Swallow(Fails(6, Ne(Live, I(0))))], null),
            new Try(Block.Of(Do(new Call("KeepThenThrow", [Add(Str("d"), Str("4"))]))), [Swallow()], null),
            Fails(7, Or(Ne(keep, Str("d4")), Ne(Live, I(1)))),
            new Try(Block.Of(Do(new Call("ThrowFirst", [Add(Str("e"), Str("5")), yes]))), [Swallow()], null),
            Fails(8, Or(Ne(keep, Str("d4")), Ne(Live, I(1)))),
            Set(S(), Add(Str("x"), Str("y"))),
            Do(new Call("Both", [S(), S()])),
            Fails(9, Or(Ne(first, Str("xy")), Ne(second, Str("xy")))),
            Set(TextOf(L("p")), Add(Str("pa"), Str("ir"))),
            Do(new Call("KeepPair", [L("p")])),
            Fails(10, Ne(TextOf(kept), Str("pair"))),
            Set(S(), Add(Str("borr"), Str("owed"))),
            Fails(12, Ne(new Call("Echo", [S(), new Call("Consume", [S()])]), Str("borrowedc"))),
            Set(keep, Null), Set(first, Null), Set(second, Null), Set(kept, new Default(pair)), Set(S(), Null),
            Fails(11, Ne(Live, I(0))),
            new Free(L("h")))],
        moveClasses, moveGlobals, trace: true, structs: [pairStruct]);

    // A struct beyond the backend's 256 bytes, which it copies in memory (a string and 40 longs, 328 bytes), is never moved: the move's
    // result local was copied field by field at -O2 (TO-DO "LNIR: A Large Struct Moved at Its Last Use Without a Copy That Grows the Code").
    var wide = new StructType("Wide");
    var wideStruct = new StructDef("Wide", [new Field("text", str), .. Enumerable.Range(0, 40).Select(i => new Field("n" + i, HType.I64))]);
    var keptWide = new GlobalRef("keptWide");

    // Lowered alone: the retains left, and the owned temporaries of a caller whose arguments are handed over.
    (int Retains, int Temporaries) LoweredIn(ImmutableArray<Function> functions, string function, bool closed)
    {
        var module = MakeModule("moves", functions, moveClasses) with
        {
            Globals = [.. moveGlobals, new Global("keptWide", wide)], Structs = [pairStruct, wideStruct], LifetimesExplicit = false,
        };
        var lowered = NativeCompiler.Lnir.LifetimeLowering.Lower(module, closed).Functions.First(fn => fn.Name == function);
        var retains = 0;
        var stack = new List<object> { lowered.Body };
        var children = new List<object>();
        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            if (node is Retain) retains++;
            children.Clear();
            Nodes.AddChildren(node, children);
            stack.AddRange(children);
        }
        return (retains, lowered.Locals.Count(l => l.Name.StartsWith("$rc", StringComparison.Ordinal)));
    }
    Function Local(string name, params Stmt[] body) => Static(name, [], HType.I32, [Var("x", str), Var("a", strings), Var("i", HType.I32), Var("e", error)], [.. body, Ret(I(0))]);
    Stmt MakeX() => Set(L("x"), Add(Str("x"), Str("y")));
    Check(LoweredIn([made], "Made", false).Retains == 0, "lowered: a local returned at its last use is moved, not retained");
    Check(LoweredIn([Local("Stores", MakeX(), Set(keep, L("x")))], "Stores", false).Retains == 0, "lowered: a local stored at its last use is moved, not retained");
    Check(LoweredIn([Local("Loops", MakeX(), Set(L("a"), new NewArray(str, I(1))),
            new While(Lt(L("i"), I(3)), Block.Of(Set(At(L("a"), I(0)), L("x")), Set(L("i"), Add(L("i"), I(1))))))], "Loops", false).Retains == 1,
        "lowered: a local stored in a loop that reads it in its next round is retained");
    Check(LoweredIn([ErrorConstructor(), Local("Caught", MakeX(), new Try(Block.Of(Set(keep, L("x")), Raise()), [Swallow(Set(first, L("x")))], null))], "Caught", false).Retains == 1,
        "lowered: a local stored where a catch clause reads it after is retained there, moved in the clause");
    Check(LoweredIn([Local("Final", MakeX(), new Try(Block.Of(Set(keep, L("x")), Ret(I(1))), [], Block.Of(Set(first, L("x")))))], "Final", false).Retains == 1,
        "lowered: a local stored before a return that a finally block reading it goes through is retained there, moved in the finally");
    Check(LoweredIn([Local("Addressed", MakeX(), Do(new AddressOf(L("x"))), Set(keep, L("x")))], "Addressed", false).Retains == 1,
        "lowered: a local whose address is taken is never moved");
    Check(LoweredIn([Local("Twice", MakeX(), Set(keep, L("x")), Set(first, L("x")))], "Twice", false).Retains == 1,
        "lowered: of a local stored twice, the second store is the move");
    var x = L("x");
    Check(LoweredIn([Local("Shared", MakeX(), new If(yes, Block.Of(Set(keep, x)), Block.Of(Set(first, x))))], "Shared", false).Retains == 0
        && LoweredIn([Local("SharedTwice", MakeX(), Set(keep, x), Set(first, x))], "SharedTwice", false).Retains == 2,
        "lowered: a read node shared by two reads is moved where both are last uses, and retained where one is not");
    ImmutableArray<Function> keeping = [Static("Keep", [Param("a", str)], HType.Void, [], Set(keep, P("a"))),
        Local("Caller", Do(new Call("Keep", [Add(Str("ow"), Str("ned"))])), MakeX(), Do(new Call("Keep", [L("x")])))];
    Check(LoweredIn(keeping, "Keep", true).Retains == 0 && LoweredIn(keeping, "Keep", false).Retains == 1,
        "lowered: a callee that stores its parameter takes it over in a closed module (no retain), not in another");
    Check(LoweredIn(keeping, "Caller", true) == (0, 0) && LoweredIn(keeping, "Caller", false) == (0, 1),
        "lowered: its caller hands a new value over as it is (no temporary to release) and a local at its last use moved");
    Check(LoweredIn([.. keeping, Local("Delegated", Do(new MakeDelegate("Keep", null, new DelegateType([str], HType.Void))))], "Keep", true).Retains == 1,
        "lowered: a function made a delegate of takes nothing over");
    var reference = new Parameter("r", str) { ByRef = true };
    Check(LoweredIn([Static("KeepRef", [Param("a", str), reference], HType.Void, [], Set(keep, P("a")))], "KeepRef", true).Retains == 1,
        "lowered: a parameter before a by-reference one is not taken over");
    Check(LoweredIn([Static("Both", [Param("a", str), Param("b", str)], HType.Void, [], Set(first, P("a")), Set(second, P("b"))),
            Local("Again", MakeX(), Do(new Call("Both", [L("x"), L("x")])))], "Again", true).Retains == 1,
        "lowered: a local handed over and passed again in one call is retained for the first and moved for the second");
    Check(LoweredIn([Static("Reads", [Param("a", str)], HType.I32, [], Set(keep, P("a")), Ret(new StringLength(P("a"))))], "Reads", true).Retains == 1,
        "lowered: a callee that reads its parameter after storing it takes nothing over");
    Check(LoweredIn([consume, echo, Local("InUse", MakeX(), Do(new Call("Echo", [L("x"), new Call("Consume", [L("x")])])))], "InUse", true).Retains == 1,
        "lowered: a local lent to a call and handed over by a later argument is retained for the hand-over");
    Check(LoweredIn([Static("StoresPair", [], HType.I32, [Var("p", pair)], Set(TextOf(L("p")), Add(Str("pa"), Str("ir"))), Set(kept, L("p")), Ret(I(0)))], "StoresPair", false).Retains == 0
        && LoweredIn([Static("StoresWide", [], HType.I32, [Var("w", wide)], Set(new FieldRef(L("w"), "Wide", "text"), Add(Str("wi"), Str("de"))), Set(keptWide, L("w")),
            Ret(I(0)))], "StoresWide", false).Retains == 1,
        "lowered: a local of a small struct stored at its last use is moved, one of a struct beyond 256 bytes retained");
    Check(LoweredIn([Static("KeepPair", [Param("p", pair)], HType.Void, [], Set(kept, P("p")))], "KeepPair", true).Retains == 0
        && LoweredIn([Static("KeepWide", [Param("w", wide)], HType.Void, [], Set(keptWide, P("w")))], "KeepWide", true).Retains == 1,
        "lowered: a callee takes over a parameter of a small struct it stores, not one of a struct beyond 256 bytes");

    // The final return handed over and addresses only compared (TO-DO-PAS "Native Pascal: RuntimeOwnership Checks of the Final Return
    // Handed Over and Addresses Only Compared"; the LNIR implementation.md, "The final return moved" and "Addresses only compared"): the
    // return that is a function's last statement hands the local it returns over as it is, whatever its type, a delegate's too, whose end
    // may run code and which no last use moves, where a return before it retains it; a struct beyond 256 bytes is kept, written at its
    // caller's place without a retain, a flag the return sets telling the final finally not to release it, which releases it where an
    // exception leaves before the return. A place whose address is only compared (`@A <> @B`) is no escape: a local so compared, or given
    // by reference to a callee that only compares its parameters' addresses, is moved at its last use, where one whose address the
    // callee takes is not. Lowered alone, then run at -O0, -O2 and traced, nothing left alive.
    var answer = new DelegateType([], HType.I32);
    var no = new Const(false, HType.Bool);
    Expr WideText(Expr instance) => new FieldRef(instance, "Wide", "text");
    var answerFunction = Static("Answer", [], HType.I32, [], Ret(I(42)));
    var endsWithDelegate = Static("EndsWithDelegate", [], answer, [Var("d", answer)], Set(L("d"), new MakeDelegate("Answer", null, answer)), Ret(L("d")));
    var delegateEarly = Static("DelegateEarly", [Param("early", HType.Bool)], answer, [Var("d", answer)], Set(L("d"), new MakeDelegate("Answer", null, answer)),
        new If(P("early"), Block.Of(Ret(L("d"))), null), Ret(new Default(answer)));
    var endsWithWide = Static("EndsWithWide", [Param("tail", str)], wide, [Var("w", wide)], Set(WideText(L("w")), Add(Str("wi"), P("tail"))),
        Set(new FieldRef(L("w"), "Wide", "n39"), new Const(39L, HType.I64)), Ret(L("w")));
    var wideEarly = Static("WideEarly", [Param("early", HType.Bool)], wide, [Var("w", wide)], Set(WideText(L("w")), Add(Str("ea"), Str("rly"))),
        new If(P("early"), Block.Of(Ret(L("w"))), null), Ret(new Default(wide)));
    var wideThrows = Static("WideThrows", [], wide, [Var("w", wide)], Set(WideText(L("w")), Add(Str("th"), Str("rown"))), Raise(), Ret(L("w")));
    var placeA = new Parameter("a", str) { ByRef = true };
    var placeB = new Parameter("b", str) { ByRef = true };
    var samePlace = Static("SamePlace", [placeA, placeB], HType.Bool, [], Ret(Eq(new AddressOf(P("a")), new AddressOf(P("b")))));
    var takesPlace = Static("TakesPlace", [placeA], HType.Bool, [], Do(new AddressOf(P("a"))), Ret(no));
    Function LoweredOne(ImmutableArray<Function> functions, string function) =>
        NativeCompiler.Lnir.LifetimeLowering.Lower(MakeModule("final-returns", functions, moveClasses) with
        {
            Globals = [.. moveGlobals, new Global("keptWide", wide)], Structs = [pairStruct, wideStruct], LifetimesExplicit = false,
        }, false).Functions.First(fn => fn.Name == function);
    List<object> NodesIn(Function lowered)
    {
        var all = new List<object>();
        var stack = new List<object> { lowered.Body };
        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            all.Add(node);
            Nodes.AddChildren(node, stack);
        }
        return all;
    }
    static int RetainsOf(List<object> nodes, string local) => nodes.OfType<Retain>().Count(r => r.Value is LocalRef { Name: var name } && name == local);
    Check(LoweredIn([answerFunction, endsWithDelegate], "EndsWithDelegate", false).Retains == 0
        && RetainsOf(NodesIn(LoweredOne([answerFunction, delegateEarly], "DelegateEarly")), "d") == 1,
        "lowered: a delegate local the last statement returns is handed over as it is, one a return before it returns retained");
    var keptReturn = LoweredOne([endsWithWide], "EndsWithWide");
    var keptNodes = NodesIn(keptReturn);
    var earlyNodes = NodesIn(LoweredOne([wideEarly], "WideEarly"));
    Check(!keptNodes.OfType<Retain>().Any() && keptReturn.Locals.Any(l => l.Name.StartsWith("$kept", StringComparison.Ordinal) && l.Type == HType.Bool)
        && keptNodes.OfType<Release>().Count(r => r.Value is LocalRef { Name: "w" }) == 1
        && keptNodes.OfType<If>().Any(i => i.Then.Statements is [Release { Value: LocalRef { Name: "w" } }]),
        "lowered: a struct beyond 256 bytes the last statement returns is kept: no retain, its release only where the return's flag is not set");
    Check(RetainsOf(earlyNodes, "w") == 1 && !earlyNodes.OfType<If>().Any(i => i.Then.Statements is [Release]),
        "lowered: a struct beyond 256 bytes a return before the last statement returns is retained, and released by the final finally");
    Check(LoweredIn([Local("ComparedAddress", MakeX(), new If(Ne(new AddressOf(L("x")), new AddressOf(keep)), Block.Of(Set(keep, L("x"))), null))],
            "ComparedAddress", false).Retains == 0,
        "lowered: a local whose address is only compared is moved at its last use");
    Check(LoweredIn([samePlace, Local("PassesPlaces", MakeX(), Fails(1, new Call("SamePlace", [L("x"), keep])), Set(keep, L("x")))], "PassesPlaces", false).Retains == 0
        && LoweredIn([takesPlace, Local("PassesPlace", MakeX(), Fails(1, new Call("TakesPlace", [L("x")])), Set(keep, L("x")))], "PassesPlace", false).Retains == 1,
        "lowered: a local given by reference to a callee that only compares its parameters' addresses is moved at its last use, not one whose address it takes");
    ExpectLowered("final-returns", "the final return handed over, a struct beyond 256 bytes kept, addresses only compared",
        [ErrorConstructor(), answerFunction, endsWithDelegate, delegateEarly, endsWithWide, wideEarly, wideThrows, samePlace,
        Work([Var("w", wide), Var("d", answer), Var("s", str), Var("t", str), Var("e", error)],
            Set(L("w"), new Call("EndsWithWide", [Add(Str("de"), Str("!"))])),
            Fails(1, Ne(WideText(L("w")), Str("wide!"))),
            Fails(2, Ne(new FieldRef(L("w"), "Wide", "n39"), new Const(39L, HType.I64))),
            Fails(3, Ne(Live, I(1))),
            Set(keptWide, new Call("EndsWithWide", [Str("r")])),
            Fails(4, Or(Ne(WideText(keptWide), Str("wir")), Ne(Live, I(2)))),
            Set(L("w"), new Call("WideEarly", [yes])),
            Fails(5, Or(Ne(WideText(L("w")), Str("early")), Ne(Live, I(2)))),
            Set(L("w"), new Call("WideEarly", [no])),
            Fails(6, Or(Ne(WideText(L("w")), Null), Ne(Live, I(1)))),
            new Try(Block.Of(Set(L("w"), new Call("WideThrows", []))), [Swallow()], null),
            Fails(7, Ne(Live, I(1))),
            Set(keptWide, new Default(wide)),
            Fails(8, Ne(Live, I(0))),
            Set(L("d"), new Call("EndsWithDelegate", [])),
            Fails(9, Ne(new Invoke(L("d"), []), I(42))),
            Set(L("d"), new Call("DelegateEarly", [yes])),
            Fails(10, Ne(new Invoke(L("d"), []), I(42))),
            Set(L("d"), new Default(answer)),
            Set(S(), Add(Str("pl"), Str("ace"))),
            Set(T(), Add(Str("ot"), Str("her"))),
            Fails(11, new Call("SamePlace", [S(), T()])),
            Fails(12, new Unary(UnaryOp.Not, new Call("SamePlace", [S(), S()]))),
            Fails(13, Ne(new AddressOf(S()), new AddressOf(S()))),
            Set(keep, S()),
            Fails(14, Or(Ne(keep, Str("place")), Ne(Live, I(2)))),
            Set(keep, Null), Set(T(), Null),
            Fails(15, Ne(Live, I(0))))],
        moveClasses, [.. moveGlobals, new Global("keptWide", wide)], trace: true, structs: [pairStruct, wideStruct], capabilities: "delegates");

    // Take, a move out of a place (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"; the LNIR
    // implementation.md, "Moves at a last use"): the place's value handed over with no retain and the place cleared with no release,
    // whatever reads the place after. A local returned taken (no retain), taken early in a branch, and taken after a store that keeps a
    // copy (that store retained, the take reading it after); a parameter by value (retained on entry, its caller's string kept) and the
    // caller's place by reference (cleared); a class's field, a global, an element of an array a global holds (the array held while its
    // element is taken), a struct's field and a struct whole, a pointer's target; and a field one argument lends while a later one takes
    // it and lets it go (Borrowing: the lent one retained, where it was read where it is and freed before the call). Lowered alone, then
    // run at -O0, -O2 and traced, nothing left alive.
    Expr Taken(Expr place) => new Take(place);
    var elements = new GlobalRef("elements");
    var takeLocal = Static("TakeLocal", [], str, [Var("x", str)], Set(L("x"), Add(Str("lo"), Str("cal"))), Ret(Taken(L("x"))));
    var keepThenTake = Static("KeepThenTake", [], str, [Var("x", str)], Set(L("x"), Add(Str("co"), Str("py"))), Set(keep, L("x")), Ret(Taken(L("x"))));
    var takeParameter = Static("TakeParameter", [Param("a", str)], str, [], Ret(Taken(P("a"))));
    var takeField = Static("TakeField", [Param("h", holderType)], str, [], Ret(Taken(new FieldRef(P("h"), "Holder", "name"))));
    var takeGlobal = Static("TakeGlobal", [], str, [], Ret(Taken(keep)));
    ImmutableArray<Function> takes = [holderConstructor, consume, echo, takeLocal, keepThenTake, takeParameter, takeField, takeGlobal,
        Static("TakeEarly", [Param("early", HType.Bool)], str, [Var("x", str)], Set(L("x"), Add(Str("ea"), Str("rly"))),
            new If(P("early"), Block.Of(Ret(Taken(L("x")))), null), Set(first, L("x")), Ret(Null)),
        Static("TakeReference", [new Parameter("r", str) { ByRef = true }], str, [], Ret(Taken(P("r")))),
        Static("TakeElement", [], str, [], Ret(Taken(At(elements, I(0))))),
        Static("TakePart", [], str, [Var("p", pair)], Set(TextOf(L("p")), Add(Str("pa"), Str("rt"))), Ret(Taken(TextOf(L("p"))))),
        Static("TakeWhole", [], pair, [Var("p", pair), Var("q", pair)], Set(TextOf(L("p")), Add(Str("wh"), Str("ole"))), Set(L("q"), Taken(L("p"))),
            new If(Ne(TextOf(L("p")), Null), Block.Of(Ret(new Default(pair))), null), Ret(L("q"))),
        Static("TakeTarget", [], str, [Var("x", str)], Set(L("x"), Add(Str("tar"), Str("get"))), Ret(Taken(new Deref(new AddressOf(L("x"))))))];
    Check(LoweredIn([takeLocal], "TakeLocal", false).Retains == 0, "lowered: a local taken is handed over, not retained");
    Check(LoweredIn([keepThenTake], "KeepThenTake", false).Retains == 1, "lowered: a local stored, then taken: the store retains its copy, the take nothing");
    Check(LoweredIn([takeParameter], "TakeParameter", false).Retains == 1, "lowered: a parameter taken is retained on entry, as one assigned, and the take retains nothing");
    Check(LoweredIn([holderConstructor, takeField], "TakeField", false).Retains == 0 && LoweredIn([takeGlobal], "TakeGlobal", false).Retains == 0,
        "lowered: a field and a global taken: no retain");
    ExpectLowered("taken", "places taken: their values handed over, the places cleared", [.. takes,
        Work([Var("s", str), Var("t", str), Var("h", holderType), Var("p", pair)],
            Set(S(), new Call("TakeLocal", [])),
            Fails(1, Or(Ne(S(), Str("local")), Ne(Live, I(1)))),
            Set(S(), new Call("TakeEarly", [yes])),
            Fails(2, Or(Ne(S(), Str("early")), Ne(first, Null))),
            Set(S(), new Call("TakeEarly", [no])),
            Fails(3, Or(Ne(S(), Null), Ne(first, Str("early")))),
            Set(first, Null),
            Set(S(), new Call("KeepThenTake", [])),
            Fails(4, Or(Ne(S(), Str("copy")), Ne(keep, Str("copy")))),
            Set(keep, Null),
            Fails(5, Ne(Live, I(1))),
            Set(T(), Add(Str("pa"), Str("ram"))),
            Set(S(), new Call("TakeParameter", [T()])),
            Fails(6, Or(Ne(S(), Str("param")), Ne(T(), Str("param")))),
            Set(T(), Null),
            Fails(7, Ne(Live, I(1))),
            Set(T(), Add(Str("re"), Str("f"))),
            Set(S(), new Call("TakeReference", [T()])),
            Fails(8, Or(Ne(S(), Str("ref")), Ne(T(), Null))),
            Set(L("h"), new New("Holder", "Holder.ctor", [])),
            Set(NameOfH(), Add(Str("fi"), Str("eld"))),
            Set(S(), new Call("TakeField", [L("h")])),
            Fails(9, Or(Ne(S(), Str("field")), Ne(NameOfH(), Null))),
            Set(keep, Add(Str("glo"), Str("bal"))),
            Set(S(), new Call("TakeGlobal", [])),
            Fails(10, Or(Ne(S(), Str("global")), Ne(keep, Null))),
            Set(elements, new NewArray(str, I(1))),
            Set(At(elements, I(0)), Add(Str("ele"), Str("ment"))),
            Set(S(), new Call("TakeElement", [])),
            Fails(11, Or(Ne(S(), Str("element")), Ne(At(elements, I(0)), Null))),
            Set(elements, Null),
            Set(S(), new Call("TakePart", [])),
            Fails(12, Ne(S(), Str("part"))),
            Set(L("p"), new Call("TakeWhole", [])),
            Fails(13, Ne(TextOf(L("p")), Str("whole"))),
            Set(S(), new Call("TakeTarget", [])),
            Fails(14, Ne(S(), Str("target"))),
            Set(NameOfH(), Add(Str("le"), Str("nt"))),
            Fails(15, Ne(new Call("Echo", [NameOfH(), new Call("Consume", [Taken(NameOfH())])]), Str("lentc"))),
            Fails(16, Ne(NameOfH(), Null)),
            Set(keep, Null), Set(first, Null), Set(second, Null), Set(S(), Null), Set(L("p"), new Default(pair)),
            Fails(17, Ne(Live, I(0))),
            new Free(L("h")))],
        moveClasses, [.. moveGlobals, new Global("elements", strings)], trace: true, structs: [pairStruct]);
}

// Class handles through the lifetime lowering (Documents/architecture/object-model-v1-draft.md, sections 4.2 and 4.3): GetInterface
// stores its reference where its out points as an assignment does, the new one retained and the old one released, which here frees
// the first object; NewThrough's object is owned, of a constructor that is not virtual and of a Constructs function, kept in a local,
// passed as a temporary and dropped. Counted objects, so the live count shows each; at -O0, -O2 and traced, nothing left alive.
{
    var resType = new ClassType("Res");
    var resInterface = new InterfaceType("IRes");
    var guid = System.Guid.Parse("6B29FC40-CA47-1067-B31D-00DD010662DA").ToByteArray();
    var guidPlace = new AddressOf(L("g"));
    Expr FoundIn(string from) => new ClassHandleCall(ClassHandleOp.GetInterface, [L(from), guidPlace, new AddressOf(L("i"))]);
    Expr MadeBy(string constructor) => new NewThrough(new ClassHandle("Res"), constructor, []);
    var handles = MakeModule("lowered-handles", [
        new Function("Res.ctor", FunctionKind.Constructor, "Res", [Param("this", resType)], HType.Void, [], Block.Of()),
        new Function("Res.Make", FunctionKind.Virtual, "Res", [Param("this", resType)], HType.Void, [], Block.Of(Set(new FieldRef(P("this"), "Res", "n"), I(5)))) { Constructs = true },
        new Function("IRes.Get", FunctionKind.Virtual, "IRes", [Param("this", resInterface)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("Res.Get", FunctionKind.Instance, "Res", [Param("this", resType)], HType.I32, [], Block.Of(Ret(new FieldRef(P("this"), "Res", "n")))),
        Static("Size", [Param("r", resType)], HType.I32, [], Ret(new FieldRef(P("r"), "Res", "n"))),
        Work([Var("a", resType), Var("b", resType), Var("i", resInterface), Var("g", new StructType("Guid16"))],
            Set(new FieldRef(L("g"), "Guid16", "Lo"), new Const(BitConverter.ToInt64(guid, 0), HType.I64)),
            Set(new FieldRef(L("g"), "Guid16", "Hi"), new Const(BitConverter.ToInt64(guid, 8), HType.I64)),
            Set(L("a"), new New("Res", "Res.ctor", [])),
            Set(new FieldRef(L("a"), "Res", "n"), I(7)),
            Set(L("b"), new New("Res", "Res.ctor", [])),
            Fails(1, new Unary(UnaryOp.Not, FoundIn("a"))),
            Set(L("a"), Null),
            Fails(2, Ne(Live, I(2))),
            Fails(3, Ne(new VirtualCall("IRes.Get", [L("i")]), I(7))),
            Fails(4, new Unary(UnaryOp.Not, FoundIn("b"))),
            Fails(5, Ne(Live, I(1))),
            Set(L("b"), Null),
            Fails(6, Ne(Live, I(1))),
            Set(L("i"), Null),
            Fails(7, Ne(Live, I(0))),
            Set(L("a"), MadeBy("Res.ctor")),
            Fails(8, Ne(Live, I(1))),
            Set(L("a"), MadeBy("Res.Make")),
            Fails(9, new Binary(BinaryOp.LogicalOr, Ne(Live, I(1)), Ne(new FieldRef(L("a"), "Res", "n"), I(5)))),
            Fails(10, Ne(new Call("Size", [MadeBy("Res.Make")]), I(5))),
            Do(MadeBy("Res.ctor")),
            Fails(11, Ne(Live, I(1))),
            Set(L("a"), Null)),
        MainOf([Var("r", HType.I32)], Set(L("r"), new Call("Work", [])), new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null), Fails(99, Ne(Live, I(0))), Ret(I(42)))],
        [new ClassDef("Root", null, [], []), new ClassDef("Res", "Root", [new Field("n", HType.I32)], ["IRes"]) { Counted = true, Implementations = [new Implementation("IRes.Get", "Res.Get")] }])
        with { LifetimesExplicit = false };
    handles = handles with
        {
            Capabilities = handles.Capabilities.Add(Capabilities.VirtualDispatch).Add(Capabilities.ClassHandles).Add(Capabilities.VirtualConstructors),
            Interfaces = [new InterfaceDef("IRes", ["IRes.Get"]) { Counted = true, Guid = "6B29FC40-CA47-1067-B31D-00DD010662DA" }],
            Structs = [new StructDef("Guid16", [new Field("Lo", HType.I64), new Field("Hi", HType.I64)])],
        };
    foreach (var (optimize, traced) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(handles, optimize, traced);
        Check(code == 42, $"lowered-handles {(optimize ? "-O2" : "-O0")}{(traced ? " traced" : "")}: GetInterface's stored reference retained and the old one released, NewThrough's object owned:"
            + $" exit code {code?.ToString() ?? "(none)"}, expected 42" + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

// A class's fields of a struct that names a value initializer, begun by the platform when New and NewThrough make the object
// (TO-DO-PAS "Platform: A Class's Managed Fields Initialized by the Platform When Its Object Is Made"; the object model draft,
// section 4.4, "Fields"): before the constructor runs, the base's fields first, each class's in their order, a field of a struct
// that names none left zero; ended by the finalizers when the object is freed, its own class's fields from the last, then its
// base's. Through a handle of the base holding the derived class, the derived class's fields are begun too; New with InstanceOnly
// begins them as well. The constructor's argument is a global's string, which the derived class's Noted field's initializer
// replaces before the constructor runs: the lifetime lowering retains the argument (the writes of New and of NewThrough while their
// arguments are in use have the initializers, of the derived classes' fields too through a handle), so the constructor sees two
// strings alive; without them the argument was read where it was and freed by the initializer (exit codes 1 and 6).
{
    var cell = new StructType("Cell");
    var noted = new StructType("Noted");
    var baseType = new ClassType("Base");
    var derivedType = new ClassType("Derived");
    Expr G(string name) => new GlobalRef(name);
    Expr Times10Plus(Expr total, Expr digit) => Add(new Binary(BinaryOp.Mul, total, I(10)), digit);
    Expr TagOf(Expr instance, string owner, string field, string type = "Cell") => new FieldRef(new FieldRef(instance, owner, field), type, "tag");
    Stmt Reset() => Block.Of(Set(G("next"), I(0)), Set(G("begun"), I(0)), Set(G("ended"), I(0)), Set(G("seen"), I(0)), Set(G("text"), Add(Str("x"), Str("y"))));
    Function Begins(string type, params Stmt[] more) => Static(type + ".Begin", [new Parameter("value", new StructType(type)) { ByRef = true }], HType.Void, [],
        [Set(G("next"), Add(G("next"), I(1))), Set(new FieldRef(P("value"), type, "tag"), G("next")), Set(G("begun"), Times10Plus(G("begun"), G("next"))), .. more]);
    Function Ends(string type) => Static(type + ".End", [new Parameter("value", new StructType(type)) { ByRef = true }], HType.Void, [],
        Set(G("ended"), Times10Plus(G("ended"), new FieldRef(P("value"), type, "tag"))));
    ExpectLowered("fields-begun", "a class's fields begun by their value initializers when New and NewThrough make its object, ended when it is freed", [
        Begins("Cell"), Ends("Cell"),
        Begins("Noted", Set(G("text"), Add(Str("a"), Str("b")))), Ends("Noted"),
        new Function("Base.ctor", FunctionKind.Constructor, "Base", [Param("this", baseType), Param("s", str)], HType.Void, [],
            Block.Of(Set(G("seen"), Add(G("seen"), TagOf(P("this"), "Base", "a"))), Set(G("alive"), Live))),
        new Function("Derived.ctor", FunctionKind.Constructor, "Derived", [Param("this", derivedType), Param("s", str)], HType.Void, [],
            Block.Of(Set(G("seen"), Times10Plus(Times10Plus(TagOf(P("this"), "Base", "a"), TagOf(P("this"), "Derived", "b", "Noted")), TagOf(P("this"), "Derived", "c"))),
                Set(G("alive"), Live))),
        Work([Var("d", derivedType), Var("o", baseType), Var("h", new ClassHandleType("Base"))],
            Reset(),
            Set(L("d"), new New("Derived", "Derived.ctor", [G("text")])),
            Fails(1, Ne(G("alive"), I(2))),
            Fails(2, Ne(G("begun"), I(123))),
            Fails(3, Ne(G("seen"), I(123))),
            Fails(4, Ne(new FieldRef(new FieldRef(L("d"), "Base", "p"), "Plain", "tag"), I(0))),
            new Free(L("d")),
            Fails(5, Ne(G("ended"), I(321))),
            Reset(),
            Set(L("h"), new ClassHandle("Derived")),
            Set(L("o"), new NewThrough(L("h"), "Base.ctor", [G("text")])),
            Fails(6, Ne(G("alive"), I(2))),
            Fails(7, Ne(G("begun"), I(123))),
            Fails(8, Ne(G("seen"), I(1))),
            Fails(9, Ne(TagOf(new HConvert(L("o"), derivedType), "Derived", "c"), I(3))),
            new Free(L("o")),
            Fails(10, Ne(G("ended"), I(321))),
            Reset(),
            Set(L("o"), new NewThrough(new ClassHandle("Base"), "Base.ctor", [G("text")])),
            Fails(11, new Binary(BinaryOp.LogicalOr, Ne(G("begun"), I(1)), Ne(G("seen"), I(1)))),
            Fails(12, Ne(G("alive"), I(1))),
            new Free(L("o")),
            Fails(13, Ne(G("ended"), I(1))),
            Reset(),
            Set(L("d"), new New("Derived", "Derived.ctor", [G("text")]) { InstanceOnly = true }),
            Fails(14, new Binary(BinaryOp.LogicalOr, Ne(G("begun"), I(123)), Ne(G("seen"), I(123)))),
            Fails(15, Ne(G("alive"), I(2))),
            new Free(L("d")),
            Fails(16, Ne(G("ended"), I(321))),
            Set(G("text"), Null))],
        [new ClassDef("Base", null, [new Field("a", cell), new Field("p", new StructType("Plain"))], []),
            new ClassDef("Derived", "Base", [new Field("n", HType.I32), new Field("b", noted), new Field("c", cell)], [])],
        [new Global("text", str), new Global("next", HType.I32), new Global("begun", HType.I32), new Global("ended", HType.I32), new Global("seen", HType.I32),
            new Global("alive", HType.I32)],
        trace: true,
        structs: [new StructDef("Cell", [new Field("tag", HType.I32)]) { ValueInitializer = "Cell.Begin", Finalizer = "Cell.End" },
            new StructDef("Noted", [new Field("tag", HType.I32)]) { ValueInitializer = "Noted.Begin", Finalizer = "Noted.End" },
            new StructDef("Plain", [new Field("tag", HType.I32)])],
        capabilities: [Capabilities.StructFinalizers, Capabilities.GenericTypeFacts, Capabilities.ClassHandles]);
}

// A field's value initializer that raises while New or NewThrough makes the object (TO-DO-PAS "Native Pascal: A Field's Value
// Initializer That Raises While Its Object Is Made, as dcc64"; the object model draft, section 4.4, "Fields"): its class's fields
// before it are ended, from the last, a struct's finalizer first, then its counted parts (Noted's string, which its initializer
// made), and the exception goes on; the base's fields stay begun and the object is not freed, no constructor run, as dcc64 37.0
// leaves an object whose field's Initialize raises. Derived's a (Base's), b, e begun, c raising: e and b ended (exit codes 1 to 4);
// through a handle of the base the same (5 to 8); Lone, whose own first field raises, ends nothing, Base's a left (9, 10).
{
    var cell = new StructType("Cell");
    var noted = new StructType("Noted");
    var raising = new StructType("Raising");
    var baseType = new ClassType("Base");
    var errorType = new ClassType("Error");
    Expr G(string name) => new GlobalRef(name);
    Expr Times10Plus(Expr total, Expr digit) => Add(new Binary(BinaryOp.Mul, total, I(10)), digit);
    Stmt Reset() => Block.Of(Set(G("next"), I(0)), Set(G("begun"), I(0)), Set(G("ended"), I(0)), Set(G("seen"), I(0)));
    Function Begins(string type, params Stmt[] more) => Static(type + ".Begin", [new Parameter("value", new StructType(type)) { ByRef = true }], HType.Void, [],
        [Set(G("next"), Add(G("next"), I(1))), Set(new FieldRef(P("value"), type, "tag"), G("next")), Set(G("begun"), Times10Plus(G("begun"), G("next"))), .. more]);
    Function Ends(string type) => Static(type + ".End", [new Parameter("value", new StructType(type)) { ByRef = true }], HType.Void, [],
        Set(G("ended"), Times10Plus(G("ended"), new FieldRef(P("value"), type, "tag"))));
    Stmt Making(string local, Expr made) =>
        new Try(Block.Of(Set(L(local), made)), [new Catch("Error", "e", null, Block.Of(Set(G("caught"), Add(G("caught"), I(1)))))], null);
    Function Constructor(string type) => new Function(type + ".ctor", FunctionKind.Constructor, type, [Param("this", new ClassType(type))], HType.Void, [],
        Block.Of(Set(G("seen"), I(1))));
    ExpectLowered("fields-begun-raising", "a field's value initializer that raises ends its class's fields before it, the base's left", [
        Begins("Cell"), Ends("Cell"),
        Begins("Noted", Set(new FieldRef(P("value"), "Noted", "text"), Add(Str("a"), Str("b")))), Ends("Noted"),
        Begins("Raising", new Throw(new New("Error", "Error.ctor", []))), Ends("Raising"),
        new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", errorType)], HType.Void, [], Block.Of()),
        Constructor("Base"), Constructor("Derived"), Constructor("Lone"),
        Work([Var("d", new ClassType("Derived")), Var("o", baseType), Var("l", new ClassType("Lone")), Var("e", errorType)],
            Reset(),
            Making("d", new New("Derived", "Derived.ctor", [])),
            Fails(1, Ne(G("begun"), I(1234))),
            Fails(2, Ne(G("ended"), I(32))),
            Fails(3, new Binary(BinaryOp.LogicalOr, Ne(G("seen"), I(0)), Ne(G("caught"), I(1)))),
            Fails(4, Ne(Live, I(0))),
            Reset(),
            Making("o", new NewThrough(new ClassHandle("Derived"), "Base.ctor", [])),
            Fails(5, Ne(G("begun"), I(1234))),
            Fails(6, Ne(G("ended"), I(32))),
            Fails(7, new Binary(BinaryOp.LogicalOr, Ne(G("seen"), I(0)), Ne(G("caught"), I(2)))),
            Fails(8, Ne(Live, I(0))),
            Reset(),
            Making("l", new New("Lone", "Lone.ctor", [])),
            Fails(9, new Binary(BinaryOp.LogicalOr, Ne(G("begun"), I(12)), Ne(G("ended"), I(0)))),
            Fails(10, new Binary(BinaryOp.LogicalOr, Ne(G("seen"), I(0)), Ne(G("caught"), I(3)))))],
        [new ClassDef("Base", null, [new Field("a", cell)], []),
            new ClassDef("Derived", "Base", [new Field("b", noted), new Field("n", HType.I32), new Field("s", str), new Field("e", cell), new Field("c", raising),
                new Field("d", cell)], []),
            new ClassDef("Lone", "Base", [new Field("c", raising), new Field("d", cell)], []),
            new ClassDef("Error", null, [], [])],
        [new Global("next", HType.I32), new Global("begun", HType.I32), new Global("ended", HType.I32), new Global("seen", HType.I32),
            new Global("caught", HType.I32)],
        trace: true,
        structs: [new StructDef("Cell", [new Field("tag", HType.I32)]) { ValueInitializer = "Cell.Begin", Finalizer = "Cell.End" },
            new StructDef("Noted", [new Field("tag", HType.I32), new Field("text", str)]) { ValueInitializer = "Noted.Begin", Finalizer = "Noted.End" },
            new StructDef("Raising", [new Field("tag", HType.I32)]) { ValueInitializer = "Raising.Begin", Finalizer = "Raising.End" }],
        capabilities: [Capabilities.StructFinalizers, Capabilities.GenericTypeFacts, Capabilities.ClassHandles]);
}

// BeginInstance and EndInstance (the object model draft, section 6.5, part A; TO-DO "Platform: BeginInstance and EndInstance, the Allocator
// Given Memory (Object ABI 8)"), run at -O0, -O2 and traced, nothing left alive. Memory from HeapAlloc, a word longer than Placed's instance
// size and filled with a pattern, is given to BeginInstance through a handle of Base holding Placed: the memory's first word is Placed's
// descriptor, and ClassOf reads it back; the object's fields are zero, but its Cell field, begun by its value initializer, and the word past
// the instance keeps the pattern (exit codes 1 to 7). A string set in a field, EndInstance releases it and runs Cell's finalizer, the
// descriptor kept, and the program gives the memory back (8 to 12). Plain, which has nothing to begin (its word -48 the image's one
// allocator), is begun so too: every word after its descriptor zero, the one past it the pattern (13 to 16). Without memory, BeginInstance
// makes the object as NewThrough with InstanceOnly makes it, on the heap, and Free ends and frees it (17 to 20). A value initializer that
// raises in memory given ends its class's fields before it and the exception goes on, the memory the program's (21 to 23). A null handle,
// null memory and a null object fail as a null reference, before anything is begun (24, 25). Then NewThrough with InstanceOnly of a class
// below a class whose own constructors alone make it runs the constructor named, where a plain NewThrough runs the table's (26, 27).
{
    var cell = new StructType("Cell");
    var placedType = new ClassType("Placed");
    var baseHandle = new ClassHandleType("Base");
    var memoryType = new PointerType(HType.Void);
    var wordsType = new PointerType(HType.U64);
    const ulong pattern = 0xABABABABABABABAB;
    Expr G(string name) => new GlobalRef(name);
    Expr Times10Plus(Expr total, Expr digit) => Add(new Binary(BinaryOp.Mul, total, I(10)), digit);
    Stmt Reset() => Block.Of(Set(G("next"), I(0)), Set(G("begun"), I(0)), Set(G("ended"), I(0)));
    Function Begins(string type, params Stmt[] more) => Static(type + ".Begin", [new Parameter("value", new StructType(type)) { ByRef = true }], HType.Void, [],
        [Set(G("next"), Add(G("next"), I(1))), Set(new FieldRef(P("value"), type, "tag"), G("next")), Set(G("begun"), Times10Plus(G("begun"), G("next"))), .. more]);
    Function Ends(string type) => Static(type + ".End", [new Parameter("value", new StructType(type)) { ByRef = true }], HType.Void, [],
        Set(G("ended"), Times10Plus(G("ended"), new FieldRef(P("value"), type, "tag"))));
    Expr U64(ulong value) => new Const(value, HType.U64);
    Expr Heap() => new Call("Heap.Process", []);
    Expr SizeOf(Expr handle) => new ClassHandleCall(ClassHandleOp.InstanceSize, [handle]);
    // Memory of a class's instance size and a word more, every word the pattern.
    Stmt Taken(Expr handle) => Block.Of(
        Set(L("p"), new Call("Heap.Alloc", [Heap(), new Const(0u, HType.U32), new HConvert(Add(SizeOf(handle), I(8)), HType.U64)])),
        Set(L("i"), I(0)),
        new While(Lt(L("i"), Add(new Binary(BinaryOp.Div, SizeOf(handle), I(8)), I(1))), Block.Of(Set(Word(L("i")), U64(pattern)), Set(L("i"), Add(L("i"), I(1))))));
    Expr Word(Expr index) => new Deref(Add(new HConvert(L("p"), wordsType), index));
    Expr GivenBack() => Eq(new Call("Heap.Free", [Heap(), new Const(0u, HType.U32), L("p")]), I(0));
    Expr Placed(string field) => new FieldRef(new HConvert(L("o"), placedType), "Placed", field);
    Expr CellTag() => new FieldRef(Placed("c"), "Cell", "tag");
    Stmt Caught(string exceptionClass, Stmt body) =>
        new Try(Block.Of(body), [new Catch(exceptionClass, null, null, Block.Of(Set(G("caught"), Add(G("caught"), I(1)))))], null);
    Function Constructor(string type) => new Function(type + ".ctor", FunctionKind.Constructor, type, [Param("this", new ClassType(type))], HType.Void, [], Block.Of());
    Expr Trace() => new FieldRef(L("w"), "Owner", "trace");
    Function Traced(string name, string owner, int digit, string? parent) => new Function(name, FunctionKind.Constructor, owner, [Param("this", new ClassType(owner))], HType.Void, [],
        Block.Of([.. parent is null ? [] : new[] { Do(new Call(parent, [P("this")])) },
            Set(new FieldRef(P("this"), "Owner", "trace"), Times10Plus(new FieldRef(P("this"), "Owner", "trace"), I(digit))), new Return(null)]));
    ImmutableArray<Function> heapImports = [
        new("Heap.Process", FunctionKind.Static, null, [], memoryType, [], Block.Of()) { ImportLibrary = "kernel32", ImportName = "GetProcessHeap" },
        new("Heap.Alloc", FunctionKind.Static, null, [Param("heap", memoryType), Param("flags", HType.U32), Param("bytes", HType.U64)], memoryType, [], Block.Of())
            { ImportLibrary = "kernel32", ImportName = "HeapAlloc" },
        new("Heap.Free", FunctionKind.Static, null, [Param("heap", memoryType), Param("flags", HType.U32), Param("memory", memoryType)], HType.I32, [], Block.Of())
            { ImportLibrary = "kernel32", ImportName = "HeapFree" }];
    var beginning = MakeModule("begin-instance", [.. heapImports,
        Begins("Cell"), Ends("Cell"), Begins("Raising", new Throw(new New("Error", "Error.ctor", []))), Ends("Raising"),
        Constructor("Fault"), Constructor("Error"),
        Traced("Owner.Create", "Owner", 1, null), Traced("Shape.ctor", "Shape", 2, "Owner.Create"),
        Work([Var("p", memoryType), Var("i", HType.I32), Var("h", baseHandle), Var("o", new ClassType("Base")), Var("q", new ClassType("Plain")),
                Var("r", new ClassType("Raised")), Var("n", baseHandle), Var("w", new ClassType("Owner")), Var("k", new ClassHandleType("Owner"))],
            Reset(),
            Set(L("h"), new ClassHandle("Placed")),
            Taken(L("h")),
            Set(L("o"), new BeginInstance(L("h"), L("p"))),
            Fails(1, Ne(new Deref(new HConvert(L("p"), new PointerType(memoryType))), new HConvert(new ClassHandle("Placed"), memoryType))),
            Fails(2, Ne(new ClassOf(L("o")), new ClassHandle("Placed"))),
            Fails(3, Ne(Placed("n"), I(0))),
            Fails(4, Ne(Placed("s"), Null)),
            Fails(5, Ne(CellTag(), I(1))),
            Fails(6, Ne(G("begun"), I(1))),
            Fails(7, Ne(Word(new Binary(BinaryOp.Div, SizeOf(L("h")), I(8))), U64(pattern))),
            Set(Placed("s"), Add(Str("ab"), Str("c"))),
            Fails(8, Ne(Live, I(1))),
            new EndInstance(L("o")),
            Fails(9, Ne(Live, I(0))),
            Fails(10, Ne(G("ended"), I(1))),
            Fails(11, Ne(new ClassOf(L("o")), new ClassHandle("Placed"))),
            Fails(12, GivenBack()),
            Taken(new ClassHandle("Plain")),
            Set(L("q"), new BeginInstance(new ClassHandle("Plain"), L("p"))),
            Fails(13, Ne(new ClassOf(L("q")), new ClassHandle("Plain"))),
            Set(L("i"), I(1)),
            new While(Lt(L("i"), new Binary(BinaryOp.Div, SizeOf(new ClassHandle("Plain")), I(8))), Block.Of(Fails(14, Ne(Word(L("i")), U64(0))), Set(L("i"), Add(L("i"), I(1))))),
            Fails(15, Ne(Word(L("i")), U64(pattern))),
            new EndInstance(L("q")),
            Fails(16, GivenBack()),
            Reset(),
            Set(L("o"), new BeginInstance(L("h"), null)),
            Fails(17, Ne(new ClassOf(L("o")), new ClassHandle("Placed"))),
            Fails(18, new Binary(BinaryOp.LogicalOr, Ne(Placed("n"), I(0)), Ne(CellTag(), I(1)))),
            Set(Placed("s"), Add(Str("de"), Str("f"))),
            new Free(L("o")),
            Fails(19, Ne(G("ended"), I(1))),
            Fails(20, Ne(Live, I(0))),
            Reset(),
            Taken(new ClassHandle("Raised")),
            Caught("Error", Set(L("r"), new BeginInstance(new ClassHandle("Raised"), L("p")))),
            Fails(21, Ne(G("caught"), I(1))),
            Fails(22, new Binary(BinaryOp.LogicalOr, Ne(G("begun"), I(12)), Ne(G("ended"), I(1)))),
            Fails(23, GivenBack()),
            Reset(),
            Set(L("n"), Null),
            Caught("Fault", Set(L("o"), new BeginInstance(L("n"), null))),
            Set(L("p"), new HConvert(Null, memoryType)),
            Caught("Fault", Set(L("o"), new BeginInstance(L("h"), L("p")))),
            Set(L("o"), Null),
            Caught("Fault", new EndInstance(L("o"))),
            Fails(24, Ne(G("caught"), I(4))),
            Fails(25, Ne(G("begun"), I(0))),
            Set(L("k"), new ClassHandle("Square")),
            Set(L("w"), new NewThrough(L("k"), "Owner.Create", []) { InstanceOnly = true }),
            Fails(26, new Binary(BinaryOp.LogicalOr, Ne(new ClassOf(L("w")), new ClassHandle("Square")), Ne(Trace(), I(1)))),
            new Free(L("w")),
            Set(L("w"), new NewThrough(L("k"), "Owner.Create", [])),
            Fails(27, Ne(Trace(), I(12))),
            new Free(L("w"))),
        MainOf([Var("r", HType.I32)], Set(L("r"), new Call("Work", [])), new If(Ne(L("r"), I(0)), Block.Of(Ret(L("r"))), null), Fails(99, Ne(Live, I(0))), Ret(I(42)))],
        [new ClassDef("Base", null, [], []),
            new ClassDef("Placed", "Base", [new Field("n", HType.I32), new Field("s", str), new Field("c", cell)], []),
            new ClassDef("Plain", null, [new Field("n", HType.I32)], []),
            new ClassDef("Raised", null, [new Field("a", cell), new Field("x", new StructType("Raising")), new Field("d", cell)], []),
            new ClassDef("Fault", null, [], []), new ClassDef("Error", null, [], []),
            new ClassDef("Owner", null, [new Field("trace", HType.I32)], []),
            new ClassDef("Shape", "Owner", [], []) { OwnConstructors = new OwnConstructors(["Shape.ctor"]) },
            new ClassDef("Square", "Shape", [], [])]) with
    {
        Globals = [new Global("next", HType.I32), new Global("begun", HType.I32), new Global("ended", HType.I32), new Global("caught", HType.I32)],
        Structs = [new StructDef("Cell", [new Field("tag", HType.I32)]) { ValueInitializer = "Cell.Begin", Finalizer = "Cell.End" },
            new StructDef("Raising", [new Field("tag", HType.I32)]) { ValueInitializer = "Raising.Begin", Finalizer = "Raising.End" }],
        Failures = ImmutableDictionary<Failure, FailureClass>.Empty.Add(Failure.NullReference, new FailureClass("Fault", "Fault.ctor")),
        LifetimesExplicit = false,
    };
    beginning = beginning with { Capabilities = beginning.Capabilities.Union([Capabilities.StructFinalizers, Capabilities.GenericTypeFacts, Capabilities.ClassHandles]) };
    var beginningErrors = Verifier.Verify(beginning);
    Check(beginningErrors.IsEmpty, "begin-instance verifies: " + string.Join(" | ", beginningErrors));
    foreach (var (optimize, traced) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(beginning, optimize, traced);
        Check(code == 42, $"begin-instance {(optimize ? "-O2" : "-O0")}{(traced ? " traced" : "")}: BeginInstance begins an object in memory given and in its own, EndInstance ends it,"
            + $" the memory kept: exit code {code?.ToString() ?? "(none)"}, expected 42" + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }

    // Where the platform cannot do what is asked, the process ends with .NET's fail-fast code and the line it writes: an object in a region
    // ended by EndInstance, which its region would end again, and a counted class's object begun in memory given, through a handle of its base,
    // which its count would free onto the heap. At -O0 and -O2.
    const int failFastCode = unchecked((int)0x80131623);
    void ExpectFailFast(string name, string message, Module module)
    {
        foreach (var optimize in new[] { false, true })
        {
            var level = optimize ? "-O2" : "-O0";
            var exe = Path.Combine(work, $"{name}-{(optimize ? "O2" : "O0")}.exe");
            var result = Driver.BuildExecutable(new PassThrough(module), new SourceModule(name, [new SourceDocument(name + ".hnir", "")]), exe, new DriverOptions { Optimize = optimize });
            if (!result.Succeeded) { Check(false, $"{name} {level}: builds: " + string.Join(" | ", result.Messages)); continue; }
            using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardError = true, StandardErrorEncoding = System.Text.Encoding.UTF8 })!;
            var error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(10_000)) { process.Kill(); Check(false, $"{name} {level}: timed out"); continue; }
            var lines = error.Result.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Check(process.ExitCode == failFastCode && lines.Length > 0 && lines[^1] == "Process terminated. " + message,
                $"{name} {level}: exit code 0x{process.ExitCode:X8}, expected 0x80131623, and its standard error [{string.Join(" | ", lines)}] ending with [Process terminated. {message}]");
        }
    }
    ExpectFailFast("end-instance-in-region", "An object in a region is ended by its region", MakeModule("end-instance-in-region", [Constructor("Plain"),
        MainOf([Var("g", HType.I64), Var("q", new ClassType("Plain"))],
            Set(L("g"), new RegionCall(RegionOp.New, [])),
            Do(new RegionCall(RegionOp.Use, [L("g")])),
            Set(L("q"), new New("Plain", "Plain.ctor", [])),
            new EndInstance(L("q")),
            Ret(I(1)))], [new ClassDef("Plain", null, [new Field("n", HType.I32)], [])]));
    var countedBegun = MakeModule("begin-instance-counted", [.. heapImports,
        MainOf([Var("p", memoryType), Var("i", HType.I32), Var("h", new ClassHandleType("Root")), Var("o", new ClassType("Root"))],
            Set(L("h"), new ClassHandle("Shared")),
            Taken(L("h")),
            Set(L("o"), new BeginInstance(L("h"), L("p"))),
            Ret(I(1)))], [new ClassDef("Root", null, [], []), new ClassDef("Shared", "Root", [new Field("n", HType.I32)], []) { Counted = true }]);
    ExpectFailFast("begin-instance-counted", "An object of Shared, a counted class, is begun in memory given, which its count would free",
        countedBegun with { Capabilities = countedBegun.Capabilities.Add(Capabilities.ClassHandles) });
}

// The driver's messages (TO-DO-PAS "npas: Lines and Columns of Diagnostics in Units"): a diagnostic in a document of the module's
// and one in a document the frontend read itself, given as its file (a Pascal unit on the unit path), by line and column; one in
// a file that is missing by its offset.
{
    var unitFile = Path.Combine(work, "unit-on-the-path.pas");
    File.WriteAllText(unitFile, "unit U;\r\ninterface\r\n  X: Missing;\r\n");
    var missingFile = Path.Combine(work, "missing-unit.pas");
    File.Delete(missingFile);
    var located = Driver.BuildExecutable(new Diagnosing([
            new FrontendDiagnostic("T0001", Severity.Error, "in the module", new SourceSpan("main.hnir", 4, 1)),
            new FrontendDiagnostic("T0002", Severity.Error, "in a unit", new SourceSpan(unitFile, 25, 7)),
            new FrontendDiagnostic("T0003", Severity.Error, "nowhere", new SourceSpan(missingFile, 5, 1))]),
        new SourceModule("located", [new SourceDocument("main.hnir", "ab\ncd\n")]), Path.Combine(work, "located.exe"));
    Check(!located.Succeeded && located.Messages.Contains("main.hnir(2,2): error T0001: in the module")
        && located.Messages.Contains(unitFile + "(3,6): error T0002: in a unit") && located.Messages.Contains(missingFile + "(@5): error T0003: nowhere"),
        "the driver's messages give the line and column in the module's document and in a file the frontend read, the offset where the file is missing: "
        + string.Join(" | ", located.Messages));
}

// An interface's base method implemented per derived interface (Implementation.Via; TO-DO-PAS "Platform: An Interface's Base
// Methods Implemented per Derived Interface"): a class lists IFoo and IBaz, which derives from IFoo, and implements IFoo.Foo by
// FooA, and via IBaz by FooB. IFoo's own table calls FooA; IBaz's table, and IFoo's table within it, which an IBaz converted to
// IFoo takes, call FooB. Without the implementation via IBaz, both call FooA, as before.
{
    var foo = new InterfaceType("IFoo");
    var baz = new InterfaceType("IBaz");
    var impl = new ClassType("Impl");
    Function Returning(string name, int value) => new(name, FunctionKind.Instance, "Impl", [Param("this", impl)], HType.I32, [], Block.Of(Ret(I(value))));
    Module Via(ImmutableArray<Implementation> implementations) => MakeModule(implementations.Any(i => i.Via is not null) ? "interface-via" : "interface-via-none", [
        new Function("IFoo.Foo", FunctionKind.Virtual, "IFoo", [Param("this", foo)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("IBaz.Baz", FunctionKind.Virtual, "IBaz", [Param("this", baz)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("Impl.ctor", FunctionKind.Constructor, "Impl", [Param("this", impl)], HType.Void, [], Block.Of()),
        Returning("Impl.FooA", 1), Returning("Impl.FooB", 2), Returning("Impl.Baz", 3),
        MainOf([Var("o", impl), Var("f", foo), Var("b", baz), Var("g", foo), Var("r", HType.I32)],
            Set(L("o"), new New("Impl", "Impl.ctor", [])),
            Set(L("f"), new HConvert(L("o"), foo)),
            Set(L("b"), new HConvert(L("o"), baz)),
            Set(L("g"), new HConvert(L("b"), foo)),
            Set(L("r"), Add(new Binary(BinaryOp.Mul, new VirtualCall("IFoo.Foo", [L("f")]), I(100)),
                Add(new Binary(BinaryOp.Mul, new VirtualCall("IFoo.Foo", [L("g")]), I(10)), new VirtualCall("IBaz.Baz", [L("b")])))),
            Ret(L("r")))],
        [new ClassDef("Impl", null, [], ["IFoo", "IBaz"]) { Implementations = implementations }]) with
    {
        Capabilities = MakeModule("", [], []).Capabilities.Add(Capabilities.VirtualDispatch),
        Interfaces = [new InterfaceDef("IFoo", ["IFoo.Foo"]), new InterfaceDef("IBaz", ["IBaz.Baz"]) { Bases = [foo] }],
    };
    ImmutableArray<Implementation> own = [new Implementation("IFoo.Foo", "Impl.FooA"), new Implementation("IBaz.Baz", "Impl.Baz")];
    var via = Via([.. own, new Implementation("IFoo.Foo", "Impl.FooB") { Via = "IBaz" }]);
    var none = Via(own);
    Check(Verifier.Verify(via).IsEmpty && HnirText.Write(via).Contains("implementation IFoo.Foo via IBaz -> Impl.FooB"),
        "a class's implementation of IFoo.Foo via IBaz verifies and is listed: " + string.Join("; ", Verifier.Verify(via)));
    Check(HnirText.Write(HnirBinary.ReadModule(HnirBinary.Write(via))) == HnirText.Write(via), "an implementation via an interface round-trips as bytes");
    foreach (var optimize in new[] { false, true })
    {
        var (code, messages) = Run(via, optimize);
        Check(code == 123, $"interface-via {(optimize ? "-O2" : "-O0")}: IFoo's table calls FooA, IBaz's and IFoo's within it FooB: exit code {code?.ToString() ?? "(none)"}, expected 123"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
        (code, messages) = Run(none, optimize);
        Check(code == 113, $"interface-via-none {(optimize ? "-O2" : "-O0")}: without the implementation via IBaz, both call FooA: exit code {code?.ToString() ?? "(none)"}, expected 113"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

// ----- --trace's reports (TO-DO "Platform: Tests That Expect --trace's Reports"; Documents\decisions\NC-003.1-amendment-trace.md) -----
// The platform's own operations, each done to an object freed, as any frontend's lowering may write them, built with --trace at -O0
// and -O2: the program ends where it happens with exit code 0xDF, the last line of its standard error the report, each "0x*" in it
// an address (sixteen hexadecimal digits), and no other line reports anything freed already. Not run without --trace, where what
// they do is undefined (the heap corrupted, freed memory read). tests\NativeExecution's trace-double-free, trace-region-double-free,
// trace-freed-slot, trace-freed-counted and trace-freed-use expect them of C# programs. A test's module is MakeModule's, shaped as it needs.
void ExpectReport(string name, string report, ImmutableArray<Function> functions, ImmutableArray<ClassDef> classes = default, Func<Module, Module>? shaped = null)
{
    var module = MakeModule(name, functions, classes.IsDefault ? [] : classes);
    if (shaped is not null) module = shaped(module);
    foreach (var optimize in new[] { false, true })
    {
        var level = optimize ? "-O2" : "-O0";
        var exe = Path.Combine(work, $"{name}-{(optimize ? "O2" : "O0")}-trace.exe");
        var result = Driver.BuildExecutable(new PassThrough(module), new SourceModule(name, [new SourceDocument(name + ".hnir", "")]), exe,
            new DriverOptions { Optimize = optimize, Trace = true });
        if (!result.Succeeded) { Check(false, $"{name} {level} traced: builds: " + string.Join(" | ", result.Messages)); continue; }
        using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, RedirectStandardError = true, StandardErrorEncoding = System.Text.Encoding.UTF8 })!;
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(10_000)) { process.Kill(); Check(false, $"{name} {level} traced: timed out"); continue; }
        var lines = error.Result.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        var pattern = "^" + string.Join("0x[0-9a-f]{16}", report.Split("0x*").Select(System.Text.RegularExpressions.Regex.Escape)) + "$";
        Check(process.ExitCode == 0xDF && lines.Length > 0 && System.Text.RegularExpressions.Regex.IsMatch(lines[^1], pattern) && lines.Count(line => line.Contains("freed already")) == 1,
            $"{name} {level} traced: exit code {process.ExitCode}, expected 223 (0xDF), and its standard error [{string.Join(" | ", lines)}] ending with the one report [{report}]");
    }
}
{
    var plain = new ClassType("Plain");
    ImmutableArray<ClassDef> plainClass = [new ClassDef("Plain", null, [], [])];
    var plainCtor = new Function("Plain.ctor", FunctionKind.Constructor, "Plain", [Param("this", plain)], HType.Void, [], Block.Of());
    // A second Free of a class object, named by the function that frees it again.
    ExpectReport("traced-double-free", "Free of an object freed already in Main", [plainCtor,
        MainOf([Var("p", plain)],
            Set(L("p"), new New("Plain", "Plain.ctor", [])),
            new Free(L("p")),
            new Free(L("p")),
            Ret(I(1)))], plainClass);
    // An EndInstance of a class object freed (the object model draft, section 6.5), named by the function that ends it.
    ExpectReport("traced-end-freed", "End of an object freed already in Main", [plainCtor,
        MainOf([Var("p", plain)],
            Set(L("p"), new New("Plain", "Plain.ctor", [])),
            new Free(L("p")),
            new EndInstance(L("p")),
            Ret(I(1)))], plainClass);
    // A release and a retain of a string freed, named by its type, with where it was freed.
    ExpectReport("traced-release-freed", "release of a counted object freed already, from 0x* (the helper at 0x*): System.String, freed from 0x*", [
        MainOf([Var("s", HType.String)],
            Set(s, Add(Str("ab"), Str("cd"))),
            new Release(s),
            new Release(s),
            Ret(I(1)))]);
    ExpectReport("traced-retain-freed", "retain of a counted object freed already, from 0x* (the helper at 0x*): System.String, freed from 0x*", [
        MainOf([Var("s", HType.String), Var("t", HType.String)],
            Set(s, Add(Str("ab"), Str("cd"))),
            new Release(s),
            Set(t, new Retain(s)),
            Ret(I(1)))]);
    // An object slot released holding a class object freed through its own type.
    ExpectReport("traced-freed-slot", "release of an object slot whose class object was freed already, from 0x* (the helper at 0x*)", [plainCtor,
        MainOf([Var("p", plain), Var("o", HType.Object)],
            Set(L("p"), new New("Plain", "Plain.ctor", [])),
            Set(L("o"), new HConvert(L("p"), HType.Object)),
            new Free(L("p")),
            new Release(L("o")),
            Ret(I(1)))], plainClass);
    // A use of a class object freed (TO-DO "Platform: --trace Checks a Class Object Before It Is Used"): a field read and a field
    // written, a method called directly and through its class's table, and an interface's method called, each named by the function
    // that does it, before the use reads the freed object.
    var item = new ClassType("Item");
    var getter = new InterfaceType("IGet");
    Expr Count(Expr instance) => new FieldRef(instance, "Item", "n");
    ImmutableArray<ClassDef> itemClass = [new ClassDef("Item", null, [new Field("n", HType.I32)], ["IGet"]) { Implementations = [new Implementation("IGet.Get", "Item.Get")] }];
    ImmutableArray<Function> itemFunctions = [
        new Function("Item.ctor", FunctionKind.Constructor, "Item", [Param("this", item)], HType.Void, [], Block.Of(Set(Count(P("this")), I(3)))),
        new Function("Item.Get", FunctionKind.Instance, "Item", [Param("this", item)], HType.I32, [], Block.Of(Ret(Count(P("this"))))),
        new Function("Item.Twice", FunctionKind.Virtual, "Item", [Param("this", item)], HType.I32, [], Block.Of(Ret(Add(Count(P("this")), Count(P("this")))))),
        new Function("IGet.Get", FunctionKind.Virtual, "IGet", [Param("this", getter)], HType.I32, [], Block.Of()) { IsAbstract = true }];
    Module Dispatching(Module m) => m with { Capabilities = m.Capabilities.Add(Capabilities.VirtualDispatch), Interfaces = [new InterfaceDef("IGet", ["IGet.Get"])] };
    void ExpectUseReport(string name, string report, Stmt use) => ExpectReport(name, report, [.. itemFunctions,
        MainOf([Var("p", item), Var("g", getter)],
            Set(L("p"), new New("Item", "Item.ctor", [])),
            Set(L("g"), new HConvert(L("p"), getter)),
            new Free(L("p")),
            use,
            Ret(I(1)))], itemClass, Dispatching);
    ExpectUseReport("traced-field-read", "Field access on an object freed already in Main", Fails(2, Ne(Count(L("p")), I(3))));
    ExpectUseReport("traced-field-write", "Field access on an object freed already in Main", Set(Count(L("p")), I(4)));
    ExpectUseReport("traced-call-freed", "Method call on an object freed already in Main", Fails(2, Ne(new Call("Item.Get", [L("p")]), I(3))));
    ExpectUseReport("traced-virtual-freed", "Method call on an object freed already in Main", Fails(2, Ne(new VirtualCall("Item.Twice", [L("p")]), I(6))));
    ExpectUseReport("traced-interface-freed", "Interface call on an object freed already in Main", Fails(2, Ne(new VirtualCall("IGet.Get", [L("g")]), I(3))));
    // A second Free inside a region, which before was left alone as a Free of an object finalized already.
    ExpectReport("traced-region-double-free", "Free of an object freed already in Main", [plainCtor,
        MainOf([Var("r", HType.I64), Var("p", plain)],
            Set(L("r"), new RegionCall(RegionOp.New, [])),
            Do(new RegionCall(RegionOp.Use, [L("r")])),
            Set(L("p"), new New("Plain", "Plain.ctor", [])),
            new Free(L("p")),
            new Free(L("p")),
            Ret(I(1)))], plainClass);
    // A second Free through a root's Free role (Module.RootMethods), a static function of the object that may be given null, as Native
    // Pascal's TObject.Free is: called twice, and HNIR's Free run twice, which calls the role. Each is reported where it meets the
    // object, in Main, before the role reads its descriptor; the role's own Free would name the role.
    var root = new ClassType("Root");
    ImmutableArray<ClassDef> rootClass = [new ClassDef("Root", null, [], [])];
    ImmutableArray<Function> rootFunctions = [
        new Function("Root.ctor", FunctionKind.Constructor, "Root", [Param("this", root)], HType.Void, [], Block.Of()),
        Static("Root.Free", [Param("Self", root)], HType.Void, [], new If(Ne(P("Self"), Null), Block.Of(new Free(P("Self")) { InstanceOnly = true }), null), new Return(null))];
    Module FreeRole(Module m) => m with { RootMethods = [new RootMethod("Root", RootRoles.Free, "Root.Free")] };
    ExpectReport("traced-role-called-twice", "Free of an object freed already in Main", [.. rootFunctions,
        MainOf([Var("t", root)],
            Set(L("t"), new New("Root", "Root.ctor", [])),
            Do(new Call("Root.Free", [L("t")])),
            Do(new Call("Root.Free", [Null])),
            Do(new Call("Root.Free", [L("t")])),
            Ret(I(1)))], rootClass, FreeRole);
    ExpectReport("traced-role-freed-twice", "Free of an object freed already in Main", [.. rootFunctions,
        MainOf([Var("t", root)],
            Set(L("t"), new New("Root", "Root.ctor", [])),
            new Free(L("t")),
            new Free(L("t")),
            Ret(I(1)))], rootClass, FreeRole);
}

// A catch of any object and a field's offset (the across draft's 8.8 and 8.10, items 9 and the catch of any object): two hierarchies under
// one root, as a join rebases Pascal's TObject onto System.Object. A catch of any object naming TObject takes an Error, which is not
// under TObject, calls the root's Caught role first, frees it through an object slot, and rethrows it to a catch of Error; a catch of
// TObject alone lets the Error pass. A field's offset in a class, its descriptor word counted, in its base, and in a struct.
{
    var (objectType, tobject, anyError, pascal) = (new ClassType("Object"), new ClassType("TObject"), new ClassType("Error"), new ClassType("Pascal"));
    var caughtCount = new GlobalRef("caught");
    Catch AnyOf(string local, params Stmt[] body) => new Catch("TObject", local, null, Block.Of(body)) { AnyObject = true };
    var anyModule = MakeModule("catch-any", [
        new Function("Error.ctor", FunctionKind.Constructor, "Error", [Param("this", anyError)], HType.Void, [], Block.Of()),
        Static("Object.Caught", [Param("taken", objectType)], HType.Void, [], Set(caughtCount, Add(caughtCount, I(1))), new Return(null)),
        Static("Throws", [], HType.Void, [], new Throw(new New("Error", "Error.ctor", []))),
        Static("Rethrows", [], HType.Void, [Var("e", tobject)], new Try(Block.Of(Do(new Call("Throws", []))), [AnyOf("e", new Rethrow())], null)),
        MainOf([Var("e", tobject), Var("o", HType.Object), Var("x", anyError)],
            new Try(Block.Of(Do(new Call("Throws", []))), [AnyOf("e", Set(L("o"), new HConvert(L("e"), HType.Object)), new Free(L("o")))], null),
            Fails(1, Ne(caughtCount, I(1))),
            new Try(Block.Of(Do(new Call("Rethrows", []))), [new Catch("Error", "x", null, Block.Of(new Free(L("x"))))], null),
            Fails(2, Ne(caughtCount, I(2))),
            new Try(Block.Of(new Try(Block.Of(Do(new Call("Throws", []))), [new Catch("TObject", "e", null, Block.Of(Ret(I(3))))], null)),
                [new Catch("Error", "x", null, Block.Of(new Free(L("x"))))], null),
            Fails(4, Ne(caughtCount, I(2))),
            Fails(5, Ne(new FieldOffset(pascal, "t"), I(8))),
            Fails(6, Ne(new FieldOffset(pascal, "b"), I(16))),
            Fails(7, Ne(new FieldOffset(new StructType("Pair"), "b"), I(8))),
            Ret(I(42)))],
        [new ClassDef("Object", null, [], []), new ClassDef("TObject", "Object", [new Field("t", HType.I32)], []), new ClassDef("Error", "Object", [], []),
            new ClassDef("Pascal", "TObject", [new Field("b", HType.I64)], [])]) with
    {
        Structs = [new StructDef("Pair", [new Field("a", HType.I8), new Field("b", HType.I64)])],
        Globals = [new Global("caught", HType.I32)],
        RootClass = "Object",
        RootMethods = [new RootMethod("Object", RootRoles.Caught, "Object.Caught")],
    };
    foreach (var (optimize, trace) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(anyModule, optimize, trace);
        Check(code == 42, $"catch-any {(optimize ? "-O2" : "-O0")}{(trace ? " --trace" : "")}: a catch of any object takes another hierarchy's exception, calls the root's"
            + $" Caught role, frees it and rethrows it, and fields' offsets: exit code {code?.ToString() ?? "(none)"}" + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

// StoreUncounted (Documents/architecture/uncounted-reference-store-v1-draft.md; TO-DO "Platform: A Reference Stored Uncounted,
// for Pascal's Open Array Constructors of Interfaces"): stores a value bitwise through a typed pointer T* without retaining Value
// or releasing *Pointer. Verifies LNIR lowering (0 retains/releases for self-counting interfaces, COM interfaces, fields, globals,
// elements, by-ref params, and AddressOf soundness on counted params) and native execution at -O0, -O2 and --trace (Pascal value
// open array constructor pattern with immediate destruction on A[0] := nil, exact AddRef/Release counts, COM interfaces, strings,
// and large structs > 256 bytes with counted fields, 0 leaks).
{
    var iThing = new InterfaceType("IThing");
    var iComThing = new InterfaceType("IComThing");
    var thingType = new ClassType("TThing");
    var boxType = new ClassType("TBox");
    var ptrI = new PointerType(iThing);
    var ptrCom = new PointerType(iComThing);
    var ptrStr = new PointerType(HType.String);
    var u64Arr = new ArrayType(HType.U64);
    var iArr = new ArrayType(iThing);
    var comArr = new ArrayType(iComThing);
    var bigStruct = new StructDef("TBig", [new Field("pad", new FixedBufferType(HType.I64, 34)), new Field("label", HType.String)]);
    var bigType = new StructType("TBig");
    var ptrBig = new PointerType(bigType);

    Expr Rc(Expr o) => new FieldRef(o, "TThing", "rc");
    Expr Id(Expr o) => new FieldRef(o, "TThing", "id");
    Expr BoxF(Expr b) => new FieldRef(b, "TBox", "f");
    var gTotalAdd = new GlobalRef("gTotalAdd");
    var gTotalRel = new GlobalRef("gTotalRel");
    var gDestroyed = new GlobalRef("gDestroyed");
    var gIntf = new GlobalRef("gIntf");
    var gArr = new GlobalRef("gArr");

    var thingDef = new ClassDef("TThing", null, [new Field("rc", HType.I32), new Field("id", HType.I32)], ["IThing", "IComThing"])
    {
        Implementations =
        [
            new Implementation("IThing.AddRef", "TThing.AddRef"),
            new Implementation("IThing.Release", "TThing.Release"),
            new Implementation("IThing.GetRc", "TThing.GetRc"),
            new Implementation("IComThing.GetRc", "TThing.ComGetRc"),
        ],
    };
    var boxDef = new ClassDef("TBox", null, [new Field("f", iThing)], []);
    var iThingDef = new InterfaceDef("IThing", ["IThing.AddRef", "IThing.Release", "IThing.GetRc"])
    {
        Counted = true,
        Retain = "IThing.AddRef",
        Release = "IThing.Release",
    };
    var iComDef = new InterfaceDef("IComThing", ["IComThing.GetRc"]) { ComId = "8A1E4D2C-5F3B-4B9E-A123-456789ABCDEF" };

    ImmutableArray<Function> baseFuncs =
    [
        new Function("IThing.AddRef", FunctionKind.Virtual, "IThing", [Param("this", iThing)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("IThing.Release", FunctionKind.Virtual, "IThing", [Param("this", iThing)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("IThing.GetRc", FunctionKind.Virtual, "IThing", [Param("this", iThing)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("IComThing.GetRc", FunctionKind.Virtual, "IComThing", [Param("this", iComThing)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("TThing.ctor", FunctionKind.Constructor, "TThing", [Param("this", thingType), Param("id", HType.I32)], HType.Void, [],
            Block.Of(Set(Rc(P("this")), I(0)), Set(Id(P("this")), P("id")))),
        new Function("TThing.AddRef", FunctionKind.Instance, "TThing", [Param("this", thingType)], HType.I32, [],
            Block.Of(
                Set(Rc(P("this")), Add(Rc(P("this")), I(1))),
                Set(gTotalAdd, Add(gTotalAdd, I(1))),
                Ret(Rc(P("this"))))),
        new Function("TThing.Release", FunctionKind.Instance, "TThing", [Param("this", thingType)], HType.I32, [Var("left", HType.I32)],
            Block.Of(
                Set(L("left"), new Binary(BinaryOp.Sub, Rc(P("this")), I(1))),
                Set(Rc(P("this")), L("left")),
                Set(gTotalRel, Add(gTotalRel, I(1))),
                new If(Eq(L("left"), I(0)), Block.Of(
                    Set(gDestroyed, new Binary(BinaryOp.Or, gDestroyed, new Binary(BinaryOp.Shl, I(1), Id(P("this"))))),
                    new Free(P("this"))), null),
                Ret(L("left")))),
        new Function("TThing.GetRc", FunctionKind.Instance, "TThing", [Param("this", thingType)], HType.I32, [], Block.Of(Ret(Rc(P("this"))))),
        new Function("TThing.ComGetRc", FunctionKind.Instance, "TThing", [Param("this", thingType)], HType.I32, [], Block.Of(Ret(Rc(P("this"))))),
        new Function("TBox.ctor", FunctionKind.Constructor, "TBox", [Param("this", boxType)], HType.Void, [], Block.Of()),
        Static("MakeThing", [Param("id", HType.I32)], iThing, [Var("r", iThing)],
            Set(L("r"), new HConvert(new New("TThing", "TThing.ctor", [P("id")]), iThing)),
            Ret(new Take(L("r")))),
        Static("MakeCom", [Param("id", HType.I32)], iComThing, [Var("r", iComThing)],
            Set(L("r"), new HConvert(new New("TThing", "TThing.ctor", [P("id")]), iComThing)),
            Ret(new Take(L("r")))),
    ];

    // 1. LNIR lowering checks: zero Retain/Release emitted by StoreUncounted for new objects, locals, globals, fields, array elements,
    //    by-ref parameters, COM interfaces, and inside Sequence; AddressOf of a counted parameter written by StoreUncounted retains on entry.
    var checkNew = Static("StoreNew", [Param("dst", ptrI)], HType.Void, [],
        new StoreUncounted(P("dst"), new HConvert(new New("TThing", "TThing.ctor", [I(1)]), iThing)), new Return(null));
    var checkCom = Static("StoreCom", [Param("dst", ptrCom)], HType.Void, [],
        new StoreUncounted(P("dst"), new HConvert(new New("TThing", "TThing.ctor", [I(1)]), iComThing)), new Return(null));
    var checkPlaces = Static("StorePlaces", [Param("dst", ptrI), Param("b", boxType), new Parameter("r", iThing) { ByRef = true }], HType.Void, [Var("loc", iThing)],
        new StoreUncounted(P("dst"), L("loc")),
        new StoreUncounted(P("dst"), gIntf),
        new StoreUncounted(P("dst"), BoxF(P("b"))),
        new StoreUncounted(P("dst"), new ArrayElement(gArr, I(0))),
        new StoreUncounted(P("dst"), P("r")),
        new StoreUncounted(P("dst"), Null),
        new Return(null));
    var checkSeq = Static("StoreInSeq", [Param("dst", ptrI)], ptrI, [],
        Ret(new Sequence([new StoreUncounted(P("dst"), new HConvert(new New("TThing", "TThing.ctor", [I(1)]), iThing))], P("dst"))));
    var checkAddrSound = Static("StoreThroughParamAddr", [Param("s", HType.String)], HType.Void, [],
        new StoreUncounted(new AddressOf(P("s")), Str("x")), new Return(null));

    var lnirProbe = new Module("StoreUncountedLnir", "hnir-test", Verifier.PlatformContract,
        [Capabilities.Exceptions, Capabilities.UncountedStore, Capabilities.Strings, Capabilities.Arrays, Capabilities.ComInterfaces, Capabilities.VirtualDispatch, Capabilities.OwnershipFree],
        [thingDef, boxDef], [bigStruct], [iThingDef, iComDef], [.. baseFuncs, checkNew, checkCom, checkPlaces, checkSeq, checkAddrSound])
    {
        Globals = [new Global("gTotalAdd", HType.I32), new Global("gTotalRel", HType.I32), new Global("gDestroyed", HType.I32),
            new Global("gIntf", iThing), new Global("gArr", iArr)],
    };
    Check(Verifier.Verify(lnirProbe).IsEmpty, "StoreUncounted LNIR probe verifies: " + string.Join("; ", Verifier.Verify(lnirProbe)));
    var lnirLowered = NativeCompiler.Lnir.LifetimeLowering.Lower(lnirProbe, closed: true);
    Check(Verifier.Verify(lnirLowered).IsEmpty, "lowered StoreUncounted module verifies: " + string.Join("; ", Verifier.Verify(lnirLowered)));
    static List<object> AllNodes(object root)
    {
        var list = new List<object>();
        var stack = new List<object> { root };
        var children = new List<object>();
        while (stack.Count > 0)
        {
            var n = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            list.Add(n);
            children.Clear();
            Nodes.AddChildren(n, children);
            stack.AddRange(children);
        }
        return list;
    }
    int RetainsIn(string fn) => AllNodes(lnirLowered.Functions.Single(f => f.Name == fn).Body).OfType<Retain>().Count();
    int ReleasesIn(string fn) => AllNodes(lnirLowered.Functions.Single(f => f.Name == fn).Body).OfType<Release>().Count();
    Check(RetainsIn("StoreNew") == 0 && ReleasesIn("StoreNew") == 0, $"lowered: StoreUncounted of new object -> IThing emits 0 retains and 0 releases (got {RetainsIn("StoreNew")}/{ReleasesIn("StoreNew")})");
    Check(RetainsIn("StoreCom") == 0 && ReleasesIn("StoreCom") == 0, $"lowered: StoreUncounted of new object -> IComThing emits 0 retains and 0 releases (got {RetainsIn("StoreCom")}/{ReleasesIn("StoreCom")})");
    // StorePlaces has one local `loc` released once in its final finally; 0 retains anywhere, and only that 1 release (never *dst or any source!).
    Check(RetainsIn("StorePlaces") == 0 && ReleasesIn("StorePlaces") == 1, $"lowered: StoreUncounted of local/global/field/element/byref/null emits 0 retains and 0 store releases (got {RetainsIn("StorePlaces")}/{ReleasesIn("StorePlaces")})");
    Check(RetainsIn("StoreInSeq") == 0 && ReleasesIn("StoreInSeq") == 0, $"lowered: StoreUncounted inside Sequence emits 0 retains and 0 releases (got {RetainsIn("StoreInSeq")}/{ReleasesIn("StoreInSeq")})");
    Check(RetainsIn("StoreThroughParamAddr") == 1, $"lowered: StoreUncounted through AddressOf(countedParam) retains the parameter on entry (got {RetainsIn("StoreThroughParamAddr")})");
    Check(AllNodes(lnirLowered).OfType<StoreUncounted>().Count() == 0, "lowered: no StoreUncounted survives LifetimeLowering");

    // 2. End-to-end native execution at -O0, -O2 and --trace:
    //    Simulates Pascal's TakeValue([TThing.Create(1), MakeThing(2), locI, gIntf, box.f, nil]) for both IThing and IComThing,
    //    plus string and large struct (> 256 bytes) uncounted stores.
    Expr ElemPtr(Expr first, int index) => new Binary(BinaryOp.Add, first, new Const((long)index, HType.I64));
    var takeValueI = Static("TakeValueI", [Param("elems", ptrI), Param("high", HType.I32)], HType.I32, [Var("copy", iArr), Var("i", HType.I32)],
        Set(L("copy"), new NewArray(iThing, Add(P("high"), I(1)))),
        Set(L("i"), I(0)),
        new While(new Binary(BinaryOp.Le, L("i"), P("high")), Block.Of(
            Set(new ArrayElement(L("copy"), L("i")), new Deref(new Binary(BinaryOp.Add, P("elems"), new HConvert(L("i"), HType.I64)))),
            Set(L("i"), Add(L("i"), I(1))))),
        // Element 0: TThing.Create(1) -> refcount must be 1; clearing copy[0] destroys it immediately!
        Fails(10, Ne(new VirtualCall("IThing.GetRc", [new ArrayElement(L("copy"), I(0))]), I(1))),
        Set(new ArrayElement(L("copy"), I(0)), new HConvert(Null, iThing)),
        Fails(11, Ne(gDestroyed, I(1 << 1))),
        // Element 1: MakeThing(2) held in caller's statement temp -> refcount 2; clearing copy[1] leaves rc 1 (not destroyed yet).
        Fails(12, Ne(new VirtualCall("IThing.GetRc", [new ArrayElement(L("copy"), I(1))]), I(2))),
        Set(new ArrayElement(L("copy"), I(1)), new HConvert(Null, iThing)),
        Fails(13, Ne(gDestroyed, I(1 << 1))),
        // Elements 2, 3, 4: local, global, field -> each refcount 2.
        Fails(14, Ne(new VirtualCall("IThing.GetRc", [new ArrayElement(L("copy"), I(2))]), I(2))),
        Fails(15, Ne(new VirtualCall("IThing.GetRc", [new ArrayElement(L("copy"), I(3))]), I(2))),
        Fails(16, Ne(new VirtualCall("IThing.GetRc", [new ArrayElement(L("copy"), I(4))]), I(2))),
        // Element 5: null (16-byte { null, null }).
        Fails(17, Ne(new ArrayElement(L("copy"), I(5)), new HConvert(Null, iThing))),
        Ret(I(0)));

    var takeValueCom = Static("TakeValueCom", [Param("elems", ptrCom), Param("high", HType.I32)], HType.I32, [Var("copy", comArr), Var("i", HType.I32)],
        // Before copying: element 0 (TThing.Create(6)) arrives with rc 0, elements 1 & 2 with rc 1!
        Fails(18, Ne(new VirtualCall("IComThing.GetRc", [new Deref(ElemPtr(P("elems"), 0))]), I(0))),
        Fails(19, Ne(new VirtualCall("IComThing.GetRc", [new Deref(ElemPtr(P("elems"), 1))]), I(1))),
        Set(L("copy"), new NewArray(iComThing, Add(P("high"), I(1)))),
        Set(L("i"), I(0)),
        new While(new Binary(BinaryOp.Le, L("i"), P("high")), Block.Of(
            Set(new ArrayElement(L("copy"), L("i")), new Deref(new Binary(BinaryOp.Add, P("elems"), new HConvert(L("i"), HType.I64)))),
            Set(L("i"), Add(L("i"), I(1))))),
        // Element 0: TThing.Create(6) as IComThing -> rc 1 after copy; clearing copy[0] destroys immediately!
        Fails(20, Ne(new VirtualCall("IComThing.GetRc", [new Deref(ElemPtr(P("elems"), 0))]), I(1))),
        Set(new ArrayElement(L("copy"), I(0)), new HConvert(Null, iComThing)),
        Fails(21, Eq(new Binary(BinaryOp.And, gDestroyed, I(1 << 6)), I(0))),
        // Element 1: MakeCom(7) in caller's statement temp -> rc 2; clearing copy[1] leaves rc 1 and alive.
        Fails(22, Ne(new VirtualCall("IComThing.GetRc", [new Deref(ElemPtr(P("elems"), 1))]), I(2))),
        Set(new ArrayElement(L("copy"), I(1)), new HConvert(Null, iComThing)),
        Fails(23, Ne(new Binary(BinaryOp.And, gDestroyed, I(1 << 7)), I(0))),
        Fails(26, Ne(new VirtualCall("IComThing.GetRc", [new Deref(ElemPtr(P("elems"), 1))]), I(1))),
        // Element 2: local COM ref (8) -> rc 2.
        Fails(24, Ne(new VirtualCall("IComThing.GetRc", [new Deref(ElemPtr(P("elems"), 2))]), I(2))),
        // Element 3: null COM ref.
        Fails(25, Ne(new ArrayElement(L("copy"), I(3)), new HConvert(Null, iComThing))),
        Ret(I(0)));

    var execMain = MainOf(
        [Var("buf", u64Arr), Var("firstI", ptrI), Var("firstCom", ptrCom), Var("stmtI", iThing), Var("locI", iThing), Var("box", boxType),
         Var("stmtCom", iComThing), Var("locCom", iComThing), Var("res", HType.I32),
         Var("sBuf", u64Arr), Var("ps", ptrStr), Var("s", HType.String), Var("sCopy", HType.String),
         Var("bBuf", u64Arr), Var("pb", ptrBig), Var("big", bigType), Var("bigCopy", bigType)],
        // Setup local, global, and field IThing (3 AddRefs: ids 3, 4, 5).
        Set(L("locI"), new Call("MakeThing", [I(3)])),
        Set(gIntf, new Call("MakeThing", [I(4)])),
        Set(L("box"), new New("TBox", "TBox.ctor", [])),
        Set(BoxF(L("box")), new Call("MakeThing", [I(5)])),
        Fails(1, Ne(gTotalAdd, I(3))),
        // Build raw u64[] buffer for 6 IThings (6 * 16 bytes = 12 u64s) and call TakeValueI.
        Set(L("buf"), new NewArray(HType.U64, I(12))),
        Set(L("firstI"), new HConvert(new AddressOf(new ArrayElement(L("buf"), I(0))), ptrI)),
        Set(L("stmtI"), new Call("MakeThing", [I(2)])), // +1 AddRef (total 4)
        new StoreUncounted(ElemPtr(L("firstI"), 0), new HConvert(new New("TThing", "TThing.ctor", [I(1)]), iThing)),
        new StoreUncounted(ElemPtr(L("firstI"), 1), L("stmtI")),
        new StoreUncounted(ElemPtr(L("firstI"), 2), L("locI")),
        new StoreUncounted(ElemPtr(L("firstI"), 3), gIntf),
        new StoreUncounted(ElemPtr(L("firstI"), 4), BoxF(L("box"))),
        new StoreUncounted(ElemPtr(L("firstI"), 5), Null),
        // Zero extra AddRefs or Releases from the 6 StoreUncounted statements!
        Fails(2, Ne(gTotalAdd, I(4))),
        Fails(3, Ne(gTotalRel, I(0))),
        Set(L("res"), new Call("TakeValueI", [L("firstI"), I(5)])),
        Fails(4, Ne(L("res"), I(0))),
        // After TakeValueI: copy did 5 AddRefs (ids 1..5) and 5 Releases; id 1 destroyed; stmtI (id 2) still alive at rc 1.
        Fails(5, Ne(gTotalAdd, I(9))),
        Fails(6, Ne(gTotalRel, I(5))),
        Fails(7, Ne(gDestroyed, I(1 << 1))),
        // End of statement: release stmtI (destroys id 2) and raw buffer (releases NO elements!).
        Set(L("stmtI"), new HConvert(Null, iThing)),
        Set(L("buf"), Null),
        Fails(8, Ne(gDestroyed, I((1 << 1) | (1 << 2)))),
        Fails(9, Ne(new VirtualCall("IThing.GetRc", [L("locI")]), I(1))),
        Fails(30, Ne(new VirtualCall("IThing.GetRc", [gIntf]), I(1))),
        Fails(31, Ne(new VirtualCall("IThing.GetRc", [BoxF(L("box"))]), I(1))),
        // Release locI, gIntf, box -> destroys 3, 4, 5.
        Set(L("locI"), new HConvert(Null, iThing)),
        Set(gIntf, new HConvert(Null, iThing)),
        new Free(L("box")),
        Fails(32, Ne(gDestroyed, I((1 << 1) | (1 << 2) | (1 << 3) | (1 << 4) | (1 << 5)))),
        Fails(33, Ne(gTotalAdd, gTotalRel)),

        // COM interface open array constructor: [TThing.Create(6), MakeCom(7), locCom(8), nil].
        Set(gTotalAdd, I(0)), Set(gTotalRel, I(0)), Set(gDestroyed, I(0)),
        Set(L("locCom"), new Call("MakeCom", [I(8)])),
        Set(L("buf"), new NewArray(HType.U64, I(4))),
        Set(L("firstCom"), new HConvert(new AddressOf(new ArrayElement(L("buf"), I(0))), ptrCom)),
        Set(L("stmtCom"), new Call("MakeCom", [I(7)])),
        new StoreUncounted(ElemPtr(L("firstCom"), 0), new HConvert(new New("TThing", "TThing.ctor", [I(6)]), iComThing)),
        new StoreUncounted(ElemPtr(L("firstCom"), 1), L("stmtCom")),
        new StoreUncounted(ElemPtr(L("firstCom"), 2), L("locCom")),
        new StoreUncounted(ElemPtr(L("firstCom"), 3), Null),
        Fails(34, Ne(gTotalAdd, I(2))),
        Fails(35, Ne(gTotalRel, I(0))),
        Set(L("res"), new Call("TakeValueCom", [L("firstCom"), I(3)])),
        Fails(36, Ne(L("res"), I(0))),
        Fails(37, Ne(gDestroyed, I(1 << 6))),
        Set(L("stmtCom"), new HConvert(Null, iComThing)),
        Set(L("buf"), Null),
        Fails(38, Ne(gDestroyed, I((1 << 6) | (1 << 7)))),
        Set(L("locCom"), new HConvert(Null, iComThing)),
        Fails(39, Ne(gDestroyed, I((1 << 6) | (1 << 7) | (1 << 8)))),
        Fails(40, Ne(gTotalAdd, gTotalRel)),

        // String and large struct (> 256 bytes, holding a counted string field) stored uncounted and read back.
        Set(L("s"), Add(Str("un"), Str("counted"))),
        Set(L("sBuf"), new NewArray(HType.U64, I(1))),
        Set(L("ps"), new HConvert(new AddressOf(new ArrayElement(L("sBuf"), I(0))), ptrStr)),
        new StoreUncounted(L("ps"), L("s")),
        Set(L("sCopy"), new Deref(L("ps"))),
        Fails(41, Ne(L("sCopy"), Str("uncounted"))),
        Set(L("sBuf"), Null), Set(L("s"), Null), Set(L("sCopy"), Null),

        Set(new FieldRef(L("big"), "TBig", "label"), Add(Str("big"), Str("-struct"))),
        Set(L("bBuf"), new NewArray(HType.U64, new Binary(BinaryOp.Div, Add(new SizeOf(bigType), I(7)), I(8)))),
        Set(L("pb"), new HConvert(new AddressOf(new ArrayElement(L("bBuf"), I(0))), ptrBig)),
        new StoreUncounted(L("pb"), L("big")),
        Set(L("bigCopy"), new Deref(L("pb"))),
        Fails(43, Ne(new FieldRef(L("bigCopy"), "TBig", "label"), Str("big-struct"))),
        Set(L("bBuf"), Null), Set(L("big"), new Default(bigType)), Set(L("bigCopy"), new Default(bigType)),

        Fails(44, Ne(Live, I(0))),
        Ret(I(42)));

    var execModule = new Module("StoreUncountedExec", "hnir-test", Verifier.PlatformContract,
        [Capabilities.Exceptions, Capabilities.UncountedStore, Capabilities.Strings, Capabilities.Arrays, Capabilities.ComInterfaces, Capabilities.VirtualDispatch, Capabilities.OwnershipFree],
        [thingDef, boxDef], [bigStruct], [iThingDef, iComDef], [.. baseFuncs, takeValueI, takeValueCom, execMain])
    {
        EntryPoint = "Main",
        Globals = [new Global("gTotalAdd", HType.I32), new Global("gTotalRel", HType.I32), new Global("gDestroyed", HType.I32),
            new Global("gIntf", iThing), new Global("gArr", iArr)],
    };
    foreach (var (optimize, trace) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(execModule, optimize, trace);
        Check(code == 42, $"store-uncounted {(optimize ? "-O2" : "-O0")}{(trace ? " --trace" : "")}: self-counting interfaces, COM interfaces, strings, and large structs stored uncounted with exact counts and 0 leaks: exit code {code?.ToString() ?? "(none)"}"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

// StructDef.Alignment (TO-DO-PAS "Platform: Structs Aligned Beyond Their Fields"; format 43):
// structs with Alignment 2, 4, 8, 16 (small without trailing padding, large > 256 bytes, nested inside structs and classes)
// are placed at multiples of their alignment on the stack, in globals, in classes, in dynamic arrays (and after resize) and in boxes.
{
    var a16 = new StructType("A16");
    var a8 = new StructType("A8");
    var a4 = new StructType("A4");
    var aBig = new StructType("ABig16");
    var outer = new StructType("OuterA16");
    var alignHolder = new ClassType("AlignHolder");

    var sA16 = new StructDef("A16", [new Field("x", HType.U8)]) { Alignment = 16 };
    var sA8 = new StructDef("A8", [new Field("x", HType.U8)]) { Alignment = 8 };
    var sA4 = new StructDef("A4", [new Field("x", HType.U8)]) { Alignment = 4 };
    var sBig = new StructDef("ABig16", [new Field("buf", new FixedBufferType(HType.U8, 300))]) { Alignment = 16 };
    var sOuter = new StructDef("OuterA16", [new Field("b", HType.U8), new Field("inner", a16)]);
    var cHolder = new ClassDef("AlignHolder", null, [new Field("b1", HType.U8), new Field("f16", a16), new Field("b2", HType.U8), new Field("fBig", aBig), new Field("b3", HType.U8), new Field("f8", a8)], []);
    var holderCtor = new Function("AlignHolder.ctor", FunctionKind.Constructor, "AlignHolder", [Param("this", alignHolder)], HType.Void, [], Block.Of());
    Expr AddrMod(Expr place, ulong n) => new Binary(BinaryOp.Rem, new HConvert(new AddressOf(place), HType.U64), new Const(n, HType.U64));

    var alignRecFn = Static("CheckStack", [Param("depth", HType.I32)], HType.I32,
        [Var("b1", HType.U8), Var("r16", a16), Var("b2", HType.U8), Var("rBig", aBig), Var("b3", HType.U8), Var("r8", a8), Var("b4", HType.U8), Var("r4", a4), Var("out16", outer)],
        Set(L("b1"), new Const((byte)1, HType.U8)),
        Set(L("b2"), new Const((byte)2, HType.U8)),
        Set(L("b3"), new Const((byte)3, HType.U8)),
        Set(L("b4"), new Const((byte)4, HType.U8)),
        Fails(1, Ne(AddrMod(L("r16"), 16), new Const(0UL, HType.U64))),
        Fails(2, Ne(AddrMod(L("rBig"), 16), new Const(0UL, HType.U64))),
        Fails(3, Ne(AddrMod(L("r8"), 8), new Const(0UL, HType.U64))),
        Fails(4, Ne(AddrMod(L("r4"), 4), new Const(0UL, HType.U64))),
        Fails(5, Ne(AddrMod(L("out16"), 16), new Const(0UL, HType.U64))),
        Fails(6, Ne(AddrMod(new FieldRef(L("out16"), "OuterA16", "inner"), 16), new Const(0UL, HType.U64))),
        new If(new Binary(BinaryOp.Gt, P("depth"), I(0)), Block.Of(Ret(new Call("CheckStack", [new Binary(BinaryOp.Sub, P("depth"), I(1))]))), null),
        Ret(I(0)));

    var alignMain = MainOf(
        [Var("h", alignHolder), Var("arr", new ArrayType(a16)), Var("arrBig", new ArrayType(aBig)), Var("boxed", HType.Object), Var("unboxed", a16)],
        // Sizes and offsets
        Fails(10, Ne(new SizeOf(a16), I(16))),
        Fails(11, Ne(new SizeOf(a8), I(8))),
        Fails(12, Ne(new SizeOf(a4), I(4))),
        Fails(13, Ne(new SizeOf(aBig), I(304))),
        Fails(14, Ne(new SizeOf(outer), I(32))),
        Fails(15, Ne(new FieldOffset(outer, "inner"), I(16))),
        Fails(16, Ne(new FieldOffset(alignHolder, "f16"), I(16))),
        Fails(17, Ne(new FieldOffset(alignHolder, "fBig"), I(48))),
        // Stack (recursive)
        Fails(18, Ne(new Call("CheckStack", [I(3)]), I(0))),
        // Globals
        Fails(20, Ne(AddrMod(new GlobalRef("g16"), 16), new Const(0UL, HType.U64))),
        Fails(21, Ne(AddrMod(new GlobalRef("gBig"), 16), new Const(0UL, HType.U64))),
        Fails(22, Ne(AddrMod(new GlobalRef("g8"), 8), new Const(0UL, HType.U64))),
        Fails(23, Ne(AddrMod(new GlobalRef("g4"), 4), new Const(0UL, HType.U64))),
        Fails(24, Ne(AddrMod(new GlobalRef("gOuter"), 16), new Const(0UL, HType.U64))),
        // Class fields
        Set(L("h"), new New("AlignHolder", "AlignHolder.ctor", [])),
        Fails(30, Ne(AddrMod(new FieldRef(L("h"), "AlignHolder", "f16"), 16), new Const(0UL, HType.U64))),
        Fails(31, Ne(AddrMod(new FieldRef(L("h"), "AlignHolder", "fBig"), 16), new Const(0UL, HType.U64))),
        Fails(32, Ne(AddrMod(new FieldRef(L("h"), "AlignHolder", "f8"), 8), new Const(0UL, HType.U64))),
        new Free(L("h")),
        // Dynamic arrays (initial + resize)
        Set(L("arr"), new NewArray(a16, I(3))),
        Fails(40, Ne(AddrMod(new ArrayElement(L("arr"), I(0)), 16), new Const(0UL, HType.U64))),
        Fails(41, Ne(AddrMod(new ArrayElement(L("arr"), I(1)), 16), new Const(0UL, HType.U64))),
        Fails(42, Ne(AddrMod(new ArrayElement(L("arr"), I(2)), 16), new Const(0UL, HType.U64))),
        Do(new ResizeArray(L("arr"), I(5))),
        Fails(43, Ne(AddrMod(new ArrayElement(L("arr"), I(4)), 16), new Const(0UL, HType.U64))),
        Set(L("arrBig"), new NewArray(aBig, I(2))),
        Fails(44, Ne(AddrMod(new ArrayElement(L("arrBig"), I(0)), 16), new Const(0UL, HType.U64))),
        Fails(45, Ne(AddrMod(new ArrayElement(L("arrBig"), I(1)), 16), new Const(0UL, HType.U64))),
        // Box + Unbox
        Set(new FieldRef(L("unboxed"), "A16", "x"), new Const((byte)77, HType.U8)),
        Set(L("boxed"), new Box(L("unboxed"))),
        Set(L("unboxed"), new Unbox(L("boxed"), a16)),
        Fails(46, Ne(new FieldRef(L("unboxed"), "A16", "x"), new Const((byte)77, HType.U8))),
        Set(L("arr"), Null), Set(L("arrBig"), Null), Set(L("boxed"), Null),
        Fails(47, Ne(Live, I(0))),
        Ret(I(42)));

    var alignExec = new Module("StructAlignmentExec", "hnir-test", Verifier.PlatformContract,
        [Capabilities.Arrays, Capabilities.Exceptions, Capabilities.OwnershipFree],
        [cHolder], [sA16, sA8, sA4, sBig, sOuter], [], [holderCtor, alignRecFn, alignMain])
    {
        EntryPoint = "Main",
        Globals = [new Global("gb1", HType.U8), new Global("g16", a16), new Global("gb2", HType.U8), new Global("gBig", aBig),
            new Global("gb3", HType.U8), new Global("g8", a8), new Global("gb4", HType.U8), new Global("g4", a4),
            new Global("gb5", HType.U8), new Global("gOuter", outer)],
    };
    foreach (var (optimize, trace) in new[] { (false, false), (true, false), (false, true) })
    {
        var (code, messages) = Run(alignExec, optimize, trace);
        Check(code == 42, $"struct-alignment {(optimize ? "-O2" : "-O0")}{(trace ? " --trace" : "")}: aligned structs on stack, globals, classes, dynamic arrays and boxes: exit code {code?.ToString() ?? "(none)"}"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

// macOS Part 3: POSIX runtime kernel cross-compilation and Mach-O linking check (regions, heap registry,
// thread-local scanning, ArrayResize zero-tail, first-use init, system values, and --trace) for arm64 and x86_64.
{
    var macDir = Directory.CreateDirectory(Path.Combine(work, "macos-part3")).FullName;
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
            symbols: [ _write, _abort, _exit, __exit, _malloc, _calloc, _free, _realloc, _getenv, _mmap, _mprotect, _munmap, _nanosleep, _clock_gettime, _sysconf, _pthread_self, _pthread_threadid_np, _pthread_get_stackaddr_np, _pthread_get_stacksize_np, _pthread_key_create, _pthread_setspecific, _os_unfair_lock_lock, _os_unfair_lock_unlock, _mach_task_self_, _task_info, __NSGetExecutablePath, _sigaction, _sigaltstack, _backtrace, _dladdr, _raise, _bzero, ___bzero, _memcpy, _memmove, _memset, _memset_pattern16, __tlv_bootstrap, _dyld_stub_binder, ___chkstk_darwin ]
        ...
        """);

    var itemType = new ClassType("Item");
    var arrType = new ArrayType(HType.I32);
    var posixKernel = new Module("posix-kernel", "hnir-test", Verifier.PlatformContract,
        [Capabilities.Strings, Capabilities.Arrays, Capabilities.OwnershipFree],
        [new ClassDef("Item", null, [new Field("Value", HType.I32), new Field("Name", HType.String)], [])],
        [], [],
        [
            new Function("Item.ctor", FunctionKind.Constructor, "Item", [Param("this", itemType)], HType.Void, [], Block.Of(new Return(null))),
            Static("InitFlag", [], HType.Void, [], Set(new GlobalRef("flag"), I(1))),
            MainOf([
                Var("r", HType.I64),
                Var("prev", HType.I64),
                Var("a", itemType),
                Var("b", itemType),
                Var("arr", arrType),
                Var("path", HType.String),
                Var("ticks", HType.I64),
                Var("cpus", HType.I32),
                Var("img", HType.I64),
                Var("mem", HType.I64),
                Var("stk", HType.I64)],
                new EnsureInitialized("InitFlag"),
                Set(L("a"), new New("Item", "Item.ctor", [])),
                Set(new FieldRef(L("a"), "Item", "Value"), I(10)),
                Set(new FieldRef(L("a"), "Item", "Name"), new Binary(BinaryOp.Add, Str("hi"), Str("!"))),
                Set(L("r"), new RegionCall(RegionOp.New, [])),
                Set(L("prev"), new RegionCall(RegionOp.Current, [])),
                Do(new RegionCall(RegionOp.Use, [L("r")])),
                Do(new RegionCall(RegionOp.Hold, [L("r")])),
                Set(L("b"), new New("Item", "Item.ctor", [])),
                Set(new FieldRef(L("b"), "Item", "Value"), I(32)),
                Set(new GlobalRef("tlsItem"), L("b")),
                Set(new GlobalRef("staticItem"), L("b")),
                Set(L("arr"), new NewArray(HType.I32, I(2))),
                Do(new ResizeArray(L("arr"), I(8))),
                Set(L("ticks"), new SystemValue(SystemValueKind.TickCount)),
                Set(L("cpus"), new SystemValue(SystemValueKind.ProcessorCount)),
                Set(L("path"), new SystemValue(SystemValueKind.ModulePath)),
                Set(L("img"), new SystemValue(SystemValueKind.ImageBase)),
                Set(L("mem"), new SystemValue(SystemValueKind.Committed)),
                Set(L("stk"), new SystemValue(SystemValueKind.StackAvailable)),
                Do(new RegionCall(RegionOp.Release, [L("r")])),
                Do(new RegionCall(RegionOp.Use, [L("prev")])),
                Do(new RegionCall(RegionOp.Free, [L("r")])),
                new Free(L("a")),
                new Release(L("arr")),
                new Release(L("path")),
                Ret(I(42)))
        ])
    {
        EntryPoint = "Main",
        LifetimesExplicit = true,
        Initializers = ["InitFlag"],
        InitializeOnFirstUse = true,
        Globals =
        [
            new Global("flag", HType.I32),
            new Global("staticItem", itemType),
            new Global("tlsItem", itemType) { ThreadLocal = true },
        ],
    };

    var objdump = Path.Combine(Toolchain.LlvmBin, "llvm-objdump.exe");
    foreach (var target in new[] { TargetDescription.MacOsArm64, TargetDescription.MacOsX64 })
    {
        foreach (var (optimize, trace) in new[] { (true, false), (false, true) })
        {
            var bin = Path.Combine(macDir, $"posix-kernel-{target.Platform}-{(optimize ? "O2" : "O0")}{(trace ? "-trace" : "")}");
            var built = Driver.BuildExecutable(new PassThrough(posixKernel), new SourceModule("posix-kernel", [new SourceDocument("posix-kernel.hnir", "")]), bin,
                new DriverOptions { TargetDescription = target, MacOsSdk = sdkDir, Optimize = optimize, Trace = trace, InitializeOnFirstUse = true });
            Check(built.Succeeded && File.Exists(bin),
                $"macos-part3 {target.Platform} {(optimize ? "-O2" : "-O0")}{(trace ? " --trace" : "")}: POSIX kernel + regions + TLS + system values + fault handler compile and link: "
                + string.Join(" | ", built.Messages));
            if (!built.Succeeded || !File.Exists(bin)) continue;
            var psi = new ProcessStartInfo(objdump) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var arg in new[] { "--macho", "--private-headers", "--syms", "--indirect-symbols", bin }) psi.ArgumentList.Add(arg);
            using var p = Process.Start(psi)!;
            var dump = p.StandardOutput.ReadToEnd();
            p.WaitForExit(10_000);
            Check(p.ExitCode == 0
                && dump.Contains("__ncdesc", StringComparison.Ordinal)
                && dump.Contains("__ncmap", StringComparison.Ordinal)
                && dump.Contains("_mmap", StringComparison.Ordinal)
                && dump.Contains("_mprotect", StringComparison.Ordinal)
                && dump.Contains("_munmap", StringComparison.Ordinal)
                && dump.Contains("_os_unfair_lock_lock", StringComparison.Ordinal)
                && dump.Contains("_sigaction", StringComparison.Ordinal)
                && dump.Contains("_backtrace", StringComparison.Ordinal)
                && dump.Contains("_dladdr", StringComparison.Ordinal)
                && dump.Contains("_clock_gettime", StringComparison.Ordinal)
                && dump.Contains("_task_info", StringComparison.Ordinal)
                && dump.Contains("__NSGetExecutablePath", StringComparison.Ordinal)
                && !dump.Contains("HeapAlloc", StringComparison.Ordinal)
                && !dump.Contains("VirtualAlloc", StringComparison.Ordinal)
                && !dump.Contains("ExitProcess", StringComparison.Ordinal)
                && !dump.Contains("AcquireSRWLock", StringComparison.Ordinal)
                && !dump.Contains("WideCharToMultiByte", StringComparison.Ordinal),
                $"macos-part3 {target.Platform} {(optimize ? "-O2" : "-O0")}{(trace ? " --trace" : "")}: Mach-O carries __ncdesc/__ncmap and POSIX/Darwin symbols with zero Win32 imports");
        }
    }
}

// Win32 (i686-pc-windows-msvc) 32-bit LLVM IR lowering verification: nint/nuint, pointers, strings, arrays,
// classes, counted classes, interfaces, delegates, atomics, vectors, and CodeView debug metadata.
{
    var nintType = HType.Primitive(PrimitiveKind.NInt);
    var nuintType = HType.Primitive(PrimitiveKind.NUInt);
    var win32Root = new ClassDef("Win32Root", null, [], []) { RuntimeName = "Win32Root" };
    var win32Base = new ClassDef("Win32Base", "Win32Root", [new Field("x", HType.I32)], []) { RuntimeName = "Win32Base" };
    var win32Counted = new ClassDef("Win32Counted", "Win32Root", [new Field("p", nintType)], []) { Counted = true, RuntimeName = "Win32Counted" };
    var win32Iface = new InterfaceDef("IWin32", ["IWin32.Get"]) { Counted = true, RuntimeName = "IWin32" };
    var win32Impl = new ClassDef("Win32Impl", "Win32Base", [new Field("s", HType.String)], ["IWin32"])
    {
        RuntimeName = "Win32Impl",
        Implementations = [new Implementation("IWin32.Get", "Win32Impl.Get")],
    };
    var delType = new DelegateType([nintType], nintType);
    var ptrI32 = new PointerType(HType.I32);
    var vecNInt = new VectorType(nintType, 128);
    var nintParam = Param("a", nintType);
    var win32Module = new Module("win32-layout", "hnir-test", Verifier.PlatformContract,
        [Capabilities.Strings, Capabilities.Arrays, Capabilities.Exceptions, Capabilities.OwnershipFree, Capabilities.Delegates, Capabilities.VirtualDispatch],
        [win32Root, win32Base, win32Counted, win32Impl], [], [win32Iface],
        [
            new Function("Win32Base.ctor", FunctionKind.Constructor, "Win32Base", [Param("this", new ClassType("Win32Base"))], HType.Void, [], Block.Of()),
            new Function("Win32Counted.ctor", FunctionKind.Constructor, "Win32Counted", [Param("this", new ClassType("Win32Counted"))], HType.Void, [], Block.Of()),
            new Function("Win32Impl.ctor", FunctionKind.Constructor, "Win32Impl", [Param("this", new ClassType("Win32Impl"))], HType.Void, [], Block.Of()),
            new Function("Win32Impl.Get", FunctionKind.Virtual, "Win32Impl", [Param("this", new ClassType("Win32Impl"))], HType.I32, [],
                Block.Of(Ret(new FieldRef(P("this"), "Win32Base", "x")))),
            new Function("IWin32.Get", FunctionKind.Virtual, "IWin32", [Param("this", new InterfaceType("IWin32"))], HType.I32, [], Block.Of()) { IsAbstract = true },
            Static("Win32Fn", [nintParam], nintType, [],
                Ret(new Binary(BinaryOp.Div, new Binary(BinaryOp.Add, P("a"), new Const(1L, nintType)), new Const(2L, nintType)))),
            MainOf(
                [
                    Var("s", HType.String),
                    Var("arr", new ArrayType(HType.I32)),
                    Var("c", new ClassType("Win32Counted")),
                    Var("o", new ClassType("Win32Impl")),
                    Var("itf", new InterfaceType("IWin32")),
                    Var("d1", delType),
                    Var("d2", delType),
                    Var("n", nintType),
                    Var("u", nuintType),
                    Var("p1", ptrI32),
                    Var("p2", ptrI32),
                    Var("v", vecNInt),
                    Var("i32v", HType.I32),
                    Var("i64v", HType.I64),
                ],
                Set(L("s"), Add(Str("win32"), Str("ok"))),
                Set(L("i32v"), new StringLength(L("s"))),
                Set(L("arr"), new NewArray(HType.I32, I(4))),
                Set(L("i32v"), new ArrayLength(L("arr"))),
                Set(L("c"), new New("Win32Counted", "Win32Counted.ctor", [])),
                Set(L("o"), new New("Win32Impl", "Win32Impl.ctor", [])),
                Set(L("itf"), new HConvert(L("o"), new InterfaceType("IWin32"))),
                Set(L("i32v"), new VirtualCall("IWin32.Get", [L("itf")])),
                Set(L("d1"), new MakeDelegate("Win32Fn", null, delType)),
                Set(L("d2"), new CombineDelegates(L("d1"), L("d1"))),
                Set(L("n"), new Invoke(L("d2"), [new Const(7L, nintType)])),
                Set(L("u"), new HConvert(L("n"), nuintType)),
                Set(L("p1"), new HConvert(L("u"), ptrI32)),
                Set(L("p2"), Add(L("p1"), L("n"))),
                Set(L("i64v"), new Binary(BinaryOp.Sub, L("p2"), L("p1"))),
                Set(L("v"), new MakeVector(vecNInt, [L("n")])),
                Set(L("n"), new VectorElement(L("v"), I(3))),
                Set(L("n"), new Atomic(AtomicOp.Exchange, L("n"), new Const(9L, nintType), null)),
                Set(L("i64v"), new Atomic(AtomicOp.Read, L("i64v"), null, null)),
                new Release(L("s")), new Release(L("arr")), new Release(L("c")), new Release(L("d1")), new Release(L("d2")),
                new Free(L("o")),
                Ret(new SizeOf(nintType)))
        ])
    { EntryPoint = "Main", LifetimesExplicit = true };

    foreach (var optimize in new[] { false, true })
    {
        var (ir, errors) = Backend.EmitIr(win32Module, new BackendOptions
        {
            TargetTriple = TargetDescription.WindowsX86.Triple,
            Optimize = optimize,
            Debug = !optimize,
        });
        Check(errors.IsEmpty && ir is not null,
            $"win32-layout {(optimize ? "-O2" : "-O0+debug")}: LLVM IR emission failed: {string.Join(" | ", errors.Select(e => $"{e.Code}: {e.Message}"))}");
        if (!optimize && ir is not null)
        {
            Check(ir.Contains("target triple = \"i686-pc-windows-msvc\"", StringComparison.Ordinal), "win32-layout: target triple i686-pc-windows-msvc");
            Check(ir.Contains("%class.Win32Counted = type { ptr, i32, i32 }", StringComparison.Ordinal), "win32-layout: counted class uses 32-bit count header { ptr, i32, i32 }");
            Check(ir.Contains("define internal i32 @Win32Fn(i32", StringComparison.Ordinal), "win32-layout: nint lowers to i32");
            Check(ir.Contains("<4 x i32>", StringComparison.Ordinal), "win32-layout: Vector128<nint> has 4 x i32 lanes");
        }
    }

    // Target Win32 Part 3: PE32 linking (lld-link /machine:x86, llvm-dlltool -m i386 -k), stdcall/cdecl imports,
    // ntdll 64-bit div/rem helpers, fmod/_fltused, strings, arrays, classes, interfaces, delegates, and native WOW64 execution.
    var sdiv = Static("Win32SDiv", [Param("x", HType.I64), Param("y", HType.I64)], HType.I64, [],
        Ret(new Binary(BinaryOp.Div, P("x"), P("y")))) with { NoInline = true };
    var srem = Static("Win32SRem", [Param("x", HType.I64), Param("y", HType.I64)], HType.I64, [],
        Ret(new Binary(BinaryOp.Rem, P("x"), P("y")))) with { NoInline = true };
    var udiv = Static("Win32UDiv", [Param("x", HType.U64), Param("y", HType.U64)], HType.U64, [],
        Ret(new Binary(BinaryOp.Div, P("x"), P("y")))) with { NoInline = true };
    var urem = Static("Win32URem", [Param("x", HType.U64), Param("y", HType.U64)], HType.U64, [],
        Ret(new Binary(BinaryOp.Rem, P("x"), P("y")))) with { NoInline = true };
    var fmodFn = Static("Win32FMod", [Param("x", HType.F64), Param("y", HType.F64)], HType.F64, [],
        Ret(new Binary(BinaryOp.Rem, P("x"), P("y")))) with { NoInline = true };
    var impTid = new Function("Imp.GetCurrentThreadId", FunctionKind.Static, null, [], HType.U32, [], Block.Of())
        { ImportLibrary = "kernel32.dll", ImportName = "GetCurrentThreadId", CallingConvention = CallConvention.StdCall };
    var impHeap = new Function("Imp.GetProcessHeap", FunctionKind.Static, null, [], new PointerType(HType.Void), [], Block.Of())
        { ImportLibrary = "kernel32.dll", ImportName = "GetProcessHeap", CallingConvention = CallConvention.StdCall };
    var impAlloc = new Function("Imp.HeapAlloc", FunctionKind.Static, null,
        [Param("h", new PointerType(HType.Void)), Param("f", HType.U32), Param("n", nuintType)], new PointerType(HType.Void), [], Block.Of())
        { ImportLibrary = "kernel32.dll", ImportName = "HeapAlloc", CallingConvention = CallConvention.StdCall };
    var impFree = new Function("Imp.HeapFree", FunctionKind.Static, null,
        [Param("h", new PointerType(HType.Void)), Param("f", HType.U32), Param("p", new PointerType(HType.Void))], HType.I32, [], Block.Of())
        { ImportLibrary = "kernel32.dll", ImportName = "HeapFree", CallingConvention = CallConvention.StdCall };
    var impStrlen = new Function("Imp.strlen", FunctionKind.Static, null,
        [Param("s", new PointerType(HType.U8))], nuintType, [], Block.Of())
        { ImportLibrary = "ntdll.dll", ImportName = "strlen", CallingConvention = CallConvention.Cdecl };
    var impStdHandle = new Function("Imp.GetStdHandle", FunctionKind.Static, null,
        [Param("id", HType.I32)], new PointerType(HType.Void), [], Block.Of())
        { ImportLibrary = "kernel32.dll", ImportName = "GetStdHandle", CallingConvention = CallConvention.StdCall };
    var impWriteFile = new Function("Imp.WriteFile", FunctionKind.Static, null,
        [Param("h", new PointerType(HType.Void)), Param("b", new PointerType(HType.U8)), Param("n", HType.U32),
         Param("w", new PointerType(HType.U32)), Param("o", new PointerType(HType.Void))], HType.I32, [], Block.Of())
        { ImportLibrary = "kernel32.dll", ImportName = "WriteFile", CallingConvention = CallConvention.StdCall };

    var win32Exec = new Module("win32-exec", "hnir-test", Verifier.PlatformContract,
        [Capabilities.Strings, Capabilities.Arrays, Capabilities.OwnershipFree, Capabilities.Delegates, Capabilities.VirtualDispatch],
        [win32Root, win32Base, win32Counted, win32Impl], [], [win32Iface],
        [
            new Function("Win32Base.ctor", FunctionKind.Constructor, "Win32Base", [Param("this", new ClassType("Win32Base"))], HType.Void, [],
                Block.Of(Set(new FieldRef(P("this"), "Win32Base", "x"), I(35)))),
            new Function("Win32Counted.ctor", FunctionKind.Constructor, "Win32Counted", [Param("this", new ClassType("Win32Counted"))], HType.Void, [], Block.Of()),
            new Function("Win32Impl.ctor", FunctionKind.Constructor, "Win32Impl", [Param("this", new ClassType("Win32Impl"))], HType.Void, [],
                Block.Of(Do(new Call("Win32Base.ctor", [P("this")])))),
            new Function("Win32Impl.Get", FunctionKind.Virtual, "Win32Impl", [Param("this", new ClassType("Win32Impl"))], HType.I32, [],
                Block.Of(Ret(new FieldRef(P("this"), "Win32Base", "x")))),
            new Function("IWin32.Get", FunctionKind.Virtual, "IWin32", [Param("this", new InterfaceType("IWin32"))], HType.I32, [], Block.Of()) { IsAbstract = true },
            Static("Win32Fn", [nintParam], nintType, [],
                Ret(new Binary(BinaryOp.Add, P("a"), new Const(5L, nintType)))),
            sdiv, srem, udiv, urem, fmodFn,
            impTid, impHeap, impAlloc, impFree, impStrlen, impStdHandle, impWriteFile,
            MainOf(
                [
                    Var("s", HType.String),
                    Var("da", new ArrayType(HType.F64)),
                    Var("c", new ClassType("Win32Counted")),
                    Var("o", new ClassType("Win32Impl")),
                    Var("itf", new InterfaceType("IWin32")),
                    Var("d1", delType),
                    Var("heap", new PointerType(HType.Void)),
                    Var("mem", new PointerType(HType.Void)),
                    Var("bp", new PointerType(HType.U8)),
                    Var("written", HType.U32),
                    Var("v", vecNInt),
                ],
                Fails(1, Ne(new SizeOf(nintType), I(4))),
                Fails(2, Ne(new SizeOf(nuintType), I(4))),
                Fails(3, Ne(new Call("Win32SDiv", [new Const(-123456789012345L, HType.I64), new Const(9876543L, HType.I64)]), new Const(-12500000L, HType.I64))),
                Fails(4, Ne(new Call("Win32SRem", [new Const(-123456789012345L, HType.I64), new Const(9876543L, HType.I64)]), new Const(-1512345L, HType.I64))),
                Fails(5, Ne(new Call("Win32UDiv", [new Const(123456789012345UL, HType.U64), new Const(9876543UL, HType.U64)]), new Const(12500000UL, HType.U64))),
                Fails(6, Ne(new Call("Win32URem", [new Const(123456789012345UL, HType.U64), new Const(9876543UL, HType.U64)]), new Const(1512345UL, HType.U64))),
                Fails(7, Ne(new Call("Win32FMod", [new Const(10.5, HType.F64), new Const(3.0, HType.F64)]), new Const(1.5, HType.F64))),
                Fails(8, Eq(new Call("Imp.GetCurrentThreadId", []), new Const(0u, HType.U32))),
                Set(L("heap"), new Call("Imp.GetProcessHeap", [])),
                Set(L("mem"), new Call("Imp.HeapAlloc", [L("heap"), new Const(8u, HType.U32), new Const(16UL, nuintType)])),
                Fails(9, Eq(L("mem"), new HConvert(new Const(0L, nintType), new PointerType(HType.Void)))),
                Set(L("bp"), new HConvert(L("mem"), new PointerType(HType.U8))),
                Set(new Deref(Add(L("bp"), I(0))), new Const((byte)'W', HType.U8)),
                Set(new Deref(Add(L("bp"), I(1))), new Const((byte)'I', HType.U8)),
                Set(new Deref(Add(L("bp"), I(2))), new Const((byte)'N', HType.U8)),
                Set(new Deref(Add(L("bp"), I(3))), new Const((byte)'3', HType.U8)),
                Set(new Deref(Add(L("bp"), I(4))), new Const((byte)'2', HType.U8)),
                Set(new Deref(Add(L("bp"), I(5))), new Const((byte)0, HType.U8)),
                Fails(10, Ne(new Call("Imp.strlen", [L("bp")]), new Const(5UL, nuintType))),
                Do(new Call("Imp.WriteFile", [new Call("Imp.GetStdHandle", [I(-11)]), L("bp"), new Const(5u, HType.U32), new AddressOf(L("written")), new HConvert(new Const(0L, nintType), new PointerType(HType.Void))])),
                Fails(11, Ne(L("written"), new Const(5u, HType.U32))),
                Fails(12, Eq(new Call("Imp.HeapFree", [L("heap"), new Const(0u, HType.U32), L("mem")]), I(0))),
                Set(L("s"), Add(Str("Win"), Str("32"))),
                Fails(13, Ne(new StringLength(L("s")), I(5))),
                Set(L("da"), new NewArray(HType.F64, I(2))),
                Set(new ArrayElement(L("da"), I(0)), new Const(1.25, HType.F64)),
                Set(new ArrayElement(L("da"), I(1)), new Const(2.75, HType.F64)),
                Fails(14, Ne(Add(new ArrayElement(L("da"), I(0)), new ArrayElement(L("da"), I(1))), new Const(4.0, HType.F64))),
                Set(L("c"), new New("Win32Counted", "Win32Counted.ctor", [])),
                Set(L("o"), new New("Win32Impl", "Win32Impl.ctor", [])),
                Set(L("itf"), new HConvert(L("o"), new InterfaceType("IWin32"))),
                Fails(15, Ne(new VirtualCall("IWin32.Get", [L("itf")]), I(35))),
                Set(L("d1"), new MakeDelegate("Win32Fn", null, delType)),
                Fails(16, Ne(new Invoke(L("d1"), [new Const(37L, nintType)]), new Const(42L, nintType))),
                Set(L("v"), new MakeVector(vecNInt, [new Const(11L, nintType)])),
                Fails(17, Ne(new VectorElement(L("v"), I(3)), new Const(11L, nintType))),
                new Release(L("s")), new Release(L("da")), new Release(L("c")), new Release(L("d1")),
                new Free(L("o")),
                Fails(18, Ne(Live, I(0))),
                Ret(I(42)))
        ])
    { EntryPoint = "Main", LifetimesExplicit = true };

    var win32Dir = Path.Combine(work, "win32-part3");
    Directory.CreateDirectory(win32Dir);
    foreach (var optimize in new[] { false, true })
    {
        var tag = optimize ? "o2" : "o0";
        var exe = Path.Combine(win32Dir, $"win32-{tag}.exe");
        var built = Driver.BuildExecutable(new PassThrough(win32Exec),
            new SourceModule("win32-exec", [new SourceDocument("win32-exec.hnir", "")]), exe,
            new DriverOptions { TargetDescription = TargetDescription.WindowsX86, Optimize = optimize });
        Check(built.Succeeded, $"win32-part3 {tag}: build failed: {string.Join(" | ", built.Messages)}");
        if (built.Succeeded)
        {
            var bytes = File.ReadAllBytes(exe);
            var peOffset = BitConverter.ToInt32(bytes, 0x3C);
            var machine = BitConverter.ToUInt16(bytes, peOffset + 4);
            var optMagic = BitConverter.ToUInt16(bytes, peOffset + 24);
            Check(machine == 0x14C && optMagic == 0x10B, $"win32-part3 {tag}: expected PE32 i386 (0x14C/0x10B), got 0x{machine:X}/0x{optMagic:X}");
            if (OperatingSystem.IsWindows())
            {
                var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                using var proc = Process.Start(psi)!;
                var stdout = proc.StandardOutput.ReadToEnd();
                var stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                Check(proc.ExitCode == 42 && stdout == "WIN32", $"win32-part3 {tag}: WOW64 run expected exit 42 & stdout 'WIN32', got exit {proc.ExitCode}, stdout '{stdout}', stderr '{stderr}'");
            }
        }
    }

    // Target Win32 Part 4: 32-bit regions (64 MB reserve, fs:0x2C TEB TLS, 4-byte escape scan, HeapWalk, Committed) + --trace.
    var regNode = new ClassDef("RegNode", null, [new Field("v", HType.I32), new Field("next", new ClassType("RegNode"))], []) { RuntimeName = "RegNode" };
    var regModule = new Module("win32-regions", "hnir-test", Verifier.PlatformContract,
        [Capabilities.OwnershipFree, Capabilities.Strings],
        [regNode], [], [],
        [
            new Function("RegNode.ctor", FunctionKind.Constructor, "RegNode", [Param("this", new ClassType("RegNode"))], HType.Void, [], Block.Of()),
            MainOf(
                [
                    Var("r", HType.I64),
                    Var("n1", new ClassType("RegNode")),
                    Var("n2", new ClassType("RegNode")),
                    Var("cleared", HType.I64),
                    Var("comm", HType.I64),
                ],
                Set(L("r"), new RegionCall(RegionOp.New, [])),
                Do(new RegionCall(RegionOp.Use, [L("r")])),
                Set(L("n1"), new New("RegNode", "RegNode.ctor", [])),
                Set(new FieldRef(L("n1"), "RegNode", "v"), I(10)),
                Set(L("n2"), new New("RegNode", "RegNode.ctor", [])),
                Set(new FieldRef(L("n2"), "RegNode", "v"), I(32)),
                Set(new FieldRef(L("n1"), "RegNode", "next"), L("n2")),
                Set(new GlobalRef("g_escaped"), L("n1")),
                Do(new RegionCall(RegionOp.Use, [new Const(0L, HType.I64)])),
                Fails(1, Ne(Add(new FieldRef(new GlobalRef("g_escaped"), "RegNode", "v"), new FieldRef(new FieldRef(new GlobalRef("g_escaped"), "RegNode", "next"), "RegNode", "v")), I(42))),
                Set(L("comm"), new SystemValue(SystemValueKind.Committed)),
                Fails(2, Eq(L("comm"), new Const(0L, HType.I64))),
                Set(L("cleared"), new RegionCall(RegionOp.Free, [L("r")])),
                Fails(3, Ne(new GlobalRef("g_escaped"), Null)),
                Fails(4, Lt(L("cleared"), new Const(1L, HType.I64))),
                Ret(I(42)))
        ])
    { EntryPoint = "Main", LifetimesExplicit = true, Globals = [new Global("g_escaped", new ClassType("RegNode"))] };

    foreach (var (optimize, trace, tag) in new[] { (false, true, "o0-trace"), (true, false, "o2") })
    {
        var exe = Path.Combine(win32Dir, $"win32-reg-{tag}.exe");
        var built = Driver.BuildExecutable(new PassThrough(regModule),
            new SourceModule("win32-regions", [new SourceDocument("win32-regions.hnir", "")]), exe,
            new DriverOptions { TargetDescription = TargetDescription.WindowsX86, Optimize = optimize, Trace = trace });
        Check(built.Succeeded, $"win32-part4 regions {tag}: build failed: {string.Join(" | ", built.Messages)}");
        if (built.Succeeded && OperatingSystem.IsWindows())
        {
            var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            using var proc = Process.Start(psi)!;
            var stdout = proc.StandardOutput.ReadToEnd();
            var stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            Check(proc.ExitCode == 42 && (!trace || stderr.Contains("region freed:", StringComparison.Ordinal)),
                $"win32-part4 regions {tag}: expected exit 42{(trace ? " & trace output" : "")}, got exit {proc.ExitCode}, stderr '{stderr}'");
        }
    }
}

if (failures > 0)
{
    Console.Error.WriteLine($"FAIL: {failures} of {checks} checks failed");
    return 1;
}
Console.WriteLine($"PASS: {checks} checks: strings with explicit and lowered retains and releases at -O0 and -O2; no leaks; failures trap; --trace reports what is done to a freed object");
return 0;

/// <summary>Hands a ready-made HNIR module to the driver, which verifies, lowers and links it.</summary>
sealed class PassThrough(Module module) : ILanguageFrontend
{
    public FrontendDescriptor Descriptor { get; } = new("hnir-test", "hnir", Verifier.PlatformContract, module.Capabilities);
    public FrontendResult Compile(SourceModule sources, FrontendOptions options) => new(module, []);
}

/// <summary>Gives the driver its diagnostics and no module.</summary>
sealed class Diagnosing(ImmutableArray<FrontendDiagnostic> diagnostics) : ILanguageFrontend
{
    public FrontendDescriptor Descriptor { get; } = new("hnir-test", "hnir", Verifier.PlatformContract, []);
    public FrontendResult Compile(SourceModule sources, FrontendOptions options) => new(null, diagnostics);
}

/// <summary>Shorthands for building the test programs.</summary>
static class Build
{
    public static LocalRef L(string name) => new(name);
    public static ParamRef P(string name) => new(name);
    public static Const I(int value) => new(value, HType.I32);
    public static Const Ch(char value) => new(value, HType.Char);
    public static Const Str(string value) => new(value, HType.String);
    public static readonly Const Null = new(null, HType.Null);
    public static readonly LiveObjects Live = new();
    public static Expr Add(Expr left, Expr right) => new Binary(BinaryOp.Add, left, right);
    public static Expr Eq(Expr left, Expr right) => new Binary(BinaryOp.Eq, left, right);
    public static Expr Ne(Expr left, Expr right) => new Binary(BinaryOp.Ne, left, right);
    public static Expr Lt(Expr left, Expr right) => new Binary(BinaryOp.Lt, left, right);
    public static Stmt Do(Expr e) => new ExprStmt(e);
    public static Stmt Set(Expr target, Expr value) => new Assign(target, value);
    public static Stmt Ret(Expr value) => new Return(value);
    /// <summary>if (condition) return code;</summary>
    public static Stmt Fails(int code, Expr condition) => new If(condition, Block.Of(Ret(I(code))), null);
    public static Local Var(string name, HType type) => new(name, type);
    public static Parameter Param(string name, HType type) => new(name, type);

    public static Function Static(string name, ImmutableArray<Parameter> parameters, HType ret, ImmutableArray<Local> locals, params Stmt[] body) =>
        new(name, FunctionKind.Static, null, parameters, ret, locals, Block.Of(body));

    public static Function MainOf(ImmutableArray<Local> locals, params Stmt[] body) => Static("Main", [], HType.I32, locals, body);

    /// <summary>A program with explicit lifetimes and Main as its entry point.</summary>
    public static Module MakeModule(string name, ImmutableArray<Function> functions, ImmutableArray<ClassDef> classes) =>
        new Module(name, "hnir-test", Verifier.PlatformContract,
            [Capabilities.Strings, Capabilities.Arrays, Capabilities.Exceptions, Capabilities.ExceptionFilters, Capabilities.OwnershipFree], classes, [], [], functions)
        { EntryPoint = "Main", LifetimesExplicit = true };
}
