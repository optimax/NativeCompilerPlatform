// M9's checks of the specialization pass (TO-DO "M9: Specialization Pass"; Documents/architecture/generics-v1-draft.md,
// section 5): HNIR modules with generic templates, written by hand as a frontend would write them, specialized by
// NativeCompiler.Generics in the driver, compiled, linked and run at -O0 and -O2. A program returns 42 when its checks
// pass, or the number of the first that fails; each ends by checking that no reference-counted object is left alive.
// Sections 6 to 11 check the generics' neutral forms (the draft's section 12). Returns 1 if any check fails.
using System.Collections.Immutable;
using System.Diagnostics;
using NativeCompiler.Platform;
using NativeCompiler.FrontendContract;
using NativeCompiler.Generics;
using NativeCompiler.Hnir;
using static Build;
using HConvert = NativeCompiler.Hnir.Convert;

int checks = 0, failures = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok) { failures++; Console.Error.WriteLine("CHECK failed: " + what); }
}

var work = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "programs")).FullName;

(int? Code, ImmutableArray<string> Messages) Run(Module module, bool optimize)
{
    var exe = Path.Combine(work, $"{module.Name}-{(optimize ? "O2" : "O0")}.exe");
    var result = Driver.BuildExecutable(new PassThrough(module), new SourceModule(module.Name, [new SourceDocument(module.Name + ".hnir", "")]), exe,
        new DriverOptions { Optimize = optimize });
    if (!result.Succeeded) return (null, result.Messages);
    using var process = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false })!;
    if (!process.WaitForExit(10_000)) { process.Kill(); return (null, ["timed out"]); }
    return (process.ExitCode, result.Messages);
}

void Expect(Module module, int expected, string what)
{
    foreach (var optimize in new[] { false, true })
    {
        var (code, messages) = Run(module, optimize);
        Check(code == expected, $"{module.Name} {(optimize ? "-O2" : "-O0")}: {what}: exit code {code?.ToString() ?? "(none)"}, expected {expected}"
            + (messages.IsEmpty ? "" : ": " + string.Join(" | ", messages)));
    }
}

void Refused(Module module, string code, string what)
{
    var (exit, messages) = Run(module, false);
    Check(exit is null && messages.Any(m => m.Contains(code)), $"{module.Name}: {what}: expected {code}, got [{string.Join(" | ", messages)}]");
}

// The templates: Box<T> with a field, a constructor, a method and a virtual method; IntBox deriving from Box<int> and
// overriding it; a class Thing with a constructor without arguments; and generic functions.
var T = new TypeParameterType("T");
var boxOfT = BoxOf(T);
var thing = new ClassType("Thing");
var intBox = new ClassType("IntBox");
ImmutableArray<ClassDef> classes =
[
    new ClassDef("Box<T>", null, [new Field("value", T)], []) { TypeParameters = [new TypeParameterDef("T")] },
    new ClassDef("IntBox", "Box<T>", [], []) { BaseTypeArguments = [HType.I32] },
    new ClassDef("Thing", null, [new Field("n", HType.I32)], []),
];
ImmutableArray<Function> library =
[
    new("Box<T>..ctor(T)", FunctionKind.Constructor, "Box<T>", [Param("this", boxOfT), Param("v", T)], HType.Void, [],
        Block.Of(Set(new FieldRef(P("this"), "Box<T>", "value"), P("v")))),
    new("Box<T>.Get()", FunctionKind.Instance, "Box<T>", [Param("this", boxOfT)], T, [], Block.Of(Ret(new FieldRef(P("this"), "Box<T>", "value")))),
    new("Box<T>.Kind()", FunctionKind.Virtual, "Box<T>", [Param("this", boxOfT)], HType.I32, [], Block.Of(Ret(I(1)))),
    new("IntBox..ctor()", FunctionKind.Constructor, "IntBox", [Param("this", intBox)], HType.Void, [],
        Block.Of(Do(new Call("Box<T>..ctor(T)", [P("this"), I(7)]) { TypeArguments = [HType.I32] }))),
    new("IntBox.Kind()", FunctionKind.Virtual, "IntBox", [Param("this", intBox)], HType.I32, [], Block.Of(Ret(I(2)))) { Overrides = "Box<T>.Kind()" },
    new("Thing..ctor()", FunctionKind.Constructor, "Thing", [Param("this", thing)], HType.Void, [], Block.Of(Set(new FieldRef(P("this"), "Thing", "n"), I(3)))),
    new("Thing.Kind()", FunctionKind.Virtual, "Thing", [Param("this", thing)], HType.I32, [], Block.Of(Ret(I(4)))),
    Over("Id<T>(T)", T, Block.Of(Ret(P("x"))), Param("x", T)),
    Over("IsNull<T>(T)", HType.Bool, Block.Of(Ret(Eq(P("x"), Null))), Param("x", T)),
    Over("ToObject<T>(T)", HType.Object, Block.Of(Ret(new HConvert(P("x"), HType.Object))), Param("x", T)),
    Over("FromObject<T>(object)", T, Block.Of(Ret(new HConvert(P("o"), T))), Param("o", HType.Object)),
    Over("Zero<T>()", T, Block.Of(Ret(new Default(T)))),
    Over("IsInt<T>(T)", HType.Bool, Block.Of(Ret(new TypeTest(P("x"), HType.I32))), Param("x", T)),
    Over("Same<T>(T,T)", HType.Bool, Block.Of(Ret(Eq(P("a"), P("b")))), TypeParameterConstraints.Class, Param("a", T), Param("b", T)),
    Over("Make<T>()", T, Block.Of(Ret(new NewOf(T))), TypeParameterConstraints.New),
];
Expr Generic(string function, HType argument, params Expr[] arguments) => new Call(function, [.. arguments]) { TypeArguments = [argument] };
Expr NewBox(HType argument, Expr value) => new New("Box<T>", "Box<T>..ctor(T)", [value]) { TypeArguments = [argument] };

// 1. A generic class and a generic method, each over an int and a string; a class deriving from Box<int>, overriding
//    its virtual method, through a Box<int> reference; the field it inherits.
var b = L("b");
var s = L("s");
var i = L("i");
var viaBase = L("viaBase");
var classAndMethod = MakeModule("class-and-method", [.. library, MainOf([Var("b", BoxOf(HType.I32)), Var("s", BoxOf(HType.String)), Var("i", intBox), Var("viaBase", BoxOf(HType.I32))],
    Set(b, NewBox(HType.I32, I(5))),
    Set(s, NewBox(HType.String, Add(Str("a"), Str("b")))),
    Set(i, new New("IntBox", "IntBox..ctor()", [])),
    Fails(1, Ne(Generic("Box<T>.Get()", HType.I32, b), I(5))),
    Fails(2, Ne(new StringLength(Generic("Box<T>.Get()", HType.String, s)), I(2))),
    Fails(3, Ne(Generic("Id<T>(T)", HType.I32, I(3)), I(3))),
    Fails(4, Ne(new StringLength(Generic("Id<T>(T)", HType.String, Str("xyz"))), I(3))),
    Set(viaBase, i),
    Fails(5, Ne(new VirtualCall("Box<T>.Kind()", [viaBase]) { TypeArguments = [HType.I32] }, I(2))),
    Fails(6, Ne(new VirtualCall("Box<T>.Kind()", [b]) { TypeArguments = [HType.I32] }, I(1))),
    Fails(7, Ne(new FieldRef(i, "Box<T>", "value"), I(7))),
    new Free(b), new Free(s), new Free(i),
    Fails(8, Ne(Live, I(0))),
    Ret(I(42)))], classes);
Expect(classAndMethod, 42, "Box<int>, Box<string>, Id<int>, Id<string>, and IntBox through Box<int>");
var specialized = Specializer.Specialize(classAndMethod).Module;
Check(specialized is not null && specialized.Classes.Select(c => c.Name).Order().SequenceEqual(["Box<T>[i32]", "Box<T>[string]", "IntBox", "Thing"])
    && specialized.Classes.Single(c => c.Name == "IntBox").Base == "Box<T>[i32]"
    && specialized.Functions.Single(f => f.Name == "IntBox.Kind()").Overrides == "Box<T>.Kind()[i32]"
    && specialized.Functions.Any(f => f.Name == "Box<T>.Get()[string]") && !specialized.Functions.Any(f => f.Name == "Box<T>.Get()")
    && !specialized.Capabilities.Contains(Capabilities.GenericTemplates),
    "the specializations are named by their arguments, IntBox derives from Box<T>[i32] and overrides its Kind, and no template is left: "
    + string.Join(", ", specialized?.Classes.Select(c => c.Name) ?? []));
var plain = MakeModule("plain", [MainOf([], Ret(I(42)))], []) with { Capabilities = [Capabilities.Strings] };
Check(ReferenceEquals(Specializer.Specialize(plain).Module, plain), "a module without templates comes back as it is");

// 2. A static field of a generic type is a global per specialization.
var count = new Global("Cache<T>.count", HType.I32) { TypeParameters = [new TypeParameterDef("T")] };
Expr Count(HType argument) => new GlobalRef("Cache<T>.count") { TypeArguments = [argument] };
Expect(MakeModule("statics", [MainOf([],
    Set(Count(HType.I32), I(1)),
    Set(Count(HType.String), I(2)),
    Set(Count(HType.I32), Add(Count(HType.I32), I(10))),
    Fails(1, Ne(Count(HType.I32), I(11))),
    Fails(2, Ne(Count(HType.String), I(2))),
    Ret(I(42)))], []) with { Globals = [count] }, 42, "Cache<int>.count and Cache<string>.count");

// 3. The operations whose meaning depends on the type argument: null tests of a value, a reference and a nullable;
//    boxing and unboxing; the zero; type tests; references compared as references, so two equal strings differ;
//    new T() of a class and of an int.
var o = L("o");
var a = L("a");
var c = L("c");
var t = L("t");
var n = L("n");
var intOrNone = new NullableType(HType.I32);
Expect(MakeModule("neutral-operations", [.. library, MainOf([Var("o", HType.Object), Var("a", HType.String), Var("c", HType.String), Var("t", thing), Var("n", intOrNone)],
    Fails(1, Generic("IsNull<T>(T)", HType.I32, I(0))),
    Fails(2, new Unary(UnaryOp.Not, Generic("IsNull<T>(T)", HType.String, Null))),
    Fails(3, Generic("IsNull<T>(T)", HType.String, Str("a"))),
    Fails(4, new Unary(UnaryOp.Not, Generic("IsNull<T>(T)", intOrNone, new Default(intOrNone)))),
    Set(o, Generic("ToObject<T>(T)", HType.I32, I(5))),
    Fails(5, new Unary(UnaryOp.Not, new TypeTest(o, HType.I32))),
    Fails(6, Ne(Generic("FromObject<T>(object)", HType.I32, o), I(5))),
    Fails(7, new Unary(UnaryOp.Not, new TypeTest(Generic("ToObject<T>(T)", HType.String, Str("s")), HType.String))),
    Fails(8, Ne(Generic("Zero<T>()", HType.I32), I(0))),
    Fails(9, Ne(Generic("Zero<T>()", HType.String), Null)),
    Set(a, Add(Str("a"), Str("b"))),
    Set(c, Add(Str("a"), Str("b"))),
    Fails(10, new Unary(UnaryOp.Not, Generic("Same<T>(T,T)", HType.String, a, a))),
    Fails(11, Generic("Same<T>(T,T)", HType.String, a, c)),
    Set(t, Generic("Make<T>()", thing)),
    Fails(12, Ne(new FieldRef(t, "Thing", "n"), I(3))),
    Fails(13, Ne(Generic("Make<T>()", HType.I32), I(0))),
    Fails(14, new Unary(UnaryOp.Not, Generic("IsInt<T>(T)", HType.I32, I(1)))),
    Fails(15, Generic("IsInt<T>(T)", HType.String, Str("x"))),
    Set(n, new MakeNullable(I(4))),
    Set(o, Generic("ToObject<T>(T)", intOrNone, n)),
    Fails(16, new Unary(UnaryOp.Not, new TypeTest(o, HType.I32))),
    Set(o, Generic("ToObject<T>(T)", intOrNone, new Default(intOrNone))),
    Fails(17, Ne(o, Null)),
    new Free(t),
    Set(a, Null), Set(c, Null),
    Fails(18, Ne(Live, I(0))),
    Ret(I(42)))], classes), 42, "null tests, boxes, zeros, type tests, reference equality and new()");

// 4. Instantiation that does not end, Grow<T> calling Grow<T[]>, is cut off (NCP2002); a constrained call with a class
//    type argument is the virtual call on the receiver as its constraint's class.
Refused(MakeModule("runaway", [Over("Grow<T>(T)", HType.I32, Block.Of(Ret(new Call("Grow<T>(T)", [new NewArray(T, I(1))]) { TypeArguments = [new ArrayType(T)] })),
    Param("x", T)), MainOf([], Ret(Generic("Grow<T>(T)", HType.I32, I(1))))], []), "NCP2002", "Grow<T> calling Grow<T[]>");
var describe = Over("Describe<T>(T)", HType.I32, Block.Of(Ret(new ConstrainedCall(T, "Thing.Kind()", [P("x")])) ), Param("x", T))
    with { TypeParameters = [new TypeParameterDef("T") { BaseClass = thing }] };
Expect(MakeModule("constrained", [.. library, describe, MainOf([], Ret(Generic("Describe<T>(T)", thing, new New("Thing", "Thing..ctor()", []))))], classes),
    4, "a constrained call of Thing.Kind() on a Thing");

// 5. A constrained call on int, which implements Ord<int> by the module's value interfaces (TO-DO "M6: Binder: The
//    Primitive Types' Interfaces"): a call of the implementing function on the value; and one of Shown's method on a
//    type parameter constrained to Formatted, which extends it.
var ordOfT = new InterfaceType("Ord<T>") { TypeArguments = [T] };
ImmutableArray<Function> valued =
[
    new Function("Ord<T>.Compare(T)", FunctionKind.Virtual, "Ord<T>", [Param("this", ordOfT), Param("other", T)], HType.I32, [], Block.Of()) { IsAbstract = true },
    new Function("Shown.Show()", FunctionKind.Virtual, "Shown", [Param("this", new InterfaceType("Shown"))], HType.I32, [], Block.Of()) { IsAbstract = true },
    new Function("IntCompare(int,int)", FunctionKind.Static, null, [Param("a", HType.I32), Param("b", HType.I32)], HType.I32, [],
        Block.Of(Ret(new Binary(BinaryOp.Sub, P("a"), P("b"))))),
    new Function("IntShow(int)", FunctionKind.Static, null, [Param("a", HType.I32)], HType.I32, [], Block.Of(Ret(Add(P("a"), I(2))))),
    Over("Order<T>(T,T)", HType.I32, Block.Of(Ret(new ConstrainedCall(T, "Ord<T>.Compare(T)", [P("x"), P("y")]) { TypeArguments = [T] })), Param("x", T), Param("y", T))
        with { TypeParameters = [new TypeParameterDef("T") { Interfaces = [ordOfT] }] },
    Over("ShowIt<T>(T)", HType.I32, Block.Of(Ret(new ConstrainedCall(T, "Shown.Show()", [P("x")]))), Param("x", T))
        with { TypeParameters = [new TypeParameterDef("T") { Interfaces = [new InterfaceType("Formatted")] }] },
    MainOf([], Ret(Add(Generic("Order<T>(T,T)", HType.I32, I(48), I(8)), Generic("ShowIt<T>(T)", HType.I32, I(0))))),
];
Expect(MakeModule("valued", valued, []) with
{
    Interfaces = [new InterfaceDef("Ord<T>", ["Ord<T>.Compare(T)"]) { TypeParameters = [new TypeParameterDef("T")] }, new InterfaceDef("Shown", ["Shown.Show()"]),
        new InterfaceDef("Formatted", []) { Bases = [new InterfaceType("Shown")] }],
    ValueInterfaces =
    [
        new ValueInterface(HType.I32, new InterfaceType("Ord<T>") { TypeArguments = [HType.I32] }, [new Implementation("Ord<T>.Compare(T)", "IntCompare(int,int)")]),
        new ValueInterface(HType.I32, new InterfaceType("Shown"), [new Implementation("Shown.Show()", "IntShow(int)")]),
        new ValueInterface(HType.I32, new InterfaceType("Formatted"), []),
    ],
}, 42, "constrained calls on int through its value interfaces, one of an extended interface's method");

// The generics' neutral forms (Documents/architecture/generics-v1-draft.md, section 12; TO-DO "Platform: HNIR's Neutral Forms for Pascal's
// Generics as Templates"). Tracked is a struct whose hooks count their calls in globals; Plain one without hooks that holds a string;
// TPair<T> a generic struct whose hooks take its fields through value hooks.
var tracked = new StructType("Tracked");
var plainStruct = new StructType("Plain");
var pairT = new StructType("TPair<T>") { TypeArguments = [T] };
StructType PairOf(HType argument) => new("TPair<T>") { TypeArguments = [argument] };
Expr Counted(string name) => new GlobalRef(name);
Stmt Bump(string name) => Set(Counted(name), Add(Counted(name), I(1)));
Expr Field(Expr place, string owner, string field) => new FieldRef(place, owner, field);
Stmt Hook(ValueHookKind kind, Expr place, Expr? source = null) => Do(new ValueHook(kind, place, source));
Expr Fact(TypeFactKind kind, HType type) => new TypeFact(kind, type);
Expr Bit(TypeFactKind kind, int bit) => new Conditional(Fact(kind, T), I(bit), I(0));
Expr Not(Expr operand) => new Unary(UnaryOp.Not, operand);
Expr Lt(Expr left, Expr right) => new Binary(BinaryOp.Lt, left, right);
Parameter Ref(string name, HType type) => new(name, type) { ByRef = true };
Function StaticOf(string name, ImmutableArray<Parameter> parameters, HType ret, ImmutableArray<Local> locals, Block body, bool generic) =>
    new(name, FunctionKind.Static, null, parameters, ret, locals, body) { TypeParameters = generic ? [new TypeParameterDef("T")] : [] };
Function Specialization(Module special, string name) => special.Functions.Single(f => f.Name == name);
static bool HasNode<TNode>(object node) => node is TNode || Nodes.Children(node).Any(HasNode<TNode>);
ImmutableArray<Global> counters = [new Global("inits", HType.I32), new Global("assigns", HType.I32), new Global("finals", HType.I32)];
ImmutableArray<StructDef> hookedStructs =
[
    new StructDef("Tracked", [new Field("n", HType.I32)]) { ValueInitializer = "Tracked.Init", Assigner = "Tracked.Assign", Finalizer = "Tracked.Done" },
    new StructDef("Plain", [new Field("s", HType.String)]),
    new StructDef("TPair<T>", [new Field("A", T), new Field("B", T)])
        { TypeParameters = [new TypeParameterDef("T")], ValueInitializer = "TPair<T>.Init", Assigner = "TPair<T>.Assign", Finalizer = "TPair<T>.Done" },
];
ImmutableArray<Function> hookFunctions =
[
    StaticOf("Tracked.Init", [Ref("p", tracked)], HType.Void, [], Block.Of(Set(Field(P("p"), "Tracked", "n"), I(1)), Bump("inits")), false),
    StaticOf("Tracked.Assign", [Ref("d", tracked), Ref("s", tracked)], HType.Void, [],
        Block.Of(Set(Field(P("d"), "Tracked", "n"), Add(Field(P("s"), "Tracked", "n"), I(10))), Bump("assigns")), false),
    StaticOf("Tracked.Done", [Ref("p", tracked)], HType.Void, [], Block.Of(Bump("finals")), false),
    StaticOf("TPair<T>.Init", [Ref("p", pairT)], HType.Void, [],
        Block.Of(Hook(ValueHookKind.Initialize, Field(P("p"), "TPair<T>", "A")), Hook(ValueHookKind.Initialize, Field(P("p"), "TPair<T>", "B"))), true),
    StaticOf("TPair<T>.Assign", [Ref("d", pairT), Ref("s", pairT)], HType.Void, [], Block.Of(
        Hook(ValueHookKind.Assign, Field(P("d"), "TPair<T>", "A"), Field(P("s"), "TPair<T>", "A")),
        Hook(ValueHookKind.Assign, Field(P("d"), "TPair<T>", "B"), Field(P("s"), "TPair<T>", "B"))), true),
    StaticOf("TPair<T>.Done", [Ref("p", pairT)], HType.Void, [],
        Block.Of(Hook(ValueHookKind.Finalize, Field(P("p"), "TPair<T>", "B")), Hook(ValueHookKind.Finalize, Field(P("p"), "TPair<T>", "A"))), true),
];

// 6. Value hooks (section 12.3) and type facts folded (section 12.4): a value's life through the hooks, of Tracked (its hooks called), of
//    Plain (nothing, an assignment, its string made empty where it ends), of TPair<T>[i32] (no call at all: its hooks do nothing, its
//    assigner only copying its fields) and of TPair<T>[Tracked]; the facts as bits by conditionals; a temporary ended in a finally that
//    only a T with a finalizer keeps.
ImmutableArray<Function> hookTemplates =
[
    .. hookFunctions,
    StaticOf("Cycle", [Param("v", T)], HType.I32, [Var("x", T), Var("y", T)], Block.Of(
        Hook(ValueHookKind.Initialize, L("x")), Hook(ValueHookKind.Assign, L("x"), P("v")), Hook(ValueHookKind.Initialize, L("y")),
        Hook(ValueHookKind.Assign, L("y"), L("x")), Hook(ValueHookKind.Finalize, L("y")), Hook(ValueHookKind.Finalize, L("x")), Ret(I(0))), true),
    // Initializes 1, Assigns 2, Finalizes 4, Managed 8.
    StaticOf("Facts", [], HType.I32, [], Block.Of(Ret(Add(Add(Bit(TypeFactKind.Initializes, 1), Bit(TypeFactKind.Assigns, 2)),
        Add(Bit(TypeFactKind.Finalizes, 4), Bit(TypeFactKind.Managed, 8))))), true),
    StaticOf("Held", [Param("v", T)], HType.I32, [Var("t", T)], Block.Of(
        Hook(ValueHookKind.Initialize, L("t")),
        new Try(Block.Of(Hook(ValueHookKind.Assign, L("t"), P("v"))), [], Block.Of(new If(Fact(TypeFactKind.Finalizes, T), Block.Of(Hook(ValueHookKind.Finalize, L("t"))), null))),
        Ret(I(0))), true),
];
var hooksModule = MakeModule("value-hooks", [.. hookTemplates, MainOf([Var("tv", tracked), Var("pv", plainStruct), Var("q", PairOf(HType.I32)), Var("q2", PairOf(tracked))],
    Fails(1, Ne(Generic("Cycle", tracked, L("tv")), I(0))),
    Fails(2, Ne(Counted("inits"), I(2))),
    Fails(3, Ne(Counted("assigns"), I(2))),
    Fails(4, Ne(Counted("finals"), I(2))),
    Set(Field(L("pv"), "Plain", "s"), Add(Str("a"), Str("b"))),
    Fails(5, Ne(Generic("Cycle", plainStruct, L("pv")), I(0))),
    Set(L("pv"), new Default(plainStruct)),
    Fails(6, Ne(Live, I(0))),
    Fails(7, Ne(Generic("Facts", PairOf(HType.I32)), I(0))),
    Fails(8, Ne(Generic("Facts", PairOf(HType.String)), I(12))),
    Fails(9, Ne(Generic("Facts", PairOf(tracked)), I(15))),
    Fails(10, Ne(Generic("Facts", tracked), I(15))),
    Fails(11, Ne(Generic("Facts", plainStruct), I(8))),
    Fails(12, Ne(Generic("Facts", HType.String), I(8))),
    Fails(13, Ne(Generic("Facts", HType.I32), I(0))),
    Fails(14, Ne(Generic("Held", tracked, L("tv")), I(0))),
    Fails(15, Ne(Counted("finals"), I(3))),
    Fails(16, Ne(Generic("Held", HType.I32, I(5)), I(0))),
    // Facts in code that is not generic, folded too.
    Fails(17, Fact(TypeFactKind.Managed, PairOf(HType.I32))),
    Fails(18, Not(Fact(TypeFactKind.Finalizes, PairOf(tracked)))),
    Fails(19, Ne(Generic("Cycle", PairOf(HType.I32), L("q")), I(0))),
    Fails(20, Ne(Generic("Cycle", PairOf(tracked), L("q2")), I(0))),
    Fails(21, Ne(Add(Counted("inits"), Counted("assigns")), I(14))),
    Fails(22, Ne(Counted("finals"), I(7))),
    Fails(23, Ne(Live, I(0))),
    Ret(I(42)))], []) with { Structs = hookedStructs, Globals = counters };
Expect(hooksModule, 42, "value hooks of a struct with hooks, one without and a generic one, and facts folded");
var hooksSpecialized = Specializer.Specialize(hooksModule).Module!;
var hooksListing = HnirText.Write(hooksSpecialized);
StructDef PairSpecialized(string name) => hooksSpecialized.Structs.Single(s => s.Name == name);
Check(PairSpecialized("TPair<T>[i32]") is { ValueInitializer: null, Assigner: null, Finalizer: null }
    && PairSpecialized("TPair<T>[Tracked]") is { ValueInitializer: "TPair<T>.Init[Tracked]", Assigner: "TPair<T>.Assign[Tracked]", Finalizer: "TPair<T>.Done[Tracked]" }
    && PairSpecialized("TPair<T>[string]") is { ValueInitializer: null, Assigner: null, Finalizer: not null }
    && hooksSpecialized.Structs.Single(s => s.Name == "Tracked") is { ValueInitializer: "Tracked.Init", Assigner: "Tracked.Assign", Finalizer: "Tracked.Done" },
    "a struct names the hooks that do anything once specialized: none for TPair<T>[i32], all for TPair<T>[Tracked], for TPair<T>[string] its finalizer,"
    + " its assigner only copying the fields as an assignment does");
Check(hooksListing.Contains("call Tracked.Init(x)", StringComparison.Ordinal) && hooksListing.Contains("call Tracked.Assign(y, x)", StringComparison.Ordinal)
    && hooksListing.Contains("call Tracked.Done(y)", StringComparison.Ordinal) && hooksListing.Contains("y = default(Plain)", StringComparison.Ordinal)
    && !HasNode<Call>(Specialization(hooksSpecialized, "Cycle[TPair<T>[i32]]")) && !HasNode<Call>(Specialization(hooksSpecialized, "Cycle[Plain]"))
    && HasNode<Try>(Specialization(hooksSpecialized, "Held[Tracked]")) && !HasNode<Try>(Specialization(hooksSpecialized, "Held[i32]"))
    && !HasNode<Conditional>(Specialization(hooksSpecialized, "Facts[TPair<T>[Tracked]]")),
    "the hooks' calls written out, a pair of ints' values with no call, a finally that does nothing gone, the facts folded:\n" + hooksListing);
Check(!HasNode<ValueHook>(hooksSpecialized) && !HasNode<TypeFact>(hooksSpecialized) && hooksSpecialized.Capabilities.Contains(Capabilities.GenericTypeFacts)
    && !hooksSpecialized.Capabilities.Contains(Capabilities.GenericTemplates) && Verifier.Verify(hooksSpecialized).IsEmpty,
    "no value hook or type fact is left after the pass, which keeps generics.type-facts for the structs' hooks");

// 7. Type information (section 12.5): entries matched exactly (int, string, a distinct type, an enum without information), generically
//    (Box<T>, one global for each instantiation) and by the catch-all (a class no other entry describes), each global's initializer run
//    before Main only where a fact reaches it; the facts' kinds and forms per instantiation; and without a catch-all, none for the class.
var tCount = new DistinctType("Unit.TCount", HType.I32);
var color = new EnumType("Unit.TColor", (PrimitiveType)HType.I32);
var voidPointer = new PointerType(HType.Void);
Global InfoGlobal(string name, bool generic = false) => new(name, HType.I64) { Initializer = name + ".Fill", TypeParameters = generic ? [new TypeParameterDef("T")] : [] };
Function InfoFill(string global, Expr value, bool generic = false) =>
    StaticOf(global + ".Fill", [], HType.Void, [], Block.Of(Set(new GlobalRef(global) { TypeArguments = generic ? [T] : [] }, value), Bump("filled")), generic);
Expr Wide(Expr value) => new HConvert(value, HType.I64);
Expr L64(long value) => new Const(value, HType.I64);
Expr Read(Expr information) => new Call("Read", [information]);
ImmutableArray<TypeInfoEntry> catchAll = [new TypeInfoEntry(T) { Global = "$ti.Other<T>", Kind = 99, TypeParameters = [new TypeParameterDef("T")] }];
ImmutableArray<TypeInfoEntry> entries =
[
    new(HType.I32) { Global = "$ti.Integer", Kind = 1, Name = "System.Integer" },
    new(HType.String) { Global = "$ti.String", Kind = 2, Name = "System.string" },
    new(HType.F64) { Global = "$ti.Double", Kind = 4, Name = "System.Double" },
    new(tCount) { Global = "$ti.TCount", Kind = 3, Name = "Unit.TCount" },
    new(color) { Kind = 5, Name = "Unit.TColor" },
    new(BoxOf(T)) { Global = "$ti.Box<T>", Kind = 7, Name = "Box<{0:d}>", TypeParameters = [new TypeParameterDef("T")] },
];
ImmutableArray<Function> informed =
[
    .. library,
    InfoFill("$ti.Integer", L64(100)), InfoFill("$ti.String", L64(200)), InfoFill("$ti.Double", L64(500)), InfoFill("$ti.TCount", L64(300)),
    InfoFill("$ti.Box<T>", Add(L64(400), Wide(Fact(TypeFactKind.Kind, T))), generic: true),
    InfoFill("$ti.Other<T>", Add(L64(900), Wide(Fact(TypeFactKind.Form, T))), generic: true),
    StaticOf("InfoOf", [], voidPointer, [], Block.Of(Ret(Fact(TypeFactKind.TypeInfo, T))), true),
    StaticOf("KindOf", [], HType.I32, [], Block.Of(Ret(Fact(TypeFactKind.Kind, T))), true),
    StaticOf("FormOf", [], HType.I32, [], Block.Of(Ret(Fact(TypeFactKind.Form, T))), true),
    StaticOf("Read", [Param("p", voidPointer)], HType.I64, [], Block.Of(Ret(new Deref(new HConvert(P("p"), new PointerType(HType.I64))))), false),
];
ImmutableArray<Global> informing = [InfoGlobal("$ti.Integer"), InfoGlobal("$ti.String"), InfoGlobal("$ti.Double"), InfoGlobal("$ti.TCount"), InfoGlobal("$ti.Box<T>", true),
    InfoGlobal("$ti.Other<T>", true), new Global("filled", HType.I32)];
Expect(MakeModule("type-information", [.. informed, MainOf([],
    Fails(1, Ne(Counted("filled"), I(5))),
    Fails(2, Ne(Read(Generic("InfoOf", HType.I32)), L64(100))),
    Fails(3, Ne(Read(Generic("InfoOf", tCount)), L64(300))),
    Fails(4, Ne(Read(Generic("InfoOf", BoxOf(HType.I32))), L64(401))),
    Fails(5, Ne(Read(Generic("InfoOf", BoxOf(tCount))), L64(403))),
    Fails(6, Eq(Generic("InfoOf", BoxOf(HType.I32)), Generic("InfoOf", BoxOf(tCount)))),
    Fails(7, Ne(Read(Generic("InfoOf", thing)), L64(903))),
    Fails(8, Ne(Generic("InfoOf", color), new Default(voidPointer))),
    Fails(9, Ne(Generic("KindOf", HType.I32), I(1))),
    Fails(10, Ne(Generic("KindOf", tCount), I(3))),
    Fails(11, Ne(Generic("KindOf", BoxOf(HType.I32)), I(7))),
    Fails(12, Ne(Generic("KindOf", thing), I(99))),
    Fails(13, Ne(Generic("KindOf", color), I(5))),
    Fails(14, Ne(Generic("KindOf", HType.String), I(2))),
    Fails(15, Ne(Generic("FormOf", HType.I32), I(TypeForms.Primitive + (int)PrimitiveKind.I32))),
    Fails(16, Ne(Generic("FormOf", tCount), I(TypeForms.Primitive + (int)PrimitiveKind.I32))),
    Fails(17, Ne(Generic("FormOf", color), I(TypeForms.Enum + (int)PrimitiveKind.I32))),
    Fails(18, Ne(Generic("FormOf", HType.String), I(TypeForms.String))),
    Fails(19, Ne(Generic("FormOf", thing), I(TypeForms.Class))),
    Fails(20, Ne(Generic("FormOf", new ArrayType(HType.I32)), I(TypeForms.Array))),
    Fails(21, Ne(Generic("FormOf", HType.Object), I(TypeForms.Object))),
    Fails(22, Ne(Generic("FormOf", intOrNone), I(TypeForms.Nullable))),
    Fails(23, Ne(Counted("filled"), I(5))),
    Fails(24, Ne(Live, I(0))),
    Ret(I(42)))], classes) with { Globals = informing, TypeInfos = [.. entries, .. catchAll] }, 42,
    "type information matched exactly, generically and by the catch-all, its initializers run only where a fact reaches them, kinds and forms");
Expect(MakeModule("type-information-of-one-language", [.. informed, MainOf([],
    Fails(1, Ne(Generic("InfoOf", thing), new Default(voidPointer))),
    Fails(2, Ne(Generic("KindOf", thing), I(-1))),
    Fails(3, Ne(Read(Generic("InfoOf", HType.I32)), L64(100))),
    Fails(4, Ne(Counted("filled"), I(1))),
    Ret(I(42)))], classes) with { Globals = informing, TypeInfos = entries }, 42, "without a catch-all, a type no entry describes has no information and the kind -1");

// 8. Distinct types (section 12.2) and described names (section 12.5): Cache<T>.count a global for Unit.TCount and another for int, Id<T> a
//    function for each; a distinct type's TypeName its name; Box<T>'s runtime name Box<{0:d}> filled with each argument's entry's name.
var bc = L("bc");
var bb = L("bb");
var named = MakeModule("described-names", [.. library, MainOf([Var("b", BoxOf(HType.I32)), Var("bc", BoxOf(tCount)), Var("bb", BoxOf(BoxOf(HType.I32)))],
    Set(Count(tCount), I(5)),
    Set(Count(HType.I32), I(7)),
    Fails(1, Ne(Count(tCount), I(5))),
    Fails(2, Ne(Count(HType.I32), I(7))),
    Fails(3, Ne(Generic("Id<T>(T)", tCount, I(3)), I(3))),
    Fails(4, Ne(Generic("Id<T>(T)", HType.I32, I(4)), I(4))),
    Fails(5, Not(Eq(new NativeCompiler.Hnir.TypeName(tCount), Str("Unit.TCount")))),
    Set(b, NewBox(HType.I32, I(1))),
    Set(bc, NewBox(tCount, I(2))),
    Set(bb, NewBox(BoxOf(HType.I32), b)),
    Fails(6, Not(Eq(new TypeNameOf(b), Str("Box<System.Integer>")))),
    Fails(7, Not(Eq(new TypeNameOf(bc), Str("Box<Unit.TCount>")))),
    Fails(8, Not(Eq(new TypeNameOf(bb), Str("Box<Box<System.Integer>>")))),
    Fails(9, Ne(Generic("Box<T>.Get()", tCount, bc), I(2))),
    new Free(bb), new Free(b), new Free(bc),
    Fails(10, Ne(Live, I(0))),
    Ret(I(42)))], [.. classes.Select(k => k.Name == "Box<T>" ? k with { RuntimeName = "Box<{0:d}>" } : k)]) with
{
    Globals = [count],
    TypeInfos = [entries[0] with { Global = null }, entries[3] with { Global = null }, entries[5] with { Global = null }],
};
Expect(named, 42, "a distinct type's own instantiations and name, and runtime names by {0:d}");
var namedSpecialized = Specializer.Specialize(named).Module!;
Check(namedSpecialized.Classes.Any(k => k.Name == "Box<T>[Unit.TCount]") && namedSpecialized.Classes.Any(k => k.Name == "Box<T>[i32]")
    && namedSpecialized.Functions.Any(f => f.Name == "Id<T>(T)[Unit.TCount]") && namedSpecialized.Functions.Any(f => f.Name == "Id<T>(T)[i32]")
    && namedSpecialized.Globals.Any(g => g.Name == "Cache<T>.count[Unit.TCount]") && namedSpecialized.Globals.Any(g => g.Name == "Cache<T>.count[i32]")
    && namedSpecialized.Classes.Single(k => k.Name == "Box<T>[Unit.TCount]").RuntimeName == "Box<Unit.TCount>" && namedSpecialized.TypeInfos.IsEmpty,
    "a distinct type's instantiations apart from its underlying type's, named by it: " + string.Join(", ", namedSpecialized.Classes.Select(k => k.Name)));

// 9. A generic function's instantiation's address and code (section 12.8): Pick<T>'s address for int, the same from Main and from a
//    template at int, another for long; Second<T>'s code for int called through a delegate made of it on a target.
var p = L("p");
var d = L("d");
var pairOfInts = new DelegateType([HType.I32, HType.I32], HType.I32);
Expect(MakeModule("addresses", [
    StaticOf("Pick", [Param("a", T)], T, [], Block.Of(Ret(P("a"))), true),
    StaticOf("AddressOfPick", [], voidPointer, [], Block.Of(Ret(new FunctionAddress("Pick") { TypeArguments = [T] })), true),
    StaticOf("Second", [Param("target", voidPointer), Param("a", T), Param("b", T)], T, [], Block.Of(Ret(P("b"))), true),
    MainOf([Var("p", voidPointer), Var("d", pairOfInts)],
        Set(p, new FunctionAddress("Pick") { TypeArguments = [HType.I32] }),
        Fails(1, Eq(p, new Default(voidPointer))),
        Fails(2, Ne(p, Generic("AddressOfPick", HType.I32))),
        Fails(3, Eq(p, new FunctionAddress("Pick") { TypeArguments = [HType.I64] })),
        Set(d, new DelegateOf(new FunctionCode("Second") { TypeArguments = [HType.I32] }, new Default(voidPointer), pairOfInts)),
        Fails(4, Ne(new Invoke(d, [I(3), I(4)]), I(4))),
        Set(d, new Default(pairOfInts)),
        Fails(5, Ne(Live, I(0))),
        Ret(I(42)))], []), 42, "a generic function's instantiation's address and code");

// 10. A SetLength-like template (section 12.6) over Tracked: Grow<T> resizes an array that nothing else holds in place, its new elements
//     begun by the hook, and makes a new one of a shared array, its elements begun and then assigned from the old one's, which keeps
//     its own; an int array grows with no hook at all. The arrays' elements end by the struct's finalizer when the arrays go.
Expr At(Expr array, Expr index) => new ArrayElement(array, index);
Stmt Loop(Expr from, Expr to, params Stmt[] body) => Block.Of(Set(L("i"), from), new While(Lt(L("i"), to), Block.Of([.. body, Set(L("i"), Add(L("i"), I(1)))])));
var grow = StaticOf("Grow", [Ref("a", new ArrayType(T)), Param("n", HType.I32)], HType.Void, [Var("old", HType.I32), Var("i", HType.I32), Var("b", new ArrayType(T))], Block.Of(
    Set(L("old"), new ArrayLength(P("a"))),
    new If(new ArrayIsUnique(P("a")),
        Block.Of(Do(new ResizeArray(P("a"), P("n"))),
            Loop(L("old"), P("n"), new If(Fact(TypeFactKind.Initializes, T), Block.Of(Hook(ValueHookKind.Initialize, At(P("a"), L("i")))), null))),
        Block.Of(Set(L("b"), new NewArray(T, P("n"))),
            Loop(I(0), P("n"), new If(Fact(TypeFactKind.Initializes, T), Block.Of(Hook(ValueHookKind.Initialize, At(L("b"), L("i")))), null)),
            Loop(I(0), new Conditional(Lt(L("old"), P("n")), L("old"), P("n")), Hook(ValueHookKind.Assign, At(L("b"), L("i")), At(P("a"), L("i")))),
            Set(P("a"), L("b"))))), true);
Expr TrackedAt(Expr array, int index) => Field(At(array, I(index)), "Tracked", "n");
var keep = L("keep");
var ia = L("ia");
var resized = MakeModule("set-length", [.. hookFunctions, grow, MainOf([Var("a", new ArrayType(tracked)), Var("b", new ArrayType(tracked)), Var("keep", new ArrayType(tracked)),
        Var("ia", new ArrayType(HType.I32))],
    Set(a, new NewArray(tracked, I(2))),
    Do(Generic("Grow", tracked, a, I(4))),
    Fails(1, Ne(new ArrayLength(a), I(4))),
    Fails(2, Ne(Counted("inits"), I(2))),
    Fails(3, Ne(TrackedAt(a, 3), I(1))),
    Fails(4, Ne(TrackedAt(a, 1), I(0))),
    Set(b, new NewArray(tracked, I(2))),
    Set(TrackedAt(b, 0), I(5)),
    Set(keep, b),
    Do(Generic("Grow", tracked, b, I(3))),
    Fails(5, Ne(new ArrayLength(b), I(3))),
    Fails(6, Ne(Counted("inits"), I(5))),
    Fails(7, Ne(Counted("assigns"), I(2))),
    Fails(8, Ne(TrackedAt(b, 0), I(15))),
    Fails(9, Ne(TrackedAt(keep, 0), I(5))),
    Fails(10, Ne(TrackedAt(b, 2), I(1))),
    Fails(11, Ne(new ArrayLength(keep), I(2))),
    Set(ia, new NewArray(HType.I32, I(2))),
    Set(At(ia, I(1)), I(9)),
    Do(Generic("Grow", HType.I32, ia, I(3))),
    Fails(12, Ne(new ArrayLength(ia), I(3))),
    Fails(13, Ne(At(ia, I(1)), I(9))),
    Fails(14, Ne(Counted("finals"), I(0))),
    Set(a, Null), Set(b, Null), Set(keep, Null), Set(ia, Null),
    Fails(15, Ne(Counted("finals"), I(9))),
    Fails(16, Ne(Live, I(0))),
    Ret(I(42)))], []) with { Structs = hookedStructs, Globals = counters };
Expect(resized, 42, "a SetLength-like template over a struct with hooks, of an unshared array and of a shared one, and of ints");
var resizedSpecialized = Specializer.Specialize(resized).Module!;
Check(HasNode<Call>(Specialization(resizedSpecialized, "Grow[Tracked]")) && !HasNode<Call>(Specialization(resizedSpecialized, "Grow[i32]")),
    "Grow<T> calls the hooks for Tracked and none for int");

// 11. An array of a distinct type as a type argument (section 12.2 as amended on 2026-11-21 for TArray<T>; the draft's 12.10, item 8; TO-DO
//     "Platform: An Array of a Distinct Type as a Generic's Type Argument"): Pascal's TArray<TCount>, Unit.TCount[], beside TArray<Integer>,
//     i32[], has instantiations of its own, Box<T> and Cache<T>.count, a template's T[] at T := Unit.TCount the same as Unit.TCount[], and so
//     has an array of arrays; their values are i32[] (Box<T>.Get(), a new T[n] of Unit.TCount and of Unit.TCount[], an array as an object);
//     the arrays' entry T[] matches each, its global one for each element, filled with the element's kind; a type name of T[] at Unit.TCount
//     is Unit.TCount[]; and Box<{0:d}> names each by the entries, System.TArray<{0:d}> of the element's name.
var countArray = new ArrayType(tCount);
var countArrays = new ArrayType(countArray);
var ints = new ArrayType(HType.I32);
var arrayOfT = new ArrayType(T);
var ca = L("ca");
var bi = L("bi");
var bd = L("bd");
var nested = L("nested");
var distinctArrays = MakeModule("distinct-arrays", [.. library,
    InfoFill("$ti.Integer", L64(100)), InfoFill("$ti.TCount", L64(300)),
    InfoFill("$ti.Box<T>", Add(L64(400), Wide(Fact(TypeFactKind.Kind, T))), generic: true),
    InfoFill("$ti.Array<T>", Add(L64(600), Wide(Fact(TypeFactKind.Kind, T))), generic: true),
    StaticOf("InfoOf", [], voidPointer, [], Block.Of(Ret(Fact(TypeFactKind.TypeInfo, T))), true),
    StaticOf("KindOf", [], HType.I32, [], Block.Of(Ret(Fact(TypeFactKind.Kind, T))), true),
    StaticOf("FormOf", [], HType.I32, [], Block.Of(Ret(Fact(TypeFactKind.Form, T))), true),
    StaticOf("Read", [Param("p", voidPointer)], HType.I64, [], Block.Of(Ret(new Deref(new HConvert(P("p"), new PointerType(HType.I64))))), false),
    StaticOf("ArrayInfoOf", [], voidPointer, [], Block.Of(Ret(Fact(TypeFactKind.TypeInfo, arrayOfT))), true),
    StaticOf("ArrayName", [], HType.String, [], Block.Of(Ret(new NativeCompiler.Hnir.TypeName(arrayOfT))), true),
    StaticOf("Boxed", [Param("a", arrayOfT)], BoxOf(arrayOfT), [], Block.Of(Ret(NewBox(arrayOfT, P("a")))), true),
    StaticOf("BumpArrays", [], HType.Void, [], Block.Of(Set(Count(arrayOfT), Add(Count(arrayOfT), I(1)))), true),
    StaticOf("MakeArray", [Param("n", HType.I32)], arrayOfT, [], Block.Of(Ret(new NewArray(T, P("n")))), true),
    MainOf([Var("ca", ints), Var("ia", ints), Var("bc", BoxOf(countArray)), Var("bi", BoxOf(ints)), Var("bd", BoxOf(countArray)), Var("nested", new ArrayType(ints)), Var("o", HType.Object)],
        Fails(1, Ne(Counted("filled"), I(3))),
        Set(ca, Generic("MakeArray", tCount, I(3))),
        Set(At(ca, I(1)), I(20)),
        Set(ia, Generic("MakeArray", HType.I32, I(2))),
        Fails(2, Ne(new ArrayLength(ca), I(3))),
        Set(bc, NewBox(countArray, ca)),
        Set(bi, NewBox(ints, ia)),
        Set(bd, Generic("Boxed", tCount, ca)),
        Fails(3, Ne(At(Generic("Box<T>.Get()", countArray, bc), I(1)), I(20))),
        Fails(4, Ne(new ArrayLength(Generic("Box<T>.Get()", ints, bi)), I(2))),
        Fails(5, Not(Eq(new TypeNameOf(bc), Str("Box<System.TArray<Unit.TCount>>")))),
        Fails(6, Not(Eq(new TypeNameOf(bi), Str("Box<System.TArray<System.Integer>>")))),
        Fails(7, Not(Eq(new TypeNameOf(bd), Str("Box<System.TArray<Unit.TCount>>")))),
        // Cache<TArray<TCount>>.count apart from Cache<TArray<Integer>>.count, a template's T[] at Unit.TCount the first.
        Set(Count(countArray), I(5)),
        Set(Count(ints), I(7)),
        Do(Generic("BumpArrays", tCount)),
        Do(Generic("BumpArrays", tCount)),
        Do(Generic("BumpArrays", HType.I32)),
        Fails(8, Ne(Count(countArray), I(7))),
        Fails(9, Ne(Count(ints), I(8))),
        // Each array's information, the arrays' entry's global for its element, filled with the element's kind; the arrays' kind and form.
        Fails(10, Ne(Read(Generic("InfoOf", countArray)), L64(603))),
        Fails(11, Ne(Read(Generic("InfoOf", ints)), L64(601))),
        Fails(12, Eq(Generic("InfoOf", countArray), Generic("InfoOf", ints))),
        Fails(13, Ne(Generic("InfoOf", countArray), Generic("ArrayInfoOf", tCount))),
        Fails(14, Ne(Generic("InfoOf", ints), Generic("ArrayInfoOf", HType.I32))),
        Fails(15, Ne(Read(Generic("InfoOf", countArrays)), L64(608))),
        Fails(16, Ne(Generic("KindOf", countArray), I(8))),
        Fails(17, Ne(Generic("FormOf", countArray), I(TypeForms.Array))),
        Fails(18, Not(Eq(Generic("ArrayName", tCount), Str("Unit.TCount[]")))),
        Fails(19, Not(Eq(Generic("ArrayName", HType.I32), Str("System.Int32[]")))),
        Fails(20, Not(Eq(new NativeCompiler.Hnir.TypeName(countArrays), Str("Unit.TCount[][]")))),
        // An array of arrays: a new T[n] at Unit.TCount[] is an i32[][], Id<T> at Unit.TCount[][] its own; an array of Unit.TCount as an object.
        Set(nested, Generic("MakeArray", countArray, I(2))),
        Set(At(nested, I(0)), ca),
        Fails(21, Ne(At(At(Generic("Id<T>(T)", countArrays, nested), I(0)), I(1)), I(20))),
        Set(o, Generic("ToObject<T>(T)", countArray, ca)),
        Fails(22, Not(new TypeTest(o, ints))),
        Set(o, Null),
        new Free(bc), new Free(bi), new Free(bd),
        Set(ca, Null), Set(ia, Null), Set(nested, Null),
        Fails(23, Ne(Counted("filled"), I(3))),
        Fails(24, Ne(Live, I(0))),
        Ret(I(42)))],
    [.. classes.Select(k => k.Name == "Box<T>" ? k with { RuntimeName = "Box<{0:d}>" } : k)]) with
{
    Globals = [count, InfoGlobal("$ti.Integer"), InfoGlobal("$ti.TCount"), InfoGlobal("$ti.Box<T>", true), InfoGlobal("$ti.Array<T>", true), new Global("filled", HType.I32)],
    TypeInfos = [entries[0], entries[3], entries[5],
        new TypeInfoEntry(arrayOfT) { Global = "$ti.Array<T>", Kind = 8, Name = "System.TArray<{0:d}>", TypeParameters = [new TypeParameterDef("T")] }],
};
Expect(distinctArrays, 42, "TArray<TCount> and TArray<Integer> as two instantiations, a template's T[] at TCount the first, their values and their information");
var arraysSpecialized = Specializer.Specialize(distinctArrays).Module!;
Check(arraysSpecialized.Classes.Count(k => k.Name == "Box<T>[Unit.TCount[]]") == 1 && arraysSpecialized.Classes.Any(k => k.Name == "Box<T>[i32[]]")
    && arraysSpecialized.Classes.Single(k => k.Name == "Box<T>[Unit.TCount[]]").RuntimeName == "Box<System.TArray<Unit.TCount>>"
    && arraysSpecialized.Classes.Single(k => k.Name == "Box<T>[i32[]]").RuntimeName == "Box<System.TArray<System.Integer>>"
    && arraysSpecialized.Globals.Any(g => g.Name == "Cache<T>.count[Unit.TCount[]]") && arraysSpecialized.Globals.Any(g => g.Name == "Cache<T>.count[i32[]]")
    && new[] { "$ti.Array<T>[Unit.TCount]", "$ti.Array<T>[i32]", "$ti.Array<T>[Unit.TCount[]]" }.All(n => arraysSpecialized.Globals.Any(g => g.Name == n))
    && arraysSpecialized.Functions.Any(f => f.Name == "Id<T>(T)[Unit.TCount[][]]") && arraysSpecialized.Functions.Any(f => f.Name == "Box<T>.Get()[Unit.TCount[]]")
    && Specialization(arraysSpecialized, "MakeArray[Unit.TCount]").Return.Equals(ints) && Specialization(arraysSpecialized, "MakeArray[Unit.TCount[]]").Return.Equals(new ArrayType(ints))
    && Specialization(arraysSpecialized, "Boxed[Unit.TCount]").Parameters[0].Type.Equals(ints) && Specialization(arraysSpecialized, "Box<T>.Get()[Unit.TCount[]]").Return.Equals(ints)
    && !arraysSpecialized.Capabilities.Contains(Capabilities.GenericTemplates) && Verifier.Verify(arraysSpecialized).IsEmpty,
    "TArray<TCount>'s instantiations apart from TArray<Integer>'s, named by Unit.TCount[], their values i32[], none of it left after the pass: "
    + string.Join(", ", arraysSpecialized.Classes.Select(k => k.Name)) + "; " + string.Join("; ", Verifier.Verify(arraysSpecialized)));

// 12. A parameter passed in place where in memory (Parameter.InPlaceWhereInMemory; the draft's 12.10, item 9; TO-DO-PAS "Platform: A const
//     Parameter Passed in Place Where Its Type Lives in Memory, Resolved per Instance"), resolved by the closed type's layout, Windows x64's
//     rule: Look<T> tells whether its X is the caller's variable (its address the pointer P to it) and whether a change of that variable
//     through P during the call shows in X (its first byte V's). At i32 and at Pair (4 bytes) X is a copy (0); at Trio (12 bytes) it is the
//     caller's variable (3), a function's result a temporary of its own (0); Pass<T> passes its own X on, the caller's variable still at
//     Trio; Peek and PeekInt, functions that are not generic, are resolved alike, also in a module without templates. Sizes checks the
//     layout the rule reads (InPlaceParameters.Layout) against the backend's SizeOf.
var trio = new StructType("Trio");
var pair4 = new StructType("Pair");
ImmutableArray<StructDef> layouts =
[
    new StructDef("Trio", [new Field("a", HType.I32), new Field("b", HType.I32), new Field("c", HType.I32)]),
    new StructDef("Pair", [new Field("a", HType.I32)]),
    new StructDef("Odd", [new Field("a", HType.I8), new Field("b", HType.I64)]),
    new StructDef("Six", [new Field("a", HType.I8), new Field("b", HType.I16), new Field("c", HType.I8)]),
    new StructDef("Three", [new Field("bytes", new FixedBufferType(HType.U8, 3))]),
    new StructDef("Nested", [new Field("t", trio), new Field("o", HType.Bool), new Field("n", new NullableType(HType.I32))]),
    new StructDef("Empty", []),
];
var u8Pointer = new PointerType(HType.U8);
Expr FirstByte(Expr place) => new Deref(new HConvert(new HConvert(new AddressOf(place), voidPointer), u8Pointer));
Parameter InPlaceParam(string name, HType type) => new(name, type) { InPlaceWhereInMemory = true };
// 1 where X is at P, the caller's variable; 2 where V stored through P shows in X.
Block LookBody() => Block.Of(Set(L("same"), new Binary(BinaryOp.Eq, new AddressOf(P("x")), P("p"))), Set(new Deref(P("p")), P("v")),
    Ret(Add(new Conditional(L("same"), I(1), I(0)), new Conditional(Eq(FirstByte(P("x")), FirstByte(P("v"))), I(2), I(0)))));
Function Looking(string name, HType type, bool generic) =>
    StaticOf(name, [InPlaceParam("x", type), Param("p", new PointerType(type)), Param("v", type)], HType.I32, [Var("same", HType.Bool)], LookBody(), generic);
Expr LookAt(string function, HType? argument, Expr x, Expr p, Expr v) => argument is null ? new Call(function, [x, p, v]) : Generic(function, argument, x, p, v);
ImmutableArray<Function> lookers =
[
    Looking("Look", T, true),
    StaticOf("Pass", [InPlaceParam("x", T), Param("p", new PointerType(T)), Param("v", T)], HType.I32, [],
        Block.Of(Ret(Generic("Look", T, P("x"), P("p"), P("v")))), true),
    Looking("Peek", trio, false),
    Looking("PeekInt", HType.I32, false),
    StaticOf("MakeTrio", [], trio, [Var("t", trio)], Block.Of(Set(Field(L("t"), "Trio", "a"), I(1)), Ret(L("t"))), false),
];
ImmutableArray<Global> callers = [new Global("gi", HType.I32), new Global("gt", trio), new Global("gp", pair4)];
Expr G(string name) => new GlobalRef(name);
Expr AddressOfGlobal(string name) => new AddressOf(new GlobalRef(name));
Stmt[] Reset() => [Set(G("gi"), I(5)), Set(Field(G("gt"), "Trio", "a"), I(1)), Set(Field(G("gp"), "Pair", "a"), I(1))];
var inPlaceMain = MainOf([Var("vi", HType.I32), Var("vt", trio), Var("vp", pair4)], [
    Set(L("vi"), I(7)), Set(Field(L("vt"), "Trio", "a"), I(9)), Set(Field(L("vp"), "Pair", "a"), I(9)),
    .. Reset(), Fails(1, Ne(LookAt("Look", HType.I32, G("gi"), AddressOfGlobal("gi"), L("vi")), I(0))),
    .. Reset(), Fails(2, Ne(LookAt("Look", trio, G("gt"), AddressOfGlobal("gt"), L("vt")), I(3))),
    .. Reset(), Fails(3, Ne(LookAt("Look", pair4, G("gp"), AddressOfGlobal("gp"), L("vp")), I(0))),
    .. Reset(), Fails(4, Ne(LookAt("Look", trio, new Call("MakeTrio", []), AddressOfGlobal("gt"), L("vt")), I(0))),
    .. Reset(), Fails(5, Ne(LookAt("Pass", trio, G("gt"), AddressOfGlobal("gt"), L("vt")), I(3))),
    .. Reset(), Fails(6, Ne(LookAt("Pass", HType.I32, G("gi"), AddressOfGlobal("gi"), L("vi")), I(0))),
    .. Reset(), Fails(7, Ne(LookAt("Peek", null, G("gt"), AddressOfGlobal("gt"), L("vt")), I(3))),
    .. Reset(), Fails(8, Ne(LookAt("PeekInt", null, G("gi"), AddressOfGlobal("gi"), L("vi")), I(0))),
    Fails(9, Ne(Live, I(0))),
    Ret(I(42))]);
var inPlaceModule = MakeModule("in-place", [.. lookers, inPlaceMain], []) with { Structs = layouts, Globals = callers };
Expect(inPlaceModule, 42, "a parameter passed in place where in memory: a copy at i32 and at a struct of 4 bytes, the caller's variable at one of 12, a temporary for a result");
var inPlaceSpecialized = Specializer.Specialize(inPlaceModule).Module!;
Parameter Resolved(Module special, string function) => special.Functions.Single(f => f.Name == function).Parameters[0];
Check(Resolved(inPlaceSpecialized, "Look[Trio]") is { ByRef: true, InPlaceWhereInMemory: false } && Resolved(inPlaceSpecialized, "Look[i32]") is { ByRef: false, InPlaceWhereInMemory: false }
    && Resolved(inPlaceSpecialized, "Look[Pair]") is { ByRef: false } && Resolved(inPlaceSpecialized, "Pass[Trio]") is { ByRef: true } && Resolved(inPlaceSpecialized, "Peek") is { ByRef: true }
    && Resolved(inPlaceSpecialized, "PeekInt") is { ByRef: false } && !inPlaceSpecialized.Functions.Any(f => f.Parameters.Any(p => p.InPlaceWhereInMemory))
    && !inPlaceSpecialized.Capabilities.Contains(Capabilities.InPlaceParameters) && Verifier.Verify(inPlaceSpecialized).IsEmpty
    && Specialization(inPlaceSpecialized, "Main").Locals.Count(l => l.Name.StartsWith("$special", StringComparison.Ordinal) && l.Type.Equals(trio)) == 1,
    "each parameter passed in place where in memory resolved by its closed type, by reference at Trio, by value at i32 and Pair, in templates and in functions"
    + " that are not generic; a result passed through a temporary; none of the flags or the capability left: " + string.Join("; ", Verifier.Verify(inPlaceSpecialized))
    + "\n" + HnirText.Write(inPlaceSpecialized));
// Without templates: only the capability brings the module through the pass, which resolves its functions' parameters.
var closedMain = MainOf([Var("vi", HType.I32), Var("vt", trio)], [
    Set(L("vi"), I(7)), Set(Field(L("vt"), "Trio", "a"), I(9)),
    .. Reset(), Fails(1, Ne(LookAt("Peek", null, G("gt"), AddressOfGlobal("gt"), L("vt")), I(3))),
    .. Reset(), Fails(2, Ne(LookAt("PeekInt", null, G("gi"), AddressOfGlobal("gi"), L("vi")), I(0))),
    .. Reset(), Fails(3, Ne(LookAt("Peek", null, new Call("MakeTrio", []), AddressOfGlobal("gt"), L("vt")), I(0))),
    Ret(I(42))]);
var closedModule = MakeModule("in-place-closed", [.. lookers.Where(f => f.TypeParameters.IsEmpty), closedMain], []) with
{
    Structs = layouts, Globals = callers,
    Capabilities = [Capabilities.InPlaceParameters],
};
Expect(closedModule, 42, "a parameter passed in place where in memory in a module without templates, resolved by the pass as in one with them");
var closedSpecialized = Specializer.Specialize(closedModule).Module!;
Check(Resolved(closedSpecialized, "Peek") is { ByRef: true, InPlaceWhereInMemory: false } && Resolved(closedSpecialized, "PeekInt") is { ByRef: false, InPlaceWhereInMemory: false }
    && closedSpecialized.Capabilities.IsEmpty && Verifier.Verify(closedSpecialized).IsEmpty,
    "a module without templates whose functions have such parameters goes through the pass, which resolves them and drops the capability: "
    + string.Join("; ", Verifier.Verify(closedSpecialized)));
// The layout the rule reads, the backend's: each struct's size as SizeOf gives it in the program.
var structsByName = layouts.ToDictionary(d => d.Name);
(long Size, long Align) LayoutOf(StructType s) => InPlaceParameters.FieldsLayout(structsByName[s.Name].Fields, LayoutOf, _ => false);
bool HooksOf(StructType s) => InPlaceParameters.HasValueHooks(structsByName[s.Name], structsByName[s.Name].Fields, HooksOf);
bool RuleInPlace(HType type) => InPlaceParameters.InPlace(type, LayoutOf, _ => false, HooksOf);
var sizes = layouts.Select(d => (d.Name, Size: LayoutOf(new StructType(d.Name)).Size)).ToArray();
Expect(MakeModule("in-place-layouts", [MainOf([], [.. sizes.Select((s, k) => Fails(k + 1, Ne(new SizeOf(new StructType(s.Name)), I((int)s.Size)))), Ret(I(42))])], [])
    with { Structs = layouts }, 42, "the layout of each struct the rule reads is the backend's: " + string.Join(", ", sizes.Select(s => $"{s.Name} {s.Size}")));
Check(string.Join(" ", sizes.Select(s => s.Size)) == "12 4 16 6 3 24 0"
    && !RuleInPlace(HType.I32) && !RuleInPlace(HType.F64) && !RuleInPlace(HType.String) && !RuleInPlace(pair4) && RuleInPlace(trio)
    && RuleInPlace(new StructType("Six")) && RuleInPlace(new StructType("Three")) && RuleInPlace(new VectorType(HType.F32, 64)) && RuleInPlace(new StructType("Empty")),
    "the rule: by value where Windows x64 passes the value in a register (1, 2, 4 or 8 bytes, not a vector), in place otherwise: "
    + string.Join(" ", sizes.Select(s => s.Size)));

// A struct with value hooks (ATLAS DevTools' decision of 2026-11-29; the draft's 12.10, item 9; TO-DO-PAS "Native Pascal: A Small or Empty
// Custom Managed Record Through a Generic Procedural Type or a Template, as dcc64"): in place at every size but 0, by value at 0, as Delphi
// passes a const custom managed record. Look<T> and Pass<T> at Tracked (4 bytes, its three hooks) are given the caller's variable (3), and so
// are Look<T> at Keeper, 4 bytes holding a Tracked and naming no hook of its own, and at TPair<T>[i32], 8 bytes, whose definition names hooks
// its instantiation drops as empty (the variables both zero, a copy gives 2); Where<T> at Hollow, of no fields with a finalizer, is given a
// copy (0), at Tracked the caller's variable (1). The rule itself on the layouts' structs and on these.
var keeper = new StructType("Keeper");
var hollow = new StructType("Hollow");
ImmutableArray<StructDef> hookedLayouts =
[
    .. layouts, .. hookedStructs,
    new StructDef("Keeper", [new Field("t", tracked)]),
    new StructDef("Hollow", []) { Finalizer = "Hollow.Done" },
];
var whereLook = StaticOf("Where", [InPlaceParam("x", T), Param("p", new PointerType(T))], HType.I32, [],
    Block.Of(Ret(new Conditional(new Binary(BinaryOp.Eq, new AddressOf(P("x")), P("p")), I(1), I(0)))), true);
Expr TrackedN(Expr place) => Field(place, "Tracked", "n");
var hookedInPlaceMain = MainOf([Var("ta", tracked), Var("tb", tracked), Var("ka", keeper), Var("kb", keeper), Var("qa", PairOf(HType.I32)), Var("qb", PairOf(HType.I32)),
    Var("ha", hollow)], [
    Set(TrackedN(L("ta")), I(1)), Set(TrackedN(L("tb")), I(9)),
    Fails(1, Ne(LookAt("Look", tracked, L("ta"), new AddressOf(L("ta")), L("tb")), I(3))),
    Set(TrackedN(L("ta")), I(1)),
    Fails(2, Ne(LookAt("Pass", tracked, L("ta"), new AddressOf(L("ta")), L("tb")), I(3))),
    Set(TrackedN(Field(L("ka"), "Keeper", "t")), I(1)), Set(TrackedN(Field(L("kb"), "Keeper", "t")), I(9)),
    Fails(3, Ne(LookAt("Look", keeper, L("ka"), new AddressOf(L("ka")), L("kb")), I(3))),
    Fails(4, Ne(LookAt("Look", PairOf(HType.I32), L("qa"), new AddressOf(L("qa")), L("qb")), I(3))),
    Fails(5, Ne(Generic("Where", hollow, L("ha"), new AddressOf(L("ha"))), I(0))),
    Fails(6, Ne(Generic("Where", tracked, L("ta"), new AddressOf(L("ta"))), I(1))),
    Fails(7, Ne(Live, I(0))),
    Ret(I(42))]);
var hookedInPlaceModule = MakeModule("in-place-hooked", [.. lookers, .. hookFunctions, whereLook,
    StaticOf("Hollow.Done", [Ref("p", hollow)], HType.Void, [], Block.Of(Bump("finals")), false), hookedInPlaceMain], [])
    with { Structs = hookedLayouts, Globals = [.. callers, .. counters] };
Expect(hookedInPlaceModule, 42, "a struct with value hooks passed in place where in memory: the caller's variable at 4 bytes, at a holder of one and at a generic"
    + " struct whose definition names hooks, a copy at no bytes");
var hookedInPlaceSpecialized = Specializer.Specialize(hookedInPlaceModule).Module!;
var hookedByName = hookedLayouts.ToDictionary(d => d.Name);
bool HookedHooksOf(StructType s) => InPlaceParameters.HasValueHooks(hookedByName[s.Name], hookedByName[s.Name].Fields, HookedHooksOf);
(long Size, long Align) HookedLayoutOf(StructType s) => InPlaceParameters.FieldsLayout(hookedByName[s.Name].Fields, HookedLayoutOf, _ => false);
Check(Resolved(hookedInPlaceSpecialized, "Look[Tracked]") is { ByRef: true, InPlaceWhereInMemory: false } && Resolved(hookedInPlaceSpecialized, "Pass[Tracked]") is { ByRef: true }
    && Resolved(hookedInPlaceSpecialized, "Look[Keeper]") is { ByRef: true } && Resolved(hookedInPlaceSpecialized, "Look[TPair<T>[i32]]") is { ByRef: true }
    && Resolved(hookedInPlaceSpecialized, "Where[Hollow]") is { ByRef: false, InPlaceWhereInMemory: false } && Resolved(hookedInPlaceSpecialized, "Where[Tracked]") is { ByRef: true }
    && Verifier.Verify(hookedInPlaceSpecialized).IsEmpty
    && InPlaceParameters.InPlace(tracked, HookedLayoutOf, _ => false, HookedHooksOf) && InPlaceParameters.InPlace(keeper, HookedLayoutOf, _ => false, HookedHooksOf)
    && !InPlaceParameters.InPlace(hollow, HookedLayoutOf, _ => false, HookedHooksOf) && !InPlaceParameters.InPlace(pair4, HookedLayoutOf, _ => false, HookedHooksOf)
    && InPlaceParameters.InPlace(new DistinctType("Unit.TTracked", tracked), HookedLayoutOf, _ => false, HookedHooksOf)
    && !InPlaceParameters.InPlace(new DistinctType("Unit.THollow", hollow), HookedLayoutOf, _ => false, HookedHooksOf),
    "a struct with value hooks resolved in place at 4 bytes, at a holder and at a generic struct naming hooks, by value at no bytes, a distinct type over"
    + " one as the struct: " + string.Join("; ", Verifier.Verify(hookedInPlaceSpecialized)) + "\n" + HnirText.Write(hookedInPlaceSpecialized));

// Type information pruned again after specialization (the draft's 12.10; TO-DO-PAS "Platform: Type Information Pruned Again After
// Specialization"): InfoOf<T> asks an open type's information, so pruning keeps every entry's information (Pruning.Result.AskedOpenTypeInfo);
// its instances at int, Unit.TCount and Box<int> take three entries, the last a generic entry's instantiation. The driver prunes the
// specialized module again: the entries no instance took go, string's and double's, Unit.TSpot's, whose initializer asks double's
// information as a record's field's, and Unit.TShown's, whose initializer takes a published method's address, with that method and the
// helper only it calls, and the catch-all's helper; double's information, which the pass listed among the data initializers for
// Unit.TSpot's fact, goes from them too, so that three initializers run. The same program asking each type's information by closed
// facts is pruned once.
var spot = new StructType("Unit.TSpot");
var shown = new ClassType("Unit.TShown");
ImmutableArray<Function> askingFunctions =
[
    .. library,
    InfoFill("$ti.Integer", L64(100)), InfoFill("$ti.String", L64(200)), InfoFill("$ti.Double", L64(500)), InfoFill("$ti.TCount", L64(300)),
    InfoFill("$ti.Box<T>", Add(L64(400), Wide(Fact(TypeFactKind.Kind, T))), generic: true),
    InfoFill("$ti.Other<T>", Wide(new Call("OtherName", [])), generic: true),
    StaticOf("OtherName", [], HType.I32, [], Block.Of(Ret(I(900))), false),
    InfoFill("$ti.TSpot", Add(L64(800), Read(Fact(TypeFactKind.TypeInfo, HType.F64)))),
    StaticOf("$ti.TShown.Fill", [], HType.Void, [], Block.Of(Set(new GlobalRef("$ti.TShown"), L64(700)),
        Set(new GlobalRef("$published"), new FunctionAddress("Unit.TShown.Greet")), Bump("filled")), false),
    StaticOf("Unit.TShown.Greet", [], HType.I32, [], Block.Of(Ret(new Call("Unit.TShown.Greeting", []))), false),
    StaticOf("Unit.TShown.Greeting", [], HType.I32, [], Block.Of(Ret(I(7))), false),
    StaticOf("InfoOf", [], voidPointer, [], Block.Of(Ret(Fact(TypeFactKind.TypeInfo, T))), true),
    StaticOf("Read", [Param("p", voidPointer)], HType.I64, [], Block.Of(Ret(new Deref(new HConvert(P("p"), new PointerType(HType.I64))))), false),
];
Module Asking(string name, Func<HType, Expr> information) => MakeModule(name, [.. askingFunctions, MainOf([],
    Fails(1, Ne(Counted("filled"), I(3))),
    Fails(2, Ne(Read(information(HType.I32)), L64(100))),
    Fails(3, Ne(Read(information(tCount)), L64(300))),
    Fails(4, Ne(Read(information(BoxOf(HType.I32))), L64(401))),
    Fails(5, Ne(Live, I(0))),
    Ret(I(42)))], [.. classes, new ClassDef("Unit.TShown", null, [], [])]) with
{
    Structs = [new StructDef("Unit.TSpot", [new Field("X", HType.F64)])],
    Globals = [InfoGlobal("$ti.Integer"), InfoGlobal("$ti.String"), InfoGlobal("$ti.Double"), InfoGlobal("$ti.TCount"), InfoGlobal("$ti.TSpot"), InfoGlobal("$ti.TShown"),
        InfoGlobal("$ti.Box<T>", true), InfoGlobal("$ti.Other<T>", true), new Global("$published", voidPointer), new Global("filled", HType.I32)],
    TypeInfos = [entries[0], entries[1], entries[2], entries[3], new(spot) { Global = "$ti.TSpot", Kind = 7, Name = "Unit.TSpot" },
        new(shown) { Global = "$ti.TShown", Kind = 6, Name = "Unit.TShown" }, entries[5], .. catchAll],
};
var askingOpen = Asking("pruned-again", type => Generic("InfoOf", type));
var askingClosed = Asking("pruned-once", type => Fact(TypeFactKind.TypeInfo, type));
Expect(askingOpen, 42, "a template's open type information, its instances' entries alone filled");
Expect(askingClosed, 42, "closed facts of type information, their entries alone filled");
string[] untaken = ["$ti.String.Fill", "$ti.Double.Fill", "$ti.TSpot.Fill", "$ti.TShown.Fill", "Unit.TShown.Greet", "Unit.TShown.Greeting", "OtherName"];
string[] taken = ["$ti.Integer.Fill", "$ti.TCount.Fill", "$ti.Box<T>.Fill[i32]"];
bool Has(Module module, string function) => module.Functions.Any(f => f.Name == function);
string Kept(Module module) => string.Join(" ", untaken.Where(n => Has(module, n)));
var openFirst = Pruning.Run(askingOpen);
var closedFirst = Pruning.Run(askingClosed);
Check(openFirst.AskedOpenTypeInfo && untaken.All(n => Has(openFirst.Module, n)) && !closedFirst.AskedOpenTypeInfo && Kept(closedFirst.Module) == "",
    $"pruning notes a template's open type information, which keeps every entry's (kept: {Kept(openFirst.Module)}), and not closed facts, which keep their"
    + $" entries' alone (kept: {Kept(closedFirst.Module)})");
var openSpecialization = Specializer.Specialize(openFirst.Module);
var openSpecialized = openSpecialization.Module!;
var reachedInformation = string.Join(" ", openSpecialization.ReachedInformation.Select(r => r.Initializer + "@" + r.Global));
Check(new[] { "$ti.Double.Fill@$ti.Double", "$ti.Integer.Fill@$ti.Integer", "$ti.TCount.Fill@$ti.TCount", "$ti.Box<T>.Fill[i32]@$ti.Box<T>[i32]" }
        .All(r => openSpecialization.ReachedInformation.Any(p => p.Initializer + "@" + p.Global == r))
    && openSpecialized.DataInitializers.Contains("$ti.Double.Fill") && untaken.All(n => Has(openSpecialized, n)),
    $"the pass lists the information its facts reached with their globals, double's for Unit.TSpot's fact among it: {reachedInformation};"
    + $" data initializers {string.Join(" ", openSpecialized.DataInitializers)}");
var prunedAgain = Pruning.PruneSpecialized(openSpecialized, default, openSpecialization.ReachedInformation);
Check(Kept(prunedAgain) == "" && taken.All(n => Has(prunedAgain, n)) && prunedAgain.DataInitializers.Order(StringComparer.Ordinal).SequenceEqual(taken.Order(StringComparer.Ordinal))
    && new[] { "InfoOf[i32]", "InfoOf[Unit.TCount]", "InfoOf[Box<T>[i32]]" }.All(n => Has(prunedAgain, n))
    && new[] { "$ti.String", "$ti.Double", "$ti.TSpot", "$ti.TShown" }.All(n => prunedAgain.Globals.Single(g => g.Name == n).Initializer is null)
    && prunedAgain.Globals.Single(g => g.Name == "$ti.Integer").Initializer == "$ti.Integer.Fill" && Verifier.Verify(prunedAgain).IsEmpty,
    $"pruned again, the entries no instance took go with what only they kept (kept: {Kept(prunedAgain)}), the information the instances take stays,"
    + $" data initializers {string.Join(" ", prunedAgain.DataInitializers)}: " + string.Join("; ", Verifier.Verify(prunedAgain)));
var prunedAsRoots = Pruning.Prune(openSpecialized);
Check(Has(prunedAsRoots, "$ti.Double.Fill") && prunedAsRoots.DataInitializers.Contains("$ti.Double.Fill") && !Has(prunedAsRoots, "$ti.TSpot.Fill"),
    "pruned again with the data initializers as roots, double's information would stay for the fact of an entry that went");
List<string> Stages(Module module)
{
    var timings = new List<(string Stage, TimeSpan Time)>();
    var built = Driver.BuildExecutable(new PassThrough(module), new SourceModule(module.Name, [new SourceDocument(module.Name + ".hnir", "")]),
        Path.Combine(work, module.Name + "-stages.exe"), new DriverOptions { Timings = timings });
    return built.Succeeded ? [.. timings.Select(t => t.Stage)] : [.. built.Messages];
}
var openStages = Stages(askingOpen);
var closedStages = Stages(askingClosed);
Check(openStages.Contains("pruning after specialization") && closedStages.Contains("pruning") && !closedStages.Contains("pruning after specialization"),
    $"the driver prunes again after specialization only where pruning met an open type's information: {string.Join(", ", openStages)} | {string.Join(", ", closedStages)}");

// A delegate type's parameter passed in place where in memory (DelegateType.InPlaceWhereInMemory; the draft's 12.10, item 10; TO-DO-PAS "Platform:
// A Delegate Type's const Parameter Passed in Place Where in Memory"), resolved by the pass where it closes the type, by section 12's rule: Look<T>
// given as a delegate of Seen(T), whose X is passed so, and invoked from closed code and from a template (Through<T>, its own X passed on), at
// i32, Pair and Trio: X the caller's variable at Trio alone (its address, a change during the call), a result a temporary of its own; closed
// functions given to Seen at a closed type, Peek and PeekInt passed so, PeekRef by reference and PeekValue by value without the flag, as the rule
// passes Trio and i32; a generic class's virtual method through its slot, overridden; Node, a struct holding a delegate type of a parameter of
// itself passed so, laid out with the delegate one word; a module without templates. Delegate type arguments that differ only by the flag make
// one instantiation, Hold<T>'s and cell<T>'s. No flag and no capability left after the pass, whose verification would refuse one (NCP0043).
DelegateType Seen(HType type) => new([type, new PointerType(type), type], HType.I32) { InPlaceWhereInMemory = [true, false, false] };
var node = new StructType("Node");
var nodeVisit = new DelegateType([node], HType.I32) { InPlaceWhereInMemory = [true] };
var flaggedOne = new DelegateType([HType.I32], HType.I32) { InPlaceWhereInMemory = [true] };
var plainOne = new DelegateType([HType.I32], HType.I32);
var trioViewer = new ClassType("TrioViewer");
ClassType ViewerOf(HType argument) => new("Viewer<T>") { TypeArguments = [argument] };
// Look's body, its result and extra added.
Block SeeingBody(int extra) => Block.Of(Set(L("same"), new Binary(BinaryOp.Eq, new AddressOf(P("x")), P("p"))), Set(new Deref(P("p")), P("v")),
    Ret(Add(I(extra), Add(new Conditional(L("same"), I(1), I(0)), new Conditional(Eq(FirstByte(P("x")), FirstByte(P("v"))), I(2), I(0))))));
ImmutableArray<Parameter> SeeingParameters(HType type, Parameter x) => [x, Param("p", new PointerType(type)), Param("v", type)];
ImmutableArray<Function> seers =
[
    StaticOf("Through", SeeingParameters(T, InPlaceParam("x", T)), HType.I32, [Var("d", Seen(T))],
        Block.Of(Set(L("d"), new MakeDelegate("Look", null, Seen(T)) { TypeArguments = [T] }), Ret(new Invoke(L("d"), [P("x"), P("p"), P("v")]))), true),
    StaticOf("PeekRef", SeeingParameters(trio, new Parameter("x", trio) { ByRef = true }), HType.I32, [Var("same", HType.Bool)], SeeingBody(0), false),
    StaticOf("PeekValue", SeeingParameters(HType.I32, Param("x", HType.I32)), HType.I32, [Var("same", HType.Bool)], SeeingBody(0), false),
    StaticOf("Visit", [InPlaceParam("n", node)], HType.I32, [], Block.Of(Ret(Field(P("n"), "Node", "tag"))), false),
];
ImmutableArray<Function> viewers =
[
    new("Viewer<T>..ctor()", FunctionKind.Constructor, "Viewer<T>", [Param("this", ViewerOf(T))], HType.Void, [], Block.Of()),
    new("Viewer<T>.Look", FunctionKind.Virtual, "Viewer<T>", [Param("this", ViewerOf(T)), .. SeeingParameters(T, InPlaceParam("x", T))], HType.I32,
        [Var("same", HType.Bool)], SeeingBody(0)),
    new("TrioViewer..ctor()", FunctionKind.Constructor, "TrioViewer", [Param("this", trioViewer)], HType.Void, [],
        Block.Of(Do(new Call("Viewer<T>..ctor()", [P("this")]) { TypeArguments = [trio] }))),
    new("TrioViewer.Look", FunctionKind.Virtual, "TrioViewer", [Param("this", trioViewer), .. SeeingParameters(trio, InPlaceParam("x", trio))], HType.I32,
        [Var("same", HType.Bool)], SeeingBody(10)) { Overrides = "Viewer<T>.Look" },
];
ImmutableArray<ClassDef> viewerClasses =
[
    new ClassDef("Viewer<T>", null, [], []) { TypeParameters = [new TypeParameterDef("T")] },
    new ClassDef("TrioViewer", "Viewer<T>", [], []) { BaseTypeArguments = [trio] },
];
ImmutableArray<StructDef> seenStructs = [.. layouts, new StructDef("Node", [new Field("visit", nodeVisit), new Field("tag", HType.I32)])];
Expr Seeing(Expr d, Expr x, string global, Expr v) => new Invoke(d, [x, AddressOfGlobal(global), v]);
Expr MakeSeen(string function, HType type, HType? argument = null) =>
    new MakeDelegate(function, null, Seen(type)) { TypeArguments = argument is null ? [] : [argument] };
Expr Cell(HType argument) => new GlobalRef("cell") { TypeArguments = [argument] };
// The checks of a module with templates and of one without: Seeing's codes, 42 where all pass.
Stmt[] Starts() => [Set(L("vi"), I(7)), Set(Field(L("vt"), "Trio", "a"), I(9)), Set(Field(L("vp"), "Pair", "a"), I(9))];
ImmutableArray<Local> seeingLocals = [Var("vi", HType.I32), Var("vt", trio), Var("vp", pair4), Var("di", Seen(HType.I32)), Var("dt", Seen(trio)), Var("dp", Seen(pair4)),
    Var("vw", ViewerOf(trio)), Var("nd", node), Var("po", plainOne)];
Stmt[] Visits(int code) => [Set(Field(L("nd"), "Node", "tag"), I(5)), Set(Field(L("nd"), "Node", "visit"), new MakeDelegate("Visit", null, nodeVisit)),
    Fails(code, Ne(new Invoke(Field(L("nd"), "Node", "visit"), [L("nd")]), I(5)))];
var seeingTemplates = StaticOf("Seeing", [], HType.I32, seeingLocals, Block.Of([
    .. Starts(),
    Set(L("di"), MakeSeen("Look", HType.I32, HType.I32)), Set(L("dt"), MakeSeen("Look", trio, trio)), Set(L("dp"), MakeSeen("Look", pair4, pair4)),
    .. Reset(), Fails(1, Ne(Seeing(L("di"), G("gi"), "gi", L("vi")), I(0))),
    .. Reset(), Fails(2, Ne(Seeing(L("dt"), G("gt"), "gt", L("vt")), I(3))),
    .. Reset(), Fails(3, Ne(Seeing(L("dp"), G("gp"), "gp", L("vp")), I(0))),
    .. Reset(), Fails(4, Ne(Seeing(L("dt"), new Call("MakeTrio", []), "gt", L("vt")), I(0))),
    .. Reset(), Fails(5, Ne(LookAt("Through", trio, G("gt"), AddressOfGlobal("gt"), L("vt")), I(3))),
    .. Reset(), Fails(6, Ne(LookAt("Through", HType.I32, G("gi"), AddressOfGlobal("gi"), L("vi")), I(0))),
    .. Reset(), Fails(7, Ne(LookAt("Through", pair4, G("gp"), AddressOfGlobal("gp"), L("vp")), I(0))),
    Set(L("dt"), MakeSeen("Peek", trio)), .. Reset(), Fails(8, Ne(Seeing(L("dt"), G("gt"), "gt", L("vt")), I(3))),
    Set(L("di"), MakeSeen("PeekInt", HType.I32)), .. Reset(), Fails(9, Ne(Seeing(L("di"), G("gi"), "gi", L("vi")), I(0))),
    Set(L("dt"), MakeSeen("PeekRef", trio)), .. Reset(), Fails(10, Ne(Seeing(L("dt"), G("gt"), "gt", L("vt")), I(3))),
    Set(L("di"), MakeSeen("PeekValue", HType.I32)), .. Reset(), Fails(11, Ne(Seeing(L("di"), G("gi"), "gi", L("vi")), I(0))),
    Set(L("vw"), new New("TrioViewer", "TrioViewer..ctor()", [])),
    Set(L("dt"), new MakeDelegate("Viewer<T>.Look", L("vw"), Seen(trio)) { TypeArguments = [trio] }),
    .. Reset(), Fails(12, Ne(Seeing(L("dt"), G("gt"), "gt", L("vt")), I(13))),
    new Free(L("vw")),
    .. Visits(13),
    Set(Cell(flaggedOne), Generic("Hold", flaggedOne, new MakeDelegate("Twice", null, flaggedOne))),
    Fails(14, Ne(new Invoke(Generic("Hold", plainOne, Cell(plainOne)), [I(21)]), I(42))),
    Set(Cell(plainOne), Null),
    Ret(I(42))]), false);
Function SeeingMain() => MainOf([Var("r", HType.I32)], Set(L("r"), new Call("Seeing", [])), Fails(50, Ne(Live, I(0))), Ret(L("r")));
var seenModule = MakeModule("in-place-delegates", [.. lookers, .. seers, .. viewers,
    StaticOf("Hold", [Param("x", T)], T, [], Block.Of(Ret(P("x"))), true),
    StaticOf("Twice", [InPlaceParam("n", HType.I32)], HType.I32, [], Block.Of(Ret(Add(P("n"), P("n")))), false),
    seeingTemplates, SeeingMain()], viewerClasses) with
{
    Structs = seenStructs,
    Globals = [.. callers, new Global("cell", T) { TypeParameters = [new TypeParameterDef("T")] }],
};
Expect(seenModule, 42, "a delegate type's parameter passed in place where in memory: through Look's instances, a template, closed functions with and without the"
    + " flag, a virtual method, a struct holding a delegate of itself, the caller's variable at Trio alone, one instance for delegate types alike after the pass");
var seenSpecialized = Specializer.Specialize(seenModule).Module!;
var seenListing = HnirText.Write(seenSpecialized);
DelegateType LocalDelegate(string function, string local) => (DelegateType)Specialization(seenSpecialized, function).Locals.Single(l => l.Name == local).Type;
Check(LocalDelegate("Through[Trio]", "d") is { ByRef: [true, false, false], InPlaceWhereInMemory.IsEmpty: true }
    && LocalDelegate("Through[i32]", "d") is { ByRef.IsEmpty: true, InPlaceWhereInMemory.IsEmpty: true } && LocalDelegate("Through[Pair]", "d").ByRef.IsEmpty
    && LocalDelegate("Seeing", "dt").IsByRef(0) && !LocalDelegate("Seeing", "di").IsByRef(0)
    && seenSpecialized.Structs.Single(st => st.Name == "Node").Fields[0].Type is DelegateType { ByRef: [true] }
    && Specialization(seenSpecialized, "Twice").Parameters[0] is { ByRef: false, InPlaceWhereInMemory: false }
    && !seenListing.Contains("in-place-where-in-memory", StringComparison.Ordinal) && !seenSpecialized.Capabilities.Contains(Capabilities.InPlaceParameters)
    && Verifier.Verify(seenSpecialized).IsEmpty,
    "each delegate type's parameter passed in place where in memory resolved where the pass closes the type, by reference at Trio and at Node, by value at i32"
    + " and Pair; none of the flags or the capability left: " + string.Join("; ", Verifier.Verify(seenSpecialized)) + "\n" + seenListing);
Check(seenSpecialized.Functions.Count(f => f.Name.StartsWith("Hold[", StringComparison.Ordinal)) == 1 && Has(seenSpecialized, "Hold[delegate(i32) -> i32]")
    && seenSpecialized.Globals.Count(g => g.Name.StartsWith("cell[", StringComparison.Ordinal)) == 1 && seenSpecialized.Globals.Any(g => g.Name == "cell[delegate(i32) -> i32]"),
    "a template instantiated at delegate(in-place-where-in-memory i32) and at delegate(i32) is one instance, named by the resolved type: "
    + string.Join(", ", seenSpecialized.Functions.Where(f => f.Name.StartsWith("Hold", StringComparison.Ordinal)).Select(f => f.Name))
    + "; " + string.Join(", ", seenSpecialized.Globals.Where(g => g.Name.StartsWith("cell", StringComparison.Ordinal)).Select(g => g.Name)));
Check(Verifier.Verify(seenSpecialized with { Globals = [.. seenSpecialized.Globals, new Global("leftover", flaggedOne)] }).Any(e => e.Code == "NCP0043"),
    "a delegate type of a parameter passed in place where in memory left after the pass is refused (NCP0043)");
// A delegate type without the flag, every C# one, closes as it is, the same object (C#'s output unchanged).
Check(ReferenceEquals(Specialization(seenSpecialized, "Seeing").Locals.Single(l => l.Name == "po").Type, plainOne),
    "a delegate type without a parameter passed in place where in memory closes to itself, the same object");
// Without templates: the capability brings the module through the pass, which resolves its delegate types.
var seeingClosed = StaticOf("Seeing", [], HType.I32, seeingLocals.RemoveAll(l => l.Name == "vw"), Block.Of([
    .. Starts(),
    Set(L("dt"), MakeSeen("Peek", trio)), .. Reset(), Fails(1, Ne(Seeing(L("dt"), G("gt"), "gt", L("vt")), I(3))),
    Set(L("di"), MakeSeen("PeekInt", HType.I32)), .. Reset(), Fails(2, Ne(Seeing(L("di"), G("gi"), "gi", L("vi")), I(0))),
    Set(L("dt"), MakeSeen("PeekRef", trio)), .. Reset(), Fails(3, Ne(Seeing(L("dt"), G("gt"), "gt", L("vt")), I(3))),
    .. Reset(), Fails(4, Ne(Seeing(L("dt"), new Call("MakeTrio", []), "gt", L("vt")), I(0))),
    .. Visits(5),
    Ret(I(42))]), false);
var seenClosedModule = MakeModule("in-place-delegates-closed", [.. lookers.Where(f => f.TypeParameters.IsEmpty), .. seers.Where(f => f.TypeParameters.IsEmpty),
    seeingClosed, SeeingMain()], []) with
{
    Structs = seenStructs,
    Globals = callers,
    // Exceptions, which the lifetime lowering's ends of the delegates use.
    Capabilities = [Capabilities.InPlaceParameters, Capabilities.Delegates, Capabilities.Exceptions],
};
Expect(seenClosedModule, 42, "a delegate type's parameter passed in place where in memory in a module without templates, resolved by the pass as in one with them");
var seenClosedSpecialized = Specializer.Specialize(seenClosedModule).Module!;
Check(!HnirText.Write(seenClosedSpecialized).Contains("in-place-where-in-memory", StringComparison.Ordinal)
    && !seenClosedSpecialized.Capabilities.Contains(Capabilities.InPlaceParameters) && seenClosedSpecialized.Capabilities.Contains(Capabilities.Delegates)
    && Verifier.Verify(seenClosedSpecialized).IsEmpty,
    "a module without templates whose delegate types have such parameters goes through the pass, which resolves them and drops the capability: "
    + string.Join("; ", Verifier.Verify(seenClosedSpecialized)));

// Take of a template's T (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"): a template's result taken out of
// its local (TakeOf<T>, as Native Pascal returns a Result of T), and an element of its T[] taken (TakeAt<T>), at a class's reference, a string, an
// array, a struct with a counted field and an int. The pass closes each take's type with its place, and the lifetime lowering makes each a load
// and a store: each value counted once, the places cleared, nothing left alive.
var takenPair = new StructType("Pair");
var takenStrings = new ArrayType(HType.String);
Expr TakeOf(HType type, Expr value) => Generic("TakeOf<T>(T)", type, value);
Expr TakeAt(HType type, Expr array) => Generic("TakeAt<T>(T[])", type, array);
Expr PairText(Expr pair) => new FieldRef(pair, "Pair", "text");
Expr Or(Expr left, Expr right) => new Binary(BinaryOp.LogicalOr, left, right);
var takingModule = MakeModule("taken-results", [.. library,
    new("TakeOf<T>(T)", FunctionKind.Static, null, [Param("v", T)], T, [Var("x", T)], Block.Of(Set(L("x"), P("v")), Ret(new Take(L("x")))))
        { TypeParameters = [new TypeParameterDef("T")] },
    Over("TakeAt<T>(T[])", T, Block.Of(Ret(new Take(new ArrayElement(P("a"), I(0))))), Param("a", new ArrayType(T))),
    MainOf([Var("k", thing), Var("s", HType.String), Var("a", takenStrings), Var("p", takenPair), Var("q", takenPair), Var("n", HType.I32)],
        Set(L("k"), new New("Thing", "Thing..ctor()", [])),
        Fails(1, Ne(TakeOf(thing, L("k")), L("k"))),
        Set(L("s"), TakeOf(HType.String, Add(Str("ta"), Str("ken")))),
        Fails(2, Or(Ne(L("s"), Str("taken")), Ne(Live, I(1)))),
        Set(L("a"), new NewArray(HType.String, I(1))),
        Set(new ArrayElement(L("a"), I(0)), L("s")),
        Set(L("s"), Null),
        Set(L("s"), TakeAt(HType.String, L("a"))),
        Fails(3, Or(Ne(L("s"), Str("taken")), Ne(new ArrayElement(L("a"), I(0)), Null))),
        Fails(4, Ne(Live, I(2))),
        Set(L("a"), TakeOf(takenStrings, L("a"))),
        Fails(5, Or(Ne(new ArrayLength(L("a")), I(1)), Ne(Live, I(2)))),
        Set(PairText(L("p")), Add(Str("pa"), Str("ir"))),
        Set(new FieldRef(L("p"), "Pair", "n"), I(3)),
        Set(L("q"), TakeOf(takenPair, L("p"))),
        Fails(6, Or(Ne(PairText(L("q")), Str("pair")), Ne(new FieldRef(L("q"), "Pair", "n"), I(3)))),
        Fails(7, Or(Ne(PairText(L("p")), Str("pair")), Ne(Live, I(3)))),
        Set(L("n"), TakeOf(HType.I32, I(5))),
        Fails(8, Ne(L("n"), I(5))),
        Set(L("s"), Null), Set(L("a"), Null), Set(L("p"), new Default(takenPair)), Set(L("q"), new Default(takenPair)),
        new Free(L("k")),
        Fails(9, Ne(Live, I(0))),
        Ret(I(42)))], classes) with
{
    Structs = [new StructDef("Pair", [new Field("text", HType.String), new Field("n", HType.I32)])],
};
Expect(takingModule, 42, "a template's result of T taken out of its local and an element of its T[] taken, at a class, a string, an array, a struct and an int");
var takingSpecialized = Specializer.Specialize(takingModule).Module!;
var takingLowered = NativeCompiler.Lnir.LifetimeLowering.Lower(takingSpecialized, closed: true);
Check(Verifier.Verify(takingSpecialized).IsEmpty && new[] { "Thing", "string", "string[]", "Pair", "i32" }.All(t => HasNode<Take>(Specialization(takingSpecialized, $"TakeOf<T>(T)[{t}]")))
    && HasNode<Take>(Specialization(takingSpecialized, "TakeAt<T>(T[])[string]")) && !takingLowered.Functions.Any(HasNode<Take>) && Verifier.Verify(takingLowered).IsEmpty,
    "each instance takes its place, at its closed type, and the lifetime lowering leaves no take: " + string.Join("; ", Verifier.Verify(takingSpecialized))
    + string.Join("; ", Verifier.Verify(takingLowered)));

// A value hook a struct names no function for, in a sequence (TO-DO "Generics: A Value Hook a Struct Names No Function For, Dropped From a
// Sequence"): Sequenced<T> initializes and finalizes its local of T as statements of a sequence, SequencedTry<T> in a cleanup's body and finally
// in one, SequencedHeld<T> in a cleanup's finally that holds nothing else. At Ints, a struct of ints that names no hook, each hook is nothing and
// is dropped, where an empty block in a sequence fails the verification after specialization (NCP0019), and the cleanup whose finally comes out
// as nothing stands as its body's statement; at Tracked its Init and Done are called, which count in globals.
var intsStruct = new StructType("Ints");
Sequence SequenceIn(Module special, string name) => (Sequence)((Return)Specialization(special, name).Body.Statements.Single()).Value!;
var sequenceModule = MakeModule("hook-in-sequence", [.. hookFunctions,
    StaticOf("Sequenced", [], HType.I32, [Var("x", T)],
        Block.Of(Ret(new Sequence([Hook(ValueHookKind.Initialize, L("x")), Hook(ValueHookKind.Finalize, L("x"))], Counted("inits")))), true),
    StaticOf("SequencedTry", [], HType.I32, [Var("x", T)], Block.Of(Ret(new Sequence(
        [new Try(Block.Of(Hook(ValueHookKind.Initialize, L("x"))), [], Block.Of(Hook(ValueHookKind.Finalize, L("x")), Bump("cleanups")))], Counted("finals")))), true),
    StaticOf("SequencedHeld", [], HType.I32, [Var("x", T)], Block.Of(Ret(new Sequence(
        [new Try(Block.Of(Bump("cleanups")), [], Block.Of(Hook(ValueHookKind.Finalize, L("x"))))], Counted("cleanups")))), true),
    MainOf([],
        Fails(1, Ne(Generic("Sequenced", intsStruct), I(0))),
        Fails(2, Ne(Generic("Sequenced", tracked), I(1))),
        Fails(3, Ne(Counted("finals"), I(1))),
        Fails(4, Ne(Generic("SequencedTry", intsStruct), I(1))),
        Fails(5, Ne(Counted("cleanups"), I(1))),
        Fails(6, Ne(Generic("SequencedTry", tracked), I(2))),
        Fails(7, Ne(Add(Counted("inits"), Counted("cleanups")), I(4))),
        Fails(8, Ne(Generic("SequencedHeld", intsStruct), I(3))),
        Fails(9, Ne(Counted("finals"), I(2))),
        Fails(10, Ne(Generic("SequencedHeld", tracked), I(4))),
        Fails(11, Ne(Counted("finals"), I(3))),
        Ret(I(42)))], []) with
{
    Structs = [.. hookedStructs, new StructDef("Ints", [new Field("a", HType.I32), new Field("b", HType.I32)])],
    Globals = [.. counters, new Global("cleanups", HType.I32)],
};
Expect(sequenceModule, 42, "value hooks in a sequence and in cleanups in one, dropped at a struct that names none, Tracked's Init and Done called");
var sequenceSpecialized = Specializer.Specialize(sequenceModule).Module!;
Check(Verifier.Verify(sequenceSpecialized).IsEmpty && SequenceIn(sequenceSpecialized, "Sequenced[Ints]").Statements.IsEmpty
    && SequenceIn(sequenceSpecialized, "Sequenced[Tracked]").Statements.Length == 2
    && SequenceIn(sequenceSpecialized, "SequencedTry[Ints]").Statements.Single() is Try { Body.Statements.IsEmpty: true, Finally.Statements: [Assign] }
    && SequenceIn(sequenceSpecialized, "SequencedTry[Tracked]").Statements.Single() is Try { Body.Statements: [ExprStmt], Finally.Statements: [ExprStmt, Assign] }
    && SequenceIn(sequenceSpecialized, "SequencedHeld[Ints]").Statements is [Assign]
    && SequenceIn(sequenceSpecialized, "SequencedHeld[Tracked]").Statements.Single() is Try { Body.Statements: [Assign], Finally.Statements: [ExprStmt] },
    "a hook that is nothing dropped from a sequence and from a cleanup's body and finally in it, a cleanup whose finally is nothing its body's"
    + " statement, the verification after specialization passing: " + string.Join("; ", Verifier.Verify(sequenceSpecialized)));

// A delegate's code in a template whose parameter passed in place where in memory is of a type parameter (TO-DO "Generics: A Delegate's Code in a
// Template Whose In-Place Parameter Is of a Type Parameter"): Coded<T> makes two delegates of Look<T> of Seen(T), compares their codes, makes a
// delegate of the first's code and target and invokes it, at i32 and Pair (X a copy, 0) and at Trio (X the caller's variable, 3). The verifier takes
// both in the template; the pass closes the type, by reference at Trio and by value at i32 and Pair, as a delegate type of a closed one.
var coded = StaticOf("Coded", SeeingParameters(T, InPlaceParam("x", T)), HType.I32, [Var("d", Seen(T)), Var("e", Seen(T)), Var("h", Seen(T))], Block.Of(
    Set(L("d"), MakeSeen("Look", T, T)), Set(L("e"), MakeSeen("Look", T, T)),
    Fails(100, Ne(new DelegateCode(L("d")), new DelegateCode(L("e")))),
    Set(L("h"), new DelegateOf(new DelegateCode(L("d")), new DelegateTarget(L("d")), Seen(T))),
    Ret(new Invoke(L("h"), [P("x"), P("p"), P("v")]))), true);
var codedModule = MakeModule("delegate-code-in-place", [.. lookers, coded,
    MainOf([Var("vi", HType.I32), Var("vt", trio), Var("vp", pair4)], [
        .. Starts(),
        .. Reset(), Fails(1, Ne(LookAt("Coded", HType.I32, G("gi"), AddressOfGlobal("gi"), L("vi")), I(0))),
        .. Reset(), Fails(2, Ne(LookAt("Coded", trio, G("gt"), AddressOfGlobal("gt"), L("vt")), I(3))),
        .. Reset(), Fails(3, Ne(LookAt("Coded", pair4, G("gp"), AddressOfGlobal("gp"), L("vp")), I(0))),
        Fails(4, Ne(Live, I(0))),
        Ret(I(42))])], []) with { Structs = layouts, Globals = callers };
Expect(codedModule, 42, "a delegate's code taken, compared and made a delegate again in a template, of a delegate type whose parameter passed in place"
    + " where in memory is of T: X the caller's variable at Trio alone");
var codedSpecialized = Specializer.Specialize(codedModule).Module!;
Check(Verifier.Verify(codedSpecialized).IsEmpty && !HnirText.Write(codedSpecialized).Contains("in-place-where-in-memory", StringComparison.Ordinal)
    && Specialization(codedSpecialized, "Coded[Trio]").Locals.Single(l => l.Name == "h").Type is DelegateType { ByRef: [true, false, false], InPlaceWhereInMemory.IsEmpty: true }
    && Specialization(codedSpecialized, "Coded[i32]").Locals.Single(l => l.Name == "h").Type is DelegateType { ByRef.IsEmpty: true, InPlaceWhereInMemory.IsEmpty: true },
    "a delegate's code and a delegate of code and a target of a type parameter's in-place parameter closed by the pass, by reference at Trio, by value at"
    + " i32: " + string.Join("; ", Verifier.Verify(codedSpecialized)));

// A function's code whose parameter is passed in place where in memory (ATLAS DevTools' decision (a) of 2026-11-29; TO-DO-PAS "Native Pascal: A
// Template Method's Code, a Pointer Cast to a Generic Procedural Type and a TMethod's Method Pointer in Templates"): Targeting<T> takes the code of
// Targeted<T>, a static function that takes a target first and X passed so, with its own T (FunctionCode), makes a delegate of Seen(T) of it on no
// target (DelegateOf) and invokes it, at i32 and Pair (X a copy, 0) and at Trio (X the caller's variable, 3); Main takes it at Trio and at i32 too.
// The verifier takes it open and at an instance; the pass resolves Targeted's X by the rule that resolves Seen's, by reference at Trio alone.
var targeted = StaticOf("Targeted", [Param("target", voidPointer), .. SeeingParameters(T, InPlaceParam("x", T))], HType.I32, [Var("same", HType.Bool)],
    SeeingBody(0), true);
Expr TargetedOf(HType argument) => new DelegateOf(new FunctionCode("Targeted") { TypeArguments = [argument] }, new Default(voidPointer), Seen(argument));
var targeting = StaticOf("Targeting", SeeingParameters(T, InPlaceParam("x", T)), HType.I32, [Var("h", Seen(T))],
    Block.Of(Set(L("h"), TargetedOf(T)), Ret(new Invoke(L("h"), [P("x"), P("p"), P("v")]))), true);
var functionCodedModule = MakeModule("function-code-in-place", [.. lookers, targeted, targeting,
    MainOf([Var("vi", HType.I32), Var("vt", trio), Var("vp", pair4), Var("di", Seen(HType.I32)), Var("dt", Seen(trio))], [
        .. Starts(),
        .. Reset(), Fails(1, Ne(LookAt("Targeting", HType.I32, G("gi"), AddressOfGlobal("gi"), L("vi")), I(0))),
        .. Reset(), Fails(2, Ne(LookAt("Targeting", trio, G("gt"), AddressOfGlobal("gt"), L("vt")), I(3))),
        .. Reset(), Fails(3, Ne(LookAt("Targeting", pair4, G("gp"), AddressOfGlobal("gp"), L("vp")), I(0))),
        Set(L("dt"), TargetedOf(trio)), .. Reset(), Fails(4, Ne(Seeing(L("dt"), G("gt"), "gt", L("vt")), I(3))),
        Set(L("di"), TargetedOf(HType.I32)), .. Reset(), Fails(5, Ne(Seeing(L("di"), G("gi"), "gi", L("vi")), I(0))),
        Set(L("dt"), new Default(Seen(trio))), Set(L("di"), new Default(Seen(HType.I32))),
        Fails(6, Ne(Live, I(0))),
        Ret(I(42))])], []) with { Structs = layouts, Globals = callers };
Expect(functionCodedModule, 42, "a function's code whose parameter is passed in place where in memory, taken in a template and at an instance, made a delegate"
    + " and invoked: X the caller's variable at Trio alone");
var functionCodedSpecialized = Specializer.Specialize(functionCodedModule).Module!;
Check(Verifier.Verify(functionCodedSpecialized).IsEmpty && !HnirText.Write(functionCodedSpecialized).Contains("in-place-where-in-memory", StringComparison.Ordinal)
    && Specialization(functionCodedSpecialized, "Targeted[Trio]").Parameters[1] is { ByRef: true, InPlaceWhereInMemory: false }
    && Specialization(functionCodedSpecialized, "Targeted[i32]").Parameters[1] is { ByRef: false, InPlaceWhereInMemory: false }
    && Specialization(functionCodedSpecialized, "Targeted[Pair]").Parameters[1] is { ByRef: false, InPlaceWhereInMemory: false },
    "a function's code of a type parameter's in-place parameter resolved by the pass as the delegate type's, by reference at Trio, by value at i32 and"
    + " Pair: " + string.Join("; ", Verifier.Verify(functionCodedSpecialized)));

// NewThrough with InstanceOnly in a template (TO-DO-PAS "Native Pascal: TObject.NewInstance, an Object Made Without Its Constructor, as Delphi"):
// Blank<T> makes a Box<T> through a handle of Box<T> with it, Made<T> without. Each instance keeps its flag, its constructor closed as the
// handle's class constructs it, and runs at an int and a string: an object of the handle's class, its constructor run, nothing left alive.
ClassHandleType BoxHandle(HType argument) => new("Box<T>") { TypeArguments = [argument] };
Expr BoxHandleOf(HType argument) => new ClassHandle("Box<T>") { TypeArguments = [argument] };
Expr BoxValue(Expr box) => new FieldRef(box, "Box<T>", "value");
var blankModule = MakeModule("new-through-instance", [.. library,
    Over("Blank<T>(class)", boxOfT, Block.Of(Ret(new NewThrough(P("h"), "Box<T>..ctor(T)", [new Default(T)]) { InstanceOnly = true })), Param("h", BoxHandle(T))),
    Over("Made<T>(class)", boxOfT, Block.Of(Ret(new NewThrough(P("h"), "Box<T>..ctor(T)", [new Default(T)]))), Param("h", BoxHandle(T))),
    MainOf([Var("b", BoxOf(HType.I32)), Var("s", BoxOf(HType.String))],
        Set(b, Generic("Blank<T>(class)", HType.I32, BoxHandleOf(HType.I32))),
        Fails(1, Ne(BoxValue(b), I(0))),
        Fails(2, Ne(new VirtualCall("Box<T>.Kind()", [b]) { TypeArguments = [HType.I32] }, I(1))),
        new Free(b),
        Set(s, Generic("Blank<T>(class)", HType.String, BoxHandleOf(HType.String))),
        Fails(3, Ne(BoxValue(s), Null)),
        new Free(s),
        Set(b, Generic("Made<T>(class)", HType.I32, BoxHandleOf(HType.I32))),
        Fails(4, Ne(BoxValue(b), I(0))),
        new Free(b),
        Fails(5, Ne(Live, I(0))),
        Ret(I(42)))], classes);
Expect(blankModule, 42, "NewThrough with InstanceOnly and without it in templates, at an int and a string");
var blankSpecialized = Specializer.Specialize(blankModule).Module!;
static NewThrough? FirstThrough(object node) => node as NewThrough ?? Nodes.Children(node).Select(FirstThrough).FirstOrDefault(found => found is not null);
NewThrough? ThroughIn(string name) => FirstThrough(Specialization(blankSpecialized, name).Body);
Check(Verifier.Verify(blankSpecialized).IsEmpty && ThroughIn("Blank<T>(class)[i32]") is { InstanceOnly: true, Constructor: "Box<T>..ctor(T)[i32]" }
    && ThroughIn("Blank<T>(class)[string]") is { InstanceOnly: true, Constructor: "Box<T>..ctor(T)[string]" }
    && ThroughIn("Made<T>(class)[i32]") is { InstanceOnly: false, Constructor: "Box<T>..ctor(T)[i32]" },
    "each instance keeps its NewThrough's InstanceOnly, its constructor closed: " + string.Join("; ", Verifier.Verify(blankSpecialized))
    + " | " + string.Join(", ", new[] { "Blank<T>(class)[i32]", "Blank<T>(class)[string]", "Made<T>(class)[i32]" }.Select(f => $"{f}: {ThroughIn(f)}")));

// BeginInstance and EndInstance in templates (the object model draft, section 6.5, part A): Begun<T> begins a Box<T> through a handle of Box<T>
// in memory the allocator takes, Placed<T> in memory given, and Ended<T> ends a Box<T>'s fields, its memory kept. At an int and a string: the
// object is of the handle's class, its field zero, its VMT the class's; a string set in it is released by Free and by Ended<T>, whose memory the
// program then gives back to the heap; nothing is left alive. Each instance closes the handle's class.
ImmutableArray<Function> heap = [
    new("Heap.Process", FunctionKind.Static, null, [], voidPointer, [], Block.Of()) { ImportLibrary = "kernel32", ImportName = "GetProcessHeap" },
    new("Heap.Alloc", FunctionKind.Static, null, [Param("heap", voidPointer), Param("flags", HType.U32), Param("bytes", HType.U64)], voidPointer, [], Block.Of())
        { ImportLibrary = "kernel32", ImportName = "HeapAlloc" },
    new("Heap.Free", FunctionKind.Static, null, [Param("heap", voidPointer), Param("flags", HType.U32), Param("memory", voidPointer)], HType.I32, [], Block.Of())
        { ImportLibrary = "kernel32", ImportName = "HeapFree" }];
Expr HeapOf(HType argument) => new Call("Heap.Alloc", [new Call("Heap.Process", []), new Const(0u, HType.U32),
    new HConvert(new ClassHandleCall(ClassHandleOp.InstanceSize, [BoxHandleOf(argument)]), HType.U64)]);
Stmt GiveBack(Expr memory) => Do(new Call("Heap.Free", [new Call("Heap.Process", []), new Const(0u, HType.U32), memory]));
var beginModule = MakeModule("begin-instance", [.. library, .. heap,
    Over("Begun<T>(class)", boxOfT, Block.Of(Ret(new BeginInstance(P("h"), null))), Param("h", BoxHandle(T))),
    Over("Placed<T>(class,void*)", boxOfT, Block.Of(Ret(new BeginInstance(P("h"), P("p")))), Param("h", BoxHandle(T)), Param("p", voidPointer)),
    Over("Ended<T>(Box<T>)", HType.Void, Block.Of(new EndInstance(new HConvert(P("x"), boxOfT))), Param("x", boxOfT)),
    MainOf([Var("b", BoxOf(HType.I32)), Var("s", BoxOf(HType.String)), Var("p", voidPointer)],
        Set(b, Generic("Begun<T>(class)", HType.I32, BoxHandleOf(HType.I32))),
        Fails(1, Ne(BoxValue(b), I(0))),
        Fails(2, Ne(new VirtualCall("Box<T>.Kind()", [b]) { TypeArguments = [HType.I32] }, I(1))),
        new Free(b),
        Set(s, Generic("Begun<T>(class)", HType.String, BoxHandleOf(HType.String))),
        Fails(3, Ne(BoxValue(s), Null)),
        Set(BoxValue(s), Add(Str("a"), Str("b"))),
        Fails(4, Ne(Live, I(1))),
        new Free(s),
        Fails(5, Ne(Live, I(0))),
        Set(p, HeapOf(HType.String)),
        Set(s, Generic("Placed<T>(class,void*)", HType.String, BoxHandleOf(HType.String), p)),
        Fails(6, new Binary(BinaryOp.LogicalOr, Ne(new ClassOf(s), BoxHandleOf(HType.String)), Ne(BoxValue(s), Null))),
        Set(BoxValue(s), Add(Str("c"), Str("d"))),
        Fails(7, Ne(Live, I(1))),
        Do(Generic("Ended<T>(Box<T>)", HType.String, s)),
        Fails(8, new Binary(BinaryOp.LogicalOr, Ne(Live, I(0)), Ne(new ClassOf(s), BoxHandleOf(HType.String)))),
        GiveBack(p),
        Set(p, HeapOf(HType.I32)),
        Set(b, Generic("Placed<T>(class,void*)", HType.I32, BoxHandleOf(HType.I32), p)),
        Set(BoxValue(b), I(9)),
        Fails(9, Ne(Generic("Box<T>.Get()", HType.I32, b), I(9))),
        Do(Generic("Ended<T>(Box<T>)", HType.I32, b)),
        GiveBack(p),
        Fails(10, Ne(Live, I(0))),
        Ret(I(42)))], classes);
Expect(beginModule, 42, "BeginInstance in memory taken and given and EndInstance in templates, at an int and a string");
var beginSpecialized = Specializer.Specialize(beginModule).Module!;
static BeginInstance? FirstBegun(object node) => node as BeginInstance ?? Nodes.Children(node).Select(FirstBegun).FirstOrDefault(found => found is not null);
static EndInstance? FirstEnded(object node) => node as EndInstance ?? Nodes.Children(node).Select(FirstEnded).FirstOrDefault(found => found is not null);
HType? BegunType(string name) => FirstBegun(Specialization(beginSpecialized, name).Body) is not null ? Specialization(beginSpecialized, name).Parameters[0].Type : null;
Check(Verifier.Verify(beginSpecialized).IsEmpty && FirstBegun(Specialization(beginSpecialized, "Begun<T>(class)[i32]").Body) is { Memory: null }
    && BegunType("Begun<T>(class)[string]") is ClassHandleType { Class: "Box<T>[string]" } && BegunType("Begun<T>(class)[i32]") is ClassHandleType { Class: "Box<T>[i32]" }
    && FirstBegun(Specialization(beginSpecialized, "Placed<T>(class,void*)[string]").Body) is { Memory: ParamRef { Name: "p" } }
    && FirstEnded(Specialization(beginSpecialized, "Ended<T>(Box<T>)[string]").Body) is { Instance: HConvert { To: ClassType { Name: "Box<T>[string]" } } }
    && Specialization(beginSpecialized, "Ended<T>(Box<T>)[i32]").Parameters[0].Type is ClassType { Name: "Box<T>[i32]" },
    "each instance's BeginInstance and EndInstance close the handle's class and the object's: " + string.Join("; ", Verifier.Verify(beginSpecialized)));

// Results given per instance (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9; TO-DO "Platform: Results With Value Hooks
// Given by the Caller (HNIR Format 37, Object ABI 9)"): Copied<T> returns T through its ResultPlace, which the Assign hook writes, and returns
// without a value. At Tracked, a struct with hooks, its result is given: t2 := Copied(tv) gives it t2 itself, begun by Main, Tracked.Assign
// called on it once (n 1 + 10), no temporary begun or ended; at int its result is a value, the lowering's local of it returned.
var givenModule = MakeModule("given-results", [.. hookFunctions,
    StaticOf("Copied", [Param("v", T)], T, [], Block.Of(Hook(ValueHookKind.Assign, new ResultPlace(), P("v")), new Return(null)), true),
    MainOf([Var("tv", tracked), Var("t2", tracked)],
        Do(new Call("Tracked.Init", [L("tv")])), Do(new Call("Tracked.Init", [L("t2")])),
        Set(L("t2"), Generic("Copied", tracked, L("tv"))),
        Fails(1, Ne(Field(L("t2"), "Tracked", "n"), I(11))),
        Fails(2, Ne(Counted("assigns"), I(1))),
        Fails(3, Ne(Counted("inits"), I(2))),
        Fails(4, Ne(Generic("Copied", HType.I32, I(5)), I(5))),
        Do(new Call("Tracked.Done", [L("tv")])), Do(new Call("Tracked.Done", [L("t2")])),
        Fails(5, Ne(Counted("finals"), I(2))),
        Ret(I(42)))], []) with { Structs = hookedStructs, Globals = counters };
Expect(givenModule, 42, "a template's result of T given at a struct with hooks, the caller's variable itself, and a value at int");
var givenSpecialized = Specializer.Specialize(givenModule).Module!;
var givenLowered = NativeCompiler.Lnir.GivenResultsLowering.Lower(givenSpecialized);
Check(Verifier.Verify(givenLowered).IsEmpty && givenLowered.ResultsGiven
    && Specialization(givenSpecialized, "Copied[Tracked]").Return is StructType { Name: "Tracked" } && HasNode<ResultPlace>(Specialization(givenLowered, "Copied[Tracked]"))
    && Specialization(givenLowered, "Copied[Tracked]").Body.Statements[^1] is Return { Value: null }
    && !HasNode<ResultPlace>(Specialization(givenLowered, "Copied[i32]")) && Specialization(givenLowered, "Copied[i32]").Body.Statements[^1] is Return { Value: LocalRef }
    && Specialization(givenLowered, "Main").Body.Statements.Any(s => s is ExprStmt { Expression: GivenCall { Call: Call { Function: "Copied[Tracked]" }, Storage: LocalRef { Name: "t2" } } }),
    "each instance's result given or not by its type: Copied[Tracked] writes its caller's storage, given t2 itself, Copied[i32] returns its value: "
    + string.Join("; ", Verifier.Verify(givenLowered)) + "\n" + HnirText.Write(givenLowered));
// A template's parameter by value of T given a call itself, per instance (the lifetime draft's section 9.3): Regiven<T>(v, w) does
// v := Copied<T>(w), then gives v to its result by the Assign hook. At Tracked, Copied[Tracked] is given v itself (v's n w's 1 + 10), then
// t3's n v's + 10: two Assigns, no temporary begun or ended; at int, v is assigned the value.
var regivenModule = MakeModule("given-parameter", [.. hookFunctions,
    StaticOf("Copied", [Param("v", T)], T, [], Block.Of(Hook(ValueHookKind.Assign, new ResultPlace(), P("v")), new Return(null)), true),
    StaticOf("Regiven", [Param("v", T), Param("w", T)], T, [], Block.Of(
        Set(P("v"), Generic("Copied", T, P("w"))), Hook(ValueHookKind.Assign, new ResultPlace(), P("v")), new Return(null)), true),
    MainOf([Var("tv", tracked), Var("t2", tracked), Var("t3", tracked)],
        Do(new Call("Tracked.Init", [L("tv")])), Do(new Call("Tracked.Init", [L("t2")])), Do(new Call("Tracked.Init", [L("t3")])),
        Set(L("t3"), Generic("Regiven", tracked, L("tv"), L("t2"))),
        Fails(1, Ne(Field(L("t3"), "Tracked", "n"), I(21))),
        Fails(2, Ne(Counted("assigns"), I(2))),
        Fails(3, Ne(Counted("inits"), I(3))),
        Fails(4, Ne(Generic("Regiven", HType.I32, I(1), I(5)), I(5))),
        Do(new Call("Tracked.Done", [L("tv")])), Do(new Call("Tracked.Done", [L("t2")])), Do(new Call("Tracked.Done", [L("t3")])),
        Fails(5, Ne(Counted("finals"), I(3))),
        Ret(I(42)))], []) with { Structs = hookedStructs, Globals = counters };
Expect(regivenModule, 42, "a template's parameter by value of T given a call itself at a struct with hooks, assigned a value at int");
var regivenLowered = NativeCompiler.Lnir.GivenResultsLowering.Lower(Specializer.Specialize(regivenModule).Module!);
Check(Verifier.Verify(regivenLowered).IsEmpty
    && Specialization(regivenLowered, "Regiven[Tracked]").Locals.IsEmpty
    && Specialization(regivenLowered, "Regiven[Tracked]").Body.Statements[0] is ExprStmt { Expression: GivenCall { Call: Call { Function: "Copied[Tracked]" }, Storage: ParamRef { Name: "v" } } }
    && !HasNode<GivenCall>(Specialization(regivenLowered, "Regiven[i32]")),
    "each instance's parameter by value given or not by its type: Regiven[Tracked] gives Copied[Tracked] v itself, Regiven[i32] assigns v: "
    + string.Join("; ", Verifier.Verify(regivenLowered)) + "\n" + HnirText.Write(regivenLowered));

// SizeOf and FieldOffset folded in a template's condition (the draft's section 12.4; TO-DO "Generics: SizeOf and FieldOffset Folded in a
// Template's Condition"): Fits<T> calls Small where SizeOf(T) <= 8 and Large otherwise; Wider<T> the same where its size converted to an
// i64 is, as Native Pascal writes SizeOf(T) <= 8; Choose<T> gives 20 where SizeOf(T) > 8 and 10 otherwise, by a conditional; Aligned<T>
// calls Small where the field b of Duo<T>, an i8 and a T, begins at 4, and Large otherwise. At i32, at Pair (4 bytes) and at Trio (12
// bytes), and Aligned at i64 and i8 too, each instance keeps only the branch its type takes, no test left; the same in a module without
// generics.type-facts, as C#'s sizeof(T) and Unsafe.SizeOf<T>() are written.
var duoT = new StructType("Duo<T>") { TypeArguments = [T] };
ImmutableArray<StructDef> sizedStructs = [.. layouts, new StructDef("Duo<T>", [new Field("a", HType.I8), new Field("b", T)]) { TypeParameters = [new TypeParameterDef("T")] }];
Block Returns(string function) => Block.Of(Ret(new Call(function, [])));
Expr Compared(BinaryOp op, Expr left, int right) => new Binary(op, left, I(right));
ImmutableArray<Function> sizedTemplates =
[
    StaticOf("Small", [], HType.I32, [], Block.Of(Ret(I(1))), false),
    StaticOf("Large", [], HType.I32, [], Block.Of(Ret(I(2))), false),
    StaticOf("Fits", [], HType.I32, [], Block.Of(new If(Compared(BinaryOp.Le, new SizeOf(T), 8), Returns("Small"), Returns("Large"))), true),
    StaticOf("Wider", [], HType.I32, [], Block.Of(new If(new Binary(BinaryOp.Le, new HConvert(new SizeOf(T), HType.I64), L64(8)), Returns("Small"), Returns("Large"))), true),
    StaticOf("Choose", [], HType.I32, [], Block.Of(Ret(new Conditional(Compared(BinaryOp.Gt, new SizeOf(T), 8), I(20), I(10)))), true),
    StaticOf("Aligned", [], HType.I32, [], Block.Of(new If(Compared(BinaryOp.Eq, new FieldOffset(duoT, "b"), 4), Returns("Small"), Returns("Large"))), true),
];
var sizedModule = MakeModule("sizeof-folded", [.. sizedTemplates, MainOf([], [
    Fails(1, Ne(Generic("Fits", HType.I32), I(1))),
    Fails(2, Ne(Generic("Fits", pair4), I(1))),
    Fails(3, Ne(Generic("Fits", trio), I(2))),
    Fails(4, Ne(Generic("Choose", HType.I32), I(10))),
    Fails(5, Ne(Generic("Choose", pair4), I(10))),
    Fails(6, Ne(Generic("Choose", trio), I(20))),
    Fails(7, Ne(Generic("Aligned", HType.I32), I(1))),
    Fails(8, Ne(Generic("Aligned", trio), I(1))),
    Fails(9, Ne(Generic("Aligned", HType.I64), I(2))),
    Fails(10, Ne(Generic("Aligned", HType.I8), I(2))),
    Fails(11, Ne(Generic("Wider", HType.I32), I(1))),
    Fails(12, Ne(Generic("Wider", trio), I(2))),
    Ret(I(42))])], []) with { Structs = sizedStructs };
var sizedWithoutFacts = sizedModule with { Name = "sizeof-folded-without-facts", Capabilities = sizedModule.Capabilities.Remove(Capabilities.GenericTypeFacts) };
static bool CallsTo(object node, string function) => node is Call call && call.Function == function || Nodes.Children(node).Any(child => CallsTo(child, function));
foreach (var sizedOf in new[] { sizedModule, sizedWithoutFacts })
{
    Expect(sizedOf, 42, "a template choosing its code by SizeOf(T) and by FieldOffset of a struct of T, at i32, at a small and a large struct");
    var sizedSpecialized = Specializer.Specialize(sizedOf).Module!;
    Function Sized(string instance) => Specialization(sizedSpecialized, instance);
    // Only the branch taken: the call it makes and not the other's, and neither the test nor its type's query.
    bool Takes(string instance, string kept, string dropped) =>
        CallsTo(Sized(instance), kept) && !CallsTo(Sized(instance), dropped) && !HasNode<If>(Sized(instance)) && !HasNode<SizeOf>(Sized(instance)) && !HasNode<FieldOffset>(Sized(instance));
    Check(Takes("Fits[i32]", "Small", "Large") && Takes("Fits[Pair]", "Small", "Large") && Takes("Fits[Trio]", "Large", "Small")
        && Takes("Wider[i32]", "Small", "Large") && Takes("Wider[Trio]", "Large", "Small")
        && Sized("Choose[i32]").Body.Statements is [Return { Value: Const { Value: 10 } }] && Sized("Choose[Pair]").Body.Statements is [Return { Value: Const { Value: 10 } }]
        && Sized("Choose[Trio]").Body.Statements is [Return { Value: Const { Value: 20 } }]
        && Takes("Aligned[i32]", "Small", "Large") && Takes("Aligned[Trio]", "Small", "Large") && Takes("Aligned[i64]", "Large", "Small") && Takes("Aligned[i8]", "Large", "Small")
        && Verifier.Verify(sizedSpecialized).IsEmpty,
        $"{sizedOf.Name}: each instance specialized with only the branch its type's size or its field's offset takes, the test gone: "
        + string.Join("; ", Verifier.Verify(sizedSpecialized)) + "\n" + HnirText.Write(sizedSpecialized));
}

// The numbers folded are the backend's: Main gives each type's SizeOf, and each field's FieldOffset, twice, in an assignment, which the
// backend values, and in a condition, which the pass folds, each compared with its number on Windows x64 (failing with its number, or 1000
// more for the condition), over every kind of closed type: the primitives, pointers, references, a class handle, a delegate, an interface's
// reference and a COM one's, enums, nullables, vectors, and structs with a fixed buffer, nested, with value hooks, generic and empty; the
// fields of structs, and of classes: a generic class's, a derived class's, a generic derived class's and a counted class's, the
// descriptor word and the count before them. A field after a base's hidden field for a COM interface, which only the backend lays out, is
// left to it: its condition stays; and so do those of a size converted to a byte, which would wrap (Big's 300 bytes, 44, and Big2's 301,
// 45: two numbers the pass does not know are not equal).
var plainly = new InterfaceType("Plainly");
var marked = new InterfaceType("IMark");
ClassType ClassOf(string name, HType? argument = null) => argument is null ? new(name) : new(name) { TypeArguments = [argument] };
StructType DuoOf(HType argument) => new("Duo<T>") { TypeArguments = [argument] };
ImmutableArray<StructDef> laidStructs =
[
    .. sizedStructs, .. hookedStructs,
    new StructDef("Keeper", [new Field("t", tracked)]),
    new StructDef("Wide", [new Field("v", new VectorType(HType.I32, 128)), new Field("c", HType.I8)]),
    new StructDef("Mixed", [new Field("flag", HType.Bool), new Field("face", plainly), new Field("d", new FixedBufferType(HType.F64, 3)), new Field("e", new NullableType(HType.I8))]),
    new StructDef("Rows", [new Field("cells", new FixedBufferType(HType.I16, 5)), new Field("k", HType.F32)]),
    new StructDef("Com", [new Field("m", marked), new Field("b", HType.U8)]),
    new StructDef("Big", [new Field("bytes", new FixedBufferType(HType.U8, 300))]),
    new StructDef("Big2", [new Field("bytes", new FixedBufferType(HType.U8, 301))]),
];
ImmutableArray<ClassDef> laidClasses =
[
    .. classes,
    new ClassDef("Base8", null, [new Field("a", HType.I8)], []),
    new ClassDef("Deriv", "Base8", [new Field("w", HType.I64), new Field("z", HType.I32)], []),
    new ClassDef("Holder<T>", null, [new Field("flag", HType.Bool), new Field("item", T)], []) { TypeParameters = [new TypeParameterDef("T")] },
    new ClassDef("HolderKid<T>", "Holder<T>", [new Field("tail", HType.I8)], []) { TypeParameters = [new TypeParameterDef("T")], BaseTypeArguments = [T] },
    new ClassDef("Root", null, [], []),
    new ClassDef("Shared", "Root", [new Field("x", HType.I32)], []) { Counted = true },
    new ClassDef("Shared2", "Shared", [new Field("y", HType.I64)], []) { Counted = true },
    new ClassDef("ComBase", null, [new Field("b", HType.I64)], ["IMark"]),
    new ClassDef("ComKid", "ComBase", [new Field("d", HType.I32)], []),
];
(HType Type, int Size)[] laidSizes =
[
    (HType.Bool, 1), (HType.Char, 2), (HType.I8, 1), (HType.U8, 1), (HType.I16, 2), (HType.U16, 2), (HType.I32, 4), (HType.U32, 4), (HType.I64, 8),
    (HType.U64, 8), (HType.F32, 4), (HType.F64, 8), (HType.Primitive(PrimitiveKind.NInt), 8), (HType.Primitive(PrimitiveKind.NUInt), 8),
    (voidPointer, 8), (new PointerType(trio), 8), (HType.String, 8), (HType.Object, 8), (new ArrayType(HType.I32), 8), (ClassOf("Thing"), 8),
    (BoxOf(HType.I64), 8), (new ClassHandleType("Thing"), 8), (new DelegateType([HType.I32], HType.I32), 8), (plainly, 16), (marked, 8),
    (color, 4), (new EnumType("Unit.TSmall", (PrimitiveType)HType.U8), 1),
    (new NullableType(HType.I32), 8), (new NullableType(HType.F64), 16), (new NullableType(HType.Bool), 2), (new NullableType(trio), 16),
    (new VectorType(HType.F32, 64), 8), (new VectorType(HType.I32, 128), 16), (new VectorType(HType.U8, 128), 16), (new VectorType(HType.F64, 256), 32),
    (trio, 12), (pair4, 4), (new StructType("Odd"), 16), (new StructType("Six"), 6), (new StructType("Three"), 3), (new StructType("Nested"), 24),
    (new StructType("Empty"), 0), (tracked, 4), (keeper, 4), (PairOf(HType.I8), 2), (PairOf(trio), 24), (DuoOf(HType.I8), 2), (DuoOf(HType.I64), 16),
    (DuoOf(trio), 16), (new StructType("Wide"), 32), (new StructType("Mixed"), 56), (new StructType("Rows"), 16), (new StructType("Com"), 16),
];
(HType Type, string Field, int Offset)[] laidOffsets =
[
    (new StructType("Odd"), "b", 8), (new StructType("Six"), "b", 2), (new StructType("Six"), "c", 4), (new StructType("Nested"), "o", 12),
    (new StructType("Nested"), "n", 16), (new StructType("Three"), "bytes", 0), (keeper, "t", 0), (PairOf(HType.I8), "B", 1), (PairOf(trio), "B", 12),
    (DuoOf(HType.I64), "b", 8), (DuoOf(trio), "b", 4), (new StructType("Wide"), "c", 16), (new StructType("Mixed"), "face", 8),
    (new StructType("Mixed"), "d", 24), (new StructType("Mixed"), "e", 48), (new StructType("Rows"), "k", 12), (new StructType("Com"), "b", 8),
    (ClassOf("Thing"), "n", 8), (BoxOf(HType.I32), "value", 8), (intBox, "value", 8), (ClassOf("Base8"), "a", 8), (ClassOf("Deriv"), "a", 8),
    (ClassOf("Deriv"), "w", 16), (ClassOf("Deriv"), "z", 24), (ClassOf("Holder<T>", HType.I8), "item", 9), (ClassOf("Holder<T>", HType.I64), "item", 16),
    (ClassOf("Holder<T>", trio), "item", 12), (ClassOf("HolderKid<T>", HType.I64), "tail", 24), (ClassOf("HolderKid<T>", HType.I64), "item", 16),
    (ClassOf("Shared"), "x", 16), (ClassOf("Shared2"), "x", 16), (ClassOf("Shared2"), "y", 24), (ClassOf("ComBase"), "b", 8),
];
// ComKid's d, after ComBase's b and its hidden field for IMark: the backend's number, the condition not folded.
var comKidD = new FieldOffset(ClassOf("ComKid"), "d");
Expr AsByte(Expr value) => new HConvert(value, HType.U8);
var laidMain = MainOf([Var("n", HType.I32)], [
    .. laidSizes.SelectMany((e, k) => new[] { Set(L("n"), new SizeOf(e.Type)), Fails(k + 1, Ne(L("n"), I(e.Size))), Fails(k + 1001, Ne(new SizeOf(e.Type), I(e.Size))) }),
    .. laidOffsets.SelectMany((e, k) => new[] { Set(L("n"), new FieldOffset(e.Type, e.Field)), Fails(k + 101, Ne(L("n"), I(e.Offset))),
        Fails(k + 1101, Ne(new FieldOffset(e.Type, e.Field), I(e.Offset))) }),
    Set(L("n"), comKidD), Fails(201, Ne(L("n"), I(24))), Fails(1201, Ne(comKidD, I(24))),
    Fails(202, Ne(AsByte(new SizeOf(new StructType("Big"))), AsByte(I(44)))),
    Fails(203, Eq(AsByte(new SizeOf(new StructType("Big"))), AsByte(new SizeOf(new StructType("Big2"))))),
    Ret(I(42))]);
var laidModule = MakeModule("sizeof-layouts", [.. library, .. hookFunctions, laidMain], laidClasses) with
{
    Structs = laidStructs, Globals = counters,
    Interfaces = [new InterfaceDef("Plainly", []), new InterfaceDef("IMark", []) { ComId = "6A3F0C2E-1B7D-4E5A-9C3B-2D8E7F1A4B61" }],
};
Expect(laidModule, 42, "each kind of closed type's SizeOf and each field's FieldOffset folded as the backend values them (the failing check's number,"
    + " 1000 more where the pass folded another number)");
var laidSpecialized = Specializer.Specialize(laidModule).Module!;
var laidMainSpecialized = Specialization(laidSpecialized, "Main");
static IEnumerable<object> Under(object node) => Nodes.Children(node).SelectMany(child => Under(child).Prepend(child));
var laidConditions = Under(laidMainSpecialized.Body).OfType<If>().ToList();
Check(Verifier.Verify(laidSpecialized).IsEmpty && Under(laidMainSpecialized.Body).OfType<SizeOf>().Count() == laidSizes.Length + 3
    && Under(laidMainSpecialized.Body).OfType<FieldOffset>().Count() == laidOffsets.Length + 2
    && laidConditions.Count(c => HasNode<SizeOf>(c.Condition) || HasNode<FieldOffset>(c.Condition)) == 3
    && laidConditions.Any(c => c.Condition is Binary { Left: FieldOffset { Field: "d", Type: ClassType { Name: "ComKid" } } })
    && laidConditions.Any(c => c.Condition is Binary { Op: BinaryOp.Eq, Left: HConvert { Value: SizeOf }, Right: HConvert { Value: SizeOf } }),
    "every condition of a SizeOf or a FieldOffset folded but the one of a field after a base's hidden field for a COM interface and those of"
    + " sizes converted to a byte, which would wrap, the assignments left to the backend: " + string.Join("; ", Verifier.Verify(laidSpecialized))
    + "\n" + HnirText.Write(laidSpecialized));

// StoreUncounted in a generic template (Documents/architecture/uncounted-reference-store-v1-draft.md): specializes Pointer and Value
// across both counted (string) and non-counted (i32) type arguments, runs at -O0 and -O2 with 0 leaks.
{
    var writeRaw = Over("WriteRaw", HType.Void, Block.Of(new StoreUncounted(P("dst"), P("val")), new Return(null)),
        Param("dst", new PointerType(T)), Param("val", T));
    var storeGenMain = MainOf([Var("buf", new ArrayType(HType.U64)), Var("ps", new PointerType(HType.String)), Var("pi", new PointerType(HType.I32)),
        Var("s", HType.String), Var("copy", HType.String)],
        Set(L("buf"), new NewArray(HType.U64, I(4))),
        Set(L("ps"), new HConvert(new AddressOf(new ArrayElement(L("buf"), I(0))), new PointerType(HType.String))),
        Set(L("pi"), new HConvert(new AddressOf(new ArrayElement(L("buf"), I(2))), new PointerType(HType.I32))),
        Set(L("s"), Add(Str("gen"), Str("-raw"))),
        Do(Generic("WriteRaw", HType.String, L("ps"), L("s"))),
        Do(Generic("WriteRaw", HType.I32, L("pi"), I(42))),
        Set(L("copy"), new Deref(L("ps"))),
        Fails(1, Ne(L("copy"), Str("gen-raw"))),
        Fails(2, Ne(new Deref(L("pi")), I(42))),
        Set(L("buf"), Null), Set(L("s"), Null), Set(L("copy"), Null),
        Fails(3, Ne(Live, I(0))),
        Ret(I(42)));
    var storeGenModule = MakeModule("store-uncounted-generic", [writeRaw, storeGenMain], []);
    Expect(storeGenModule, 42, "StoreUncounted in a generic template specializes for string and i32 and runs with 0 leaks");
    var storeGenSpec = Specializer.Specialize(storeGenModule).Module!;
    Check(Verifier.Verify(storeGenSpec).IsEmpty && storeGenSpec.Functions.Any(f => f.Name == "WriteRaw[string]")
        && storeGenSpec.Functions.Any(f => f.Name == "WriteRaw[i32]"),
        "generic StoreUncounted specializes cleanly: " + string.Join("; ", Verifier.Verify(storeGenSpec)));
}

// Generic struct with StructDef.Alignment = 16: preserved across specialization and enforced natively.
{
    var alignedGen = new StructDef("AlignedBox<T>", [new Field("v", T)]) { TypeParameters = [new TypeParameterDef("T")], Alignment = 16 };
    var alignedU8 = new StructType("AlignedBox<T>") { TypeArguments = [HType.U8] };
    var alignedI64 = new StructType("AlignedBox<T>") { TypeArguments = [HType.I64] };
    var holderClass = new ClassType("AlignedHolder");
    var holderDef = new ClassDef("AlignedHolder", null, [new Field("b", HType.U8), new Field("a", alignedU8)], []);
    var holderCtor = new Function("AlignedHolder..ctor()", FunctionKind.Constructor, "AlignedHolder", [Param("this", holderClass)], HType.Void, [], Block.Of());
    Expr AddrMod16(Expr place) => new Binary(BinaryOp.Rem, new HConvert(new AddressOf(place), HType.U64), new Const(16UL, HType.U64));
    var alignMain = MainOf([Var("b", HType.U8), Var("u", alignedU8), Var("w", alignedI64), Var("h", holderClass), Var("arr", new ArrayType(alignedU8))],
        Set(L("b"), new Const((byte)1, HType.U8)),
        Set(L("h"), new New("AlignedHolder", "AlignedHolder..ctor()", [])),
        Set(L("arr"), new NewArray(alignedU8, I(3))),
        Fails(1, Ne(new SizeOf(alignedU8), I(16))),
        Fails(2, Ne(new SizeOf(alignedI64), I(16))),
        Fails(3, Ne(AddrMod16(L("u")), new Const(0UL, HType.U64))),
        Fails(4, Ne(AddrMod16(L("w")), new Const(0UL, HType.U64))),
        Fails(5, Ne(AddrMod16(new GlobalRef("gU8")), new Const(0UL, HType.U64))),
        Fails(6, Ne(AddrMod16(new FieldRef(L("h"), "AlignedHolder", "a")), new Const(0UL, HType.U64))),
        Fails(7, Ne(AddrMod16(new ArrayElement(L("arr"), I(0))), new Const(0UL, HType.U64))),
        Fails(8, Ne(AddrMod16(new ArrayElement(L("arr"), I(1))), new Const(0UL, HType.U64))),
        Fails(9, Ne(AddrMod16(new ArrayElement(L("arr"), I(2))), new Const(0UL, HType.U64))),
        new Free(L("h")),
        Set(L("arr"), Null),
        Fails(10, Ne(Live, I(0))),
        Ret(I(42)));
    var alignMod = new Module("generic-struct-alignment", "hnir-test", Verifier.PlatformContract, Verifier.PlatformCapabilities,
        [holderDef], [alignedGen], [], [holderCtor, alignMain])
    { EntryPoint = "Main", Globals = [new Global("gB", HType.U8), new Global("gU8", alignedU8)] };
    var alignSpec = Specializer.Specialize(alignMod).Module!;
    Check(Verifier.Verify(alignSpec).IsEmpty
        && alignSpec.Structs.Any(s => s.Name == "AlignedBox<T>[u8]" && s.Alignment == 16)
        && alignSpec.Structs.Any(s => s.Name == "AlignedBox<T>[i64]" && s.Alignment == 16),
        "generic StructDef.Alignment is preserved on specialized structs");
    Expect(alignMod, 42, "specialized aligned structs are 16-byte aligned on stack, globals, classes and dynamic arrays");
}

// Generic template implementations of imported interfaces in a client linked against shared DLLs: a made generic class from
// an imported library (such as List<T> from NativeCore.nlib) is compiled into the client (neither in ownFunctions nor in
// importedFunctions), so its implementation of an imported interface slot must stay alive (not FailFast-stubbed) even when
// the client never calls that interface slot directly, while non-generic imported implementations stay stubbed and unused
// client-only interface implementations stay stubbed.
{
    var tp = new TypeParameterDef("T");
    var tpType = new TypeParameterType("T");
    var genericBox = new ClassType("CoreBox<T>") { TypeArguments = [tpType] };
    var iExternal = new InterfaceType("IExternal");
    var iClientOnly = new InterfaceType("IClientOnly");
    var importedClass = new ClassType("ImportedThing");
    var clientClass = new ClassType("ClientThing");
    var module = new Module("shared-client-generic-impls", "hnir-test", Verifier.PlatformContract, Verifier.PlatformCapabilities,
        [
            new ClassDef("CoreBox<T>", null, [new Field("Item", tpType)], ["IExternal"])
            {
                TypeParameters = [tp],
                Implementations = [new Implementation("IExternal.Read", "CoreBox<T>.Read")],
            },
            new ClassDef("ImportedThing", null, [], ["IExternal"])
            {
                Implementations = [new Implementation("IExternal.Read", "ImportedThing.Read")],
            },
            new ClassDef("ClientThing", null, [], ["IClientOnly"])
            {
                Implementations = [new Implementation("IClientOnly.Ping", "ClientThing.Ping")],
            },
        ],
        [],
        [
            new InterfaceDef("IExternal", ["IExternal.Read"]),
            new InterfaceDef("IClientOnly", ["IClientOnly.Ping"]),
        ],
        [
            new Function("IExternal.Read", FunctionKind.Virtual, "IExternal", [Param("this", iExternal)], HType.I32, [], Block.Of()) { IsAbstract = true },
            new Function("IClientOnly.Ping", FunctionKind.Virtual, "IClientOnly", [Param("this", iClientOnly)], HType.I32, [], Block.Of()) { IsAbstract = true },
            new Function("CoreBox<T>.ctor", FunctionKind.Constructor, "CoreBox<T>", [Param("this", genericBox), Param("v", tpType)], HType.Void, [],
                Block.Of(Set(new FieldRef(P("this"), "CoreBox<T>", "Item"), P("v")))),
            new Function("CoreBox<T>.Read", FunctionKind.Instance, "CoreBox<T>", [Param("this", genericBox)], HType.I32, [],
                Block.Of(Ret(I(7)))),
            new Function("ImportedThing.ctor", FunctionKind.Constructor, "ImportedThing", [Param("this", importedClass)], HType.Void, [], Block.Of()),
            new Function("ImportedThing.Read", FunctionKind.Instance, "ImportedThing", [Param("this", importedClass)], HType.I32, [], Block.Of(Ret(I(9)))),
            new Function("ClientThing.ctor", FunctionKind.Constructor, "ClientThing", [Param("this", clientClass)], HType.Void, [], Block.Of()),
            new Function("ClientThing.Ping", FunctionKind.Instance, "ClientThing", [Param("this", clientClass)], HType.I32, [], Block.Of(Ret(I(11)))),
            MainOf([],
                Do(new New("CoreBox<T>", "CoreBox<T>.ctor", [I(1)]) { TypeArguments = [HType.I32] }),
                Do(new New("ImportedThing", "ImportedThing.ctor", [])),
                Do(new New("ClientThing", "ClientThing.ctor", [])),
                Ret(I(0))),
        ]) { EntryPoint = "Main" };
    ImmutableArray<string> own = ["Main", "ClientThing.ctor", "ClientThing.Ping", "IClientOnly.Ping"];
    var imported = new HashSet<string>(StringComparer.Ordinal) { "ImportedThing.ctor", "ImportedThing.Read", "IExternal.Read" };
    var pruned = Pruning.Run(module, ownFunctions: own, importedFunctions: imported).Module;
    bool IsStub(string name) => pruned.Functions.Single(f => f.Name == name).Body.Statements.Any(s => s is FailFast);
    Check(!IsStub("CoreBox<T>.Read") && IsStub("ImportedThing.Read") && IsStub("ClientThing.Ping") && Verifier.Verify(pruned).IsEmpty,
        $"shared-client generic implementation of imported interface stays live while imported non-generic and unused client-only implementations stay stubbed: "
        + $"CoreBox={IsStub("CoreBox<T>.Read")} Imported={IsStub("ImportedThing.Read")} ClientOnly={IsStub("ClientThing.Ping")}");
}

if (failures > 0)
{
    Console.Error.WriteLine($"FAIL: {failures} of {checks} checks failed");
    return 1;
}
Console.WriteLine($"PASS: {checks} checks: generic templates specialized, run at -O0 and -O2, without leaks; runaway instantiation refused, constrained calls resolved, on int too;"
    + " value hooks, type facts, type information, distinct types, described names, instantiations' addresses and code, a SetLength-like template,"
    + " arrays of a distinct type, parameters passed in place where in memory, structs with value hooks passed in place at every size but 0,"
    + " type information pruned again after specialization,"
    + " delegate types' parameters passed in place where in memory, results of T taken, value hooks a struct names no function for dropped from a sequence,"
    + " a delegate's code in a template of a type parameter's in-place parameter, a function's code of one, NewThrough's InstanceOnly kept,"
    + " BeginInstance and EndInstance, results of T given per instance,"
    + " a parameter by value of T given a call itself per instance");
return 0;

sealed class PassThrough(Module module) : ILanguageFrontend
{
    public FrontendDescriptor Descriptor { get; } = new("hnir-test", "hnir", Verifier.PlatformContract, module.Capabilities);
    public FrontendResult Compile(SourceModule sources, FrontendOptions options) => new(module, []);
}

/// <summary>Shorthands for building the test programs.</summary>
static class Build
{
    public static LocalRef L(string name) => new(name);
    public static ParamRef P(string name) => new(name);
    public static Const I(int value) => new(value, HType.I32);
    public static Const Str(string value) => new(value, HType.String);
    public static readonly Const Null = new(null, HType.Null);
    public static readonly LiveObjects Live = new();
    public static Expr Add(Expr left, Expr right) => new Binary(BinaryOp.Add, left, right);
    public static Expr Eq(Expr left, Expr right) => new Binary(BinaryOp.Eq, left, right);
    public static Expr Ne(Expr left, Expr right) => new Binary(BinaryOp.Ne, left, right);
    public static Stmt Do(Expr e) => new ExprStmt(e);
    public static Stmt Set(Expr target, Expr value) => new Assign(target, value);
    public static Stmt Ret(Expr value) => new Return(value);
    /// <summary>if (condition) return code;</summary>
    public static Stmt Fails(int code, Expr condition) => new If(condition, Block.Of(Ret(I(code))), null);
    public static Local Var(string name, HType type) => new(name, type);
    public static Parameter Param(string name, HType type) => new(name, type);
    public static ClassType BoxOf(HType argument) => new("Box<T>") { TypeArguments = [argument] };

    /// <summary>A static function over one type parameter T, with the constraints given.</summary>
    public static Function Over(string name, HType ret, Block body, params Parameter[] parameters) => Over(name, ret, body, TypeParameterConstraints.None, parameters);
    public static Function Over(string name, HType ret, Block body, TypeParameterConstraints constraints, params Parameter[] parameters) =>
        new(name, FunctionKind.Static, null, [.. parameters], ret, [], body) { TypeParameters = [new TypeParameterDef("T") { Constraints = constraints }] };

    public static Function MainOf(ImmutableArray<Local> locals, params Stmt[] body) =>
        new("Main", FunctionKind.Static, null, [], HType.I32, locals, Block.Of(body));

    public static Module MakeModule(string name, ImmutableArray<Function> functions, ImmutableArray<ClassDef> classes) =>
        new(name, "hnir-test", Verifier.PlatformContract, Verifier.PlatformCapabilities, classes, [], [], functions) { EntryPoint = "Main" };
}
