// Checks of the HNIR verifier (TO-DO "M2A: First HNIR Projects and Verifier"): a hand-built valid module must
// verify, each malformed variant must be rejected with its NCP code, and the HNIR assembly must not reference
// Roslyn or any frontend (invariant 11). Returns 1 if any check fails.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;

int checks = 0, failures = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok) { failures++; Console.Error.WriteLine("CHECK failed: " + what); }
}

void Rejects(Module module, string code, string what)
{
    var errors = Verifier.Verify(module);
    Check(errors.Any(e => e.Code == code), $"{what}: expected {code}, got [{string.Join("; ", errors)}]");
}

var valid = Samples.Counter();
var validErrors = Verifier.Verify(valid);
Check(validErrors.IsEmpty, "the Counter module verifies: " + string.Join("; ", validErrors));

// NCP0001: contract versions (1.0 while the platform is in development; Documents/architecture/frontend-contract-v1-draft.md,
// section 3.1).
Check(Verifier.PlatformContract == new ContractVersion(1, 0), "the platform implements contract 1.0");
Check(Verifier.IsCompatible(new ContractVersion(1, 0)), "contract 1.0 is compatible");
Check(!Verifier.IsCompatible(new ContractVersion(2, 0)), "contract 2.0 (newer major) is rejected");
Check(!Verifier.IsCompatible(new ContractVersion(1, 1)), "contract 1.1 (newer minor) is rejected");
Check(!Verifier.IsCompatible(new ContractVersion(0, 9)), "contract 0.9 (older major) is rejected");
Rejects(valid with { Contract = new ContractVersion(2, 0) }, "NCP0001", "a module with contract 2.0");
Rejects(valid with { Contract = new ContractVersion(0, 9) }, "NCP0001", "a module with contract 0.9");

// NCP0002: capabilities must be provided by the platform and declared when used.
Rejects(valid with { Capabilities = valid.Capabilities.Add("gc.tracing") }, "NCP0002", "an unknown capability");
Rejects(valid with { Capabilities = valid.Capabilities.Remove(Capabilities.OwnershipFree) }, "NCP0002", "Free used without its capability");

// NCP0003: duplicate names.
Rejects(valid with { Functions = valid.Functions.Add(valid.Functions[0]) }, "NCP0003", "a duplicate function");

// NCP0004 / NCP0005: unknown types and base classes.
Rejects(valid with { Classes = [valid.Classes[0] with { Fields = [new Field("x", new ClassType("Missing"))] }] }, "NCP0004", "a field of an unknown class");
Rejects(valid with { Classes = [valid.Classes[0] with { Base = "Missing" }] }, "NCP0005", "an unknown base class");
Rejects(valid with { Classes = [valid.Classes[0] with { Base = "Counter" }] }, "NCP0005", "a class that is its own base");

// Function-level defects: each replaces Main's body.
Module WithMain(Block body, ImmutableArray<Local>? locals = null) => valid with
{
    Functions = valid.Functions.Select(f => f.Name == "Main" ? f with { Body = body, Locals = locals ?? f.Locals } : f).ToImmutableArray(),
};
var c = new LocalRef("c");
Rejects(WithMain(Block.Of(new Return(new Const(true, HType.Bool)))), "NCP0006", "returning a bool from an int function");
Rejects(WithMain(Block.Of(new Return(new LocalRef("nope")))), "NCP0007", "an unknown local");
Rejects(WithMain(Block.Of(new ExprStmt(new Call("Counter.Increment", [])), new Return(new Const(0, HType.I32)))), "NCP0008", "a call with too few arguments");
Rejects(WithMain(Block.Of(new Free(new Const("text", HType.String)), new Return(new Const(0, HType.I32)))), "NCP0009", "Free of an RC string (NC-002)");
// An object slot may hold a class object, which Free frees, its counted value left to its count where it runs (TO-DO "Native C#:
// Object.Free of a Pascal Object Held as object or a Type Parameter").
var freedSlot = WithMain(Block.Of(new Assign(new LocalRef("o"), new NativeCompiler.Hnir.Convert(new New("Counter", "Counter.ctor", []), HType.Object)), new Free(new LocalRef("o")),
    new Return(new Const(0, HType.I32))), [new Local("o", HType.Object)]);
Check(Verifier.Verify(freedSlot).IsEmpty, "Free of an object slot verifies: " + string.Join("; ", Verifier.Verify(freedSlot)));
Rejects(WithMain(Block.Of(new Assign(c, new New("Counter", "Counter.ctor", [])))), "NCP0010", "a path that does not return");
Rejects(WithMain(Block.Of(new Rethrow(), new Return(new Const(0, HType.I32)))), "NCP0011", "rethrow outside a catch");
Rejects(WithMain(Block.Of(new Try(Block.Of(), [], null), new Return(new Const(0, HType.I32)))), "NCP0012", "a try without catch or finally");
Rejects(WithMain(Block.Of(new Assign(new Const(1, HType.I32), new Const(2, HType.I32)), new Return(new Const(0, HType.I32)))), "NCP0013", "assigning to a constant");
Rejects(WithMain(Block.Of(new Return(new Binary(BinaryOp.Add, new Const(1, HType.I32), new Const(1L, HType.I64))))), "NCP0014", "adding an int32 and an int64");

// ArrayIsUnique and ResizeArray (TO-DO "Platform: An Unshared Array Resized in Place"): of an array in a place, which they
// read without a retain, ResizeArray to an integer length.
var heldArray = new LocalRef("a");
Module ArrayMain(params Stmt[] statements) =>
    WithMain(Block.Of([.. statements, new Return(new Const(0, HType.I32))]), [new Local("a", new ArrayType(HType.String)), new Local("n", HType.I32)])
        with { Capabilities = valid.Capabilities.Add(Capabilities.Arrays).Add(Capabilities.Strings) };
var resizing = ArrayMain(new Assign(heldArray, new NewArray(HType.String, new Const(2, HType.I32))),
    new If(new ArrayIsUnique(heldArray), Block.Of(new ExprStmt(new ResizeArray(heldArray, new Const(4, HType.I32)))), null));
var resizingErrors = Verifier.Verify(resizing);
Check(resizingErrors.IsEmpty, "an array in a local tested for uniqueness and resized verifies: " + string.Join("; ", resizingErrors));
Check(HnirText.Write(resizing).Contains("if unique(a)") && HnirText.Write(resizing).Contains("resize a to 4"), "the listing writes unique(...) and resize ... to ...");
Rejects(ArrayMain(new ExprStmt(new ArrayIsUnique(new NewArray(HType.String, new Const(1, HType.I32))))), "NCP0013", "the uniqueness of an array that is not in a place");
Rejects(ArrayMain(new ExprStmt(new ResizeArray(new NewArray(HType.String, new Const(1, HType.I32)), new Const(2, HType.I32)))), "NCP0013", "resizing an array that is not in a place");
Rejects(ArrayMain(new ExprStmt(new ArrayIsUnique(new LocalRef("n")))), "NCP0006", "the uniqueness of an int");
Rejects(ArrayMain(new ExprStmt(new ResizeArray(new LocalRef("n"), new Const(2, HType.I32)))), "NCP0006", "resizing an int");
Rejects(ArrayMain(new ExprStmt(new ResizeArray(heldArray, new Const(true, HType.Bool)))), "NCP0006", "resizing to a bool's length");
// ElementTypeCall (TO-DO "Native C#: Array's Forms of System.Array"): an array's element type at run time, a void*, given to
// the other operations; each takes its arguments of its types.
var elementType = new ElementTypeCall(ElementTypeOp.Of, [heldArray]);
var elementTyped = ArrayMain(new Assign(heldArray, new NewArray(HType.String, new Const(2, HType.I32))),
    new ExprStmt(new ElementTypeCall(ElementTypeOp.Kind, [elementType])),
    new Assign(heldArray, new HConvert(new ElementTypeCall(ElementTypeOp.NewArray, [elementType, new Const(3, HType.I32)]), new ArrayType(HType.String))),
    new ExprStmt(new ElementTypeCall(ElementTypeOp.IsInstance, [elementType, new Const("x", HType.String)])),
    new ExprStmt(new ElementTypeCall(ElementTypeOp.Converts, [elementType, new ElementTypeCall(ElementTypeOp.Named, [new Const("System.Object[]", HType.String)])])));
var elementTypedErrors = Verifier.Verify(elementTyped);
Check(elementTypedErrors.IsEmpty, "an array's element type, its kind, a new array of it, an instance test and a conversion verify: " + string.Join("; ", elementTypedErrors));
Check(HnirText.Write(elementTyped).Contains("element-type-newarray(element-type-of(a), 3)"), "the listing writes element-type-<operation>(...)");
Rejects(ArrayMain(new ExprStmt(new ElementTypeCall(ElementTypeOp.Kind, [heldArray]))), "NCP0006", "the kind of an array rather than of its element type");
Rejects(ArrayMain(new ExprStmt(new ElementTypeCall(ElementTypeOp.NewArray, [elementType]))), "NCP0006", "a new array of an element type without its length");
Rejects(WithMain(Block.Of(new ExprStmt(new VirtualCall("Counter.Get", [new New("Counter", "Counter.ctor", [])])), new Return(new Const(0, HType.I32)))), "NCP0015", "a virtual call to a nonvirtual function");
Rejects(valid with { Functions = valid.Functions.Select(f => f.Name == "Counter.Get" ? f with { Parameters = [] } : f).ToImmutableArray() }, "NCP0016", "an instance function without a receiver");

// A constructor may chain to its base's on its own receiver (C#'s base(...)); nothing else calls a constructor.
var special = new ClassType("Special");
var chained = valid with
{
    Classes = valid.Classes.Add(new ClassDef("Special", "Counter", [], [])),
    Functions = valid.Functions.Add(new Function("Special.ctor", FunctionKind.Constructor, "Special", [new Parameter("this", special)], HType.Void, [],
        Block.Of(new ExprStmt(new Call("Counter.ctor", [new ParamRef("this")]))))),
};
Check(Verifier.Verify(chained).IsEmpty, "a derived constructor calls its base constructor on its receiver: " + string.Join("; ", Verifier.Verify(chained)));

// NCP0035: nothing derives from a sealed class (TO-DO "Native C#: A Sealed Class's Type Test as One Comparison"), which may derive from another.
var sealedLeaf = chained with { Classes = [.. chained.Classes.Select(k => k.Name == "Special" ? k with { Sealed = true } : k)] };
Check(Verifier.Verify(sealedLeaf).IsEmpty, "a sealed class derived from a class that is not: " + string.Join("; ", Verifier.Verify(sealedLeaf)));
Check(HnirText.Write(sealedLeaf).Contains("class Special : Counter [sealed]\n", StringComparison.Ordinal), "the listing writes a sealed class's flag");
Rejects(chained with { Classes = [.. chained.Classes.Select(k => k.Name == "Counter" ? k with { Sealed = true } : k)] }, "NCP0035", "a class derived from a sealed class");

// NCP0028 and NCP0009: counted classes (TO-DO "Async and Await", the user's answer (b) to question 1). One derives from a root class without fields, another from it,
// and the interface they implement is counted; Free does not apply to their objects.
var countedClasses = valid with
{
    Classes = [.. valid.Classes, new ClassDef("Root", null, [], []), new ClassDef("Shared", "Root", [new Field("value", HType.I32)], ["IMarker"]) { Counted = true },
        new ClassDef("SharedMore", "Shared", [], []) { Counted = true }],
    Interfaces = [new InterfaceDef("IMarker", []) { Counted = true }],
};
Check(Verifier.Verify(countedClasses).IsEmpty, "counted classes from a root class without fields: " + string.Join("; ", Verifier.Verify(countedClasses)));
Module CountedClasses(Func<ClassDef, ClassDef> change, string name) =>
    countedClasses with { Classes = [.. countedClasses.Classes.Select(k => k.Name == name ? change(k) : k)] };
Rejects(CountedClasses(k => k with { Counted = false }, "SharedMore"), "NCP0028", "a class derived from a counted class that is not counted");
Rejects(CountedClasses(k => k with { Base = "Counter" }, "Shared"), "NCP0028", "a counted class derived from a class with fields that is not counted");
Rejects(CountedClasses(k => k with { Base = null }, "Shared"), "NCP0028", "a counted root class");
Rejects(countedClasses with { Interfaces = [new InterfaceDef("IMarker", [])] }, "NCP0028", "a counted class implementing an interface that is not counted");

// NCP0029: an interface whose objects count themselves (TO-DO-PAS "Native Pascal: Interfaces"): its retain and release are its methods, or its
// bases', of only the receiver, and it is counted; an interface derived from it names its base's.
var counting = new InterfaceType("ICounting");
var selfCounting = valid with
{
    Interfaces = [new InterfaceDef("ICounting", ["ICounting.AddRef", "ICounting.Release"]) { Counted = true, Retain = "ICounting.AddRef", Release = "ICounting.Release" },
        new InterfaceDef("IDerived", []) { Counted = true, Bases = [counting], Retain = "ICounting.AddRef", Release = "ICounting.Release" }],
    Functions = [.. valid.Functions,
        new Function("ICounting.AddRef", FunctionKind.Virtual, "ICounting", [new Parameter("this", counting)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("ICounting.Release", FunctionKind.Virtual, "ICounting", [new Parameter("this", counting)], HType.I32, [], Block.Of()) { IsAbstract = true }],
};
Check(Verifier.Verify(selfCounting).IsEmpty, "an interface counted by its own methods, and one derived from it: " + string.Join("; ", Verifier.Verify(selfCounting)));
Check(HnirText.Write(selfCounting).Contains("retain ICounting.AddRef", StringComparison.Ordinal), "the listing names an interface's retain");
Rejects(selfCounting with { Interfaces = [.. selfCounting.Interfaces.Select(i => i with { Counted = false })] }, "NCP0029", "an interface counted by its own methods that is not counted");
Rejects(selfCounting with { Interfaces = [.. selfCounting.Interfaces.Select(i => i.Name == "IDerived" ? i with { Retain = "Main" } : i)] }, "NCP0029", "a retain that is not a method of the interface or its bases");
Rejects(selfCounting with { Functions = [.. selfCounting.Functions.Select(f => f.Name == "ICounting.Release" ? f with { Parameters = [new Parameter("this", counting), new Parameter("x", HType.I32)] } : f)] },
    "NCP0029", "a release with a parameter besides the receiver");
// InterfaceDef.Query (NCP0029): an interface whose objects answer COM's QueryInterface themselves names its query, its method or its
// bases', of the receiver, the interface ID's address (a pointer, or a struct by reference) and the address the reference is stored
// at (a pointer, or a pointer by reference), returning an int; an interface derived from it names its base's.
var queryId = new Parameter("iid", new PointerType(HType.U8));
var queryResult = new Parameter("result", new PointerType(new PointerType(HType.Void)));
Module Querying(params Parameter[] after) => selfCounting with
{
    Structs = [.. selfCounting.Structs, new StructDef("Guid", [new Field("low", HType.U64), new Field("high", HType.U64)])],
    Interfaces = [.. selfCounting.Interfaces.Select(i => i with { Methods = i.Name == "ICounting" ? [.. i.Methods, "ICounting.Query"] : i.Methods, Query = "ICounting.Query" })],
    Functions = [.. selfCounting.Functions,
        new Function("ICounting.Query", FunctionKind.Virtual, "ICounting", [new Parameter("this", counting), .. after], HType.I32, [], Block.Of()) { IsAbstract = true }],
};
var querying = Querying(queryId, queryResult);
Check(Verifier.Verify(querying).IsEmpty, "an interface whose objects answer QueryInterface, and one derived from it: " + string.Join("; ", Verifier.Verify(querying)));
var queryingBack = HnirBinary.ReadModule(HnirBinary.Write(querying));
Check(HnirText.Write(querying).Contains(" query ICounting.Query\n", StringComparison.Ordinal) && queryingBack.Interfaces.All(i => i.Query == "ICounting.Query")
    && HnirText.Write(queryingBack) == HnirText.Write(querying) && HnirBinary.ReadModule(HnirBinary.Write(selfCounting)).Interfaces.All(i => i.Query is null),
    "the listing names an interface's query, and the bytes keep it, and its absence");
var byReference = Querying(queryId with { Type = new StructType("Guid"), ByRef = true }, queryResult with { Type = new PointerType(HType.Void), ByRef = true });
Check(Verifier.Verify(byReference).IsEmpty, "a query of the interface ID by reference and of a pointer by reference: " + string.Join("; ", Verifier.Verify(byReference)));
Rejects(querying with { Interfaces = [.. querying.Interfaces.Select(i => i.Name == "IDerived" ? i with { Query = "Main" } : i)] }, "NCP0029", "a query that is not a method of the interface or its bases");
Rejects(Querying(queryId), "NCP0029", "a query without the address the reference is stored at");
Rejects(Querying(queryId with { Type = HType.I64 }, queryResult), "NCP0029", "a query whose interface ID is not an address");
Rejects(Querying(queryId with { Type = new StructType("Guid") }, queryResult), "NCP0029", "a query of the interface ID by value");
Rejects(Querying(queryId, queryResult with { Type = HType.I64 }), "NCP0029", "a query whose result is not stored at an address");
Rejects(querying with { Functions = [.. querying.Functions.Select(f => f.Name == "ICounting.Query" ? f with { Return = HType.Void } : f)] }, "NCP0029", "a query that does not return an int");
Rejects(countedClasses with
{
    Functions = countedClasses.Functions.Select(f => f.Name == "Main" ? f with { Locals = [new Local("shared", new ClassType("Shared"))],
        Body = Block.Of(new Free(new LocalRef("shared")), new Return(new Const(0, HType.I32))) } : f).ToImmutableArray(),
}, "NCP0009", "Free of a counted class's object");
Rejects(WithMain(Block.Of(new Assign(c, new New("Counter", "Counter.ctor", [])), new ExprStmt(new Call("Counter.ctor", [c])), new Return(new Const(0, HType.I32)))),
    "NCP0016", "Main calling a constructor");

// An abstract function is a virtual slot without a body.
var describe = valid.Functions.Single(f => f.Name == "Counter.Describe");
Check(Verifier.Verify(valid with { Functions = valid.Functions.Replace(describe, describe with { IsAbstract = true, Body = Block.Of() }) }).IsEmpty,
    "an abstract virtual function with no body verifies");
Rejects(valid with { Functions = valid.Functions.Replace(describe, describe with { IsAbstract = true }) }, "NCP0015", "an abstract function with a body");
var get = valid.Functions.Single(f => f.Name == "Counter.Get");
Rejects(valid with { Functions = valid.Functions.Replace(get, get with { IsAbstract = true, Body = Block.Of() }) }, "NCP0015", "an abstract function that is not virtual");

// A destructor: one per class, only its receiver, run only by Free.
// A system library's function imported by its ordinal (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"): #1 to #65535.
Module Importing(string name) => valid with
{
    Functions = valid.Functions.Add(new Function("Native.Length", FunctionKind.Static, null, [new Parameter("text", new PointerType(HType.Void))], HType.U32, [], Block.Of())
        { ImportLibrary = "oleaut32", ImportName = name }),
};
Check(Verifier.Verify(Importing("#7")).IsEmpty && Verifier.Verify(Importing("SysStringLen")).IsEmpty && Imports.Symbol("OleAut32.dll", "#7") == "__nc_ordinal_oleaut32_7"
    && Imports.Symbol("oleaut32", "SysStringLen") == "SysStringLen", "an import by ordinal (#7) and by name verify, and an ordinal's symbol names its library and ordinal");
Rejects(Importing("#0"), "NCP0015", "an import by ordinal 0");
Rejects(Importing("#65536"), "NCP0015", "an import by an ordinal past 65535");
Rejects(Importing("#7a"), "NCP0015", "an import by an ordinal that is not a number");
// An import that never calls back (TO-DO "Native C#: Imports That Never Call Back, for Borrowed Arguments"): only an import is so marked,
// and the listing says it.
var quietImport = Importing("SysStringLen") with { Functions = Importing("SysStringLen").Functions.Select(f => f.ImportLibrary is null ? f : f with { NeverCallsBack = true }).ToImmutableArray() };
Check(Verifier.Verify(quietImport).IsEmpty && HnirText.Write(quietImport).Contains("import oleaut32 SysStringLen [never-calls-back]")
    && !HnirText.Write(Importing("SysStringLen")).Contains("never-calls-back"), "an import marked as never calling back verifies, and its listing says so");
Rejects(valid with { Functions = valid.Functions.Replace(get, get with { NeverCallsBack = true }) }, "NCP0015", "a function with a body marked as never calling back");

var destructor = new Function("Counter.Finalize()", FunctionKind.Destructor, "Counter", [new Parameter("this", new ClassType("Counter"))], HType.Void, [], Block.Of());
var withDestructor = valid with { Functions = valid.Functions.Add(destructor) };
Check(Verifier.Verify(withDestructor).IsEmpty, "a class with a destructor verifies: " + string.Join("; ", Verifier.Verify(withDestructor)));
Rejects(valid with { Functions = valid.Functions.Add(destructor).Add(destructor with { Name = "Counter.Second()" }) }, "NCP0016", "two destructors in one class");
Rejects(withDestructor with { Functions = withDestructor.Functions.Select(f => f.Name == "Main" ? f with { Body = Block.Of(
    new Assign(new LocalRef("c"), new New("Counter", "Counter.ctor", [])), new ExprStmt(new Call("Counter.Finalize()", [new LocalRef("c")])),
    new Return(new Const(0, HType.I32))) } : f).ToImmutableArray() }, "NCP0016", "a direct call of a destructor");

// Interfaces: their methods are abstract virtual functions they own; an implementing class maps each to a function.
var getSlot = new Function("IGet.Get()", FunctionKind.Virtual, "IGet", [new Parameter("this", new InterfaceType("IGet"))], HType.I32, [], Block.Of()) { IsAbstract = true };
var counterDef = valid.Classes.Single(k => k.Name == "Counter");
Module Implementing(ImmutableArray<Implementation> map) => valid with
{
    Interfaces = [new InterfaceDef("IGet", ["IGet.Get()"])],
    Classes = valid.Classes.Replace(counterDef, counterDef with { Interfaces = ["IGet"], Implementations = map }),
    Functions = valid.Functions.Add(getSlot),
};
var implementing = Implementing([new Implementation("IGet.Get()", "Counter.Get")]);
Check(Verifier.Verify(implementing).IsEmpty, "a class implements an interface: " + string.Join("; ", Verifier.Verify(implementing)));
Rejects(Implementing([]), "NCP0015", "an interface method without an implementation");
Rejects(Implementing([new Implementation("IGet.Get()", "Counter.Increment")]), "NCP0015", "an implementation with the wrong signature");

// Base interfaces: what implements an interface implements its bases too, and none is its own base.
var baseSlot = new Function("IBase.Base()", FunctionKind.Virtual, "IBase", [new Parameter("this", new InterfaceType("IBase"))], HType.I32, [], Block.Of()) { IsAbstract = true };
Module Extending(ImmutableArray<InterfaceType> getBases, InterfaceDef baseDef, ImmutableArray<Implementation> map) => valid with
{
    Interfaces = [new InterfaceDef("IGet", ["IGet.Get()"]) { Bases = getBases }, baseDef],
    Classes = valid.Classes.Replace(counterDef, counterDef with { Interfaces = ["IGet"], Implementations = map }),
    Functions = valid.Functions.Add(getSlot).Add(baseSlot),
};
var bothImplemented = ImmutableArray.Create(new Implementation("IGet.Get()", "Counter.Get"), new Implementation("IBase.Base()", "Counter.Get"));
var extending = Extending([new InterfaceType("IBase")], new InterfaceDef("IBase", ["IBase.Base()"]), bothImplemented);
Check(Verifier.Verify(extending).IsEmpty, "an interface extends another: " + string.Join("; ", Verifier.Verify(extending)));
Rejects(Extending([new InterfaceType("IBase")], new InterfaceDef("IBase", ["IBase.Base()"]), [new Implementation("IGet.Get()", "Counter.Get")]),
    "NCP0015", "a base interface's method without an implementation");
Rejects(Extending([new InterfaceType("IMissing")], new InterfaceDef("IBase", ["IBase.Base()"]), bothImplemented), "NCP0005", "an unknown base interface");
Rejects(Extending([new InterfaceType("IBase")], new InterfaceDef("IBase", ["IBase.Base()"]) { Bases = [new InterfaceType("IGet")] }, bothImplemented),
    "NCP0005", "interfaces that are each other's base");
// A base interface's method implemented via a derived interface (Implementation.Via; TO-DO-PAS "Platform: An Interface's Base Methods
// Implemented per Derived Interface"): after the method's own implementation, once per interface, via an interface of the class that is
// the method's or derives from it; a struct's implementation has none.
Module ExtendingVia(params Implementation[] via) => Extending([new InterfaceType("IBase")], new InterfaceDef("IBase", ["IBase.Base()"]), [.. bothImplemented, .. via]);
var baseViaGet = new Implementation("IBase.Base()", "Counter.Get") { Via = "IGet" };
Check(Verifier.Verify(ExtendingVia(baseViaGet)).IsEmpty && Verifier.Verify(ExtendingVia(baseViaGet with { Via = "IBase" })).IsEmpty,
    "a base interface's method implemented via the derived interface, and via its own: " + string.Join("; ", Verifier.Verify(ExtendingVia(baseViaGet))));
Rejects(Extending([new InterfaceType("IBase")], new InterfaceDef("IBase", ["IBase.Base()"]), [new Implementation("IGet.Get()", "Counter.Get"), baseViaGet,
    new Implementation("IBase.Base()", "Counter.Get")]), "NCP0015", "an implementation via an interface before the method's own");
Rejects(ExtendingVia(baseViaGet, baseViaGet), "NCP0015", "two implementations of a method via one interface");
Rejects(ExtendingVia(baseViaGet with { Via = "IMissing" }), "NCP0015", "an implementation via an interface the class does not implement");
Rejects(ExtendingVia(new Implementation("IGet.Get()", "Counter.Get") { Via = "IBase" }), "NCP0015", "an implementation via a base of the method's interface");
Rejects(ExtendingVia(baseViaGet with { Function = "Counter.Increment" }), "NCP0015", "an implementation via an interface with the wrong signature");
Rejects(ExtendingVia(baseViaGet with { InterfaceTypeArguments = [HType.I32] }), "NCP0015", "an implementation via an interface with type arguments");
// A class's tables' slots (ClassDef.Slots; TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as Delphi's"): each of an
// interface the class lists itself, once, and not 0; listed on the interface's implements line, and kept by the bytes and by pruning.
Module Slotted(params InterfaceSlot[] slots) => extending with
{
    Classes = [.. extending.Classes.Select(k => k.Name == "Counter" ? k with { Slots = [.. slots] } : k)],
};
var slotted = Slotted(new InterfaceSlot("IGet", 65537));
var slottedListing = HnirText.Write(slotted);
var slottedBack = HnirBinary.ReadModule(HnirBinary.Write(slotted));
var slottedPruned = Pruning.Prune(slotted with { EntryPoint = "Main" });
Check(Verifier.Verify(slotted).IsEmpty && slottedListing.Contains("  implements IGet slot 65537\n", StringComparison.Ordinal)
    && HnirText.Write(extending).Contains("  implements IGet\n", StringComparison.Ordinal) && HnirText.Write(slottedBack) == slottedListing
    && slottedBack.Classes.Single(k => k.Name == "Counter").Slots is [{ Interface: "IGet", Slot: 65537 }]
    && slottedPruned.Classes.Single(k => k.Name == "Counter").Slots is [{ Interface: "IGet", Slot: 65537 }],
    "a class's slot for an interface it lists verifies, is listed, and is kept by the bytes and by pruning: " + string.Join("; ", Verifier.Verify(slotted)) + "\n" + slottedListing);
Rejects(Slotted(new InterfaceSlot("IBase", 3)), "NCP0015", "a slot of an interface the class implements without listing it");
Rejects(Slotted(new InterfaceSlot("IMissing", 3)), "NCP0015", "a slot of an interface the class does not implement");
Rejects(Slotted(new InterfaceSlot("IGet", 0)), "NCP0015", "a slot 0, which a table without one has");
Rejects(Slotted(new InterfaceSlot("IGet", 3), new InterfaceSlot("IGet", 4)), "NCP0015", "two slots of one interface");

// A struct implements an interface with instance functions that take its place, for constrained calls on it.
var point = new StructType("Point");
var pointGet = new Function("Point.Get", FunctionKind.Instance, "Point", [new Parameter("this", point) { ByRef = true }], HType.I32, [],
    Block.Of(new Return(new Const(1, HType.I32))));
Module StructImplementing(ImmutableArray<Implementation> map, Function get) => valid with
{
    Interfaces = [new InterfaceDef("IGet", ["IGet.Get()"])],
    Structs = [new StructDef("Point", [new Field("x", HType.I32)]) { Interfaces = ["IGet"], Implementations = map }],
    Functions = valid.Functions.Add(getSlot).Add(get),
};
var structImplementing = StructImplementing([new Implementation("IGet.Get()", "Point.Get")], pointGet);
Check(Verifier.Verify(structImplementing).IsEmpty, "a struct implements an interface: " + string.Join("; ", Verifier.Verify(structImplementing)));
Rejects(StructImplementing([], pointGet), "NCP0015", "a struct's interface method without an implementation");
Rejects(StructImplementing([new Implementation("IGet.Get()", "Point.Get")], pointGet with { Parameters = [new Parameter("this", point)] }),
    "NCP0015", "a struct's implementation whose receiver is not its place");
Rejects(StructImplementing([new Implementation("IGet.Get()", "Point.Get"), new Implementation("Counter.Get", "Point.Get")], pointGet),
    "NCP0015", "a struct implementing a method of neither its interfaces nor the root class");
Rejects(StructImplementing([new Implementation("IGet.Get()", "Point.Get"), new Implementation("IGet.Get()", "Point.Get") { Via = "IGet" }], pointGet),
    "NCP0015", "a struct's implementation via an interface");

// Value methods give a primitive type or string a virtual method of the root class (Counter has no base here).
var intDescribe = new Function("int.Describe", FunctionKind.Static, null, [new Parameter("this", HType.I32)], HType.I32, [],
    Block.Of(new Return(new ParamRef("this"))));
Module WithValueMethod(ValueMethod v) => valid with { Functions = valid.Functions.Add(intDescribe), ValueMethods = [v] };
var valued = WithValueMethod(new ValueMethod(HType.I32, "Counter.Describe", "int.Describe"));
Check(Verifier.Verify(valued).IsEmpty, "a value method verifies: " + string.Join("; ", Verifier.Verify(valued)));
Rejects(WithValueMethod(new ValueMethod(point, "Counter.Describe", "int.Describe")), "NCP0006", "a value method for a struct");
Rejects(WithValueMethod(new ValueMethod(HType.I32, "Counter.Get", "int.Describe")), "NCP0007", "a value method of a nonvirtual function");
Rejects(WithValueMethod(new ValueMethod(HType.I64, "Counter.Describe", "int.Describe")), "NCP0015", "a value method that takes another type");

// A constant's value must be of its type's representation.
Rejects(WithMain(Block.Of(new Return(new Const(7L, HType.I32)))), "NCP0006", "a long constant typed int");

// StringOf makes a string of a string's or a char array's code units.
Rejects(WithMain(Block.Of(new ExprStmt(new StringOf(new Const(7, HType.I32), new Const(0, HType.I32), new Const(1, HType.I32))), new Return(new Const(0, HType.I32)))),
    "NCP0006", "a string made of an int");
Rejects(WithMain(Block.Of(new ExprStmt(new StringOf(new Const("abc", HType.String), new Const(0L, HType.I64), new Const(1, HType.I32))), new Return(new Const(0, HType.I32)))),
    "NCP0006", "a string made from a long start");

// UniqueString makes the string in a place its own and gives the address of its characters (TO-DO-PAS "Platform: A
// String's Characters Written in Place"): a place of a string, with an int length or none.
var uniqueText = new LocalRef("text");
Module WithText(Expr unique) => WithMain(Block.Of(new ExprStmt(unique), new Return(new Const(0, HType.I32))),
    [new Local("text", HType.String), new Local("n", HType.I32)]) with { Capabilities = valid.Capabilities.Add(Capabilities.Strings) };
foreach (var unique in new[] { new UniqueString(uniqueText, null), new UniqueString(uniqueText, new Const(3, HType.I32)) })
    Check(Verifier.Verify(WithText(unique)).IsEmpty, "a string made its own: " + string.Join("; ", Verifier.Verify(WithText(unique))));
Rejects(WithText(new UniqueString(new Const("abc", HType.String), null)), "NCP0006", "a string made its own that is no place");
Rejects(WithText(new UniqueString(new LocalRef("n"), null)), "NCP0006", "an int made its own");
Rejects(WithText(new UniqueString(uniqueText, new Const(3L, HType.I64))), "NCP0006", "a string made its own with a long length");

// DelegatesEqual compares two delegates of one type, either of which may be null (TO-DO-PAS "Platform: Delegates Compared").
var action = new DelegateType([], HType.Void);
var noop = new Function("Noop", FunctionKind.Static, null, [], HType.Void, [], Block.Of(new Return(null)));
Module WithDelegates(Expr compared) => WithFunction(noop, WithMain(Block.Of(
    new Assign(new LocalRef("d"), new MakeDelegate("Noop", null, action)),
    new If(compared, Block.Of(new Return(new Const(1, HType.I32))), null),
    new Return(new Const(0, HType.I32))),
    [new Local("d", action), new Local("e", new DelegateType([HType.I32], HType.Void)), new Local("n", HType.I32)]));
static Module WithFunction(Function added, Module module) =>
    module with { Functions = module.Functions.Add(added), Capabilities = module.Capabilities.Add(Capabilities.Delegates) };
var dRef = new LocalRef("d");
var nullDelegate = new Const(null, HType.Null);
foreach (var (compared, what) in new[] { (new DelegatesEqual(dRef, dRef), "two delegates"), (new DelegatesEqual(dRef, nullDelegate), "a delegate and null"), (new DelegatesEqual(nullDelegate, dRef), "null and a delegate") })
    Check(Verifier.Verify(WithDelegates(compared)).IsEmpty, $"{what} compared: " + string.Join("; ", Verifier.Verify(WithDelegates(compared))));
Rejects(WithDelegates(new DelegatesEqual(dRef, new LocalRef("e"))), "NCP0006", "delegates of two types compared");
Rejects(WithDelegates(new DelegatesEqual(nullDelegate, nullDelegate)), "NCP0006", "two nulls compared as delegates");
Rejects(WithDelegates(new DelegatesEqual(new LocalRef("n"), new LocalRef("n"))), "NCP0006", "two ints compared as delegates");

// A delegate's parts and a delegate made of them (TO-DO-PAS "Platform: A Delegate's Code"; capability delegates.parts):
// DelegateCode and DelegateTarget of a delegate, void*s; DelegateOf of a void* code and a void* target, of a delegate type;
// FunctionCode of an instance or virtual function of a class, or of a static function that takes a target first.
var codePointer = new PointerType(HType.Void);
var pRef = new LocalRef("p");
var takesTarget = new Function("TakesTarget", FunctionKind.Static, null, [new Parameter("target", codePointer)], HType.Void, [], Block.Of(new Return(null)));
Module WithParts(Expr part, bool declared = true)
{
    var module = WithFunction(takesTarget, WithFunction(noop, WithMain(Block.Of(
        new Assign(new LocalRef("d"), new MakeDelegate("Noop", null, action)),
        new Assign(pRef, new HConvert(new Const(null, HType.Null), codePointer)),
        new ExprStmt(part),
        new Return(new Const(0, HType.I32))),
        [new Local("d", action), new Local("p", codePointer), new Local("n", HType.I32)])));
    return declared ? module with { Capabilities = module.Capabilities.Add(Capabilities.DelegateParts) } : module;
}
foreach (var (part, what) in new (Expr, string)[] { (new DelegateCode(dRef), "a delegate's code"), (new DelegateTarget(dRef), "a delegate's target"),
    (new DelegateOf(pRef, pRef, action), "a delegate of code and a target"), (new DelegateOf(new DelegateCode(dRef), new DelegateTarget(dRef), action), "a delegate of another's parts"),
    (new FunctionCode("Counter.Get"), "an instance function's code"), (new FunctionCode("Counter.Describe"), "a virtual function's code"), (new FunctionCode("TakesTarget"), "a static function's code that takes a target") })
    Check(Verifier.Verify(WithParts(part)).IsEmpty, what + ": " + string.Join("; ", Verifier.Verify(WithParts(part))));
Rejects(WithParts(new DelegateCode(dRef), declared: false), "NCP0002", "a delegate's code in a module without delegates.parts");
Rejects(WithParts(new DelegateCode(new LocalRef("n"))), "NCP0006", "an int's code");
Rejects(WithParts(new DelegateTarget(pRef)), "NCP0006", "a pointer's target");
Rejects(WithParts(new DelegateOf(new LocalRef("n"), pRef, action)), "NCP0006", "a delegate of an int as its code");
Rejects(WithParts(new DelegateOf(pRef, dRef, action)), "NCP0006", "a delegate of a delegate as its target");
Rejects(WithParts(new DelegateOf(pRef, pRef, HType.I32)), "NCP0006", "an int made of code and a target");
Rejects(WithParts(new FunctionCode("Noop")), "NCP0006", "the code of a static function without a target");
Rejects(WithParts(new FunctionCode("Missing")), "NCP0007", "the code of a function not defined");

// A delegate made on a target that may be null (NullTarget; TO-DO "Native C#: An Extension Method's Group as a Delegate"): a static
// function's that takes the target first, as C#'s extension method on its receiver; not an instance function's, nor one without a target.
var shout = new Function("Shout", FunctionKind.Static, null, [new Parameter("s", HType.String)], HType.String, [], Block.Of(new Return(new ParamRef("s"))));
Module WithNullTarget(MakeDelegate made) => WithFunction(shout, WithFunction(noop, WithMain(Block.Of(
    new Assign(new LocalRef("c"), new New("Counter", "Counter.ctor", [])),
    new Assign(new LocalRef("f"), made),
    new Return(new Const(0, HType.I32))),
    [new Local("c", new ClassType("Counter")), new Local("s", HType.String), new Local("f", made.Type)]))) with { Capabilities = [.. valid.Capabilities, Capabilities.Delegates, Capabilities.Strings] };
var onNull = WithNullTarget(new MakeDelegate("Shout", new LocalRef("s"), new DelegateType([], HType.String)) { NullTarget = true });
Check(Verifier.Verify(onNull).IsEmpty, "a static function's delegate made on a target that may be null: " + string.Join("; ", Verifier.Verify(onNull)));
Check(HnirText.Write(onNull).Contains("of Shout on s null-target"), "the listing writes a delegate made on a target that may be null");
Rejects(WithNullTarget(new MakeDelegate("Counter.Get", new LocalRef("c"), new DelegateType([], HType.I32)) { NullTarget = true }), "NCP0006", "an instance function's delegate made on a null target");
Rejects(WithNullTarget(new MakeDelegate("Noop", null, action) { NullTarget = true }), "NCP0006", "a delegate without a target made on a null one");

// A delegate of a function whose array result or parameter differs from the delegate type's by C#'s array covariance between arrays
// of references, the same pointer (KeepsRepresentation; TO-DO "Native C#: An Array by Variance as the Same Reference in a Method
// Group"): a string[] given as an object[], an object[] taken for a string[], arrays of arrays; an int[] is no object[].
Module WithArrayDelegate(HType result, HType parameter, DelegateType type) => WithFunction(
    new Function("Arrays", FunctionKind.Static, null, [new Parameter("a", parameter)], result, [], Block.Of(new Return(new Default(result)))),
    WithMain(Block.Of(new Assign(new LocalRef("f"), new MakeDelegate("Arrays", null, type)), new Return(new Const(0, HType.I32))), [new Local("f", type)]))
    with { Capabilities = [.. valid.Capabilities, Capabilities.Delegates, Capabilities.Strings, Capabilities.Arrays] };
var strings = new ArrayType(HType.String);
var objects = new ArrayType(HType.Object);
foreach (var (result, parameter, type, what) in new (HType, HType, DelegateType, string)[]
{
    (strings, objects, new DelegateType([strings], objects), "a string[] result as an object[] and a string[] given for an object[]"),
    (new ArrayType(strings), objects, new DelegateType([objects], new ArrayType(objects)), "a string[][] result as an object[][]"),
    (new ArrayType(new ArrayType(HType.I32)), objects, new DelegateType([objects], objects), "an int[][] result as an object[]"),
})
    Check(Verifier.Verify(WithArrayDelegate(result, parameter, type)).IsEmpty, what + ": " + string.Join("; ", Verifier.Verify(WithArrayDelegate(result, parameter, type))));
Rejects(WithArrayDelegate(new ArrayType(HType.I32), objects, new DelegateType([objects], objects)), "NCP0006", "an int[] result as an object[]");
Rejects(WithArrayDelegate(objects, objects, new DelegateType([objects], strings)), "NCP0006", "an object[] result as a string[]");

// NCP0014: a Convert between arrays only where their elements are alike, the same pointer (ElementsAlike; TO-DO "Native C#: An Array
// Whose Elements Change Their Representation Converted as the Same Array"): up and down between arrays of one-word references, arrays
// of arrays in turn, integers of one size; not an array of a class's references as one of an interface's, nor one of interfaces as an
// object[], nor so one level down.
Module ArrayConvert(HType from, HType to) => countedClasses with
{
    Functions = [.. countedClasses.Functions.Select(f => f.Name == "Main" ? f with
    {
        Body = Block.Of(new Assign(new LocalRef("to"), new HConvert(new LocalRef("from"), to)), new Return(new Const(0, HType.I32))),
        Locals = [.. f.Locals, new Local("from", from), new Local("to", to)],
    } : f)],
    Capabilities = [.. countedClasses.Capabilities, Capabilities.Strings, Capabilities.Arrays],
};
var markers = new ArrayType(new InterfaceType("IMarker"));
foreach (var (from, to, what) in new (HType, HType, string)[]
{
    (strings, objects, "a string[] as an object[]"),
    (objects, strings, "an object[] as a string[], checked"),
    (new ArrayType(new ClassType("Shared")), new ArrayType(new ClassType("Root")), "an array of a class's references as an array of its base's"),
    (new ArrayType(new ClassType("Root")), new ArrayType(new ClassType("SharedMore")), "an array of a base's references as an array of a derived class's, checked"),
    (new ArrayType(strings), new ArrayType(objects), "a string[][] as an object[][]"),
    (new ArrayType(new ArrayType(HType.I32)), objects, "an int[][] as an object[]"),
    (new ArrayType(markers), objects, "an array of arrays of interfaces as an object[]"),
    (new ArrayType(HType.I32), new ArrayType(HType.U32), "an int[] as a uint[]"),
})
    Check(Verifier.Verify(ArrayConvert(from, to)).IsEmpty, what + ": " + string.Join("; ", Verifier.Verify(ArrayConvert(from, to))));
Rejects(ArrayConvert(new ArrayType(new ClassType("Shared")), markers), "NCP0014", "an array of a class's references as an array of an interface's");
Rejects(ArrayConvert(markers, objects), "NCP0014", "an array of interfaces as an object[]");
Rejects(ArrayConvert(objects, markers), "NCP0014", "an object[] as an array of interfaces");
Rejects(ArrayConvert(new ArrayType(markers), new ArrayType(objects)), "NCP0014", "an array of arrays of interfaces as an object[][]");
Rejects(ArrayConvert(new ArrayType(HType.I32), objects), "NCP0014", "an int[] as an object[]");
Rejects(ArrayConvert(new ArrayType(HType.I32), new ArrayType(HType.I64)), "NCP0014", "an int[] as a long[]");

// On the 64-bit target an array of nint and one of long are one array, the same pointer, and an array of nuint and one of ulong
// (ArrayType.ConvertKind; TO-DO "Platform: nint[] and long[] One Array on the 64-bit Target"): both ways, signed or not as an int[]
// is a uint[], and nested; not as an int[] or a double[], nor one level off. The runtime's kind (IntegerKind, .NET's) stays nint's.
var nints = new ArrayType(HType.Primitive(PrimitiveKind.NInt));
var nuints = new ArrayType(HType.Primitive(PrimitiveKind.NUInt));
var longs = new ArrayType(HType.I64);
var ulongs = new ArrayType(HType.U64);
Check(Equals(nints.IntegerKind, HType.Primitive(PrimitiveKind.NInt)) && Equals(nuints.IntegerKind, HType.Primitive(PrimitiveKind.NInt))
    && Equals(longs.IntegerKind, HType.I64) && Equals(nints.ConvertKind, HType.I64) && Equals(nuints.ConvertKind, HType.I64)
    && Equals(ulongs.ConvertKind, HType.I64) && Equals(new ArrayType(HType.U32).ConvertKind, HType.I32) && new ArrayType(HType.F64).ConvertKind is null,
    "nint's kind is long's for a Convert (ConvertKind) and its own for the runtime (IntegerKind)");
foreach (var (from, to, what) in new (HType, HType, string)[]
{
    (nints, longs, "an nint[] as a long[]"),
    (longs, nints, "a long[] as an nint[]"),
    (nuints, ulongs, "an nuint[] as a ulong[]"),
    (ulongs, nuints, "a ulong[] as an nuint[]"),
    (nints, ulongs, "an nint[] as a ulong[], signed or not as an int[] is a uint[]"),
    (nuints, longs, "an nuint[] as a long[], signed or not"),
    (new ArrayType(nints), new ArrayType(longs), "an nint[][] as a long[][]"),
    (new ArrayType(longs), new ArrayType(nints), "a long[][] as an nint[][]"),
    (new ArrayType(nuints), new ArrayType(ulongs), "an nuint[][] as a ulong[][]"),
    (new ArrayType(new ArrayType(ulongs)), new ArrayType(new ArrayType(nuints)), "a ulong[][][] as an nuint[][][]"),
})
    Check(Verifier.Verify(ArrayConvert(from, to)).IsEmpty, what + ": " + string.Join("; ", Verifier.Verify(ArrayConvert(from, to))));
Rejects(ArrayConvert(nints, new ArrayType(HType.I32)), "NCP0014", "an nint[] as an int[]");
Rejects(ArrayConvert(new ArrayType(HType.I32), nints), "NCP0014", "an int[] as an nint[]");
Rejects(ArrayConvert(nuints, new ArrayType(HType.U32)), "NCP0014", "an nuint[] as a uint[]");
Rejects(ArrayConvert(nints, new ArrayType(HType.F64)), "NCP0014", "an nint[] as a double[]");
Rejects(ArrayConvert(new ArrayType(nints), new ArrayType(new ArrayType(HType.I32))), "NCP0014", "an nint[][] as an int[][]");
Rejects(ArrayConvert(nints, new ArrayType(longs)), "NCP0014", "an nint[] as a long[][]");

// On the 64-bit target a delegate over nint and one over long are one delegate, an nuint's and a ulong's too, and so over their arrays
// (DelegateType.PassesAlike; TO-DO "Platform: A Delegate Over nint Taken as One Over long on the 64-bit Target"): a MakeDelegate of a
// function over the one as a delegate of the other, both ways, by value and by reference, a static function's and a method's; and a
// Convert between such delegate types, which the verifier takes as any between references (the backend's DelegateKeepsRepresentation
// makes it the same delegate). Signed or not stays apart, as in a delegate's signature otherwise, and an nint is no int.
var nativeInt = HType.Primitive(PrimitiveKind.NInt);
var nativeUInt = HType.Primitive(PrimitiveKind.NUInt);
Check(DelegateType.PassesAlike(nativeInt, HType.I64) && DelegateType.PassesAlike(HType.I64, nativeInt) && DelegateType.PassesAlike(nativeUInt, HType.U64)
    && DelegateType.PassesAlike(HType.U64, nativeUInt) && DelegateType.PassesAlike(nints, longs) && DelegateType.PassesAlike(new ArrayType(ulongs), new ArrayType(nuints))
    && DelegateType.PassesAlike(HType.I32, HType.I32) && !DelegateType.PassesAlike(nativeInt, HType.U64) && !DelegateType.PassesAlike(nativeInt, nativeUInt)
    && !DelegateType.PassesAlike(nativeInt, HType.I32) && !DelegateType.PassesAlike(HType.I32, HType.U32) && !DelegateType.PassesAlike(nints, ulongs)
    && !DelegateType.PassesAlike(new ArrayType(HType.I32), new ArrayType(HType.U32)) && !DelegateType.PassesAlike(nints, new ArrayType(longs))
    && !DelegateType.PassesAlike(new PointerType(nativeInt), new PointerType(HType.I64)),
    "nint passes as long and nuint as ulong in a delegate's signature, their arrays too; signed or not apart, and not under a pointer");
DelegateType Passing(HType type, bool byRef) => byRef ? new DelegateType([type], HType.Void) { ByRef = [true] } : new DelegateType([type], type);
Module WithPassed(HType parameter, DelegateType type, bool method = false)
{
    var byRef = type.IsByRef(0);
    var body = byRef ? Block.Of(new Return(null)) : Block.Of(new Return(new ParamRef("x")));
    var passed = new Parameter("x", parameter) { ByRef = byRef };
    var function = method
        ? new Function("Counter.Pass", FunctionKind.Instance, "Counter", [new Parameter("this", new ClassType("Counter")), passed], byRef ? HType.Void : parameter, [], body)
        : new Function("Pass", FunctionKind.Static, null, [passed], byRef ? HType.Void : parameter, [], body);
    return WithFunction(function, WithMain(Block.Of(
        new Assign(new LocalRef("c"), new New("Counter", "Counter.ctor", [])),
        new Assign(new LocalRef("f"), new MakeDelegate(function.Name, method ? new LocalRef("c") : null, type)),
        new Return(new Const(0, HType.I32))),
        [new Local("c", new ClassType("Counter")), new Local("f", type)])) with { Capabilities = [.. valid.Capabilities, Capabilities.Delegates, Capabilities.Arrays] };
}
foreach (var byRef in new[] { false, true })
{
    var how = byRef ? " by reference" : "";
    foreach (var (parameter, made, what) in new (HType, HType, string)[]
    {
        (HType.I64, nativeInt, "a function over long as a delegate over nint"),
        (nativeInt, HType.I64, "a function over nint as a delegate over long"),
        (HType.U64, nativeUInt, "a function over ulong as a delegate over nuint"),
        (nativeUInt, HType.U64, "a function over nuint as a delegate over ulong"),
        (longs, nints, "a function over long[] as a delegate over nint[]"),
        (nints, longs, "a function over nint[] as a delegate over long[]"),
        (new ArrayType(longs), new ArrayType(nints), "a function over long[][] as a delegate over nint[][]"),
        (nuints, ulongs, "a function over nuint[] as a delegate over ulong[]"),
    })
    {
        var errors = Verifier.Verify(WithPassed(parameter, Passing(made, byRef)));
        Check(errors.IsEmpty, what + how + ": " + string.Join("; ", errors));
    }
    var methodErrors = Verifier.Verify(WithPassed(HType.I64, Passing(nativeInt, byRef), method: true));
    Check(methodErrors.IsEmpty, "a method over long as a delegate over nint on its object" + how + ": " + string.Join("; ", methodErrors));
    Rejects(WithPassed(nativeInt, Passing(HType.I32, byRef)), "NCP0006", "a function over nint as a delegate over int" + how);
    Rejects(WithPassed(HType.I32, Passing(nativeInt, byRef)), "NCP0006", "a function over int as a delegate over nint" + how);
    Rejects(WithPassed(nativeInt, Passing(HType.U64, byRef)), "NCP0006", "a function over nint as a delegate over ulong" + how);
    Rejects(WithPassed(HType.I32, Passing(HType.U32, byRef)), "NCP0006", "a function over int as a delegate over uint" + how);
    Rejects(WithPassed(nints, Passing(ulongs, byRef)), "NCP0006", "a function over nint[] as a delegate over ulong[]" + how);
    Rejects(WithPassed(nints, Passing(new ArrayType(HType.I32), byRef)), "NCP0006", "a function over nint[] as a delegate over int[]" + how);
}
Module PassedConvert(DelegateType from, DelegateType to) => WithMain(Block.Of(
    new Assign(new LocalRef("to"), new HConvert(new LocalRef("from"), to)), new Return(new Const(0, HType.I32))),
    [new Local("from", from), new Local("to", to)]) with { Capabilities = [.. valid.Capabilities, Capabilities.Delegates, Capabilities.Arrays] };
foreach (var (from, to, what) in new (DelegateType, DelegateType, string)[]
{
    (Passing(HType.I64, false), Passing(nativeInt, false), "a delegate over long as one over nint"),
    (Passing(nativeInt, false), Passing(HType.I64, false), "a delegate over nint as one over long"),
    (Passing(HType.U64, false), Passing(nativeUInt, false), "a delegate over ulong as one over nuint"),
    (Passing(nativeUInt, false), Passing(HType.U64, false), "a delegate over nuint as one over ulong"),
    (Passing(HType.I64, true), Passing(nativeInt, true), "a delegate over a ref long as one over a ref nint"),
    (Passing(nativeInt, true), Passing(HType.I64, true), "a delegate over a ref nint as one over a ref long"),
    (Passing(longs, false), Passing(nints, false), "a delegate over long[] as one over nint[]"),
    (Passing(nints, true), Passing(longs, true), "a delegate over a ref nint[] as one over a ref long[]"),
})
{
    var errors = Verifier.Verify(PassedConvert(from, to));
    Check(errors.IsEmpty, what + ": " + string.Join("; ", errors));
}

// NCP0018: break outside a loop or breakable block, continue outside a loop; a loop that only a break leaves.
var i = new LocalRef("i");
var looping = WithMain(Block.Of(
    new While(new Const(true, HType.Bool), Block.Of(
        new If(new Binary(BinaryOp.Eq, i, new Const(3, HType.I32)), Block.Of(new Continue()), null),
        new BreakableBlock(Block.Of(new If(new Binary(BinaryOp.Gt, i, new Const(5, HType.I32)), Block.Of(new Break()), null))),
        new If(new Binary(BinaryOp.Gt, i, new Const(9, HType.I32)), Block.Of(new Break()), null)))
    { Step = Block.Of(new Assign(i, new Binary(BinaryOp.Add, i, new Const(1, HType.I32)))) },
    new Return(new Conditional(new Binary(BinaryOp.Gt, i, new Const(0, HType.I32)), i, new Const(0, HType.I32)))),
    [new Local("i", HType.I32)]);
Check(Verifier.Verify(looping).IsEmpty, "a loop with continue, a step, a breakable block and break: " + string.Join("; ", Verifier.Verify(looping)));
Rejects(WithMain(Block.Of(new Break(), new Return(new Const(0, HType.I32)))), "NCP0018", "break outside a loop");
Rejects(WithMain(Block.Of(new BreakableBlock(Block.Of(new Continue())), new Return(new Const(0, HType.I32)))), "NCP0018", "continue in a breakable block outside a loop");
Rejects(WithMain(Block.Of(new While(new Const(true, HType.Bool), Block.Of(new Break())))), "NCP0010", "a loop left by break that does not return after it");
Rejects(WithMain(Block.Of(new Return(new Conditional(new Const(true, HType.Bool), new Const(1, HType.I32), new Const(1L, HType.I64))))), "NCP0006", "?: with branches of different types");

// Globals (C#'s static fields): read and assigned through GlobalRef; unique, of a defined type, with a fitting initial value.
var withGlobal = WithMain(Block.Of(
    new Assign(new GlobalRef("count"), new Binary(BinaryOp.Add, new GlobalRef("count"), new Const(1, HType.I32))),
    new Return(new GlobalRef("count")))) with { Globals = [new Global("count", HType.I32) { Initial = new Const(41, HType.I32) }] };
Check(Verifier.Verify(withGlobal).IsEmpty, "a global read and assigned: " + string.Join("; ", Verifier.Verify(withGlobal)));
Rejects(withGlobal with { Globals = [new Global("count", HType.I32), new Global("count", HType.I32)] }, "NCP0003", "a duplicate global");
Rejects(withGlobal with { Globals = [new Global("count", HType.I32) { Initial = new Const(1L, HType.I64) }] }, "NCP0006", "a global's initial value of another type");
Rejects(withGlobal with { Globals = [new Global("count", HType.I32), new Global("other", new ClassType("Missing"))] }, "NCP0004", "a global of an undefined class");
Rejects(withGlobal with { Globals = [] }, "NCP0007", "an undefined global");

// NCP0019: a sequence expression (an object initializer) runs assignments and expression statements, then yields its value.
var sequence = WithMain(Block.Of(new Return(new Call("Counter.Get", [new Sequence(
    [new Assign(c, new New("Counter", "Counter.ctor", [])), new ExprStmt(new Call("Counter.Increment", [c]))], c)]))));
Check(Verifier.Verify(sequence).IsEmpty, "a sequence expression: " + string.Join("; ", Verifier.Verify(sequence)));
Rejects(WithMain(Block.Of(new Return(new Sequence([new Return(new Const(1, HType.I32))], new Const(0, HType.I32))))), "NCP0019", "a return inside a sequence expression");
// A cleanup inside one, a try with only a finally, which frees the object an initializer was building should it throw
// (TO-DO "Native C#: An Initializer That Throws Frees What It Made"); a try that catches, or a finally that returns, is control flow.
var cleanupInSequence = WithMain(Block.Of(new Return(new Call("Counter.Get", [new Sequence(
    [new Assign(c, new New("Counter", "Counter.ctor", [])),
     new Try(Block.Of(new ExprStmt(new Call("Counter.Increment", [c]))), [], Block.Of(new Free(c), new Assign(c, new Const(null, HType.Null))))], c)]))));
Check(Verifier.Verify(cleanupInSequence).IsEmpty, "a cleanup in a sequence expression: " + string.Join("; ", Verifier.Verify(cleanupInSequence)));
Rejects(WithMain(Block.Of(new Return(new Call("Counter.Get", [new Sequence(
    [new Assign(c, new New("Counter", "Counter.ctor", [])),
     new Try(Block.Of(new ExprStmt(new Call("Counter.Increment", [c]))), [new Catch("Counter", null, null, Block.Of())], null)], c)])))), "NCP0019", "a try that catches inside a sequence expression");
Rejects(WithMain(Block.Of(new Return(new Sequence(
    [new Try(Block.Of(), [], Block.Of(new Return(new Const(1, HType.I32))))], new Const(0, HType.I32))))), "NCP0019", "a cleanup whose finally returns, inside a sequence expression");
// A by-reference local bound inside one (an increment whose value is used, of a reference a call returns; TO-DO "Native C#:
// An Increment of a Computed Object's Member").
var boundInSequence = WithMain(Block.Of(new Return(new Sequence([new BindRef("r", new LocalRef("n")), new Assign(new LocalRef("r"), new Const(2, HType.I32))], new LocalRef("n")))),
    [new Local("n", HType.I32), new Local("r", HType.I32) { ByRef = true }]);
Check(Verifier.Verify(boundInSequence).IsEmpty, "a by-reference local bound in a sequence expression: " + string.Join("; ", Verifier.Verify(boundInSequence)));

// Strings and chars: + and == on strings, length and indexing; chars only compare; explicit lifetime operations
// only in a module whose lifetimes are explicit (NCP0020).
var text = new Const("abc", HType.String);
var stringy = WithMain(Block.Of(new Return(new Binary(BinaryOp.Add, new StringLength(new Binary(BinaryOp.Add, text, new Const(null, HType.Null))),
    new HConvert(new StringChar(text, new Const(1, HType.I32)), HType.I32))))) with { Capabilities = valid.Capabilities.Add(Capabilities.Strings) };
Check(Verifier.Verify(stringy).IsEmpty, "string length, indexing and concatenation: " + string.Join("; ", Verifier.Verify(stringy)));
Rejects(stringy with { Capabilities = valid.Capabilities }, "NCP0002", "strings without their capability");
// A type's runtime name (C#'s typeof): a string, of a type the module defines.
var named = WithMain(Block.Of(new Return(new StringLength(new TypeName(new ClassType("Counter")))))) with { Capabilities = stringy.Capabilities };
Check(Verifier.Verify(named).IsEmpty, "a class's type name: " + string.Join("; ", Verifier.Verify(named)));
Rejects(WithMain(Block.Of(new Return(new StringLength(new TypeName(new ClassType("Missing")))))) with { Capabilities = stringy.Capabilities }, "NCP0004", "the type name of an undefined class");
// The system's values and a type's references (Environment, RuntimeHelpers): an i64 tick count, a bool of a defined type, not of an undefined one.
var system = WithMain(Block.Of(new Return(new Conditional(new ContainsReferences(new ClassType("Counter")), new HConvert(new SystemValue(SystemValueKind.TickCount), HType.I32), new SystemValue(SystemValueKind.ProcessorCount)))));
Check(Verifier.Verify(system).IsEmpty, "system values and a class's references: " + string.Join("; ", Verifier.Verify(system)));
Rejects(WithMain(Block.Of(new Return(new Conditional(new ContainsReferences(new ClassType("Missing")), new Const(1, HType.I32), new Const(0, HType.I32))))), "NCP0004", "the references of an undefined class");
// A fused multiply-add of three doubles or of three floats, where the processor's features have FMA (TO-DO "Native C#: The
// Core's Math at Speed"); of ints, or of a double, a float and a double, it is rejected.
FusedMultiplyAdd Fma(HType type, object one) => new(new Const(one, type), new Const(one, type), new Const(one, type));
var hasFma = new Binary(BinaryOp.Ne, new Binary(BinaryOp.And, new SystemValue(SystemValueKind.ProcessorFeatures), new Const(ProcessorFeature.Fma, HType.I64)), new Const(0L, HType.I64));
var fused = WithMain(Block.Of(new Return(new HConvert(new Conditional(hasFma, Fma(HType.F64, 1.0), new HConvert(Fma(HType.F32, 1.0f), HType.F64)), HType.I32))));
Check(Verifier.Verify(fused).IsEmpty, "fused multiply-adds of doubles and of floats where the processor has FMA: " + string.Join("; ", Verifier.Verify(fused)));
Rejects(WithMain(Block.Of(new Return(Fma(HType.I32, 1)))), "NCP0006", "a fused multiply-add of ints");
Rejects(WithMain(Block.Of(new Return(new HConvert(new FusedMultiplyAdd(new Const(1.0, HType.F64), new Const(1.0f, HType.F32), new Const(1.0, HType.F64)), HType.I32)))), "NCP0006", "a fused multiply-add of a double, a float and a double");
// A 128-bit product's high half of two ulongs, and the leading zeros of a uint or a ulong; of other types they are rejected.
var productBits = WithMain(Block.Of(new Return(new Binary(BinaryOp.Add, new HConvert(new MultiplyHigh(new Const(3UL, HType.U64), new Const(5UL, HType.U64)), HType.I32),
    new Binary(BinaryOp.Add, new LeadingZeroCount(new Const(1UL, HType.U64)), new LeadingZeroCount(new Const(1U, HType.U32)))))));
Check(Verifier.Verify(productBits).IsEmpty, "a product's high half and leading zeros: " + string.Join("; ", Verifier.Verify(productBits)));
Rejects(WithMain(Block.Of(new Return(new HConvert(new MultiplyHigh(new Const(3L, HType.I64), new Const(5UL, HType.U64)), HType.I32)))), "NCP0006", "the high half of a long's product");
Rejects(WithMain(Block.Of(new Return(new LeadingZeroCount(new Const(1, HType.I32))))), "NCP0006", "the leading zeros of an int");
// Pointers: an address of a local, read and written through, a block on the stack, a type's size; a pointer to an undefined class, what a non-pointer points to and the address of a value are rejected.
var pointed = WithMain(Block.Of(new Assign(new Deref(new AddressOf(new LocalRef("x"))), new SizeOf(HType.I64)), new Return(new Binary(BinaryOp.Add, new Deref(new StackAlloc(HType.I32, new Const(4, HType.I32))), new LocalRef("x")))), [new Local("x", HType.I32)]);
Check(Verifier.Verify(pointed).IsEmpty, "an address read and written through, a stackalloc and a size: " + string.Join("; ", Verifier.Verify(pointed)));
Rejects(WithMain(Block.Of(new Return(new SizeOf(new PointerType(new ClassType("Missing")))))), "NCP0004", "a pointer to an undefined class");
Rejects(WithMain(Block.Of(new Return(new Deref(new LocalRef("x")))), [new Local("x", HType.I32)]), "NCP0006", "what an int points to");
Rejects(WithMain(Block.Of(new Return(new Deref(new AddressOf(new Const(1, HType.I32)))))), "NCP0006", "the address of a constant");
// A field's offset (FieldOffset; the across draft's 8.10, item 9): of a class's own field, of a base's, of a struct's, accepted and
// listed; of a type parameter, not closed yet, of a field the type has not, and of an undefined class, rejected.
var offsetModule = WithMain(Block.Of(new Return(new Binary(BinaryOp.Add, new Binary(BinaryOp.Add, new FieldOffset(new ClassType("Deep"), "extra"),
    new FieldOffset(new ClassType("Deep"), "count")), new FieldOffset(new StructType("Pair"), "b"))))) with
{
    Classes = [.. valid.Classes, new ClassDef("Deep", "Counter", [new Field("extra", HType.I32)], [])],
    Structs = [new StructDef("Pair", [new Field("a", HType.I8), new Field("b", HType.I64)])],
};
Check(Verifier.Verify(offsetModule).IsEmpty && HnirText.Write(offsetModule).Contains("(field-offset(Deep, extra) + field-offset(Deep, count))", StringComparison.Ordinal)
    && HnirText.Write(offsetModule).Contains("field-offset(Pair, b)", StringComparison.Ordinal),
    "a field's offset in a class, in its base and in a struct, listed: " + string.Join("; ", Verifier.Verify(offsetModule)));
Module OffsetOf(FieldOffset offset) => offsetModule with
{
    Functions = offsetModule.Functions.Select(f => f.Name == "Main" ? f with { Body = Block.Of(new Return(offset)) } : f).ToImmutableArray(),
};
var offsetGeneric = offsetModule with
{
    Functions = [.. offsetModule.Functions, new Function("OffsetIn", FunctionKind.Static, null, [], HType.I32, [], Block.Of(new Return(new FieldOffset(new TypeParameterType("T"), "count"))))
        { TypeParameters = [new TypeParameterDef("T") { BaseClass = new ClassType("Counter") }] }],
};
Rejects(offsetGeneric, "NCP0006", "a field's offset in a type parameter, before its type is closed");
Rejects(OffsetOf(new FieldOffset(new ClassType("Deep"), "missing")), "NCP0007", "a field's offset of a field the class and its bases have not");
Rejects(OffsetOf(new FieldOffset(new StructType("Pair"), "count")), "NCP0007", "a field's offset of a field the struct has not");
Rejects(OffsetOf(new FieldOffset(new ClassType("Missing"), "count")), "NCP0004", "a field's offset in an undefined class");
Rejects(OffsetOf(new FieldOffset(HType.I32, "count")), "NCP0006", "a field's offset in an int");
// Vectors: made of four ints or one for all, added, an element read; three elements, a vector of strings and a vector added to an int are rejected.
var vectors = WithMain(Block.Of(new Return(new VectorElement(new Binary(BinaryOp.Add, new MakeVector(new VectorType(HType.I32, 128), [new Const(1, HType.I32), new Const(2, HType.I32), new Const(3, HType.I32), new Const(4, HType.I32)]), new MakeVector(new VectorType(HType.I32, 128), [new Const(5, HType.I32)])), new Const(3, HType.I32)))));
Check(Verifier.Verify(vectors).IsEmpty, "vectors made, added and read: " + string.Join("; ", Verifier.Verify(vectors)));
Rejects(WithMain(Block.Of(new Return(new VectorElement(new MakeVector(new VectorType(HType.I32, 128), [new Const(1, HType.I32), new Const(2, HType.I32), new Const(3, HType.I32)]), new Const(0, HType.I32))))), "NCP0006", "a vector of four ints made of three");
Rejects(WithMain(Block.Of(new Return(new SizeOf(new VectorType(HType.String, 128))))), "NCP0006", "a vector of strings");
Rejects(WithMain(Block.Of(new Return(new VectorElement(new Binary(BinaryOp.Add, new MakeVector(new VectorType(HType.I32, 128), [new Const(1, HType.I32)]), new Const(1, HType.I32)), new Const(0, HType.I32))))), "NCP0014", "a vector added to an int");
// A value's bits as another primitive of its size (BitConverter), and not of another size.
var reinterpreted = WithMain(Block.Of(new Return(new BitCast(new BitCast(new Const(42, HType.I32), HType.F32), HType.I32))));
Check(Verifier.Verify(reinterpreted).IsEmpty, "an int's bits as a float and back: " + string.Join("; ", Verifier.Verify(reinterpreted)));
Rejects(WithMain(Block.Of(new Return(new HConvert(new BitCast(new Const(42, HType.I32), HType.F64), HType.I32)))), "NCP0014", "an int's bits as a double");
Rejects(WithMain(Block.Of(new Return(new HConvert(new Binary(BinaryOp.Add, new Const('a', HType.Char), new Const('b', HType.Char)), HType.I32)))), "NCP0014", "adding two chars");
Rejects(WithMain(Block.Of(new Return(new StringLength(new Binary(BinaryOp.Sub, text, text))))) with { Capabilities = stringy.Capabilities }, "NCP0014", "subtracting strings");
Rejects(WithMain(Block.Of(new Return(new StringLength(new Retain(text))))) with { Capabilities = stringy.Capabilities }, "NCP0020", "Retain in a module whose lifetimes are implicit");
Check(Verifier.Verify(WithMain(Block.Of(new Release(text), new Return(new Const(0, HType.I32)))) with { Capabilities = stringy.Capabilities, LifetimesExplicit = true }).IsEmpty,
    "Release in a module whose lifetimes are explicit");

// Atomic operations on places, and a function's address for the system (TO-DO "Async and Await").
var counter = new LocalRef("n");
var held = new LocalRef("s");
var atomics = WithMain(Block.Of(
    new ExprStmt(new Atomic(AtomicOp.Add, counter, new Const(2, HType.I32), null)),
    new ExprStmt(new Atomic(AtomicOp.CompareExchange, counter, new Const(5, HType.I32), new Const(2, HType.I32))),
    new ExprStmt(new Atomic(AtomicOp.Exchange, held, text, null)),
    new ExprStmt(new Atomic(AtomicOp.CompareExchange, held, text, new Const(null, HType.Null))),
    new ExprStmt(new Atomic(AtomicOp.Write, held, new Const(null, HType.Null), null)),
    new ExprStmt(new Atomic(AtomicOp.Fence, null, null, null)),
    new Return(new Atomic(AtomicOp.Read, counter, null, null))), [new Local("n", HType.I32), new Local("s", HType.String)]) with { Capabilities = stringy.Capabilities };
Check(Verifier.Verify(atomics).IsEmpty, "atomic operations on an int and a string: " + string.Join("; ", Verifier.Verify(atomics)));
Module WithAtomic(Expr atomic) => WithMain(Block.Of(new ExprStmt(atomic), new Return(new Const(0, HType.I32))), [new Local("n", HType.I32), new Local("s", HType.String)])
    with { Capabilities = stringy.Capabilities };
Rejects(WithAtomic(new Atomic(AtomicOp.Add, held, text, null)), "NCP0014", "an atomic add of a string");
Rejects(WithAtomic(new Atomic(AtomicOp.Exchange, new Const(1, HType.I32), new Const(2, HType.I32), null)), "NCP0006", "an atomic exchange of a constant");
Rejects(WithAtomic(new Atomic(AtomicOp.CompareExchange, counter, new Const(2, HType.I32), null)), "NCP0006", "a compare-exchange without a comparand");
Rejects(WithAtomic(new Atomic(AtomicOp.Exchange, counter, new Const(2L, HType.I64), null)), "NCP0006", "an atomic exchange of a long into an int");
var entry = new Function("Entry", FunctionKind.Static, null, [new Parameter("parameter", new PointerType(HType.Void))], HType.U32, [], Block.Of(new Return(new Const(0u, HType.U32))));
Module Addressing(Function target) => WithMain(Block.Of(new ExprStmt(new FunctionAddress(target.Name)), new Return(new Const(0, HType.I32)))) is var m
    ? m with { Functions = m.Functions.Add(target) } : m;
Check(Verifier.Verify(Addressing(entry)).IsEmpty, "a static function's address: " + string.Join("; ", Verifier.Verify(Addressing(entry))));
var reals = entry with { Parameters = [new Parameter("x", HType.F64), new Parameter("y", HType.F32)], Return = HType.F64, Body = Block.Of(new Return(new Const(0.5, HType.F64))) };
Check(Verifier.Verify(Addressing(reals)).IsEmpty, "the address of a function of a double and a float that returns a double: " + string.Join("; ", Verifier.Verify(Addressing(reals))));
Rejects(Addressing(entry with { Parameters = [new Parameter("parameter", HType.F64) { ByRef = true }] }), "NCP0027", "the address of a function of a double by reference");
Rejects(Addressing(entry with { Parameters = [new Parameter("parameter", HType.String)] }), "NCP0027", "the address of a function of a string");

// The address of native code as a delegate that calls it (TO-DO "Platform: Delegates of Native Code"): its parameters and
// result as an export's, primitives and pointers by value and any type by reference; others are NCP0014.
Module NativeDelegate(DelegateType type) => WithMain(Block.Of(
    new ExprStmt(new HConvert(new HConvert(new Const(0L, HType.I64), new PointerType(HType.Void)), type)), new Return(new Const(0, HType.I32)))) is var m
    ? m with { Capabilities = m.Capabilities.Add(Capabilities.Delegates).Add(Capabilities.Strings) } : m;
var nativeOk = Verifier.Verify(NativeDelegate(new DelegateType([HType.I32, HType.F64, new PointerType(HType.Void), HType.Bool], HType.Bool)));
Check(nativeOk.IsEmpty, "an address as a delegate of primitives and a pointer: " + string.Join("; ", nativeOk));
var nativeByRef = Verifier.Verify(NativeDelegate(new DelegateType([HType.String], HType.Void) { ByRef = [true] }));
Check(nativeByRef.IsEmpty, "an address as a delegate of a string by reference: " + string.Join("; ", nativeByRef));
Rejects(NativeDelegate(new DelegateType([HType.String], HType.I32)), "NCP0014", "an address as a delegate of a string");
Rejects(NativeDelegate(new DelegateType([HType.I32], HType.String)), "NCP0014", "an address as a delegate that returns a string");
Rejects(Addressing(entry with { TypeParameters = [new TypeParameterDef("T")] }), "NCP0027", "the address of a generic function");
Rejects(WithMain(Block.Of(new ExprStmt(new FunctionAddress("Missing")), new Return(new Const(0, HType.I32)))), "NCP0007", "the address of a function that is not defined");

// Failures: the class thrown for each must exist, with a constructor that takes only the receiver.
var failing = valid with { Failures = ImmutableDictionary<Failure, FailureClass>.Empty.Add(Failure.NullReference, new FailureClass("Counter", "Counter.ctor")) };
Check(Verifier.Verify(failing).IsEmpty, "a failure thrown as a class with a constructor: " + string.Join("; ", Verifier.Verify(failing)));
Rejects(valid with { Failures = failing.Failures.SetItem(Failure.NullReference, new FailureClass("Missing", "Missing.ctor")) }, "NCP0004", "a failure class that is not defined");
Rejects(valid with { Failures = failing.Failures.SetItem(Failure.NullReference, new FailureClass("Counter", "Counter.Get")) }, "NCP0016", "a failure class's constructor that is a method");
// A cast's failure detailed by a static function of the object and the type's runtime name (TO-DO "Native C#: A Failed Interface Cast's Message").
var castFailed = new Function("Failed", FunctionKind.Static, null, [new Parameter("value", HType.Object), new Parameter("type", HType.String)], HType.Void, [], Block.Of(new Return(null)));
var detailing = failing with
{
    Functions = failing.Functions.Add(castFailed), Capabilities = failing.Capabilities.Add(Capabilities.Strings),
    Failures = failing.Failures.Add(Failure.InvalidCast, new FailureClass("Counter", "Counter.ctor") { Detailed = "Failed" }),
};
Check(Verifier.Verify(detailing).IsEmpty, "a cast's failure detailed by a static function of an object and a string: " + string.Join("; ", Verifier.Verify(detailing)));
Rejects(detailing with { Failures = detailing.Failures.SetItem(Failure.InvalidCast, new FailureClass("Counter", "Counter.ctor") { Detailed = "Counter.Get" }) }, "NCP0016",
    "a cast's failure detailed by a method");
Rejects(detailing with { Functions = detailing.Functions.Replace(castFailed, castFailed with { Parameters = [castFailed.Parameters[0]] }) }, "NCP0016",
    "a cast's failure detailed by a function without the type's name");
// A fault's constructor (Documents/architecture/access-violation-v1-draft.md, section 6.1): a constructor of the failure's class of the
// receiver, the code and data addresses (void*) and the access (int), and the capability exceptions.faults, which it and a class for
// AccessViolation use; listed fault, kept by the bytes at format 39 and by pruning.
var faultPointer = new PointerType(HType.Void);
var faultMade = new Function("Counter.fault", FunctionKind.Constructor, "Counter",
    [new Parameter("this", new ClassType("Counter")), new Parameter("code", faultPointer), new Parameter("data", faultPointer), new Parameter("access", HType.I32)],
    HType.Void, [], Block.Of());
var faulting = failing with
{
    Functions = failing.Functions.Add(faultMade), Capabilities = failing.Capabilities.Add(Capabilities.ExceptionFaults),
    Failures = failing.Failures.SetItem(Failure.NullReference, new FailureClass("Counter", "Counter.ctor") { FaultConstructor = "Counter.fault" })
        .Add(Failure.AccessViolation, new FailureClass("Counter", "Counter.ctor") { FaultConstructor = "Counter.fault" }),
};
Check(Verifier.Verify(faulting).IsEmpty, "a fault's constructor of the receiver, two addresses and an access: " + string.Join("; ", Verifier.Verify(faulting)));
Check(Verifier.PlatformCapabilities.Contains(Capabilities.ExceptionFaults) && Capabilities.ExceptionFaults == "exceptions.faults", "the platform provides exceptions.faults");
Rejects(faulting with { Failures = faulting.Failures.SetItem(Failure.NullReference, new FailureClass("Counter", "Counter.ctor") { FaultConstructor = "Counter.Get" }) },
    "NCP0016", "a fault's constructor that is a method");
Rejects(faulting with { Failures = faulting.Failures.SetItem(Failure.NullReference, new FailureClass("Counter", "Counter.ctor") { FaultConstructor = "Missing" }) },
    "NCP0016", "a fault's constructor that is not defined");
Rejects(faulting with { Functions = faulting.Functions.Replace(faultMade, faultMade with { Parameters = faultMade.Parameters.RemoveAt(3) }) }, "NCP0016",
    "a fault's constructor without the access");
Rejects(faulting with { Functions = faulting.Functions.Replace(faultMade, faultMade with { Parameters = faultMade.Parameters.SetItem(1, new Parameter("code", HType.I64)) }) },
    "NCP0016", "a fault's constructor whose code address is a long");
Rejects(faulting with { Functions = faulting.Functions.Replace(faultMade, faultMade with { Parameters = faultMade.Parameters.SetItem(3, new Parameter("access", HType.I32) { ByRef = true }) }) },
    "NCP0016", "a fault's constructor whose access is by reference");
Rejects(faulting with { Classes = faulting.Classes.Add(new ClassDef("Other", null, [], [])), Functions = faulting.Functions.Replace(faultMade, faultMade with { Owner = "Other",
    Parameters = faultMade.Parameters.SetItem(0, new Parameter("this", new ClassType("Other"))) }) }, "NCP0016", "a fault's constructor of another class");
Rejects(faulting with { Capabilities = failing.Capabilities }, "NCP0002", "a fault's constructor in a module that does not declare exceptions.faults");
Rejects(failing with { Failures = failing.Failures.Add(Failure.AccessViolation, new FailureClass("Counter", "Counter.ctor")) }, "NCP0002",
    "a class for AccessViolation in a module that does not declare exceptions.faults");
Check(Verifier.Verify(valid with { Capabilities = valid.Capabilities.Add(Capabilities.ExceptionFaults) }).IsEmpty, "a module may declare exceptions.faults and name no class for a fault");

// NCP0021: an argument passed by reference is a place of exactly the parameter's type.
var setter = new Function("Set", FunctionKind.Static, null, [new Parameter("p", HType.I32) { ByRef = true }], HType.Void, [],
    Block.Of(new Assign(new ParamRef("p"), new Const(1, HType.I32))));
Module CallsSet(Expr argument, HType localType)
{
    var module = WithMain(Block.Of(new ExprStmt(new Call("Set", [argument])), new Return(new Const(0, HType.I32))), [new Local("i", localType)]);
    return module with { Functions = module.Functions.Add(setter) };
}
Check(Verifier.Verify(CallsSet(new LocalRef("i"), HType.I32)).IsEmpty, "a local passed by reference: " + string.Join("; ", Verifier.Verify(CallsSet(new LocalRef("i"), HType.I32))));
Rejects(CallsSet(new Const(1, HType.I32), HType.I32), "NCP0021", "a constant passed by reference");
Rejects(CallsSet(new LocalRef("i"), HType.I64), "NCP0006", "a long local passed by reference for an int");
// C#'s temporary for an `in` argument that is a value: a sequence that assigns a local, whose value is that local.
var heldArgument = new Sequence([new Assign(new LocalRef("i"), new Const(2, HType.I32))], new LocalRef("i"));
Check(Verifier.Verify(CallsSet(heldArgument, HType.I32)).IsEmpty, "a sequence ending in a place passed by reference: " + string.Join("; ", Verifier.Verify(CallsSet(heldArgument, HType.I32))));
Rejects(CallsSet(heldArgument with { Value = new Const(2, HType.I32) }, HType.I32), "NCP0021", "a sequence ending in a constant passed by reference");

// Structs: a method's receiver is its struct by reference, and only a field of a place can be assigned.
var pointType = new StructType("Pt");
var bump = new Function("Pt.Bump", FunctionKind.Instance, "Pt", [new Parameter("this", pointType) { ByRef = true }], HType.Void, [],
    Block.Of(new Assign(new FieldRef(new ParamRef("this"), "Pt", "x"), new Const(3, HType.I32))));
Module WithPoint(Stmt store, Function method)
{
    var module = WithMain(Block.Of(new Assign(new LocalRef("pt"), new Default(pointType)), store, new ExprStmt(new Call("Pt.Bump", [new LocalRef("pt")])),
        new Return(new FieldRef(new LocalRef("pt"), "Pt", "x"))), [new Local("pt", pointType)]);
    return module with { Structs = [new StructDef("Pt", [new Field("x", HType.I32)])], Functions = module.Functions.Add(method) };
}
var pointStore = new Assign(new FieldRef(new LocalRef("pt"), "Pt", "x"), new Const(2, HType.I32));
Check(Verifier.Verify(WithPoint(pointStore, bump)).IsEmpty, "a struct with a method, a default value and a field store: " + string.Join("; ", Verifier.Verify(WithPoint(pointStore, bump))));
Rejects(WithPoint(pointStore, bump with { Parameters = [new Parameter("this", pointType)] }), "NCP0016", "a struct method whose receiver is not by reference");
Rejects(WithPoint(new Assign(new FieldRef(new Default(pointType), "Pt", "x"), new Const(2, HType.I32)), bump), "NCP0013", "a store into a field of a struct value");

// Boxes: a primitive boxed, tested and unboxed verifies; a box of a string, and unboxing to a string, do not.
var boxing = WithMain(Block.Of(new Assign(new LocalRef("o"), new Box(new Const(7, HType.I32))),
    new If(new TypeTest(new LocalRef("o"), HType.I32), Block.Of(new Return(new Unbox(new LocalRef("o"), HType.I32))), null),
    new Return(new Const(0, HType.I32))), [new Local("o", HType.Object)]);
Check(Verifier.Verify(boxing).IsEmpty, "a primitive boxed, tested and unboxed: " + string.Join("; ", Verifier.Verify(boxing)));
Rejects(WithMain(Block.Of(new Assign(new LocalRef("o"), new Box(new Const("x", HType.String))), new Return(new Const(0, HType.I32))), [new Local("o", HType.Object)])
    with { Capabilities = valid.Capabilities.Add(Capabilities.Strings) }, "NCP0006", "a box of a string");
Rejects(WithMain(Block.Of(new ExprStmt(new Unbox(new Default(HType.Object), HType.String)), new Return(new Const(0, HType.I32))))
    with { Capabilities = valid.Capabilities.Add(Capabilities.Strings) }, "NCP0006", "unboxing to a string");

// Nullables: a value wrapped, tested and read verifies; a nullable of a class, and HasValue of an int, do not.
var nullableInt = new NullableType(HType.I32);
var nullable = WithMain(Block.Of(new Assign(new LocalRef("n"), new MakeNullable(new Const(7, HType.I32))),
    new If(new HasValue(new LocalRef("n")), Block.Of(new Return(new ValueOf(new LocalRef("n"), true))), null),
    new Return(new ValueOf(new Default(nullableInt), false))), [new Local("n", nullableInt)]);
Check(Verifier.Verify(nullable).IsEmpty, "a nullable wrapped, tested and read: " + string.Join("; ", Verifier.Verify(nullable)));
Rejects(WithMain(Block.Of(new Return(new Const(0, HType.I32))), [new Local("n", new NullableType(new ClassType("Counter")))]), "NCP0006", "a nullable of a class");
Rejects(WithMain(Block.Of(new If(new HasValue(new Const(1, HType.I32)), Block.Of(), null), new Return(new Const(0, HType.I32)))), "NCP0006", "HasValue of an int");

// FailFast: one with a string message verifies; one whose message is an int does not. It ends a function as return does.
var failFast = WithMain(Block.Of(new If(new Const(false, HType.Bool), Block.Of(new FailFast(new Const("boom", HType.String))), null), new Return(new Const(0, HType.I32))))
    with { Capabilities = valid.Capabilities.Add(Capabilities.Strings) };
Check(Verifier.Verify(failFast).IsEmpty, "a fail-fast with a message: " + string.Join("; ", Verifier.Verify(failFast)));
Rejects(WithMain(Block.Of(new FailFast(new Const(1, HType.I32)))), "NCP0006", "a fail-fast whose message is an int");

// Generic templates (Documents/architecture/generics-v1-draft.md, sections 3 and 4): a generic class, a generic method,
// a constrained one and a constructed base verify. Rejected: templates without their capability, a type parameter out
// of scope, the wrong number of type arguments (NCP0022), a violated constraint, arguments and fields that do not
// match the instantiation, null for an unconstrained type parameter, a conversion that no constraint allows, new()
// without its constraint, and a constrained call outside the constraints.
var tT = new TypeParameterType("T");
var tU = new TypeParameterType("U");
var tC = new TypeParameterType("C");
var tV = new TypeParameterType("V");
var boxOfT = new ClassType("Box<T>") { TypeArguments = [tT] };
var boxOfInt = new ClassType("Box<T>") { TypeArguments = [HType.I32] };
var counterType = new ClassType("Counter");
Function Over(string name, HType result, Stmt body, TypeParameterDef parameter, params Parameter[] parameters) =>
    new(name, FunctionKind.Static, null, [.. parameters], result, [], Block.Of(body)) { TypeParameters = [parameter] };
Module Templates(Block main, ImmutableArray<Local> locals, params Function[] more) => valid with
{
    Capabilities = valid.Capabilities.Add(Capabilities.GenericTemplates),
    Classes = valid.Classes.Add(new ClassDef("Box<T>", null, [new Field("value", tT)], []) { TypeParameters = [new TypeParameterDef("T")] }),
    Functions = [.. valid.Functions.Select(f => f.Name == "Main" ? f with { Body = main, Locals = locals } : f),
        new Function("Box<T>..ctor(T)", FunctionKind.Constructor, "Box<T>", [new Parameter("this", boxOfT), new Parameter("v", tT)], HType.Void, [],
            Block.Of(new Assign(new FieldRef(new ParamRef("this"), "Box<T>", "value"), new ParamRef("v")))),
        new Function("Box<T>.Get()", FunctionKind.Instance, "Box<T>", [new Parameter("this", boxOfT)], tT, [],
            Block.Of(new Return(new FieldRef(new ParamRef("this"), "Box<T>", "value")))),
        Over("Id<U>(U)", tU, new Return(new ParamRef("x")), new TypeParameterDef("U"), new Parameter("x", tU)),
        Over("Read<C>(C)", HType.I32, new Return(new Call("Counter.Get", [new HConvert(new ParamRef("c"), counterType)])),
            new TypeParameterDef("C") { BaseClass = counterType }, new Parameter("c", tC)),
        .. more],
};
var genericMain = Block.Of(
    new Assign(new LocalRef("b"), new New("Box<T>", "Box<T>..ctor(T)", [new Const(5, HType.I32)]) { TypeArguments = [HType.I32] }),
    new Assign(new LocalRef("n"), new FieldRef(new LocalRef("b"), "Box<T>", "value")),
    new Assign(new LocalRef("n"), new Call("Id<U>(U)", [new Call("Box<T>.Get()", [new LocalRef("b")]) { TypeArguments = [HType.I32] }]) { TypeArguments = [HType.I32] }),
    new Return(new Binary(BinaryOp.Add, new LocalRef("n"), new Call("Read<C>(C)", [new New("Counter", "Counter.ctor", [])]) { TypeArguments = [counterType] })));
ImmutableArray<Local> genericLocals = [new Local("b", boxOfInt), new Local("n", HType.I32)];
var templates = Templates(genericMain, genericLocals);
Check(Verifier.Verify(templates).IsEmpty, "a generic class, a generic method and a constrained one: " + string.Join("; ", Verifier.Verify(templates)));
Rejects(templates with { Capabilities = valid.Capabilities }, "NCP0002", "templates without their capability");
Rejects(Templates(genericMain, [.. genericLocals, new Local("t", tT)]), "NCP0004", "a type parameter out of scope");
Rejects(Templates(genericMain, [new Local("b", boxOfInt with { TypeArguments = [HType.I32, HType.I32] }), new Local("n", HType.I32)]), "NCP0022", "two type arguments for one parameter");
Rejects(Templates(genericMain, [new Local("b", new ClassType("Box<T>")), new Local("n", HType.I32)]), "NCP0022", "a generic class without its type argument");
Rejects(Templates(Block.Of(new Return(new Call("Read<C>(C)", [new Default(HType.Object)]) { TypeArguments = [HType.Object] })), genericLocals),
    "NCP0022", "a type argument outside its base-class constraint");
Rejects(Templates(Block.Of(new Assign(new LocalRef("b"), new New("Box<T>", "Box<T>..ctor(T)", [new Const(true, HType.Bool)]) { TypeArguments = [HType.I32] }),
    new Return(new Const(0, HType.I32))), genericLocals), "NCP0006", "a constructor argument that does not match the instantiation");
Rejects(Templates(Block.Of(new Assign(new LocalRef("f"), new FieldRef(new LocalRef("b"), "Box<T>", "value")), new Return(new Const(0, HType.I32))),
    [.. genericLocals, new Local("f", HType.Bool)]), "NCP0006", "a field of Box<T>[int] stored as a bool");
var nothing = Over("Nothing<V>()", tV, new Return(new Const(null, HType.Null)), new TypeParameterDef("V"));
Rejects(Templates(genericMain, genericLocals, nothing), "NCP0006", "null as an unconstrained type parameter");
var classNothing = nothing with { TypeParameters = [new TypeParameterDef("V") { Constraints = TypeParameterConstraints.Class }] };
Check(Verifier.Verify(Templates(genericMain, genericLocals, classNothing)).IsEmpty, "null as a type parameter constrained to class");
Rejects(Templates(genericMain, genericLocals, Over("Flag<V>(V)", HType.Bool, new Return(new HConvert(new ParamRef("v"), HType.Bool)),
    new TypeParameterDef("V"), new Parameter("v", tV))), "NCP0014", "a type parameter converted to bool");
// A type parameter that must convert to another (C#'s `where A : B`; TO-DO "M6: Binder: ImmutableArray"): its values
// convert to it, and a type argument that does not is refused.
var tA = new TypeParameterType("A");
var tB = new TypeParameterType("B");
var widen = new Function("Widen<A, B>(A)", FunctionKind.Static, null, [new Parameter("a", tA)], tB, [], Block.Of(new Return(new HConvert(new ParamRef("a"), tB))))
    { TypeParameters = [new TypeParameterDef("A") { ConvertsTo = ["B"] }, new TypeParameterDef("B")] };
Check(Verifier.Verify(Templates(genericMain, genericLocals, widen)).IsEmpty, "a type parameter converted to the one it must convert to: "
    + string.Join("; ", Verifier.Verify(Templates(genericMain, genericLocals, widen))));
Rejects(Templates(genericMain, genericLocals, widen with { TypeParameters = [new TypeParameterDef("A"), new TypeParameterDef("B")] }), "NCP0014",
    "a type parameter converted to another without the constraint");
Rejects(Templates(genericMain, genericLocals, widen with { TypeParameters = [new TypeParameterDef("A") { ConvertsTo = ["Z"] }, new TypeParameterDef("B")] }), "NCP0022",
    "a type parameter that must convert to one out of scope");
Rejects(Templates(Block.Of(new ExprStmt(new Call("Widen<A, B>(A)", [new Const(1, HType.I32)]) { TypeArguments = [HType.I32, HType.String] }), new Return(new Const(0, HType.I32))),
    genericLocals, widen), "NCP0022", "a type argument that does not convert to the other");
var make = Over("Make<V>()", tV, new Return(new NewOf(tV)), new TypeParameterDef("V") { Constraints = TypeParameterConstraints.New });
Check(Verifier.Verify(Templates(genericMain, genericLocals, make)).IsEmpty, "new V() under new()");
// Of any type parameter in scope, as Activator.CreateInstance<T>() (the core's Intrinsics.Created for Lazy<T>(); TO-DO "Native C#:
// Random, Guid, BitConverter, Nullable and Lazy: the Rest"): the specialization makes a struct's default or calls a class's constructor.
Check(Verifier.Verify(Templates(genericMain, genericLocals, make with { TypeParameters = [new TypeParameterDef("V")] })).IsEmpty, "new V() without new()");
Rejects(Templates(genericMain, genericLocals, make with { Body = Block.Of(new Return(new NewOf(new TypeParameterType("W")))) }), "NCP0006", "new W() of a type parameter out of scope");
Rejects(Templates(genericMain, genericLocals, Over("MakeInt<V>()", HType.I32, new Return(new NewOf(HType.I32)), new TypeParameterDef("V"))), "NCP0006", "new of a type that is not a type parameter");
var constrainedCall = Over("Describe<C>(C)", HType.I32, new Return(new ConstrainedCall(tC, "Counter.Describe", [new ParamRef("c")])),
    new TypeParameterDef("C") { BaseClass = counterType }, new Parameter("c", tC));
Check(Verifier.Verify(Templates(genericMain, genericLocals, constrainedCall)).IsEmpty, "a constrained call of a virtual method of the base-class constraint: "
    + string.Join("; ", Verifier.Verify(Templates(genericMain, genericLocals, constrainedCall))));
Rejects(Templates(genericMain, genericLocals, constrainedCall with { TypeParameters = [new TypeParameterDef("C")] }), "NCP0006", "a constrained call outside the constraints");

// NCP0034 ("Across" slice 1, Documents/architecture/pascal-csharp-across-draft.md, section 4): the root class named, not
// taken as the first class without a base. A module names its root (Module.RootClass), a class of its own without a base,
// not generic and not counted; other classes without a base may be beside it (Counter the root, Error and Box<T>
// hierarchies of their own), but object's operations reach only the root's virtual methods: a value method, a struct's
// override, a constrained call without a base class constraint. A module that names none keeps the rule from before: any
// class without a base for the first two, the only one for the third.
var rooted = valid with { RootClass = "Counter" };
Check(Verifier.Verify(rooted).IsEmpty, "a module naming its root beside another class without a base verifies: " + string.Join("; ", Verifier.Verify(rooted)));
Check(HnirText.Write(rooted).Contains("  root Counter\n") && !HnirText.Write(valid).Contains("  root "), "the root in the listing, where named");
Check(HnirText.Write(HnirBinary.ReadModule(HnirBinary.Write(rooted))) == HnirText.Write(rooted) && HnirBinary.ReadModule(HnirBinary.Write(rooted)).RootClass == "Counter",
    "the root through HNIR as bytes");
Rejects(valid with { RootClass = "Missing" }, "NCP0034", "a root that is not a class of the module");
Rejects(valid with { RootClass = "Special", Classes = valid.Classes.Add(new ClassDef("Special", "Counter", [], [])) }, "NCP0034", "a root with a base");
Rejects(Templates(genericMain, genericLocals) with { RootClass = "Box<T>" }, "NCP0034", "a generic root");
Rejects(CountedClasses(k => k with { Base = null }, "Shared") with { RootClass = "Shared" }, "NCP0034", "a counted root");
Check(rooted.IsRoot(rooted.Classes.Single(k => k.Name == "Counter")) && !rooted.IsRoot(rooted.Classes.Single(k => k.Name == "Error"))
    && valid.IsRoot(valid.Classes.Single(k => k.Name == "Error")), "IsRoot: the named root alone, or any class without a base where none is named");
var valuedRooted = valued with { RootClass = "Counter" };
Check(Verifier.Verify(valuedRooted).IsEmpty, "a value method of the named root's virtual method verifies: " + string.Join("; ", Verifier.Verify(valuedRooted)));
Rejects(valued with { RootClass = "Error" }, "NCP0007", "a value method of a class without a base that is not the named root");
var pointDescribe = new Function("Point.Describe", FunctionKind.Instance, "Point", [new Parameter("this", point) { ByRef = true }], HType.I32, [],
    Block.Of(new Return(new Const(2, HType.I32))));
var overridingStruct = structImplementing with
{
    Structs = [structImplementing.Structs[0] with { Implementations = [.. structImplementing.Structs[0].Implementations, new Implementation("Counter.Describe", "Point.Describe")] }],
    Functions = structImplementing.Functions.Add(pointDescribe),
};
Check(Verifier.Verify(overridingStruct).IsEmpty && Verifier.Verify(overridingStruct with { RootClass = "Counter" }).IsEmpty,
    "a struct's override of a root's virtual method verifies, its root named or not: " + string.Join("; ", Verifier.Verify(overridingStruct with { RootClass = "Counter" })));
Rejects(overridingStruct with { RootClass = "Error" }, "NCP0015", "a struct's override of a virtual method of a class without a base that is not the named root");
var unconstrained = constrainedCall with { TypeParameters = [new TypeParameterDef("C")] };
Check(Verifier.Verify(Templates(genericMain, genericLocals, unconstrained) with { RootClass = "Counter" }).IsEmpty,
    "a constrained call of the named root's virtual method without a base-class constraint verifies beside other classes without a base: "
    + string.Join("; ", Verifier.Verify(Templates(genericMain, genericLocals, unconstrained) with { RootClass = "Counter" })));
Rejects(Templates(genericMain, genericLocals, unconstrained) with { RootClass = "Error" }, "NCP0006", "a constrained call of a virtual method of a class that is not the named root");
var intBox = new ClassDef("IntBox", "Box<T>", [], []) { BaseTypeArguments = [HType.I32] };
var viaBase = Block.Of(new Assign(new LocalRef("b"), new LocalRef("i")), new Return(new FieldRef(new LocalRef("i"), "Box<T>", "value")));
var derived = Templates(viaBase, [.. genericLocals, new Local("i", new ClassType("IntBox"))]);
Check(Verifier.Verify(derived with { Classes = derived.Classes.Add(intBox) }).IsEmpty, "a class deriving from Box<T>[int] is one, with an int field: "
    + string.Join("; ", Verifier.Verify(derived with { Classes = derived.Classes.Add(intBox) })));
Rejects(derived with { Classes = derived.Classes.Add(intBox with { BaseTypeArguments = [HType.Bool] }) }, "NCP0006", "a class deriving from Box<T>[bool] taken as Box<T>[int]");

// Value interfaces (TO-DO "M6: Binder: The Primitive Types' Interfaces"): int implements Ord<int> by a static function that
// takes the int, and Formatted, which extends Shown, with Shown; so constraints to them hold for int, and a constrained
// call may name the method of an interface its constraint extends.
var ordOfT = new InterfaceType("Ord<T>") { TypeArguments = [tT] };
var ordOfV = new InterfaceType("Ord<T>") { TypeArguments = [tV] };
var intCompare = new Function("IntCompare", FunctionKind.Static, null, [new Parameter("a", HType.I32), new Parameter("b", HType.I32)], HType.I32, [],
    Block.Of(new Return(new Const(0, HType.I32))));
var intShow = new Function("IntShow", FunctionKind.Static, null, [new Parameter("a", HType.I32)], HType.I32, [], Block.Of(new Return(new ParamRef("a"))));
ValueInterface OrdOfInt(string function) => new(HType.I32, new InterfaceType("Ord<T>") { TypeArguments = [HType.I32] }, [new Implementation("Ord<T>.Compare(T)", function)]);
var showsInt = new ValueInterface(HType.I32, new InterfaceType("Shown"), [new Implementation("Shown.Show()", "IntShow")]);
var formatsInt = new ValueInterface(HType.I32, new InterfaceType("Formatted"), []);
Module Valued(ImmutableArray<ValueInterface> values) => Templates(Block.Of(new Return(new Binary(BinaryOp.Add,
        new Call("Least<V>(V,V)", [new Const(1, HType.I32), new Const(2, HType.I32)]) { TypeArguments = [HType.I32] },
        new Call("ShowIt<V>(V)", [new Const(3, HType.I32)]) { TypeArguments = [HType.I32] }))), genericLocals,
    new Function("Ord<T>.Compare(T)", FunctionKind.Virtual, "Ord<T>", [new Parameter("this", ordOfT), new Parameter("other", tT)], HType.I32, [], Block.Of()) { IsAbstract = true },
    new Function("Shown.Show()", FunctionKind.Virtual, "Shown", [new Parameter("this", new InterfaceType("Shown"))], HType.I32, [], Block.Of()) { IsAbstract = true },
    intCompare, intShow, intCompare with { Name = "BoolCompare", Parameters = [new Parameter("a", HType.Bool), new Parameter("b", HType.I32)] },
    Over("Least<V>(V,V)", HType.I32, new Return(new ConstrainedCall(tV, "Ord<T>.Compare(T)", [new ParamRef("a"), new ParamRef("b")]) { TypeArguments = [tV] }),
        new TypeParameterDef("V") { Interfaces = [ordOfV] }, new Parameter("a", tV), new Parameter("b", tV)),
    Over("ShowIt<V>(V)", HType.I32, new Return(new ConstrainedCall(tV, "Shown.Show()", [new ParamRef("v")])),
        new TypeParameterDef("V") { Interfaces = [new InterfaceType("Formatted")] }, new Parameter("v", tV))) with
{
    Interfaces = [new InterfaceDef("Ord<T>", ["Ord<T>.Compare(T)"]) { TypeParameters = [new TypeParameterDef("T")] }, new InterfaceDef("Shown", ["Shown.Show()"]),
        new InterfaceDef("Formatted", []) { Bases = [new InterfaceType("Shown")] }],
    ValueInterfaces = values,
};
var withValues = Valued([OrdOfInt("IntCompare"), showsInt, formatsInt]);
Check(Verifier.Verify(withValues).IsEmpty, "int implementing interfaces by its value interfaces, constrained calls on it and of an extended interface's method: "
    + string.Join("; ", Verifier.Verify(withValues)));
Rejects(Valued([showsInt, formatsInt]), "NCP0022", "int as a type argument constrained to an interface it does not implement");
Rejects(Valued([OrdOfInt("BoolCompare"), showsInt, formatsInt]), "NCP0015", "a value interface's function that does not take the int");
// Strings and enums have value interfaces too (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"): a string's functions
// take the string, an enum's its underlying type; a class has none.
Rejects(Valued([new ValueInterface(HType.String, new InterfaceType("Shown"), [new Implementation("Shown.Show()", "IntShow")]), OrdOfInt("IntCompare"), showsInt, formatsInt]),
    "NCP0015", "a value interface for string whose function takes an int");
var colorType = new EnumType("Color", (PrimitiveType)HType.I32);
var stringAndEnum = Valued([new ValueInterface(HType.String, new InterfaceType("Shown"), [new Implementation("Shown.Show()", "StringShow")]),
    new ValueInterface(colorType, new InterfaceType("Shown"), [new Implementation("Shown.Show()", "IntShow")]), OrdOfInt("IntCompare"), showsInt, formatsInt]);
stringAndEnum = stringAndEnum with { Capabilities = stringAndEnum.Capabilities.Add(Capabilities.Strings), Functions = stringAndEnum.Functions.Add(intShow with { Name = "StringShow", Parameters = [new Parameter("a", HType.String)], Body = Block.Of(new Return(new Const(1, HType.I32))) }) };
Check(Verifier.Verify(stringAndEnum).IsEmpty, "string and an enum implementing an interface by value interfaces: " + string.Join("; ", Verifier.Verify(stringAndEnum)));
Rejects(Valued([new ValueInterface(new ClassType("Counter"), new InterfaceType("Shown"), [new Implementation("Shown.Show()", "IntShow")]), OrdOfInt("IntCompare"), showsInt, formatsInt]),
    "NCP0006", "a value interface for a class");
Rejects(Valued([OrdOfInt("IntCompare") with { Implementations = [] }, showsInt, formatsInt]), "NCP0015", "a value interface without its method's implementation");
Rejects(Valued([OrdOfInt("IntCompare"), formatsInt]), "NCP0015", "a value interface without its base");
Rejects(Valued([OrdOfInt("IntCompare"), OrdOfInt("IntCompare"), showsInt, formatsInt]), "NCP0015", "a value interface listed twice");

// Interface variance (TO-DO "M6: Interface Variance"): a struct that implements Make<Counter> is boxed into Make<object>
// when Make's type parameter is out, and not when it is invariant, nor into Make<string>.
var tM = new TypeParameterType("M");
InterfaceType MakeOf(HType argument) => new("Make<M>") { TypeArguments = [argument] };
Module Variances(TypeParameterVariance variance, HType target) => Templates(
    Block.Of(new Assign(new LocalRef("made"), new HConvert(new Default(new StructType("CounterBox")), MakeOf(target))), new Return(new Const(0, HType.I32))),
    [.. genericLocals, new Local("made", MakeOf(target))],
    new Function("Make<M>.Get()", FunctionKind.Virtual, "Make<M>", [new Parameter("this", MakeOf(tM))], tM, [], Block.Of()) { IsAbstract = true },
    new Function("CounterBox.Get()", FunctionKind.Instance, "CounterBox", [new Parameter("this", new StructType("CounterBox")) { ByRef = true }], counterType, [],
        Block.Of(new Return(new Const(null, HType.Null))))) with
{
    Interfaces = [new InterfaceDef("Make<M>", ["Make<M>.Get()"]) { TypeParameters = [new TypeParameterDef("M") { Variance = variance }], Counted = true }],
    Structs = [new StructDef("CounterBox", [])
    {
        ConstructedInterfaces = [MakeOf(counterType)],
        Implementations = [new Implementation("Make<M>.Get()", "CounterBox.Get()") { InterfaceTypeArguments = [counterType] }],
    }],
};
Check(Verifier.Verify(Variances(TypeParameterVariance.Out, HType.Object)).IsEmpty, "a struct boxed into an out interface's construction its own converts to: "
    + string.Join("; ", Verifier.Verify(Variances(TypeParameterVariance.Out, HType.Object))));
Rejects(Variances(TypeParameterVariance.None, HType.Object), "NCP0014", "a struct boxed into an invariant interface's other construction");
Rejects(Variances(TypeParameterVariance.Out, HType.String), "NCP0014", "a struct boxed by variance into a construction its own does not convert to");
Rejects(Variances(TypeParameterVariance.In, HType.Object), "NCP0014", "a struct boxed into an in interface's construction of a wider type argument");

// NCP0024: a goto reaches a label of a block around it, never one inside a nested block or outside its finally.
var loop = Block.Of(new Label("top"), new If(new Const(false, HType.Bool), Block.Of(new Goto("top")), null), new Return(new Const(0, HType.I32)));
Check(Verifier.Verify(WithMain(loop)).IsEmpty, "a goto to a label of a block around it: " + string.Join("; ", Verifier.Verify(WithMain(loop))));
Rejects(WithMain(Block.Of(new Goto("inner"), new If(new Const(true, HType.Bool), Block.Of(new Label("inner")), null), new Return(new Const(0, HType.I32)))),
    "NCP0024", "a goto into a nested block");
Rejects(WithMain(Block.Of(new Label("out"), new Try(Block.Of(), [], Block.Of(new Goto("out"))), new Return(new Const(0, HType.I32)))),
    "NCP0024", "a goto out of a finally");
Rejects(WithMain(Block.Of(new Label("twice"), new Label("twice"), new Return(new Const(0, HType.I32)))), "NCP0003", "a label declared twice");
Rejects(WithMain(Block.Of(new Return(new Const(0, HType.I32)), new Label("after"))), "NCP0010", "a label after the return, where control falls off the end");

// NCP0017: the entry point.
Check(Verifier.Verify(valid with { EntryPoint = "Main" }).IsEmpty, "Main is a valid entry point");
Rejects(valid with { EntryPoint = "Counter.Get" }, "NCP0017", "an instance function as the entry point");
Rejects(valid with { EntryPoint = "Missing" }, "NCP0017", "an entry point that is not a function");

// NCP0026: the unhandled-exception handler is a static function of one class parameter that returns the exit code.
var handler = new Function("Unhandled", FunctionKind.Static, null, [new Parameter("e", new ClassType("Counter"))], HType.I32, [], Block.Of(new Return(new Const(1, HType.I32))));
Check(Verifier.Verify(valid with { Functions = valid.Functions.Add(handler), UnhandledHandler = "Unhandled" }).IsEmpty, "a static handler of a class parameter verifies");
Rejects(valid with { Functions = valid.Functions.Add(handler with { Parameters = [new Parameter("e", HType.I32)] }), UnhandledHandler = "Unhandled" },
    "NCP0026", "a handler whose parameter is not a class");
Rejects(valid with { Functions = valid.Functions.Add(handler with { Return = HType.Void, Body = Block.Of() }), UnhandledHandler = "Unhandled" },
    "NCP0026", "a handler that returns no exit code");
Rejects(valid with { UnhandledHandler = "Counter.Get" }, "NCP0026", "an instance function as the handler");

// NCP0023: initializers are static functions without parameters that return void.
var initializer = new Function("Init", FunctionKind.Static, null, [], HType.Void, [], Block.Of());
Check(Verifier.Verify(valid with { Functions = valid.Functions.Add(initializer), Initializers = ["Init"] }).IsEmpty, "a static initializer verifies");
Rejects(valid with { Functions = valid.Functions.Add(initializer with { Parameters = [new Parameter("x", HType.I32)] }), Initializers = ["Init"] },
    "NCP0023", "an initializer with a parameter");
Rejects(valid with { Initializers = ["Counter.Get"] }, "NCP0023", "an instance function as an initializer");
// A generic type's initializer has the type's type parameters; the specialization pass runs one per instantiation.
var genericInitializer = initializer with { Name = "Box<T>..cctor()", TypeParameters = [new TypeParameterDef("T")] };
var boxClass = new ClassDef("Box<T>", null, [], []) { TypeParameters = [new TypeParameterDef("T")], Initializer = genericInitializer.Name };
var withBox = valid with { Classes = valid.Classes.Add(boxClass), Functions = valid.Functions.Add(genericInitializer), Capabilities = valid.Capabilities.Add(Capabilities.GenericTemplates) };
Check(Verifier.Verify(withBox).IsEmpty, "a generic type's initializer verifies: " + string.Join("; ", Verifier.Verify(withBox)));
Rejects(withBox with { Functions = valid.Functions.Add(genericInitializer with { TypeParameters = [] }) }, "NCP0023", "a generic type's initializer without the type's type parameters");

// NCP0023 and NCP0030 (TO-DO "Platform: DLLs Loaded by Any Program"): a DLL's finalizers, as its initializers; its exports, static
// functions of primitives and pointers by a name the linker takes, an ordinal from 1 to 65535, or both, each once; its notification,
// a static function of one int; and the three in the listing.
var exported = new Function("Twice", FunctionKind.Static, null, [new Parameter("x", HType.I32), new Parameter("p", new PointerType(HType.U8))], HType.I32, [],
    Block.Of(new Return(new ParamRef("x"))));
var notified = new Function("Notify", FunctionKind.Static, null, [new Parameter("reason", HType.I32)], HType.Void, [], Block.Of());
var library = valid with { Functions = valid.Functions.Add(initializer).Add(exported).Add(notified), Finalizers = ["Init"], LibraryNotification = "Notify",
    Exports = [new Export("Twice", "twice", 0), new Export("Twice", null, 3), new Export("Twice", "again", 4)] };
Check(Verifier.Verify(library).IsEmpty, "a library's finalizer, exports and notification verify: " + string.Join("; ", Verifier.Verify(library)));
Rejects(library with { Finalizers = ["Counter.Get"] }, "NCP0023", "an instance function as a finalizer");
Rejects(library with { Exports = [new Export("Counter.Get", "get", 0)] }, "NCP0030", "an instance function exported");
Rejects(library with { Functions = library.Functions.Replace(exported, exported with { Return = HType.String, Body = Block.Of(new Return(new Const("s", HType.String))) }),
    Capabilities = valid.Capabilities.Add(Capabilities.Strings) }, "NCP0030", "an export that returns a string");
Rejects(library with { Exports = [new Export("Twice", null, 0)] }, "NCP0030", "an export without a name or an ordinal");
Rejects(library with { Exports = [new Export("Twice", "a b", 0)] }, "NCP0030", "an export name with a space");
Rejects(library with { Exports = [new Export("Twice", "x=y", 0)] }, "NCP0030", "an export name with an equals sign");
Rejects(library with { Exports = [new Export("Twice", "t", 0), new Export("Twice", "t", 0)] }, "NCP0030", "a name exported twice");
Rejects(library with { Exports = [new Export("Twice", null, 65536)] }, "NCP0030", "an ordinal beyond 65535");
Rejects(library with { Exports = [new Export("Twice", "a", 2), new Export("Twice", "b", 2)] }, "NCP0030", "an ordinal exported twice");
Rejects(library with { LibraryNotification = "Init" }, "NCP0030", "a notification without the reason");
var libraryListing = HnirText.Write(library);
Check(libraryListing.Contains("  finalizer Init\n") && libraryListing.Contains("  library-notification Notify\n") && libraryListing.Contains("  export Twice as twice\n")
    && libraryListing.Contains("  export Twice index 3\n") && libraryListing.Contains("  export Twice as again index 4\n"), "a library's finalizers, notification and exports in the listing:\n" + libraryListing);

// NCP0023 and NCP0036 ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5): a data initializer is of
// an initializer's shape, a whole-program function a static function of the module, a module initialized first named; RunFinalizers
// goes anywhere; all of them in the listing, and nothing of them where the lists are empty.
var started = library with
{
    Functions = library.Functions.Replace(initializer, initializer with { Body = Block.Of(new RunFinalizers()) }),
    DataInitializers = ["Init"], WholeProgram = ["Init"], InitializeAfter = ["System", "Other.Unit"],
};
Check(Verifier.Verify(started).IsEmpty, "a data initializer, a whole-program function, the modules initialized first and RunFinalizers verify: " + string.Join("; ", Verifier.Verify(started)));
Rejects(started with { DataInitializers = ["Counter.Get"] }, "NCP0023", "an instance function as a data initializer");
Rejects(started with { DataInitializers = ["Twice"] }, "NCP0023", "a data initializer with parameters");
Rejects(started with { WholeProgram = ["Counter.Get"] }, "NCP0036", "an instance function as a whole-program function");
Rejects(started with { WholeProgram = ["Missing"] }, "NCP0036", "a whole-program function the module does not have");
Rejects(started with { InitializeAfter = [""] }, "NCP0036", "a module initialized first named by an empty name");
var startedListing = HnirText.Write(started);
Check(startedListing.Contains("  data-initializer Init\n") && startedListing.Contains("  whole-program Init\n") && startedListing.Contains("  initialize-after System\n")
    && startedListing.Contains("  initialize-after Other.Unit\n") && startedListing.Contains("run-finalizers\n"), "the data initializers, the whole-program functions, the modules initialized first and RunFinalizers in the listing:\n" + startedListing);
Check(!libraryListing.Contains("data-initializer") && !libraryListing.Contains("whole-program") && !libraryListing.Contains("initialize-after"),
    "nothing of them in the listing where the lists are empty");
var startedBack = HnirBinary.ReadModule(HnirBinary.Write(started));
Check(startedBack.DataInitializers.SequenceEqual(started.DataInitializers) && startedBack.WholeProgram.SequenceEqual(started.WholeProgram)
    && startedBack.InitializeAfter.SequenceEqual(started.InitializeAfter) && HnirText.Write(startedBack) == startedListing, "they go through HNIR's bytes and back");

// NCP0031 (TO-DO "Platform: Array Elements Finalized by the Frontend"): a struct's finalizer is a static function, with the
// struct's type parameters, of one by-reference parameter of the struct, that returns void; and it is in the listing.
var pairEnd = new Function("EndPair", FunctionKind.Static, null, [new Parameter("p", new StructType("Pair")) { ByRef = true }], HType.Void, [], Block.Of(new Return(null)));
var cellEnd = new Function("EndCell<T>", FunctionKind.Static, null, [new Parameter("c", new StructType("Cell<T>") { TypeArguments = [tT] }) { ByRef = true }], HType.Void, [],
    Block.Of(new Return(null))) { TypeParameters = [new TypeParameterDef("T")] };
var finalized = valid with
{
    Structs = valid.Structs.Add(new StructDef("Pair", [new Field("A", HType.I32)]) { Finalizer = "EndPair" })
        .Add(new StructDef("Cell<T>", [new Field("V", tT)]) { TypeParameters = [new TypeParameterDef("T")], Finalizer = "EndCell<T>" }),
    Functions = valid.Functions.Add(pairEnd).Add(cellEnd),
    Capabilities = valid.Capabilities.Add(Capabilities.GenericTemplates).Add(Capabilities.StructFinalizers),
};
Check(Verifier.Verify(finalized).IsEmpty, "structs' finalizers, a generic struct's with its type parameters, verify: " + string.Join("; ", Verifier.Verify(finalized)));
Rejects(finalized with { Capabilities = finalized.Capabilities.Remove(Capabilities.StructFinalizers) }, "NCP0002", "a struct's finalizer without its capability");
StructDef WithFinalizer(StructDef s, string? finalizer) => s with { Finalizer = finalizer };
Rejects(finalized with { Structs = finalized.Structs.Select(s => s.Name == "Pair" ? WithFinalizer(s, "Missing") : s).ToImmutableArray() }, "NCP0031", "a finalizer that is not a function");
Rejects(finalized with { Functions = finalized.Functions.Replace(pairEnd, pairEnd with { Parameters = [new Parameter("p", new StructType("Pair"))] }) }, "NCP0031", "a finalizer that takes the struct by value");
Rejects(finalized with { Functions = finalized.Functions.Replace(pairEnd, pairEnd with { Return = HType.I32, Body = Block.Of(new Return(new Const(0, HType.I32))) }) },
    "NCP0031", "a finalizer that returns a value");
Rejects(finalized with { Structs = finalized.Structs.Select(s => s.Name == "Pair" ? WithFinalizer(s, "Counter.Get") : s).ToImmutableArray() }, "NCP0031", "an instance function as a finalizer");
Rejects(finalized with { Functions = finalized.Functions.Replace(cellEnd, cellEnd with { TypeParameters = [], Parameters = [new Parameter("c", new StructType("Pair")) { ByRef = true }] }) },
    "NCP0031", "a generic struct's finalizer without its type parameters, of another struct");
Check(HnirText.Write(finalized).Contains("struct Pair") && HnirText.Write(finalized).Contains("  finalizer EndPair\n"), "a struct's finalizer in the listing");

// NCP0033 (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters"): a struct that carries its own object names a field of
// type object, and its object cast and test are static functions with its type parameters, of one object parameter, that return the
// struct and a bool; as a type argument it satisfies a class constraint, which a struct without one does not (NCP0022); the listing
// names the three.
var gridOfT = new StructType("Grid<T>") { TypeArguments = [tT] };
var gridOfInt = new StructType("Grid<T>") { TypeArguments = [HType.I32] };
var gridCast = new Function("Grid<T>.FromObject(object)", FunctionKind.Static, null, [new Parameter("o", HType.Object)], gridOfT, [], Block.Of(new Return(new Default(gridOfT))))
    { TypeParameters = [new TypeParameterDef("T")] };
var gridTest = new Function("Grid<T>.IsObject(object)", FunctionKind.Static, null, [new Parameter("o", HType.Object)], HType.Bool, [], Block.Of(new Return(new Const(false, HType.Bool))))
    { TypeParameters = [new TypeParameterDef("T")] };
var gridDef = new StructDef("Grid<T>", [new Field("Items", tT), new Field("Self", HType.Object)])
    { TypeParameters = [new TypeParameterDef("T")], ObjectField = "Self", ObjectCast = gridCast.Name, ObjectTest = gridTest.Name };
var classTaker = Over("Take<V>(V)", HType.I32, new Return(new Const(0, HType.I32)), new TypeParameterDef("V") { Constraints = TypeParameterConstraints.Class }, new Parameter("v", tV));
Module Carrier(StructDef def, params Function[] functions) => valid with
{
    Structs = valid.Structs.Add(def),
    Functions = [.. valid.Functions.Select(f => f.Name == "Main" ? f with { Body = Block.Of(new Return(new Call(classTaker.Name, [new Default(gridOfInt)]) { TypeArguments = [gridOfInt] })) } : f),
        classTaker, .. functions],
    Capabilities = valid.Capabilities.Add(Capabilities.GenericTemplates),
};
var carrier = Carrier(gridDef, gridCast, gridTest);
Check(Verifier.Verify(carrier).IsEmpty, "a struct carrying its own object, its cast and test, as a class-constrained type argument: " + string.Join("; ", Verifier.Verify(carrier)));
Rejects(Carrier(gridDef with { ObjectField = "Items" }, gridCast, gridTest), "NCP0033", "an object field that is not of type object");
Rejects(Carrier(gridDef with { ObjectField = "Missing" }, gridCast, gridTest), "NCP0033", "an object field that is not a field");
Rejects(Carrier(gridDef with { ObjectField = null }, gridCast, gridTest), "NCP0033", "an object cast and test without an object field");
Rejects(Carrier(gridDef with { ObjectField = null, ObjectCast = null, ObjectTest = null }), "NCP0022", "a struct without an object field as a class-constrained type argument");
Rejects(Carrier(gridDef, gridCast with { Return = HType.Object, Body = Block.Of(new Return(new ParamRef("o"))) }, gridTest), "NCP0033", "an object cast that returns an object");
Rejects(Carrier(gridDef, gridCast with { Parameters = [new Parameter("o", HType.Object) { ByRef = true }] }, gridTest), "NCP0033", "an object cast of an object by reference");
Rejects(Carrier(gridDef, gridCast with { TypeParameters = [], Return = new StructType("Pair"), Body = Block.Of(new Return(new Default(new StructType("Pair")))) }, gridTest)
    with { Structs = valid.Structs.Add(gridDef).Add(new StructDef("Pair", [new Field("A", HType.I32)])) }, "NCP0033", "an object cast without the struct's type parameters, of another struct");
Rejects(Carrier(gridDef, gridCast, gridTest with { Return = HType.I32, Body = Block.Of(new Return(new Const(0, HType.I32))) }), "NCP0033", "an object test that returns an int");
Rejects(Carrier(gridDef, gridCast, gridTest with { Parameters = [new Parameter("o", HType.I32)] }), "NCP0033", "an object test of an int");
Rejects(Carrier(gridDef with { ObjectTest = "Counter.Get" }, gridCast, gridTest), "NCP0033", "an instance function as an object test");
var carrierListing = HnirText.Write(carrier);
Check(carrierListing.Contains("  object-field Self\n") && carrierListing.Contains("  object-cast \"Grid<T>.FromObject(object)\"\n")
    && carrierListing.Contains("  object-test \"Grid<T>.IsObject(object)\"\n"), "a struct's object field, cast and test in the listing:\n" + carrierListing);

// What a struct names survives pruning as the struct does (TO-DO "Native C#: The Compiler's Gap Report Refuses ArrayND's Object Cast
// (NCP0033)": the compiler, which never names the core's ArrayND, kept the struct and lost its object cast and test, and its pruned
// module failed NCP0033): pruning keeps every struct, so where nothing names one, its object cast and test and its finalizer stay as
// stubs that fail fast and the module verifies; where a type argument names it, they stay whole.
var unnamedCarrier = valid with
{
    EntryPoint = "Main",
    Structs = valid.Structs.Add(gridDef),
    Functions = [.. valid.Functions, gridCast, gridTest],
    Capabilities = valid.Capabilities.Add(Capabilities.GenericTemplates),
};
foreach (var (what, unnamed) in new[] { ("a struct carrying its own object that nothing names", unnamedCarrier), ("structs' finalizers that nothing names", finalized with { EntryPoint = "Main" }) })
{
    var pruned = Pruning.Prune(unnamed);
    Check(Verifier.Verify(pruned).IsEmpty, $"pruned, {what} verify: " + string.Join("; ", Verifier.Verify(pruned)));
}
var prunedUnnamed = Pruning.Prune(unnamedCarrier);
Check(prunedUnnamed.Functions.Single(f => f.Name == gridCast.Name).Body.Statements is [FailFast, ..]
    && prunedUnnamed.Functions.Single(f => f.Name == gridTest.Name).Body.Statements is [FailFast, ..], "pruned, an object cast and test that nothing calls are stubs");
var prunedCarrier = Pruning.Prune(carrier with { EntryPoint = "Main" });
Check(Verifier.Verify(prunedCarrier).IsEmpty && ReferenceEquals(prunedCarrier.Functions.Single(f => f.Name == gridCast.Name), gridCast)
    && ReferenceEquals(prunedCarrier.Functions.Single(f => f.Name == gridTest.Name), gridTest),
    "pruned, the object cast and test of a struct a type argument names stay whole: " + string.Join("; ", Verifier.Verify(prunedCarrier)));

// NCP0032 (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal", (a)): a COM interface has an interface ID, no type
// parameters, at most one base, itself COM, and methods of what a system library takes; classes implement it and structs do not; its
// references convert only among COM interfaces, from null and from a class that implements it, are tested only against COM interfaces,
// are counted by AddRef and Release rather than freed, and pass to a system library's functions, by reference too; the listing names its ID.
var comGetType = new InterfaceType("IComGet");
var comMoreType = new InterfaceType("IComMore");
var comGet = new Function("IComGet.Get()", FunctionKind.Virtual, "IComGet", [new Parameter("this", comGetType)], HType.I32, [], Block.Of()) { IsAbstract = true };
var comGetDef = new InterfaceDef("IComGet", ["IComGet.Get()"]) { ComId = "6A3F0C2E-1B7D-4E5A-9C3B-2D8E7F1A4B60" };
var comMoreDef = new InterfaceDef("IComMore", []) { ComId = "0000010B-0000-0000-C000-000000000046", Bases = [comGetType] };
var comCreate = new Function("Native.Create", FunctionKind.Static, null, [new Parameter("made", comMoreType) { ByRef = true }, new Parameter("given", comGetType)], HType.I32, [],
    Block.Of()) { ImportLibrary = "ole32", ImportName = "Create" };
var comG = new LocalRef("g");
var comM = new LocalRef("m");
Module Com(ImmutableArray<InterfaceDef> interfaces, ImmutableArray<Function> functions, params Stmt[] statements) => valid with
{
    Capabilities = valid.Capabilities.Add(Capabilities.ComInterfaces),
    Interfaces = interfaces,
    Classes = valid.Classes.Replace(counterDef, counterDef with { Interfaces = ["IComMore"], Implementations = [new Implementation("IComGet.Get()", "Counter.Get")] }),
    Functions = valid.Functions.AddRange(functions).Select(f => f.Name == "Main" ? f with { Locals = [.. f.Locals, new Local("g", comGetType), new Local("m", comMoreType)],
        Body = Block.Of(statements.Append(new Return(new Const(0, HType.I32))).ToArray()) } : f).ToImmutableArray(),
};
Module ComUsing(params Stmt[] statements) => Com([comGetDef, comMoreDef], [comGet, comCreate], statements);
var com = ComUsing(
    new Assign(comM, new HConvert(new New("Counter", "Counter.ctor", []), comMoreType)),
    new Assign(comG, new HConvert(comM, comGetType)),
    new Assign(comM, new HConvert(comG, comMoreType)),
    new If(new TypeTest(comG, comMoreType), Block.Of(new Assign(comG, new Const(null, HType.Null))), null),
    new ExprStmt(new Call("Native.Create", [comM, comG])),
    new ExprStmt(new VirtualCall("IComGet.Get()", [comM])));
Check(Verifier.Verify(com).IsEmpty, "COM interfaces, a class's, their conversions, a type test, an import's and a call verify: " + string.Join("; ", Verifier.Verify(com)));
Rejects(com with { Capabilities = com.Capabilities.Remove(Capabilities.ComInterfaces) }, "NCP0002", "COM interfaces without their capability");
Check(HnirText.Write(com).Contains("interface IComGet [com 6A3F0C2E-1B7D-4E5A-9C3B-2D8E7F1A4B60]") && HnirText.Write(HnirBinary.ReadModule(HnirBinary.Write(com))) == HnirText.Write(com),
    "a COM interface's ID in the listing and through HNIR as bytes:\n" + HnirText.Write(com));
Rejects(Com([comGetDef with { ComId = "IComGet" }, comMoreDef], [comGet]), "NCP0032", "a COM interface whose ID is not a GUID");
Rejects(Com([comGetDef with { Counted = true }, comMoreDef], [comGet]), "NCP0032", "a COM interface counted as arrays' interfaces are");
Rejects(Com([comGetDef with { TypeParameters = [new TypeParameterDef("T")] }, comMoreDef], [comGet]) with { Capabilities = valid.Capabilities.Add(Capabilities.GenericTemplates) },
    "NCP0032", "a generic COM interface");
Rejects(Com([comGetDef, comMoreDef with { Bases = [comGetType, new InterfaceType("IPlain")] }, new InterfaceDef("IPlain", [])], [comGet]), "NCP0032", "a COM interface with two bases");
Rejects(Com([comGetDef, comMoreDef with { Bases = [new InterfaceType("IPlain")] }, new InterfaceDef("IPlain", [])], [comGet]), "NCP0032", "a COM interface whose base is not COM");
Rejects(Com([comGetDef, comMoreDef], [comGet with { Return = HType.Bool }]), "NCP0032", "a COM interface's method that returns a bool");
Rejects(Com([comGetDef, comMoreDef], [comGet with { Parameters = [new Parameter("this", comGetType), new Parameter("text", HType.String)] }]) with { Capabilities = valid.Capabilities.Add(Capabilities.Strings) },
    "NCP0032", "a COM interface's method that takes a string");
Rejects(Com([comGetDef, comMoreDef], [comGet]) with { Structs = [new StructDef("Point", [new Field("x", HType.I32)]) { Interfaces = ["IComGet"], Implementations = [new Implementation("IComGet.Get()", "Point.Get")] }],
    Functions = Com([comGetDef, comMoreDef], [comGet]).Functions.Add(pointGet) }, "NCP0032", "a struct that implements a COM interface");
Rejects(ComUsing(new ExprStmt(new HConvert(comG, new ClassType("Counter")))), "NCP0032", "a conversion of a COM reference to a class");
Rejects(ComUsing(new Assign(comG, new HConvert(new New("Error", "Error.ctor", []), comGetType))), "NCP0032", "a conversion to a COM interface of a class that does not implement it");
Rejects(ComUsing(new ExprStmt(new TypeTest(comG, new ClassType("Counter")))), "NCP0032", "a type test of a COM reference against a class");
Rejects(ComUsing(new ExprStmt(new IsInstance(comG, "Counter"))), "NCP0032", "a class test of a COM reference");
Rejects(ComUsing(new Free(comG)), "NCP0032", "Free of a COM reference");
// TO-DO-PAS "Platform: Atomic Exchange of a COM Reference and a COM Reference Moved Into a Counted Interface": a COM reference's place
// is read and exchanged atomically, and written or compared and exchanged not; a COM reference converts to a counted interface of the
// platform's, its count moved, and not to one that is not counted.
var comCountedType = new InterfaceType("ICountedPlain");
var comPlainType = new InterfaceType("IUncountedPlain");
Module ComMoving(params Stmt[] statements) =>
    Com([comGetDef, comMoreDef, new InterfaceDef("ICountedPlain", []) { Counted = true }, new InterfaceDef("IUncountedPlain", [])], [comGet, comCreate], statements);
var comMoving = ComMoving(
    new Assign(comM, new HConvert(new New("Counter", "Counter.ctor", []), comMoreType)),
    new ExprStmt(new Atomic(AtomicOp.Read, comM, null, null)),
    new Assign(comM, new Atomic(AtomicOp.Exchange, comM, new HConvert(new Const(null, HType.Null), comMoreType), null)),
    new ExprStmt(new HConvert(comG, comCountedType)),
    new ExprStmt(new HConvert(new Atomic(AtomicOp.Exchange, comG, new Const(null, HType.Null), null), comCountedType)));
Check(Verifier.Verify(comMoving).IsEmpty, "a COM reference's place read and exchanged atomically, and a COM reference converted to a counted interface, verify: "
    + string.Join("; ", Verifier.Verify(comMoving)));
Rejects(ComMoving(new ExprStmt(new Atomic(AtomicOp.Write, comG, new Const(null, HType.Null), null))), "NCP0032", "an atomic write of a COM reference");
Rejects(ComMoving(new ExprStmt(new Atomic(AtomicOp.CompareExchange, comG, new Const(null, HType.Null), new Const(null, HType.Null)))), "NCP0032",
    "an atomic compare-exchange of a COM reference");
Rejects(ComMoving(new ExprStmt(new HConvert(comG, comPlainType))), "NCP0032", "a conversion of a COM reference to an interface that is not counted");
Rejects(ComMoving(new ExprStmt(new HConvert(new LocalRef("counted"), comGetType))) with
    {
        Functions = [.. ComMoving().Functions.Select(f => f.Name == "Main" ? f with { Locals = [.. f.Locals, new Local("counted", comCountedType)],
            Body = Block.Of(new ExprStmt(new HConvert(new LocalRef("counted"), comGetType)), new Return(new Const(0, HType.I32))) } : f)],
    }, "NCP0032", "a conversion of a counted interface's reference to a COM interface");
// TO-DO-PAS "Platform: A Class or a COM Reference Converted to COM's IUnknown Without a Query": a class that lists any COM interface
// converts to a COM interface of IUnknown's ID, which it does not list, as a COM reference does; a class that lists none does not.
var comUnknownType = new InterfaceType("IComUnknown");
Module ComUnknown(params Stmt[] statements) =>
    Com([comGetDef, comMoreDef, new InterfaceDef("IComUnknown", []) { ComId = InterfaceDef.UnknownId.ToLowerInvariant() }], [comGet, comCreate], statements);
var comUnknown = ComUnknown(
    new ExprStmt(new HConvert(new New("Counter", "Counter.ctor", []), comUnknownType)),
    new ExprStmt(new HConvert(comG, comUnknownType)),
    new ExprStmt(new HConvert(new Const(null, HType.Null), comUnknownType)));
Check(Verifier.Verify(comUnknown).IsEmpty, "a class that lists a COM interface, and a COM reference, converted to a COM interface of IUnknown's ID verify: "
    + string.Join("; ", Verifier.Verify(comUnknown)));
Check(comUnknown.Interfaces.Single(i => i.Name == "IComUnknown").IsUnknown && !comGetDef.IsUnknown, "a COM interface of IUnknown's ID, whatever its case, is IUnknown, another is not");
Rejects(ComUnknown(new ExprStmt(new HConvert(new New("Error", "Error.ctor", []), comUnknownType))), "NCP0032",
    "a conversion to a COM interface of IUnknown's ID of a class that lists no COM interface");
// One with a method of its own or a base would take every COM reference without a query, and a call of its method use a slot the
// object's table need not have.
var comUnknownGet = new Function("IComUnknown.Get()", FunctionKind.Virtual, "IComUnknown", [new Parameter("this", comUnknownType)], HType.I32, [], Block.Of()) { IsAbstract = true };
Rejects(Com([comGetDef, comMoreDef, new InterfaceDef("IComUnknown", ["IComUnknown.Get()"]) { ComId = InterfaceDef.UnknownId }], [comGet, comCreate, comUnknownGet]),
    "NCP0032", "a COM interface of IUnknown's ID with a method of its own");
Rejects(Com([comGetDef, comMoreDef, new InterfaceDef("IComUnknown", []) { ComId = InterfaceDef.UnknownId, Bases = [comGetType] }], [comGet, comCreate]),
    "NCP0032", "a COM interface of IUnknown's ID with a base");
// An interface's retain, release and query implemented via a listed interface (Implementation.Via; TO-DO "Platform: Retain, Release
// and Query Taken per Table via Its Listed Interface"): via an interface derived from the counted one, whose tables then count by
// them, and via a COM interface the class lists, whose table takes them; not a COM interface's method via a COM interface, nor via a
// COM interface the class implements only as the base of one it lists.
var countingAsk = new Function("Counter.Ask", FunctionKind.Instance, "Counter", [new Parameter("this", new ClassType("Counter")), queryId, queryResult], HType.I32, [],
    Block.Of(new Return(new Const(0, HType.I32))));
Module PerTable(params Implementation[] via) => querying with
{
    Capabilities = querying.Capabilities.Add(Capabilities.ComInterfaces),
    Interfaces = [.. querying.Interfaces, comGetDef, comMoreDef],
    Classes = querying.Classes.Replace(counterDef, counterDef with
    {
        Interfaces = ["IDerived", "IComMore"],
        Implementations = [new Implementation("ICounting.AddRef", "Counter.Get"), new Implementation("ICounting.Release", "Counter.Get"),
            new Implementation("ICounting.Query", "Counter.Ask"), new Implementation("IComGet.Get()", "Counter.Get"), .. via],
    }),
    Functions = [.. querying.Functions, comGet, countingAsk],
};
var perTable = PerTable(new Implementation("ICounting.AddRef", "Counter.Get") { Via = "IDerived" }, new Implementation("ICounting.Release", "Counter.Get") { Via = "IDerived" },
    new Implementation("ICounting.AddRef", "Counter.Get") { Via = "IComMore" }, new Implementation("ICounting.Query", "Counter.Ask") { Via = "IComMore" });
Check(Verifier.Verify(PerTable()).IsEmpty && Verifier.Verify(perTable).IsEmpty && HnirText.Write(perTable).Contains("implementation ICounting.Query via IComMore -> Counter.Ask"),
    "a retain and release via an interface derived from the counted one, and a retain and query via a listed COM interface, verify and are listed: "
    + string.Join("; ", Verifier.Verify(PerTable()).Concat(Verifier.Verify(perTable))));
Rejects(PerTable(new Implementation("IComGet.Get()", "Counter.Get") { Via = "IComMore" }), "NCP0015", "a COM interface's method via a COM interface");
Rejects(PerTable(new Implementation("ICounting.AddRef", "Counter.Get") { Via = "IComGet" }), "NCP0015", "a retain via a COM interface the class implements only as a listed one's base");
Rejects(PerTable(new Implementation("ICounting.Query", "Counter.Get") { Via = "IComMore" }), "NCP0015", "a query via a COM interface by a function that does not implement it");

// NCP0025: arrays implement a counted generic interface with generic functions that take the array
// (Documents/architecture/enumerables-v1-draft.md); an array converts to it only then, and no array holds its references.
var tS = new TypeParameterType("S");
var seqOfS = new InterfaceType("Seq<T>") { TypeArguments = [tT] };
var seqOfInt = new InterfaceType("Seq<T>") { TypeArguments = [HType.I32] };
var seqFirst = new Function("Seq<T>.First()", FunctionKind.Virtual, "Seq<T>", [new Parameter("this", seqOfS)], tT, [], Block.Of()) { IsAbstract = true };
var arrayFirst = Over("First<S>(S[])", tS, new Return(new ArrayElement(new ParamRef("a"), new Const(0, HType.I32))), new TypeParameterDef("S"), new Parameter("a", new ArrayType(tS)));
Module Sequences(Block main, ImmutableArray<Local> locals, bool counted = true, Function? implementation = null, bool implemented = true) =>
    Templates(main, locals, seqFirst, implementation ?? arrayFirst) with
    {
        Capabilities = valid.Capabilities.Add(Capabilities.GenericTemplates).Add(Capabilities.Arrays),
        Interfaces = [new InterfaceDef("Seq<T>", ["Seq<T>.First()"]) { TypeParameters = [new TypeParameterDef("T")], Counted = counted }],
        ArrayInterfaces = implemented ? [new ArrayInterface("Seq<T>", [new Implementation("Seq<T>.First()", (implementation ?? arrayFirst).Name)])] : [],
    };
ImmutableArray<Local> sequenceLocals = [new Local("a", new ArrayType(HType.I32)), new Local("s", seqOfInt)];
var sequenceMain = Block.Of(
    new Assign(new LocalRef("a"), new NewArray(HType.I32, new Const(1, HType.I32))),
    new Assign(new LocalRef("s"), new HConvert(new LocalRef("a"), seqOfInt)),
    new Return(new Const(0, HType.I32)));
Check(Verifier.Verify(Sequences(sequenceMain, sequenceLocals)).IsEmpty, "arrays implementing a counted generic interface, and an array converted to it, verify: "
    + string.Join(" | ", Verifier.Verify(Sequences(sequenceMain, sequenceLocals))));
Rejects(Sequences(sequenceMain, sequenceLocals, counted: false), "NCP0025", "arrays implementing an interface that is not counted");
Rejects(Sequences(sequenceMain, sequenceLocals, implementation: Over("First<S>(S)", tS, new Return(new ParamRef("a")), new TypeParameterDef("S"), new Parameter("a", tS))),
    "NCP0025", "an array interface's function that does not take the array");
Rejects(Sequences(sequenceMain, sequenceLocals, implemented: false), "NCP0014", "an array converted to an interface arrays do not implement");
// An object's runtime type tested against an interface, and an object converted to one (TO-DO "M4: Patterns II"), verify;
// a string tested against an interface is rejected.
var interfaceTests = Sequences(Block.Of(
    new Assign(new LocalRef("o"), new HConvert(new NewArray(HType.I32, new Const(1, HType.I32)), HType.Object)),
    new If(new TypeTest(new LocalRef("o"), seqOfInt), Block.Of(new Assign(new LocalRef("s"), new HConvert(new LocalRef("o"), seqOfInt))), null),
    new Return(new Const(0, HType.I32))), [.. sequenceLocals, new Local("o", HType.Object)]);
Check(Verifier.Verify(interfaceTests).IsEmpty, "an object tested against and converted to an interface: " + string.Join("; ", Verifier.Verify(interfaceTests)));
Rejects(Sequences(Block.Of(new Return(new HConvert(new TypeTest(new LocalRef("t"), seqOfInt), HType.I32))), [.. sequenceLocals, new Local("t", HType.String)]),
    "NCP0006", "a string tested against an interface");
// An array held as an object (C#'s System.Array): its length, a test against an array type and a cast to one verify
// (TO-DO "M3: Array Covariance and System.Array"); the length of an int is rejected.
var arrayObject = Sequences(Block.Of(
    new Assign(new LocalRef("o"), new HConvert(new NewArray(HType.I32, new Const(2, HType.I32)), HType.Object)),
    new If(new TypeTest(new LocalRef("o"), new ArrayType(HType.I32)), Block.Of(new Assign(new LocalRef("a"), new HConvert(new LocalRef("o"), new ArrayType(HType.I32)))), null),
    new Return(new ArrayLength(new LocalRef("o")))), [.. sequenceLocals, new Local("o", HType.Object)]);
Check(Verifier.Verify(arrayObject).IsEmpty, "an array held as an object, its length, a test and a cast: " + string.Join("; ", Verifier.Verify(arrayObject)));
Rejects(Sequences(Block.Of(new Return(new ArrayLength(new Const(1, HType.I32)))), sequenceLocals), "NCP0006", "the length of an int");
var counteds = Sequences(sequenceMain, [.. sequenceLocals, new Local("many", new ArrayType(seqOfInt))]);
Check(Verifier.Verify(counteds).IsEmpty, "an array of a counted interface: " + string.Join("; ", Verifier.Verify(counteds)));

// Ref locals and returns (TO-DO "M6: Ref Locals and Returns"): a reference bound to a place and written through, a
// function that returns one and its call as a place verify; a by-value local bound, a reference bound to a value or to a
// place of another type, a value returned as a reference, and a store into a call that returns a value are rejected.
var refLocals = ImmutableArray.Create(new Local("r", HType.I32) { ByRef = true }, new Local("n", HType.I32), new Local("w", HType.I64));
var elementOf = new Function("ElementOf", FunctionKind.Static, null, [new Parameter("a", new ArrayType(HType.I32))], HType.I32, [],
    Block.Of(new Return(new ArrayElement(new ParamRef("a"), new Const(0, HType.I32))))) { ReturnsByRef = true };
Module References(Block main, Function? returning = null) => WithMain(main, refLocals) with
{
    Functions = [.. WithMain(main, refLocals).Functions, returning ?? elementOf],
    Capabilities = valid.Capabilities.Add(Capabilities.Arrays),
};
Block ReturningN(params Stmt[] statements) => Block.Of([.. statements, new Return(new LocalRef("n"))]);
var referenceMain = ReturningN(
    new BindRef("r", new LocalRef("n")),
    new Assign(new LocalRef("r"), new Const(5, HType.I32)),
    new Assign(new Call("ElementOf", [new NewArray(HType.I32, new Const(1, HType.I32))]), new LocalRef("r")),
    new BindRef("r", new Call("ElementOf", [new NewArray(HType.I32, new Const(1, HType.I32))])));
Check(Verifier.Verify(References(referenceMain)).IsEmpty, "references bound to places, and a function that returns one: " + string.Join("; ", Verifier.Verify(References(referenceMain))));
Rejects(References(ReturningN(new BindRef("n", new LocalRef("r")))), "NCP0013", "a by-value local bound as a reference");
Rejects(References(ReturningN(new BindRef("r", new Const(1, HType.I32)))), "NCP0013", "a reference bound to a value");
Rejects(References(ReturningN(new BindRef("r", new LocalRef("w")))), "NCP0006", "a reference bound to a place of another type");
Rejects(References(referenceMain, elementOf with { Body = Block.Of(new Return(new Const(0, HType.I32))) }), "NCP0013", "a value returned as a reference");
Rejects(References(ReturningN(new Assign(new Call("ElementOf", [new NewArray(HType.I32, new Const(1, HType.I32))]), new Const(1, HType.I32))),
    elementOf with { ReturnsByRef = false }), "NCP0013", "a store into a call that returns a value");

// A filter needs its capability; a filter that is not a bool is rejected.
var filtered = WithMain(Block.Of(
    new Try(Block.Of(new Throw(new New("Error", "Error.ctor", []))),
        [new Catch("Error", null, new Const(1, HType.I32), Block.Of(new Return(new Const(1, HType.I32))))], null),
    new Return(new Const(0, HType.I32))));
Rejects(filtered, "NCP0006", "a filter that is not a bool");

// The listing (TO-DO "Tooling: HNIR and LNIR as Text"): the Counter module as text, exactly; a span as a comment, `file:line`, only
// where asked; constants with their types where the literal would not say them; names quoted where they hold a space or a parenthesis.
var expectedListing = """
    module CounterSample
      language native-csharp
      contract 1.0
      capabilities dispatch.virtual, exceptions, ownership.free
    class Counter
      field count: i32
    class Error
    func constructor Counter.ctor(this: Counter): void
      owner Counter
    {
      this.Counter::count = 0
    }
    func constructor Error.ctor(this: Error): void
      owner Error
    {
    }
    func instance Counter.Increment(this: Counter): void
      owner Counter
    {
      this.Counter::count = (this.Counter::count + 1)
    }
    func instance Counter.Get(this: Counter): i32
      owner Counter
    {
      return this.Counter::count
    }
    func virtual Counter.Describe(this: Counter): i32
      owner Counter
    {
      return convert(7 → i32)
    }
    func static Main(): i32
      local c: Counter
    {
      c = new Counter Counter.ctor()
      try {
        call Counter.Increment(c)
        call Counter.Increment(c)
        return (40 + call Counter.Get(c))
      } finally {
        free c
      }
    }

    """.Replace("\r\n", "\n");
var listing = HnirText.Write(valid);
Check(listing == expectedListing, "the Counter module's listing:\n" + listing);
Check(HnirText.Write(valid) == listing, "the same listing twice");
var spanned = valid with { Functions = valid.Functions.Replace(valid.Functions[^1], valid.Functions[^1] with { Span = new SourceSpan("a.cs", 10, 4) }) };
var spannedListing = HnirText.Write(spanned, new HnirTextOptions { Locate = span => $"{span.Document}:{span.Start / 5 + 1}" });
Check(spannedListing.Contains("func static Main(): i32  ; a.cs:3\n"), "a span as a comment: " + spannedListing);
Check(!HnirText.Write(spanned, new HnirTextOptions { Spans = false }).Contains("; a.cs"), "no spans where they are left out");
var constants = HnirText.Write(WithMain(Block.Of(
    new ExprStmt(new Call("F(int, string)", [new Const(5L, HType.I64), new Const(2.0, HType.F64), new Const("a\"b", HType.String), new Const('c', HType.Char),
        new Const((byte)1, new PrimitiveType(PrimitiveKind.U8)), new Const(null, HType.String)])),
    new Return(new Const(0, HType.I32)))));
Check(constants.Contains("call \"F(int, string)\"(5L, 2.0, \"a\\\"b\", 'c', (u8)1, (string)null)"), "constants and a quoted name: " + constants);

// HNIR's walk without reflection (Nodes.Children; TO-DO "Self-Hosting: HNIR's Nodes Without Reflection"): for every
// concrete node type of the model, an instance whose properties that hold nodes, or arrays of them, each hold nodes of
// their own, gives those children in the order reflection gives its properties, as the frontend's FirstUse walked them.
var nodeNamespace = typeof(Module).Namespace;
bool IsNode(Type t) => t.IsClass && t.Namespace == nodeNamespace && !typeof(HType).IsAssignableFrom(t);
object Dummy(Type t) =>
    t == typeof(Expr) ? new Const(1, HType.I32)
    : t == typeof(Stmt) ? new ExprStmt(new Const(1, HType.I32))
    : t == typeof(Block) ? Block.Of()
    : System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(t);
int walked = 0;
foreach (var type in typeof(Module).Assembly.GetTypes().Where(t => IsNode(t) && !t.IsAbstract && t.IsPublic && !t.IsGenericType))
{
    var node = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type);
    var expected = new List<object>();
    foreach (var property in type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0))
    {
        if (IsNode(property.PropertyType))
        {
            if (property.SetMethod is null) continue;
            var child = Dummy(property.PropertyType);
            property.SetValue(node, child);
            expected.Add(child);
        }
        else if (property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(ImmutableArray<>)
            && property.PropertyType.GetGenericArguments()[0] is var element && IsNode(element) && property.SetMethod is not null)
        {
            var items = new[] { Dummy(element), Dummy(element) };
            var array = Array.CreateInstance(element, 2);
            items.CopyTo(array, 0);
            property.SetValue(node, typeof(ImmutableArray).GetMethods().Single(m => m.Name == "Create" && m.GetParameters() is [{ ParameterType.IsArray: true }])
                .MakeGenericMethod(element).Invoke(null, [array]));
            expected.AddRange(items);
        }
    }
    var children = Nodes.Children(node).ToList();
    Check(children.Count == expected.Count && children.Zip(expected).All(p => ReferenceEquals(p.First, p.Second)),
        $"Nodes.Children of {type.Name} gives its {expected.Count} children in their properties' order, as reflection does (it gave {children.Count})");
    walked++;
}
Check(walked > 80, $"Nodes.Children compared with reflection for every node type ({walked})");

// The model as bytes and back (HnirBinary; TO-DO "Precompiled Core"): for every record of the model that HnirBinary writes,
// an instance whose every value is set (each string, number and flag not its default, each node and array filled, a
// constant's value of each type) goes to bytes and back equal to itself, field by field, and writes the same bytes again;
// a record the generated code was not made for would throw. So does a module of the listing's samples, whole.
object? Filled(Type t, int depth)
{
    if (t == typeof(string)) return "s" + depth;
    if (t == typeof(bool)) return true;
    if (t == typeof(int)) return 7 + depth;
    if (t == typeof(byte)) return (byte)(200 + depth);
    if (t == typeof(long)) return -5L - depth;
    // A variable's held variables hold none in turn below the first level, as a C# closure's do (VariableDebug.Held).
    if (t == typeof(ImmutableArray<HeldVariable>) && depth > 3) return ImmutableArray<HeldVariable>.Empty;
    if (t == typeof(object)) return (object)(depth % 3 == 0 ? 2.5 : depth % 3 == 1 ? (object)"text" : 9UL);
    if (t == typeof(SourceSpan?)) return new SourceSpan("doc", 3, 4);
    if (t == typeof(ContractVersion)) return new ContractVersion(1, 2);
    if (t.IsEnum) return Enum.GetValues(t).GetValue(Math.Min(1, Enum.GetValues(t).Length - 1));
    if (t == typeof(ImmutableHashSet<string>)) return ImmutableHashSet.Create("b", "a");
    if (t == typeof(ImmutableDictionary<Failure, FailureClass>)) return ImmutableDictionary<Failure, FailureClass>.Empty.Add(Failure.Overflow, new FailureClass("C", "C..ctor"));
    if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ImmutableArray<>))
    {
        var element = t.GetGenericArguments()[0];
        var items = Array.CreateInstance(element, 2);
        for (int i = 0; i < 2; i++) items.SetValue(Filled(element, depth + 1), i);
        return typeof(ImmutableArray).GetMethods().Single(m => m.Name == "Create" && m.GetParameters() is [{ ParameterType.IsArray: true }]).MakeGenericMethod(element).Invoke(null, [items]);
    }
    if (t == typeof(Expr) || depth > 2 && typeof(Expr).IsAssignableFrom(t) && t.IsAbstract) return new Const(depth, HType.I32);
    if (t == typeof(Stmt)) return new ExprStmt(new Const(1, HType.I32));
    if (t == typeof(Block)) return depth > 2 ? Block.Of() : Block.Of(new ExprStmt(new Const(depth, HType.I32)));
    if (t == typeof(HType)) return HType.I64;
    if (t == typeof(InterfaceType)) return new InterfaceType("I") { TypeArguments = [HType.I32] };
    if (t == typeof(PrimitiveType)) return HType.U8;
    if (t == typeof(EnumType)) return new EnumType("E", (PrimitiveType)HType.I32);
    if (t == typeof(VectorType)) return new VectorType(HType.F32, 128);
    if (t.IsAbstract) return null;
    return Instance(t, depth + 1);
}
object Instance(Type t, int depth)
{
    var constructor = t.GetConstructors().Where(c => !c.GetParameters().Any(p => p.ParameterType == t)).OrderByDescending(c => c.GetParameters().Length).First();
    var made = constructor.Invoke([.. constructor.GetParameters().Select(p => Filled(p.ParameterType, depth))]);
    foreach (var property in t.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
        .Where(p => p.SetMethod is { IsPublic: true } && p.GetIndexParameters().Length == 0 && !constructor.GetParameters().Any(q => string.Equals(q.Name, p.Name, StringComparison.OrdinalIgnoreCase))))
        property.SetValue(made, Filled(property.PropertyType, depth));
    return made;
}
// Two values equal field by field: records by their public properties, arrays item by item.
bool Same(object? a, object? b)
{
    if (a is null || b is null) return a is null && b is null;
    if (a.GetType() != b.GetType()) return false;
    var type = a.GetType();
    if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ImmutableArray<>))
    {
        var (x, y) = ((System.Collections.IEnumerable)a, (System.Collections.IEnumerable)b);
        var (left, right) = (x.Cast<object?>().ToList(), y.Cast<object?>().ToList());
        return left.Count == right.Count && left.Zip(right).All(p => Same(p.First, p.Second));
    }
    if (a is ImmutableHashSet<string> sa) return sa.SetEquals((ImmutableHashSet<string>)b);
    if (a is ImmutableDictionary<Failure, FailureClass> da) return da.Count == ((ImmutableDictionary<Failure, FailureClass>)b).Count && da.All(p => Equals(((ImmutableDictionary<Failure, FailureClass>)b)[p.Key], p.Value));
    if (type.Namespace != nodeNamespace || type.IsEnum || type.IsValueType) return Equals(a, b);
    return type.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0 && p.Name != "EqualityContract")
        .All(p => Same(p.GetValue(a), p.GetValue(b)));
}
int recorded = 0;
foreach (var type in typeof(Module).Assembly.GetTypes().Where(t => t.Namespace == nodeNamespace && t.IsPublic && t.IsClass && !t.IsAbstract && !t.IsGenericType
    && (typeof(Expr).IsAssignableFrom(t) || typeof(Stmt).IsAssignableFrom(t) || typeof(HType).IsAssignableFrom(t) || t == typeof(Module) || t == typeof(Function)
        || t == typeof(ClassDef) || t == typeof(StructDef) || t == typeof(InterfaceDef) || t == typeof(Global) || t == typeof(Catch))))
{
    var node = Instance(type, 0);
    var writer = new HnirBinary.Writer();
    writer.Node(node);
    var written = writer.ToArray();
    var reader = new HnirBinary.Reader(written);
    var back = reader.Node();
    var again = new HnirBinary.Writer();
    again.Node(back);
    Check(reader.AtEnd && Same(node, back) && written.AsSpan().SequenceEqual(again.ToArray()), $"HnirBinary writes and reads {type.Name} back as it was ({written.Length} bytes)");
    recorded++;
}
Check(recorded > 90, $"HnirBinary goes through every record of the model ({recorded})");
var sampleModule = Samples.Counter();
var sampleBytes = HnirBinary.Write(sampleModule);
Check(HnirText.Write(HnirBinary.ReadModule(sampleBytes)) == HnirText.Write(sampleModule) && Same(HnirBinary.ReadModule(sampleBytes), sampleModule),
    $"HnirBinary writes and reads a module back as it was, its listing the same ({sampleBytes.Length} bytes)");

// NCP0037 ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.10): the values' root is the module's root;
// a root method is of a class without a base or derived from the root, its role one of RootRoles, once a class, and of the role's shape
// (System.Object's three virtual functions of the class; Free and the construction roles functions of only the object, returning void);
// an interface's GUID of the registry's form. Free and New with InstanceOnly. The interface finder slice 5 added (Module.InterfaceFinder)
// is gone since the object model's part 3 (Documents/architecture/object-model-v1-draft.md, section 4.8): HNIR has no such field or
// record, and no listing writes it.
var rootClassType = new ClassType("Counter");
var rootSelf = new Parameter("this", rootClassType);
Function RootFunction(string name, FunctionKind kind, HType result, params Parameter[] more) =>
    new(name, kind, kind == FunctionKind.Static ? null : "Counter", [rootSelf, .. more], result, [], Block.Of(result is VoidType ? new Return(null) : new Return(new Default(result))));
var valuesRooted = valid with
{
    Capabilities = valid.Capabilities.Add(Capabilities.Strings),
    Classes = [.. valid.Classes, new ClassDef("Deep", "Error", [], [])],
    Interfaces = [new InterfaceDef("IShape", []) { Guid = "A1B2C3D4-0001-0002-0304-050607080910" }],
    Functions = [.. valid.Functions,
        RootFunction("Counter.ToString", FunctionKind.Virtual, HType.String), RootFunction("Counter.Equals", FunctionKind.Virtual, HType.Bool, new Parameter("obj", HType.Object)),
        RootFunction("Counter.GetHashCode", FunctionKind.Virtual, HType.I32),
        new Function("Counter.Free", FunctionKind.Instance, "Counter", [rootSelf], HType.Void, [], Block.Of(new Free(new ParamRef("this")) { InstanceOnly = true })),
        RootFunction("Counter.Constructing", FunctionKind.Static, HType.Void),
        new Function("MakeAlone", FunctionKind.Static, null, [], rootClassType, [], Block.Of(new Return(new New("Counter", "Counter.ctor", []) { InstanceOnly = true })))],
    RootClass = "Counter",
    ValuesRoot = true,
    RootMethods = [new RootMethod("Counter", RootRoles.ToStringMethod, "Counter.ToString"), new RootMethod("Counter", RootRoles.EqualsMethod, "Counter.Equals"),
        new RootMethod("Counter", RootRoles.GetHashCodeMethod, "Counter.GetHashCode"), new RootMethod("Counter", RootRoles.Free, "Counter.Free"),
        new RootMethod("Counter", RootRoles.Constructing, "Counter.Constructing")],
};
Check(Verifier.Verify(valuesRooted).IsEmpty, "a values' root with its root methods and an interface's GUID verify: " + string.Join("; ", Verifier.Verify(valuesRooted)));
var rootListing = HnirText.Write(valuesRooted);
Check(rootListing.Contains("\n  values-root\n", StringComparison.Ordinal) && rootListing.Contains("root-method Counter ToString Counter.ToString\n", StringComparison.Ordinal)
    && rootListing.Contains("guid A1B2C3D4-0001-0002-0304-050607080910", StringComparison.Ordinal)
    && rootListing.Contains("free-instance this", StringComparison.Ordinal) && rootListing.Contains("new-instance Counter Counter.ctor()", StringComparison.Ordinal),
    "the listing writes the values' root, the root methods, a GUID and Free and New with InstanceOnly:\n" + rootListing);
Check(!HnirText.Write(valid).Contains("values-root", StringComparison.Ordinal) && !HnirText.Write(valid).Contains("root-method", StringComparison.Ordinal), "a module without them lists none");
var rootBack = HnirBinary.ReadModule(HnirBinary.Write(valuesRooted));
Check(HnirText.Write(rootBack) == rootListing && rootBack.ValuesRoot && rootBack.RootMethods.Length == 5,
    "the bytes keep the values' root, the root methods and InstanceOnly");
Check(typeof(Module).GetProperty("InterfaceFinder") is null && typeof(Module).Assembly.GetType("NativeCompiler.Hnir.InterfaceFinder") is null
    && !rootListing.Contains("interface-finder", StringComparison.Ordinal),
    "the interface finder is gone: Module has no InterfaceFinder, HNIR no InterfaceFinder record, and the listing no interface-finder line");
Module RootWith(Func<ImmutableArray<RootMethod>, ImmutableArray<RootMethod>> change) => valuesRooted with { RootMethods = change(valuesRooted.RootMethods) };
Rejects(valuesRooted with { RootClass = null }, "NCP0037", "a values' root that names no root class");
Rejects(RootWith(r => r.Add(new RootMethod("Counter", "Finalize", "Counter.Free"))), "NCP0037", "a root method of a role that is none");
Rejects(RootWith(r => r.Add(new RootMethod("Counter", RootRoles.Constructing, "Counter.Free"))), "NCP0037", "a class's root method for a role twice");
Rejects(RootWith(r => r.Add(new RootMethod("Deep", RootRoles.Free, "Counter.Free"))), "NCP0037", "a root method of a class derived from a class that is not the root");
Rejects(RootWith(r => r.Add(new RootMethod("Counter", RootRoles.Constructed, "Missing"))), "NCP0037", "a root method that is not a function of the module");
Rejects(RootWith(r => r.Add(new RootMethod("Error", RootRoles.ToStringMethod, "Counter.ToString"))), "NCP0037", "a virtual root method of another class");
Rejects(RootWith(r => r.Add(new RootMethod("Error", RootRoles.GetHashCodeMethod, "Counter.Equals"))), "NCP0037", "a virtual root method of another role's shape");
Rejects(RootWith(r => r.Add(new RootMethod("Counter", RootRoles.Unconstructed, "Counter.GetHashCode"))), "NCP0037", "a construction role of a function that returns a value");
Rejects(valuesRooted with { Interfaces = [new InterfaceDef("IShape", []) { Guid = "{A1B2C3D4-0001-0002-0304-050607080910}" }] }, "NCP0037", "a GUID of another form");
// A catch of any object (Catch.AnyObject; the across draft's 8.8 and 8.10): it names a root as its code knows it, a class whose base is
// none (a root before its join) or the module's root, and the root's Caught role is a function of only the object returning void;
// listed with [any-object] and through the bytes; one naming a class derived from another than the root, and a Caught role of another
// shape, rejected.
Module CatchingAny(string caught, string role = "Counter.Caught") => valuesRooted with
{
    Functions = [.. valuesRooted.Functions.Select(f => f.Name == "Main" ? f with
    {
        Locals = [.. f.Locals, new Local("e", new ClassType(caught))],
        Body = Block.Of(new Try(Block.Of(new Throw(new New("Error", "Error.ctor", []))),
            [new Catch(caught, "e", null, Block.Of(new Return(new Const(1, HType.I32)))) { AnyObject = true }], null), new Return(new Const(0, HType.I32))),
    } : f), RootFunction("Counter.Caught", FunctionKind.Static, HType.Void)],
    RootMethods = valuesRooted.RootMethods.Add(new RootMethod("Counter", RootRoles.Caught, role)),
};
var catchingAny = CatchingAny("Error");
Check(Verifier.Verify(catchingAny).IsEmpty && HnirText.Write(catchingAny).Contains("catch Error [any-object] e", StringComparison.Ordinal)
    && HnirText.Write(HnirBinary.ReadModule(HnirBinary.Write(catchingAny))) == HnirText.Write(catchingAny),
    "a catch of any object naming a root, with the root's Caught role, verifies, is listed and goes through the bytes: " + string.Join("; ", Verifier.Verify(catchingAny)));
Rejects(CatchingAny("Deep"), "NCP0037", "a catch of any object naming a class derived from another class than the root");
Rejects(CatchingAny("Error", "Counter.GetHashCode"), "NCP0037", "a Caught role of a function that returns a value");

// The object model's part 1 (Documents/architecture/object-model-v1-draft.md, sections 4.2 and 7): class handles and their nodes,
// class-side virtual functions and their delegates, virtual constructors (Constructs) called by New, by NewThrough and directly, New of
// a base's constructor, the classes' descriptor data, NCP0038, NCP0039 and NCP0016's new cases, the listing and the bytes (format 24, then 25 for part 3).
var squareType = new ClassType("Square");
var counterHandle = new ClassHandleType("Counter");
var squareHandle = new ClassHandleType("Square");
var voidPointer = new PointerType(HType.Void);
var (hRef, sRef, bRef, nRef, nameRef, dRef2, eRef) = (new LocalRef("h"), new LocalRef("s"), new LocalRef("b"), new LocalRef("n"), new LocalRef("name"), new LocalRef("d"),
    new LocalRef("e"));
var thisRef = new ParamRef("this");
Function Virtually(string name, string owner, HType receiver, HType result, Block body, string? overrides = null, bool constructs = false) =>
    new(name, FunctionKind.Virtual, owner, [new Parameter("this", receiver)], result, [], body) { Overrides = overrides, Constructs = constructs };
var classHandleFunctions = ImmutableArray.Create(
    new Function("Square.ctor", FunctionKind.Constructor, "Square", [new Parameter("this", squareType)], HType.Void, [], Block.Of(new ExprStmt(new Call("Counter.ctor", [thisRef])))),
    // A virtual constructor calls a base's constructor on its receiver, and an override calls the one it overrides directly (inherited Create).
    Virtually("Counter.Make", "Counter", counterType, HType.Void, Block.Of(new ExprStmt(new Call("Counter.ctor", [thisRef]))), constructs: true),
    Virtually("Square.Make", "Square", squareType, HType.Void, Block.Of(new ExprStmt(new Call("Counter.Make", [thisRef]))), "Counter.Make", constructs: true),
    Virtually("Counter.Kind", "Counter", counterHandle, HType.I32, Block.Of(new Return(new Const(1, HType.I32)))),
    Virtually("Square.Kind", "Square", squareHandle, HType.I32, Block.Of(new Return(new Const(2, HType.I32))), "Counter.Kind"),
    new Function("Counter.OnSeven", FunctionKind.Instance, "Counter", [new Parameter("this", counterType), new Parameter("message", HType.I64) { ByRef = true }], HType.Void, [], Block.Of()),
    new Function("Counter.FindFound", FunctionKind.Static, null, [new Parameter("instance", counterType), new Parameter("obj", voidPointer)], HType.Bool, [],
        Block.Of(new Return(new Const(false, HType.Bool)))),
    new Function("Counter.Named", FunctionKind.Static, null, [new Parameter("self", counterHandle)], HType.String, [],
        Block.Of(new Return(new ClassHandleCall(ClassHandleOp.Name, [new ParamRef("self")])))));
ImmutableArray<Local> handleLocals = [new Local("c", counterType), new Local("h", counterHandle), new Local("s", squareHandle), new Local("p", voidPointer), new Local("b", HType.Bool),
    new Local("n", HType.I32), new Local("name", HType.String), new Local("d", new DelegateType([], HType.I32)), new Local("e", new DelegateType([], HType.String))];
var handledBody = Block.Of(
    new Assign(c, new New("Square", "Counter.ctor", [])),
    new Free(c),
    new Assign(c, new New("Square", "Counter.Make", [])),
    new ExprStmt(new Call("Counter.Make", [c])),
    new Free(c),
    new Assign(hRef, new ClassHandle("Square")),
    new Assign(sRef, new HConvert(hRef, squareHandle)),
    new Assign(pRef, new HConvert(hRef, voidPointer)),
    new Assign(hRef, new HConvert(pRef, counterHandle)),
    new Assign(hRef, new Const(null, HType.Null)),
    new Assign(hRef, sRef),
    new Assign(c, new NewThrough(hRef, "Counter.Make", [])),
    new Free(c),
    new Assign(c, new NewThrough(sRef, "Square.ctor", [])),
    new Assign(hRef, new ClassOf(c)),
    new Assign(nRef, new VirtualCall("Counter.Kind", [hRef])),
    new Assign(nRef, new VirtualCall("Counter.Kind", [sRef])),
    new Assign(pRef, new ClassHandleCall(ClassHandleOp.Parent, [hRef])),
    new Assign(nameRef, new ClassHandleCall(ClassHandleOp.Name, [pRef])),
    new Assign(nRef, new ClassHandleCall(ClassHandleOp.InstanceSize, [hRef])),
    new Assign(pRef, new ClassHandleCall(ClassHandleOp.TypeInfo, [hRef])),
    new Assign(bRef, new ClassHandleCall(ClassHandleOp.GetInterface, [c, pRef, pRef])),
    new Assign(bRef, new ClassHandleCall(ClassHandleOp.ClassGetInterface, [hRef, pRef])),
    new Assign(bRef, new ClassHandleCall(ClassHandleOp.FirstComInterface, [c, pRef])),
    new Assign(bRef, new ClassHandleCall(ClassHandleOp.Dispatch, [c, new Const(7, HType.I32), pRef])),
    new Assign(dRef2, new MakeDelegate("Counter.Kind", hRef, new DelegateType([], HType.I32))),
    new Assign(dRef2, new MakeDelegate("Counter.Kind", sRef, new DelegateType([], HType.I32)) { Direct = true }),
    new Assign(eRef, new MakeDelegate("Counter.Named", sRef, new DelegateType([], HType.String))),
    new Assign(pRef, new DelegateTarget(dRef2)),
    new Assign(pRef, new FunctionCode("Counter.Kind")),
    new If(new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Eq, hRef, sRef), new Binary(BinaryOp.Ne, hRef, new Const(null, HType.Null))),
        Block.Of(new Assign(nameRef, new Call("Counter.Named", [hRef]))), null),
    new Free(c),
    new Return(nRef));
var handled = valid with
{
    Capabilities = valid.Capabilities.Add(Capabilities.ClassHandles).Add(Capabilities.Strings).Add(Capabilities.Delegates).Add(Capabilities.DelegateParts)
        .Add(Capabilities.MessageMethods).Add(Capabilities.InterfaceDelegation).Add(Capabilities.VirtualConstructors).Add(Capabilities.ComInterfaces),
    Classes = [.. valid.Classes.Select(k => k.Name == "Counter" ? k with
        {
            TypeInfo = "Counter$info",
            Messages = [new MessageMethod(7, "Counter.OnSeven")],
            Delegations = [new InterfaceDelegation("IFound", "Counter.FindFound")],
        } : k),
        new ClassDef("Square", "Counter", [new Field("side", HType.I32)], ["IListed"])],
    Interfaces = [new InterfaceDef("IFound", []) { Guid = "00000001-0002-0003-0405-060708090A0B" }, new InterfaceDef("IListed", []) { Guid = "00000002-0002-0003-0405-060708090A0B" },
        new InterfaceDef("IPlain", [])],
    Globals = [new Global("Counter$info", HType.I64)],
    Functions = [.. valid.Functions.Select(f => f.Name == "Main" ? f with { Locals = handleLocals, Body = handledBody } : f), .. classHandleFunctions],
};
Check(Verifier.Verify(handled).IsEmpty, "class handles, class-side functions and their delegates, virtual constructors, New of a base's constructor and a class's descriptor data verify: "
    + string.Join("; ", Verifier.Verify(handled)));
Module HandledMain(params Stmt[] statements) => handled with
{
    Functions = [.. handled.Functions.Select(f => f.Name == "Main" ? f with { Body = Block.Of([.. statements, new Return(new Const(0, HType.I32))]) } : f)],
};
Module HandledFunction(string name, Func<Function, Function> change) => handled with { Functions = [.. handled.Functions.Select(f => f.Name == name ? change(f) : f)] };
Module HandledClass(string name, Func<ClassDef, ClassDef> change) => handled with { Classes = [.. handled.Classes.Select(k => k.Name == name ? change(k) : k)] };
var handledListing = HnirText.Write(handled);
foreach (var expected in new[] { "local h: class(Counter)\n", "h = class-handle Square\n", "s = convert(h → class(Square))\n", "c = new-through(h, Counter.Make)\n",
    "c = new Square Counter.ctor()\n", "h = class-of(c)\n", "n = virtual Counter.Kind(h)\n", "p = class-parent(h)\n", "name = class-name(p)\n", "n = class-instancesize(h)\n",
    "b = class-getinterface(c, p, p)\n", "b = class-dispatch(c, 7, p)\n", "func virtual Counter.Make(this: Counter): void [constructs]\n",
    "func virtual Counter.Kind(this: class(Counter)): i32\n", "  type-info Counter$info\n", "  message 7 Counter.OnSeven\n", "  delegates IFound Counter.FindFound\n" })
    Check(handledListing.Contains(expected, StringComparison.Ordinal), $"the listing writes '{expected.Trim()}':\n" + handledListing);
var plainListing = HnirText.Write(valid);
Check(!plainListing.Contains("class(", StringComparison.Ordinal) && !plainListing.Contains("constructs", StringComparison.Ordinal) && !plainListing.Contains("type-info", StringComparison.Ordinal)
    && !plainListing.Contains("message ", StringComparison.Ordinal) && !plainListing.Contains("delegates ", StringComparison.Ordinal), "a module without them lists none of them");
var handledBack = HnirBinary.ReadModule(HnirBinary.Write(handled));
Check(HnirText.Write(handledBack) == handledListing && Same(handledBack, handled), "the bytes keep the class handles, their nodes, Constructs and the classes' descriptor data");
Check(HnirBinary.FormatVersion == 44, "HNIR's format is version 44: 24 the object model's part 1, 25 its part 3, the interface finder gone, 26 debug information's part 1, 27 its part 5,"
    + " 28 FieldOffset and the catch of any object, 29 a class's own constructors, 30 the generics' neutral forms, 31 a class's tables' slots,"
    + " 32 a parameter passed in place where in memory, 33 a delegate type's parameter passed so, 34 Take, 35 NewThrough's InstanceOnly, 36 BeginInstance and EndInstance,"
    + " 37 a global's data and read-only flag, 38 ResultPlace, GivenCall and a module's ResultsGiven, 39 Function.PreserveNone and Invoke.Direct/PreserveNone,"
    + " 40 AccessViolation and a fault's constructor, 41 StoreUncounted, 42 ExceptionModel and ExceptionHooks, 43 StructDef.Alignment, 44 CallConvention");
// NewThrough with InstanceOnly (TO-DO-PAS "Native Pascal: TObject.NewInstance, an Object Made Without Its Constructor, as Delphi"; the object
// model draft, sections 4.2 and 4.4): of a constructor that is not virtual and of a Constructs function, verified as NewThrough is, listed
// new-through-instance, kept by the bytes at format 35; a NewThrough without it lists as before.
var throughInstance = HandledMain(new Assign(hRef, new ClassHandle("Square")), new Assign(c, new NewThrough(hRef, "Counter.Make", []) { InstanceOnly = true }), new Free(c),
    new Assign(c, new NewThrough(sRef, "Square.ctor", []) { InstanceOnly = true }), new Free(c));
var throughInstanceListing = HnirText.Write(throughInstance);
var throughInstanceBack = HnirBinary.ReadModule(HnirBinary.Write(throughInstance));
Check(Verifier.Verify(throughInstance).IsEmpty && throughInstanceListing.Contains("c = new-through-instance(h, Counter.Make)\n", StringComparison.Ordinal)
    && throughInstanceListing.Contains("c = new-through-instance(s, Square.ctor)\n", StringComparison.Ordinal) && !handledListing.Contains("new-through-instance", StringComparison.Ordinal)
    && HnirText.Write(throughInstanceBack) == throughInstanceListing && Same(throughInstanceBack, throughInstance)
    && throughInstanceBack.Functions.Single(f => f.Name == "Main").Body.Statements.OfType<Assign>().Count(s => s.Value is NewThrough { InstanceOnly: true }) == 2,
    "NewThrough with InstanceOnly verifies, is listed new-through-instance and goes through the bytes: " + string.Join("; ", Verifier.Verify(throughInstance)) + "\n" + throughInstanceListing);
// BeginInstance and EndInstance (the object model draft, section 6.5, part A): an object begun by the handle's class's allocator in memory it
// takes and in memory given, and its fields ended with its memory kept; verified, listed begin-instance(h), begin-instance(h, p) and
// end-instance(o), kept by the bytes at format 36.
var beginning = HandledMain(new Assign(hRef, new ClassHandle("Square")), new Assign(c, new BeginInstance(hRef, null)), new EndInstance(c),
    new Assign(c, new BeginInstance(sRef, pRef)), new EndInstance(c), new Assign(c, new BeginInstance(hRef, new Const(null, HType.Null))));
var beginningListing = HnirText.Write(beginning);
var beginningBack = HnirBinary.ReadModule(HnirBinary.Write(beginning));
Check(Verifier.Verify(beginning).IsEmpty && beginningListing.Contains("c = begin-instance(h)\n", StringComparison.Ordinal)
    && beginningListing.Contains("c = begin-instance(s, p)\n", StringComparison.Ordinal) && beginningListing.Contains("end-instance(c)\n", StringComparison.Ordinal)
    && !handledListing.Contains("begin-instance", StringComparison.Ordinal) && !handledListing.Contains("end-instance", StringComparison.Ordinal)
    && HnirText.Write(beginningBack) == beginningListing && Same(beginningBack, beginning)
    && beginningBack.Functions.Single(f => f.Name == "Main").Body.Statements is [_, Assign { Value: BeginInstance { Memory: null } }, EndInstance { Instance: LocalRef { Name: "c" } },
        Assign { Value: BeginInstance { Handle: LocalRef { Name: "s" }, Memory: LocalRef { Name: "p" } } }, EndInstance, Assign { Value: BeginInstance { Memory: Const } }, Return],
    "BeginInstance with and without memory and EndInstance verify, are listed and go through the bytes: " + string.Join("; ", Verifier.Verify(beginning)) + "\n" + beginningListing);
// Pruned: a BeginInstance makes each made class's bases too, as a NewThrough does, since its handle may hold a base (Parent): Leaf made by its
// handle, its base Counter's own implementation of a called interface method is kept whole; without the BeginInstance only Leaf is made, and
// Counter's implementation, which only Counter's table names, is a stub.
var shapeSlot = new Function("IShape.Sides()", FunctionKind.Virtual, "IShape", [new Parameter("this", new InterfaceType("IShape"))], HType.I32, [], Block.Of()) { IsAbstract = true };
var counterSides = new Function("Counter.Sides", FunctionKind.Instance, "Counter", [new Parameter("this", counterType)], HType.I32, [], Block.Of(new Return(new Const(4, HType.I32))));
var leafSides = new Function("Leaf.Sides", FunctionKind.Instance, "Leaf", [new Parameter("this", new ClassType("Leaf"))], HType.I32, [], Block.Of(new Return(new Const(3, HType.I32))));
Module Beginning(params Stmt[] body) => valid with
{
    Capabilities = valid.Capabilities.Add(Capabilities.ClassHandles),
    Interfaces = [new InterfaceDef("IShape", ["IShape.Sides()"])],
    Classes = [.. valid.Classes.Select(k => k.Name == "Counter" ? k with { Interfaces = ["IShape"], Implementations = [new Implementation("IShape.Sides()", "Counter.Sides")] } : k),
        new ClassDef("Leaf", "Counter", [], []) { Implementations = [new Implementation("IShape.Sides()", "Leaf.Sides")] }],
    Functions = [.. valid.Functions.Where(f => f.Name != "Main"), shapeSlot, counterSides, leafSides,
        new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("h", counterHandle), new Local("c", counterType), new Local("n", HType.I32)],
            Block.Of([new Assign(hRef, new ClassHandle("Leaf")), .. body, new Assign(nRef, new VirtualCall("IShape.Sides()", [new HConvert(c, new InterfaceType("IShape"))])),
                new Return(nRef)]))],
    EntryPoint = "Main",
};
var begunModule = Beginning(new Assign(c, new BeginInstance(hRef, null)));
var begunPruned = Pruning.Prune(begunModule);
var unbegunPruned = Pruning.Prune(Beginning());
Check(Verifier.Verify(begunModule).IsEmpty && Verifier.Verify(begunPruned).IsEmpty && Verifier.Verify(unbegunPruned).IsEmpty
    && ReferenceEquals(begunPruned.Functions.Single(f => f.Name == "Counter.Sides"), counterSides)
    && unbegunPruned.Functions.Single(f => f.Name == "Counter.Sides") is { } stubbed && !ReferenceEquals(stubbed, counterSides)
    && ReferenceEquals(unbegunPruned.Functions.Single(f => f.Name == "Leaf.Sides"), leafSides),
    "pruned, a BeginInstance makes the made classes' bases: " + string.Join("; ", Verifier.Verify(begunModule).Concat(Verifier.Verify(begunPruned))));
// NCP0038: a BeginInstance's handle typed class(C), its memory a pointer, and with memory a class that is not counted; an EndInstance's object of a
// class that is not counted. A counted class and a plain base (the counted classes' rule, NCP0028) to try them on.
Module Counting(params Stmt[] statements) => HandledMain(statements) with
{
    Classes = [.. handled.Classes, new ClassDef("Root", null, [], []), new ClassDef("Shared", "Root", [new Field("value", HType.I32)], []) { Counted = true }],
};
Check(Verifier.Verify(Counting(new ExprStmt(new BeginInstance(new ClassHandle("Root"), pRef)), new EndInstance(new Default(new ClassType("Root"))),
    new ExprStmt(new BeginInstance(new ClassHandle("Shared"), null)))).IsEmpty, "BeginInstance of a plain base in memory, EndInstance of its object and BeginInstance of a counted class"
    + " in memory it takes verify: " + string.Join("; ", Verifier.Verify(Counting(new ExprStmt(new BeginInstance(new ClassHandle("Root"), pRef))))));
Rejects(HandledMain(new Assign(c, new BeginInstance(c, null))), "NCP0038", "begin-instance through an object");
Rejects(HandledMain(new Assign(c, new BeginInstance(pRef, pRef))), "NCP0038", "begin-instance through a void*");
Rejects(HandledMain(new Assign(c, new BeginInstance(hRef, nRef))), "NCP0038", "begin-instance in memory that is an int");
Rejects(HandledMain(new Assign(c, new BeginInstance(hRef, c))), "NCP0038", "begin-instance in memory that is an object");
Rejects(Counting(new ExprStmt(new BeginInstance(new ClassHandle("Shared"), pRef))), "NCP0038", "begin-instance of a counted class in memory given");
Rejects(Counting(new EndInstance(new Default(new ClassType("Shared")))), "NCP0038", "end-instance of a counted class's object");
Rejects(HandledMain(new EndInstance(new Default(HType.Object))), "NCP0038", "end-instance of an object typed object");
Rejects(HandledMain(new EndInstance(nRef)), "NCP0038", "end-instance of an int");
Rejects(HandledMain(new EndInstance(hRef)), "NCP0038", "end-instance of a class handle");
// A class whose own constructors alone make its objects (ClassDef.OwnConstructors; the object model draft, section 4.5; TO-DO "Platform: A
// Constructor That Is Not Virtual, Called Through a Handle of a C# Class"): it lists those a handle makes them by, none for one it never makes,
// written in the listing, kept by the bytes and by pruning; each a constructor of the class, no two of the same parameters (NCP0039).
var owned = HandledClass("Square", k => k with { OwnConstructors = new OwnConstructors(["Square.ctor"]) });
var ownedListing = HnirText.Write(owned);
var ownedBack = HnirBinary.ReadModule(HnirBinary.Write(owned));
var ownedPruned = Pruning.Prune(owned with { EntryPoint = "Main" });
var noneOwned = HandledClass("Square", k => k with { OwnConstructors = new OwnConstructors([]) });
Check(Verifier.Verify(owned).IsEmpty && Verifier.Verify(noneOwned).IsEmpty && Verifier.Verify(ownedPruned).IsEmpty
    && ownedListing.Contains("  own-constructors Square.ctor\n", StringComparison.Ordinal) && HnirText.Write(noneOwned).Contains("  own-constructors\n", StringComparison.Ordinal)
    && !handledListing.Contains("own-constructors", StringComparison.Ordinal) && HnirText.Write(ownedBack) == ownedListing && Same(ownedBack, owned)
    && ownedPruned.Classes.Single(k => k.Name == "Square").OwnConstructors is { Constructors: ["Square.ctor"] } && ownedPruned.Functions.Any(f => f.Name == "Square.ctor"),
    "a class's own constructors verify, listed, through the bytes and pruned: " + string.Join("; ", Verifier.Verify(owned).Concat(Verifier.Verify(ownedPruned))));
Rejects(HandledClass("Square", k => k with { OwnConstructors = new OwnConstructors(["Counter.ctor"]) }), "NCP0039", "a class made by a base's constructor");
Rejects(HandledClass("Square", k => k with { OwnConstructors = new OwnConstructors(["Square.Make"]) }), "NCP0039", "a class made by a virtual constructor as its own");
Rejects(HandledClass("Square", k => k with { OwnConstructors = new OwnConstructors(["Square.Missing"]) }), "NCP0039", "a class made by a constructor that is not there");
Rejects(HandledClass("Square", k => k with { OwnConstructors = new OwnConstructors(["Square.ctor", "Square.ctor"]) }), "NCP0039", "a class made by two constructors of the same parameters");
// Pruned: a constructor that is not virtual, which only NewThrough runs, kept; New of a Constructs function keeps the made class's
// override, which the class's slot holds; the message method a dispatch may call and the getter a search may call kept whole.
var prunedHandled = Pruning.Prune(handled with { EntryPoint = "Main" });
Function? PrunedOf(string name) => prunedHandled.Functions.FirstOrDefault(f => f.Name == name);
Check(Verifier.Verify(prunedHandled).IsEmpty && PrunedOf("Square.ctor") is not null
    && PrunedOf("Square.Make") is { } prunedMake && ReferenceEquals(prunedMake, handled.Functions.Single(f => f.Name == "Square.Make"))
    && PrunedOf("Counter.OnSeven") is { } prunedSeven && ReferenceEquals(prunedSeven, handled.Functions.Single(f => f.Name == "Counter.OnSeven"))
    && PrunedOf("Counter.FindFound") is { } prunedFound && ReferenceEquals(prunedFound, handled.Functions.Single(f => f.Name == "Counter.FindFound")),
    "pruned, what class handles reach is kept whole: " + string.Join("; ", Verifier.Verify(prunedHandled)) + " | " + string.Join(" ", prunedHandled.Functions.Select(f => f.Name)));
// The roots' roles NewInstance and FreeInstance (the object model draft, section 6.5, part B): Root names both, with Free and Unconstructed;
// Pooled overrides NewInstance, which Leaf inherits, and Plain overrides neither. Verified and listed as root-method lines, through the bytes;
// NCP0037 for each role's shape, for one without the other, and for a root that names NewInstance without Free or Unconstructed; pruned, a
// New of a class whose slot holds an override reaching it, of one whose slot holds the root's own leaving that a stub, which no role reaches
// by itself, and a NewThrough reaching the root's own and the made classes' overrides, none with InstanceOnly.
var poolRoot = new ClassType("Root");
Function PoolConstructor(string owner) =>
    new(owner + ".ctor", FunctionKind.Constructor, owner, [new Parameter("this", new ClassType(owner))], HType.Void, [], Block.Of(new Return(null)));
Function PoolNewInstance(string owner, string? overrides) =>
    new(owner + ".NewInstance", FunctionKind.Virtual, owner, [new Parameter("Self", new ClassHandleType(owner))], poolRoot, [],
        Block.Of(new Return(new BeginInstance(new ParamRef("Self"), null)))) { Overrides = overrides };
Function PoolRootFunction(string name, FunctionKind kind, Stmt body) => new("Root." + name, kind, "Root", [new Parameter("Self", poolRoot)], HType.Void, [], Block.Of(body, new Return(null)));
var poolFreeInstance = new ExprStmt(new VirtualCall("Root.FreeInstance", [new ParamRef("Self")]));
ImmutableArray<RootMethod> poolRoles = [new RootMethod("Root", RootRoles.NewInstance, "Root.NewInstance"), new RootMethod("Root", RootRoles.FreeInstance, "Root.FreeInstance"),
    new RootMethod("Root", RootRoles.Free, "Root.Free"), new RootMethod("Root", RootRoles.Unconstructed, "Root.Unconstructed")];
Module Pool(ImmutableArray<RootMethod> roles, params Stmt[] main) => new("Pool", "native-pascal", Verifier.PlatformContract,
    [Capabilities.Exceptions, Capabilities.OwnershipFree, Capabilities.VirtualDispatch, Capabilities.ClassHandles],
    [new ClassDef("Root", null, [], []), new ClassDef("Pooled", "Root", [], []), new ClassDef("Leaf", "Pooled", [], []), new ClassDef("Plain", "Root", [], [])], [], [],
    [PoolConstructor("Root"), PoolConstructor("Pooled"), PoolConstructor("Leaf"), PoolConstructor("Plain"), PoolNewInstance("Root", null), PoolNewInstance("Pooled", "Root.NewInstance"),
        PoolRootFunction("FreeInstance", FunctionKind.Virtual, new Free(new ParamRef("Self")) { InstanceOnly = true }),
        PoolRootFunction("Free", FunctionKind.Instance, poolFreeInstance), PoolRootFunction("Unconstructed", FunctionKind.Instance, poolFreeInstance),
        new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("o", poolRoot), new Local("h", new ClassHandleType("Root"))],
            Block.Of([.. main, new Return(new Const(0, HType.I32))]))])
{ RootClass = "Root", RootMethods = roles, EntryPoint = "Main" };
var pool = Pool(poolRoles, new Assign(new LocalRef("o"), new New("Pooled", "Pooled.ctor", [])), new Free(new LocalRef("o")));
var poolListing = HnirText.Write(pool);
var poolBack = HnirBinary.ReadModule(HnirBinary.Write(pool));
Check(Verifier.Verify(pool).IsEmpty && poolListing.Contains("root-method Root NewInstance Root.NewInstance\n", StringComparison.Ordinal)
    && poolListing.Contains("root-method Root FreeInstance Root.FreeInstance\n", StringComparison.Ordinal) && HnirText.Write(poolBack) == poolListing && Same(poolBack, pool),
    "a root's NewInstance and FreeInstance verify, are listed as root-method lines and go through the bytes: " + string.Join("; ", Verifier.Verify(pool)) + "\n" + poolListing);
void RejectsRole(Module module, string text, string what)
{
    var errors = Verifier.Verify(module);
    Check(errors.Any(e => e.Code == "NCP0037" && e.Message.Contains(text, StringComparison.Ordinal)), $"{what}: expected NCP0037 with '{text}', got [{string.Join("; ", errors)}]");
}
ImmutableArray<RootMethod> PoolRolesWith(string role, string? function) =>
    [.. poolRoles.Where(r => r.Role != role), .. function is null ? Array.Empty<RootMethod>() : [new RootMethod("Root", role, function)]];
RejectsRole(Pool(PoolRolesWith(RootRoles.NewInstance, "Root.FreeInstance")), "for NewInstance must be a class-side virtual function", "a NewInstance role of an instance's virtual function");
RejectsRole(Pool(PoolRolesWith(RootRoles.NewInstance, "Root.Free")), "for NewInstance must be a class-side virtual function", "a NewInstance role of a function that is not virtual");
RejectsRole(Pool(PoolRolesWith(RootRoles.NewInstance, "Pooled.NewInstance")), "for NewInstance must be a class-side virtual function of 'Root'", "a NewInstance role of a derived class's override");
RejectsRole(Pool(PoolRolesWith(RootRoles.FreeInstance, "Root.NewInstance")), "for FreeInstance must be a virtual function of 'Root' of only the object", "a FreeInstance role of a class-side function");
RejectsRole(Pool(PoolRolesWith(RootRoles.FreeInstance, "Root.Free")), "for FreeInstance must be a virtual function of 'Root' of only the object", "a FreeInstance role of a function that is not virtual");
RejectsRole(Pool(PoolRolesWith(RootRoles.FreeInstance, null)), "but none for FreeInstance", "a root that names NewInstance without FreeInstance");
RejectsRole(Pool(PoolRolesWith(RootRoles.NewInstance, null)), "but none for NewInstance", "a root that names FreeInstance without NewInstance");
RejectsRole(Pool(PoolRolesWith(RootRoles.Free, null)), "but none for Free", "a root that names NewInstance without Free");
RejectsRole(Pool(PoolRolesWith(RootRoles.Unconstructed, null)), "but none for Unconstructed", "a root that names NewInstance without Unconstructed");
Function? PoolPruned(Module pruned, string name) => pruned.Functions.FirstOrDefault(f => f.Name == name);
bool Stubbed(Module pruned, string name) => PoolPruned(pruned, name) is { Body.Statements: [FailFast, ..] };
bool Whole(Module pruned, string name) => PoolPruned(pruned, name) is not null && !Stubbed(pruned, name);
var newPruned = Pruning.Prune(Pool(poolRoles, new Assign(new LocalRef("o"), new New("Plain", "Plain.ctor", [])), new Free(new LocalRef("o")),
    new Assign(new LocalRef("o"), new New("Leaf", "Leaf.ctor", [])), new Free(new LocalRef("o"))));
var plainPruned = Pruning.Prune(Pool(poolRoles, new Assign(new LocalRef("o"), new New("Plain", "Plain.ctor", [])), new Free(new LocalRef("o"))));
var instancePruned = Pruning.Prune(Pool(poolRoles, new Assign(new LocalRef("o"), new New("Pooled", "Pooled.ctor", []) { InstanceOnly = true }), new Free(new LocalRef("o"))));
Expr PoolThrough(bool instanceOnly) => new NewThrough(new LocalRef("h"), "Root.ctor", []) { InstanceOnly = instanceOnly };
var throughPruned = Pruning.Prune(Pool(poolRoles, new Assign(new LocalRef("h"), new ClassHandle("Pooled")), new Assign(new LocalRef("o"), PoolThrough(false)), new Free(new LocalRef("o"))));
var throughInstancePruned = Pruning.Prune(Pool(poolRoles, new Assign(new LocalRef("h"), new ClassHandle("Pooled")), new Assign(new LocalRef("o"), PoolThrough(true)),
    new Free(new LocalRef("o"))));
Check(new[] { newPruned, plainPruned, instancePruned, throughPruned, throughInstancePruned }.All(p => Verifier.Verify(p).IsEmpty)
    && Whole(newPruned, "Pooled.NewInstance") && Stubbed(newPruned, "Root.NewInstance") && Whole(newPruned, "Root.FreeInstance")
    && Stubbed(plainPruned, "Pooled.NewInstance") && Stubbed(plainPruned, "Root.NewInstance")
    && Stubbed(instancePruned, "Pooled.NewInstance") && Stubbed(instancePruned, "Root.NewInstance")
    && Whole(throughPruned, "Root.NewInstance") && Whole(throughPruned, "Pooled.NewInstance")
    && Stubbed(throughInstancePruned, "Root.NewInstance") && Stubbed(throughInstancePruned, "Pooled.NewInstance"),
    "pruned, New of a class whose NewInstance slot holds an override reaches it, the root's own a stub, and NewThrough reaches the root's own and the made classes' overrides,"
    + " none with InstanceOnly: " + string.Join("; ", new[] { newPruned, plainPruned, instancePruned, throughPruned, throughInstancePruned }.SelectMany(p => Verifier.Verify(p)))
    + " | " + string.Join(" ", new[] { newPruned, plainPruned, instancePruned, throughPruned, throughInstancePruned }.Select(p => string.Join(",", p.Functions.Where(f => f.Name.Contains("Instance"))
        .Select(f => f.Name + (f.Body.Statements is [FailFast, ..] ? "(stub)" : ""))))));
// The capabilities: class handles', message methods', interface delegation's and virtual constructors'
// (Documents/architecture/frontend-contract-v1-draft.md, section 3.2), each used by the module.
Rejects(handled with { Capabilities = handled.Capabilities.Remove(Capabilities.ClassHandles) }, "NCP0002", "class handles without their capability");
Rejects(handled with { Capabilities = handled.Capabilities.Remove(Capabilities.MessageMethods) }, "NCP0002", "message methods without their capability");
Rejects(handled with { Capabilities = handled.Capabilities.Remove(Capabilities.InterfaceDelegation) }, "NCP0002", "an interface's delegation without its capability");
Rejects(handled with { Capabilities = handled.Capabilities.Remove(Capabilities.VirtualConstructors) }, "NCP0002", "virtual constructors without their capability");
Rejects(HandledClass("Counter", k => k with { Messages = [] }) with { Capabilities = handled.Capabilities.Remove(Capabilities.MessageMethods) }, "NCP0002",
    "a dispatch without the message methods' capability");
// A search of a class's COM tables (System's _FirstComInterface in Native Pascal) uses the COM interfaces' capability where the module
// has no COM interface; a module that uses none of the language's features verifies declaring none, as a Pascal unit of a constant and
// a record does (TO-DO-PAS "Native Pascal: The Frontend Contract 2.0's Target and Capabilities"; tests\FrontendContract, section 22).
Rejects(handled with { Capabilities = handled.Capabilities.Remove(Capabilities.ComInterfaces) }, "NCP0002", "a search of COM tables without the COM interfaces' capability");
Check(!valid.Capabilities.Overlaps([Capabilities.MessageMethods, Capabilities.VirtualConstructors, Capabilities.InterfaceDelegation, Capabilities.ComInterfaces,
    Capabilities.StructFinalizers, Capabilities.NullPointersFault]) && Verifier.Verify(valid).IsEmpty, "a module that uses none of the language's features verifies declaring none");
var nullFaulting = valid with
{
    Capabilities = valid.Capabilities.Add(Capabilities.NullPointersFault),
    Functions = [.. valid.Functions.Select(f => f.Name == "Main" ? f with { NullPointersFault = true } : f)],
};
Check(Verifier.Verify(nullFaulting).IsEmpty, "a function whose null pointers fault verifies with its capability: " + string.Join("; ", Verifier.Verify(nullFaulting)));
Rejects(nullFaulting with { Capabilities = valid.Capabilities }, "NCP0002", "a function whose null pointers fault without its capability");
// NCP0038: a class handle's rules.
Rejects(HandledMain(new Assign(hRef, new HConvert(new Default(new ClassHandleType("Missing")), counterHandle))), "NCP0038", "a handle of a class that is not the module's");
Rejects(HandledMain(new ExprStmt(new HConvert(hRef, HType.Object))), "NCP0038", "a handle converted to object");
Rejects(HandledMain(new ExprStmt(new HConvert(hRef, counterType))), "NCP0038", "a handle converted to its class");
Rejects(HandledMain(new ExprStmt(new HConvert(hRef, new PointerType(HType.I32)))), "NCP0038", "a handle converted to a pointer that is not void*");
Rejects(HandledMain(new ExprStmt(new HConvert(nRef, counterHandle))), "NCP0038", "an int converted to a handle");
Rejects(HandledMain(new ExprStmt(new HConvert(new ClassHandle("Error"), counterHandle))), "NCP0038", "a handle converted to one of an unrelated class");
Rejects(HandledMain(new Assign(hRef, new ClassHandle("Error"))), "NCP0006", "a handle assigned where a handle of an unrelated class is expected");
Rejects(HandledMain(new Assign(bRef, new Binary(BinaryOp.Eq, hRef, c))), "NCP0038", "a handle compared with an object");
Rejects(HandledMain(new Assign(bRef, new Binary(BinaryOp.Lt, hRef, sRef))), "NCP0038", "two handles ordered");
Rejects(HandledMain(new Assign(hRef, new ClassOf(hRef))), "NCP0038", "the class of a handle");
Rejects(HandledMain(new Assign(hRef, new ClassOf(nRef))), "NCP0038", "the class of an int");
Rejects(HandledMain(new Assign(c, new NewThrough(c, "Counter.Make", []))), "NCP0038", "new through an object");
Rejects(HandledMain(new Assign(c, new NewThrough(pRef, "Counter.Make", []))), "NCP0038", "new through a void*");
Rejects(HandledMain(new Assign(nameRef, new ClassHandleCall(ClassHandleOp.Name, [c]))), "NCP0038", "a class's name of an object");
Rejects(HandledMain(new Assign(bRef, new ClassHandleCall(ClassHandleOp.Dispatch, [c, new Const(true, HType.Bool), pRef]))), "NCP0038", "a dispatch of a bool's id");
Rejects(HandledMain(new Assign(bRef, new ClassHandleCall(ClassHandleOp.GetInterface, [c, pRef]))), "NCP0038", "a GetInterface without its out");
Rejects(HandledMain(new Assign(nRef, new VirtualCall("Counter.Kind", [c]))), "NCP0038", "a class-side function called on an object");
Rejects(HandledMain(new Assign(dRef2, new MakeDelegate("Counter.Kind", c, new DelegateType([], HType.I32)))), "NCP0038", "a class-side function's delegate on an object");
Rejects(HandledFunction("Counter.Get", f => f with { Constructs = true }), "NCP0038", "a nonvirtual function that constructs");
Rejects(HandledFunction("Counter.Describe", f => f with { Constructs = true }), "NCP0038", "a virtual constructor that returns a value");
Rejects(HandledFunction("Counter.Kind", f => f with { Constructs = true }), "NCP0038", "a class-side function that constructs");
Rejects(HandledFunction("Square.Make", f => f with { Constructs = false }), "NCP0038", "an override of a virtual constructor that does not construct");
Rejects(HandledFunction("Square.Kind", f => f with { Parameters = [new Parameter("this", squareType)] }), "NCP0038", "an override of a class-side function that is not class-side");
Rejects(HandledFunction("Counter.Kind", f => f with { TypeParameters = [new TypeParameterDef("T")] }), "NCP0038", "a class-side function with type parameters of its own");
// NCP0016: New and NewThrough run a constructor or a constructing function of the class or of a base, nothing else.
Rejects(HandledMain(new Assign(c, new NewThrough(hRef, "Counter.Get", []))), "NCP0016", "new through a function that neither is a constructor nor constructs");
Rejects(HandledMain(new Assign(c, new New("Counter", "Square.ctor", []))), "NCP0016", "new of a derived class's constructor");
Rejects(HandledMain(new Assign(c, new New("Counter", "Square.Make", []))), "NCP0016", "new of a derived class's constructing function");
Rejects(HandledMain(new Assign(c, new New("Counter", "Counter.Kind", []))), "NCP0016", "new of a class-side function");
// NCP0039: a class's descriptor data.
Rejects(HandledClass("Counter", k => k with { TypeInfo = "Missing" }), "NCP0039", "type information that is no global");
Rejects(HandledClass("Counter", k => k with { Messages = [.. k.Messages, new MessageMethod(7, "Counter.OnSeven")] }), "NCP0039", "two message methods of one id");
Rejects(HandledClass("Counter", k => k with { Messages = [new MessageMethod(8, "Counter.FindFound")] }), "NCP0039", "a static function as a message method");
Rejects(HandledFunction("Counter.OnSeven", f => f with { Parameters = [f.Parameters[0], new Parameter("message", HType.I64)] }), "NCP0039", "a message method of a value");
Rejects(HandledClass("Counter", k => k with { Delegations = [new InterfaceDelegation("IPlain", "Counter.FindFound")] }), "NCP0039", "a delegation of an interface without a GUID");
Rejects(HandledClass("Counter", k => k with { Interfaces = ["IFound"] }), "NCP0039", "a delegation of an interface the class lists");
Rejects(HandledClass("Counter", k => k with { Delegations = [new InterfaceDelegation("IFound", "Counter.OnSeven")] }), "NCP0039", "a delegation's getter of another shape");

// Debug information's part 1 (Documents/architecture/native-debug-info-v1-draft.md, sections 4 and 9): a function's own language
// (Function.Language), the module's languages' DWARF names (Module.Languages), a variable's debug data (VariableDebug on a local and a
// parameter) and the module's source files (Module.SourceFiles), each accepted; NCP0040 and NCP0041 for each case the draft names; a
// module without any stays valid; the listing writes a function's language always, the rest only with spans; SourceFiles makes an entry
// of a document's lines and SHA-256, once; and the bytes keep it all at format 26.
var declaredAt = new SourceSpan("a.cs", 30, 5);
var scopeOf = new SourceSpan("a.cs", 20, 40);
const string aText = "class A\n{\n  int x;\n}";
var debugged = valid with
{
    Languages = [new LanguageInfo("native-csharp", "C_sharp"), new LanguageInfo("native-pascal", "Pascal83")],
    SourceFiles = [SourceFiles.Of("a.cs", aText, System.Text.Encoding.UTF8.GetBytes(aText))],
    Functions = [.. valid.Functions.Select(f => f.Name == "Main" ? f with { Language = "native-pascal", Locals = [f.Locals[0] with { Debug = new VariableDebug("c", declaredAt, scopeOf) }] }
        : f.Name == "Counter.Get" ? f with { Parameters = [f.Parameters[0] with { Debug = new VariableDebug("this", null, null) }] } : f)],
};
Check(Verifier.Verify(debugged).IsEmpty, "a function's language, the languages, a local's and a parameter's debug data and a source file verify: " + string.Join("; ", Verifier.Verify(debugged)));
Check(Verifier.Verify(valid).IsEmpty && valid.Languages.IsEmpty && valid.SourceFiles.IsEmpty && valid.Functions.All(f => f.Language is null
    && f.Locals.All(l => l.Debug is null) && f.Parameters.All(p => p.Debug is null)), "a module without debug data stays valid");
Module DebugFunction(string name, Func<Function, Function> change) => debugged with { Functions = [.. debugged.Functions.Select(f => f.Name == name ? change(f) : f)] };
Module DebugLocal(VariableDebug debug) => DebugFunction("Main", f => f with { Locals = [f.Locals[0] with { Debug = debug }] });
Module DebugParameter(VariableDebug debug) => DebugFunction("Counter.Get", f => f with { Parameters = [f.Parameters[0] with { Debug = debug }] });
Module DebugFile(Func<SourceFile, SourceFile> change) => debugged with { SourceFiles = [change(debugged.SourceFiles[0])] };
Rejects(DebugFunction("Main", f => f with { Language = "" }), "NCP0040", "a function's language set but empty");
Rejects(debugged with { Languages = [.. debugged.Languages, new LanguageInfo("native-csharp", "C_plus_plus")] }, "NCP0040", "two languages of one ID");
Rejects(debugged with { Languages = [new LanguageInfo("native-csharp", "")] }, "NCP0040", "a language whose DWARF name is empty");
Rejects(debugged with { Languages = [new LanguageInfo("", "C_sharp")] }, "NCP0040", "a language of an empty ID");
Rejects(DebugLocal(new VariableDebug("", declaredAt, scopeOf)), "NCP0041", "a local's debug name empty");
Rejects(DebugParameter(new VariableDebug("", null, null)), "NCP0041", "a parameter's debug name empty");
Rejects(DebugLocal(new VariableDebug("c", declaredAt, scopeOf with { Document = "b.cs" })), "NCP0041", "a declaration and a scope in two documents");
Rejects(DebugLocal(new VariableDebug("c", new SourceSpan("a.cs", 61, 1), scopeOf)), "NCP0041", "a scope that ends before the declaration");
Rejects(DebugLocal(new VariableDebug("c", new SourceSpan("a.cs", 19, 1), scopeOf)), "NCP0041", "a scope that begins after the declaration");
Check(Verifier.Verify(DebugLocal(new VariableDebug("c", new SourceSpan("a.cs", 60, 1), scopeOf))).IsEmpty && Verifier.Verify(DebugLocal(new VariableDebug("c", new SourceSpan("a.cs", 20, 1), scopeOf))).IsEmpty
    && Verifier.Verify(DebugLocal(new VariableDebug("c", declaredAt, null))).IsEmpty && Verifier.Verify(DebugLocal(new VariableDebug("c", null, scopeOf))).IsEmpty,
    "a declaration at either end of its scope is in it, and either may be missing");
Rejects(debugged with { SourceFiles = [.. debugged.SourceFiles, debugged.SourceFiles[0] with { Checksum = "" }] }, "NCP0041", "two source files of one document");
Rejects(DebugFile(f => f with { LineLengths = [8, 0, 1] }), "NCP0041", "a line of length 0");
Rejects(DebugFile(f => f with { LineLengths = [-2] }), "NCP0041", "a line of a negative length");
Rejects(DebugFile(f => f with { Checksum = "abc" }), "NCP0041", "a checksum of 3 digits");
Rejects(DebugFile(f => f with { Checksum = new string('g', 64) }), "NCP0041", "a checksum of 64 characters that are not hex digits");
Check(Verifier.Verify(DebugFile(f => f with { Checksum = "" })).IsEmpty && Verifier.Verify(DebugFile(f => f with { Checksum = f.Checksum.ToUpperInvariant(), Path = "D:\\src\\a.cs" })).IsEmpty,
    "an unknown checksum (empty), one in capitals, and a file's path verify");
// SourceFiles: the lengths of the lines, each with its line end (a CR, an LF or a CR LF, as the driver's messages count lines; TO-DO
// "Platform: ncs's Line of a Diagnostic in a File of Lone CR Line Ends, as Roslyn's"), the last as it is and none after a last line
// end; the SHA-256 of the bytes.
Check(SourceFiles.LineLengths(aText).SequenceEqual([8, 2, 9, 1]) && SourceFiles.LineLengths("a\r\nbc\n").SequenceEqual([3, 3]) && SourceFiles.LineLengths("").IsEmpty
    && SourceFiles.LineLengths("a\rbc\r\nd\ne\r").SequenceEqual([2, 4, 2, 2]) && SourceFiles.LineLengths("\r\r\n\n").SequenceEqual([1, 2, 1]),
    "a text's line lengths: " + string.Join(",", SourceFiles.LineLengths(aText)) + " | " + string.Join(",", SourceFiles.LineLengths("a\rbc\r\nd\ne\r")));
Check(SourceFiles.Checksum(System.Text.Encoding.ASCII.GetBytes("abc")) == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", "the checksum is SHA-256's, in lower-case hex");
var spannedMain = DebugFunction("Main", f => f with { Span = new SourceSpan("a.cs", 0, 4), Body = Block.Of([.. f.Body.Statements.Select(s => s with { Span = new SourceSpan("b.cs", 2, 1) })]) });
var completed = SourceFiles.Complete(spannedMain with { SourceFiles = [] }, document => document == "a.cs" ? (aText, System.Text.Encoding.UTF8.GetBytes(aText)) : null);
Check(completed.SourceFiles is [{ Document: "a.cs" } only] && Same(only, debugged.SourceFiles[0]) && Verifier.Verify(completed).IsEmpty,
    "SourceFiles.Complete makes an entry for each document the spans name whose text it is given (a.cs), and none for one it is not (b.cs): "
    + string.Join(", ", completed.SourceFiles.Select(f => f.Document)));
Check(ReferenceEquals(SourceFiles.Complete(completed, document => document == "a.cs" ? throw new InvalidOperationException("asked again") : null), completed)
    && ReferenceEquals(SourceFiles.Complete(valid, _ => null), valid),
    "a document with an entry is not asked for again, and a module without spans is the module itself");
var bothFiles = SourceFiles.Complete(spannedMain with { SourceFiles = [] }, document => (document, System.Text.Encoding.UTF8.GetBytes(document)));
Check(bothFiles.SourceFiles.Select(f => f.Document).SequenceEqual(["a.cs", "b.cs"]), "the entries added in the order of their documents' names");
// The listing: a function's language always; a variable's debug data, the languages and the source files only with spans.
var debuggedPlain = HnirText.Write(debugged, new HnirTextOptions { Spans = false });
Check(debuggedPlain.Contains("func static Main(): i32\n  language native-pascal\n  local c: Counter\n", StringComparison.Ordinal) && !debuggedPlain.Contains("dwarf-language", StringComparison.Ordinal)
    && !debuggedPlain.Contains("source-file", StringComparison.Ordinal) && !debuggedPlain.Contains(" = this", StringComparison.Ordinal)
    && debuggedPlain.Split('\n').Count(l => l.Trim().StartsWith("language ", StringComparison.Ordinal)) == 2,
    "without spans, the listing writes a function's own language and none of the rest:\n" + debuggedPlain);
var debuggedSpanned = HnirText.Write(debugged, new HnirTextOptions { Locate = span => $"{span.Document}:{span.Start / 10 + 1}" });
foreach (var expected in new[] { "  language native-pascal\n", "  local c: Counter = c @a.cs:4 in a.cs:3-6\n", "func instance Counter.Get(this: Counter = this): i32\n",
    "dwarf-language native-csharp C_sharp\n", "dwarf-language native-pascal Pascal83\n", $"source-file a.cs lines 4 sha256 {debugged.SourceFiles[0].Checksum}\n" })
    Check(debuggedSpanned.Contains(expected, StringComparison.Ordinal), $"with spans, the listing writes '{expected.Trim()}':\n" + debuggedSpanned);
var unlocated = HnirText.Write(DebugFile(f => f with { Path = "D:\\src\\a.cs" }));
Check(unlocated.Contains("  local c: Counter = c @a.cs@30 in a.cs@20-59\n", StringComparison.Ordinal) && unlocated.Contains("path \"D:\\\\src\\\\a.cs\"\n", StringComparison.Ordinal),
    "without Locate, a variable's places are offsets, and a file's path is written:\n" + unlocated);
Check(!HnirText.Write(valid).Contains("dwarf-language", StringComparison.Ordinal) && HnirText.Write(valid) == expectedListing, "a module without debug data lists as before");
// The bytes at format 26: the module, its functions' languages, the variables' debug data and the source files, with their line lengths.
var debuggedBack = HnirBinary.ReadModule(HnirBinary.Write(debugged));
Check(Same(debuggedBack, debugged) && HnirText.Write(debuggedBack, new HnirTextOptions { Locate = span => $"{span.Document}:{span.Start / 10 + 1}" }) == debuggedSpanned,
    "the bytes keep a function's language, the languages, the variables' debug data and the source files");
// A span's document renamed in the bytes (HnirRenaming.RenameDocuments), not a constant of the same text (C#'s CallerFilePath).
var withPath = DebugFunction("Main", f => f with { Span = new SourceSpan("a.cs", 0, 4), Body = Block.Of([new ExprStmt(new Const("a.cs", HType.String)) { Span = new SourceSpan("a.cs", 9, 2) }, .. f.Body.Statements]) })
    with { Capabilities = debugged.Capabilities.Add(Capabilities.Strings) };
var renamedDocuments = HnirRenaming.RenameDocuments(withPath, new Dictionary<string, string> { ["a.cs"] = "a.cs#12345678" });
var renamedMain = renamedDocuments.Functions.Single(f => f.Name == "Main");
Check(renamedMain.Span?.Document == "a.cs#12345678" && renamedMain.Body.Statements[0] is ExprStmt { Span.Document: "a.cs#12345678", Expression: Const { Value: "a.cs" } }
    && renamedMain.Locals[0].Debug is { Declared.Document: "a.cs#12345678", Scope.Document: "a.cs#12345678" } && renamedDocuments.SourceFiles[0].Document == "a.cs",
    "RenameDocuments renames the spans' document and leaves a constant of its text and the source files' entries as they are");

// Debug information's part 5 (Documents/architecture/native-debug-info-v1-draft.md, sections 4.2, 4.5 and 9): a variable's debug type
// (VariableDebug.Type), an enum where it holds the enum's integer, also as a nullable's value; the variables it holds in fields of what it
// refers to (VariableDebug.Held), of a class or of the struct an array of one holds (a C# closure); the enums' members (Module.Enums);
// each accepted, NCP0041 for each case section 4.5 names; the listing with spans writes them, and the bytes keep them at format 27.
var shade = new EnumType("Shade", (PrimitiveType)HType.I32);
var shades = new EnumDef("Shade", (PrimitiveType)HType.I32, [new EnumMember("Red", 0), new EnumMember("Green", 5), new EnumMember("Huge", long.MinValue)]);
var heldCount = new HeldVariable("count", new VariableDebug("count", declaredAt, scopeOf));
Module Typed(VariableDebug counter, params Local[] more) => DebugFunction("Main", f => f with { Locals = [f.Locals[0] with { Debug = counter }, .. more] })
    with { Structs = [new StructDef("Frame", [new Field("seed", HType.I32)])], Enums = [shades], Capabilities = debugged.Capabilities.Add(Capabilities.Arrays) };
var shaded = Typed(new VariableDebug("c", declaredAt, scopeOf) { Held = [heldCount] },
    new Local("n", HType.I32) { Debug = new VariableDebug("n", null, null) { Type = shade } },
    new Local("m", new NullableType(HType.I32)) { Debug = new VariableDebug("m", null, null) { Type = new NullableType(shade) } },
    new Local("frame", new ArrayType(new StructType("Frame"))) { Debug = new VariableDebug("$closure", null, null) { Held = [new HeldVariable("seed", new VariableDebug("seed", null, null))] } });
Check(Verifier.Verify(shaded).IsEmpty, "an enum's debug type on an int and on a nullable int, a class's and a closure's held variables and an enum's members verify: "
    + string.Join("; ", Verifier.Verify(shaded)));
Rejects(Typed(new VariableDebug("c", declaredAt, scopeOf) { Type = HType.I32 }), "NCP0041", "a debug type that is not the variable's");
Rejects(Typed(new VariableDebug("c", declaredAt, scopeOf), new Local("n", HType.I64) { Debug = new VariableDebug("n", null, null) { Type = shade } }), "NCP0041",
    "an enum's debug type on an integer of another size");
Rejects(Typed(new VariableDebug("c", declaredAt, scopeOf) { Held = [new HeldVariable("missing", heldCount.Debug)] }), "NCP0041", "a held variable in a field the class has not");
Rejects(Typed(new VariableDebug("c", declaredAt, scopeOf) { Held = [heldCount with { Debug = heldCount.Debug with { Type = HType.I64 } }] }), "NCP0041",
    "a held variable whose debug type is not its field's");
Rejects(Typed(new VariableDebug("c", declaredAt, scopeOf) { Held = [heldCount with { Debug = heldCount.Debug with { Name = "" } }] }), "NCP0041", "a held variable's empty name");
Rejects(Typed(new VariableDebug("c", declaredAt, scopeOf), new Local("frame", new ArrayType(new StructType("Frame"))) { Debug = new VariableDebug("$closure", null, null)
    { Held = [new HeldVariable("other", new VariableDebug("seed", null, null))] } }), "NCP0041", "a closure's held variable in a field its struct has not");
Rejects(shaded with { Enums = [shades, shades with { Members = [] }] }, "NCP0041", "an enum listed twice");
Rejects(shaded with { Enums = [shades with { Underlying = (PrimitiveType)HType.F64 }] }, "NCP0041", "an enum of a double");
Rejects(shaded with { Enums = [shades with { Members = [.. shades.Members, new EnumMember("Red", 9)] }] }, "NCP0041", "an enum's member listed twice");
Rejects(shaded with { Enums = [shades with { Name = "" }] }, "NCP0041", "an enum of an empty name");
var shadedSpanned = HnirText.Write(shaded, new HnirTextOptions { Locate = span => $"{span.Document}:{span.Start / 10 + 1}" });
foreach (var expected in new[] { "  local c: Counter = c @a.cs:4 in a.cs:3-6 holds (count = count @a.cs:4 in a.cs:3-6)\n", "  local n: i32 = n as Shade\n",
    "  local m: i32? = m as Shade?\n", "  local frame: Frame[] = $closure holds (seed = seed)\n", "enum-debug Shade: i32 Red 0, Green 5, Huge -9223372036854775808\n" })
    Check(shadedSpanned.Contains(expected, StringComparison.Ordinal), $"with spans, the listing writes '{expected.Trim()}':\n" + shadedSpanned);
var shadedPlain = HnirText.Write(shaded, new HnirTextOptions { Spans = false });
Check(!shadedPlain.Contains(" as ", StringComparison.Ordinal) && !shadedPlain.Contains("holds", StringComparison.Ordinal) && !shadedPlain.Contains("enum-debug", StringComparison.Ordinal),
    "without spans, the listing writes none of them:\n" + shadedPlain);
var shadedBack = HnirBinary.ReadModule(HnirBinary.Write(shaded));
Check(Same(shadedBack, shaded) && HnirText.Write(shadedBack, new HnirTextOptions { Locate = span => $"{span.Document}:{span.Start / 10 + 1}" }) == shadedSpanned,
    "the bytes keep the debug types, the held variables and the enums");

// The generics' neutral forms (Documents/architecture/generics-v1-draft.md, section 12; TO-DO "Platform: HNIR's Neutral Forms for Pascal's
// Generics as Templates"): a distinct type as a type argument, value hooks, type facts, a struct's value initializer and assigner, the
// module's type information, a data initializer standing for its instantiations, and a generic function's address and code; each
// accepted where it may be and refused where not (NCP0042, NCP0031, NCP0023, NCP0039 and the codes of the rules they share), in the
// listing, kept by the bytes at format 30 and by pruning.
var tCount = new DistinctType("Unit.TCount", HType.I32);
var pairOfT = new StructType("TPair<T>") { TypeArguments = [tT] };
var pairOfInt = new StructType("TPair<T>") { TypeArguments = [HType.I32] };
ImmutableArray<TypeParameterDef> overT = [new TypeParameterDef("T")];
FieldRef PairField(string place, string field) => new(new ParamRef(place), "TPair<T>", field);
Stmt Hooks(ValueHookKind kind, Expr place, Expr? source = null) => new ExprStmt(new ValueHook(kind, place, source));
Function PairHook(string name, Block body, params string[] places) =>
    new(name, FunctionKind.Static, null, [.. places.Select(p => new Parameter(p, pairOfT) { ByRef = true })], HType.Void, [], body) { TypeParameters = overT };
var pairInit = PairHook("TPair<T>.Init", Block.Of(Hooks(ValueHookKind.Initialize, PairField("p", "A")), Hooks(ValueHookKind.Initialize, PairField("p", "B"))), "p");
var pairAssign = PairHook("TPair<T>.Assign", Block.Of(Hooks(ValueHookKind.Assign, PairField("d", "A"), PairField("s", "A")),
    Hooks(ValueHookKind.Assign, PairField("d", "B"), PairField("s", "B"))), "d", "s");
var pairDone = PairHook("TPair<T>.Done", Block.Of(Hooks(ValueHookKind.Finalize, PairField("p", "B")), Hooks(ValueHookKind.Finalize, PairField("p", "A"))), "p");
var useOfT = new Function("Use", FunctionKind.Static, null, [new Parameter("v", tT)], HType.I32, [new Local("x", tT)], Block.Of(
    Hooks(ValueHookKind.Initialize, new LocalRef("x")),
    Hooks(ValueHookKind.Assign, new LocalRef("x"), new ParamRef("v")),
    new If(new TypeFact(TypeFactKind.Finalizes, tT), Block.Of(Hooks(ValueHookKind.Finalize, new LocalRef("x"))), null),
    new Return(new Binary(BinaryOp.Add, new TypeFact(TypeFactKind.Kind, tT), new TypeFact(TypeFactKind.Form, tT))))) { TypeParameters = overT };
var pick = new Function("Pick", FunctionKind.Static, null, [new Parameter("a", tT)], tT, [], Block.Of(new Return(new ParamRef("a")))) { TypeParameters = overT };
var stray = new Function("Stray", FunctionKind.Static, null, [], HType.Void, [], Block.Of()) { TypeParameters = overT };
var infoFill = new Function("$info<T>.Fill", FunctionKind.Static, null, [], HType.Void, [],
    Block.Of(new Assign(new GlobalRef("$info<T>") { TypeArguments = [tT] }, new Const(7L, HType.I64)))) { TypeParameters = overT };
var integerFill = new Function("$info.Integer.Fill", FunctionKind.Static, null, [], HType.Void, [], Block.Of(new Assign(new GlobalRef("$info.Integer"), new Const(1L, HType.I64))));
var neutralMain = new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("p", voidPointer)], Block.Of(
    new ExprStmt(new Call("Use", [new Const(1, HType.I32)]) { TypeArguments = [tCount] }),
    new ExprStmt(new Call("Use", [new Default(pairOfInt)]) { TypeArguments = [pairOfInt] }),
    new Assign(new LocalRef("p"), new FunctionAddress("Pick") { TypeArguments = [HType.I32] }),
    new Assign(new LocalRef("p"), new FunctionCode("Pick") { TypeArguments = [HType.I32] }),
    new Assign(new LocalRef("p"), new TypeFact(TypeFactKind.TypeInfo, tCount)),
    new Return(new Const(0, HType.I32))));
TypeInfoEntry integerInfo = new(HType.I32) { Global = "$info.Integer", Kind = 1, Name = "System.Integer" };
TypeInfoEntry countInfo = new(tCount) { Kind = 1, Name = "Unit.TCount" };
TypeInfoEntry pairInfo = new(pairOfT) { Global = "$info<T>", Kind = 7, Name = "TPair<{0:d}>", TypeParameters = overT };
TypeInfoEntry otherInfo = new(tU) { Global = "$info<T>", TypeParameters = [new TypeParameterDef("U")] };
var neutral = valid with
{
    Capabilities = valid.Capabilities.Union([Capabilities.GenericTemplates, Capabilities.GenericTypeFacts, Capabilities.StructFinalizers, Capabilities.DelegateParts]),
    Structs = [new StructDef("TPair<T>", [new Field("A", tT), new Field("B", tT)]) { TypeParameters = overT, ValueInitializer = "TPair<T>.Init", Assigner = "TPair<T>.Assign", Finalizer = "TPair<T>.Done" }],
    Functions = [.. valid.Functions.Where(f => f.Name != "Main"), neutralMain, pairInit, pairAssign, pairDone, useOfT, pick, stray, infoFill, integerFill],
    Globals = [new Global("$info<T>", HType.I64) { TypeParameters = overT, Initializer = "$info<T>.Fill" }, new Global("$info.Integer", HType.I64) { Initializer = "$info.Integer.Fill" }],
    TypeInfos = [integerInfo, countInfo, pairInfo, otherInfo],
    DataInitializers = ["$info<T>.Fill"],
    EntryPoint = "Main",
};
Check(Verifier.Verify(neutral).IsEmpty, "the generics' neutral forms verify: " + string.Join("; ", Verifier.Verify(neutral)));
Module Neutral(string function, Func<Function, Function> change) => neutral with { Functions = [.. neutral.Functions.Select(f => f.Name == function ? change(f) : f)] };
Module NeutralUse(params Stmt[] body) => Neutral("Use", f => f with { Body = Block.Of([.. body, new Return(new Const(0, HType.I32))]) });
Module NeutralStruct(Func<StructDef, StructDef> change) => neutral with { Structs = [change(neutral.Structs[0])] };
Rejects(neutral with { Capabilities = neutral.Capabilities.Remove(Capabilities.GenericTypeFacts) }, "NCP0002", "the neutral forms without generics.type-facts");
var hooksOnly = valid.Capabilities.Add(Capabilities.GenericTypeFacts);
Rejects(WithMain(Block.Of(Hooks(ValueHookKind.Finalize, c), new Return(new Const(0, HType.I32)))) with { Capabilities = hooksOnly }, "NCP0042",
    "a value hook in a module without templates, as after the pass");
Rejects(WithMain(Block.Of(new Return(new TypeFact(TypeFactKind.Form, HType.I32)))) with { Capabilities = hooksOnly }, "NCP0042", "a type fact in a module without templates");
Rejects(NeutralUse(new ExprStmt(new Sequence([], new ValueHook(ValueHookKind.Initialize, new LocalRef("x"), null)))), "NCP0042", "a value hook used as a value");
Rejects(NeutralUse(Hooks(ValueHookKind.Initialize, new Const(1, HType.I32))), "NCP0013", "a value hook on what is not a place");
Rejects(NeutralUse(Hooks(ValueHookKind.Assign, new LocalRef("x"))), "NCP0006", "an Assign hook without a source");
Rejects(NeutralUse(Hooks(ValueHookKind.Initialize, new LocalRef("x"), new ParamRef("v"))), "NCP0006", "an Initialize hook with a source");
Rejects(Neutral("Use", f => f with { Locals = [.. f.Locals, new Local("w", HType.I64)], Body = Block.Of(Hooks(ValueHookKind.Assign, new LocalRef("x"), new LocalRef("w")), new Return(new Const(0, HType.I32))) }),
    "NCP0006", "an Assign hook from a place of another type");
Rejects(Neutral("Use", f => f with { Locals = [new Local("x", tCount)] }), "NCP0042", "a distinct type as a local's type");
Rejects(Neutral("Main", f => f with { Body = Block.Of(new ExprStmt(new Call("Use", [new Const(1, HType.I32)]) { TypeArguments = [new DistinctType("Unit.TCount2", tCount)] }),
    new Return(new Const(0, HType.I32))) }), "NCP0042", "a distinct type over a distinct type");
Rejects(Neutral("Main", f => f with { Body = Block.Of(new Return(new TypeFact(TypeFactKind.Kind, tU))) }), "NCP0004", "a type fact of a type parameter out of scope");
Rejects(NeutralStruct(s => s with { Assigner = "TPair<T>.Init" }), "NCP0031", "an assigner of one parameter");
Rejects(NeutralStruct(s => s with { ValueInitializer = "Missing" }), "NCP0031", "a value initializer that is not a function");
Rejects(Neutral("TPair<T>.Init", f => f with { Parameters = [new Parameter("p", pairOfT)] }), "NCP0031", "a value initializer that takes the struct by value");
Rejects(neutral with { TypeInfos = [.. neutral.TypeInfos, integerInfo with { Kind = 2 }] }, "NCP0042", "two entries of type information of one type");
Rejects(neutral with { TypeInfos = [pairInfo with { Type = pairOfInt }] }, "NCP0042", "a generic entry of a type that is not its parameters'");
Rejects(neutral with { TypeInfos = [integerInfo with { Global = "Missing" }] }, "NCP0042", "an entry of information in no global");
Rejects(neutral with { TypeInfos = [pairInfo with { Global = "$info.Integer" }] }, "NCP0042", "a generic entry's global without its type parameters");
Rejects(neutral with { TypeInfos = [pairInfo with { Name = "TPair<{1:d}>" }] }, "NCP0042", "an entry's name with a placeholder past its type parameters");
Rejects(neutral with { DataInitializers = ["Stray"] }, "NCP0023", "a generic data initializer that is no definition's initializer");
Rejects(Neutral("Main", f => f with { Body = Block.Of(new Assign(new LocalRef("p"), new FunctionAddress("Pick")), new Return(new Const(0, HType.I32))) }), "NCP0027",
    "the address of a generic function without its type arguments");
Rejects(Neutral("Main", f => f with { Body = Block.Of(new Assign(new LocalRef("p"), new FunctionCode("Pick")), new Return(new Const(0, HType.I32))) }), "NCP0006",
    "the code of a generic function without its type arguments");
Rejects(Neutral("Main", f => f with { Body = Block.Of(new Assign(new LocalRef("p"), new FunctionAddress("Pick") { TypeArguments = [HType.I32, HType.I64] }), new Return(new Const(0, HType.I32))) }),
    "NCP0022", "the address of a generic function with too many type arguments");
Rejects(neutral with { Classes = [.. neutral.Classes, new ClassDef("Described", null, [], []) { TypeInfo = "$info<T>" }] }, "NCP0039",
    "a class whose type information is a generic global of other type parameters");
// A module without templates may describe its types for others' (section 12.5), a distinct one among them.
var described = valid with
{
    Capabilities = hooksOnly,
    Functions = valid.Functions.Add(integerFill),
    Globals = [new Global("$info.Integer", HType.I64) { Initializer = "$info.Integer.Fill" }],
    TypeInfos = [integerInfo, countInfo],
};
Check(Verifier.Verify(described).IsEmpty, "type information of a distinct type in a module without templates verifies: " + string.Join("; ", Verifier.Verify(described)));
Rejects(described with { Capabilities = valid.Capabilities }, "NCP0002", "type information without generics.type-facts");
var neutralListing = HnirText.Write(neutral);
foreach (var expected in new[] { "  value-initializer TPair<T>.Init\n", "  assigner TPair<T>.Assign\n", "  finalizer TPair<T>.Done\n", "value-hook-initialize(x)\n",
    "value-hook-assign(x, v)\n", "value-hook-finalize(x)\n", "value-hook-assign(d.TPair<T>::A, s.TPair<T>::A)\n", "if type-fact-finalizes(T)", "(type-fact-kind(T) + type-fact-form(T))",
    "call Use<distinct(Unit.TCount: i32)>(1)", "p = function-address Pick<i32>\n", "p = function-code Pick<i32>\n", "p = type-fact-typeinfo(distinct(Unit.TCount: i32))\n",
    "  type-info i32 global $info.Integer kind 1 name \"System.Integer\"\n", "  type-info distinct(Unit.TCount: i32) kind 1 name \"Unit.TCount\"\n",
    "  type-info TPair<T>[T] global $info<T> kind 7 name \"TPair<{0:d}>\"\n    type-parameter T\n", "  type-info U global $info<T> kind 0\n    type-parameter U\n",
    "  data-initializer $info<T>.Fill\n" })
    Check(neutralListing.Contains(expected, StringComparison.Ordinal), $"the listing writes '{expected.Trim()}':\n" + neutralListing);
Check(!plainListing.Contains("value-hook", StringComparison.Ordinal) && !plainListing.Contains("type-fact", StringComparison.Ordinal) && !plainListing.Contains("distinct(", StringComparison.Ordinal),
    "a module without them lists none of the neutral forms");
var neutralBack = HnirBinary.ReadModule(HnirBinary.Write(neutral));
Check(Same(neutralBack, neutral) && HnirText.Write(neutralBack) == neutralListing, "the bytes keep the neutral forms, the hooks, the type information and the instantiations' addresses");
// Pruning keeps a struct's hooks as its finalizer, and where a fact asks for information, the initializer of the global of the entry the
// specialization pass will take: a closed type's own entry, else its definition's generic entry, else the catch-all; an open type's, a
// template's of its type parameter, every entry's (TO-DO-PAS "Platform: A Type Information Fact Keeps Only Its Matched Entry in Pruning").
// Where none does, a global's initializer goes with its function. Main asks for TCount's, whose entry has no information.
var neutralPruned = Pruning.Prune(neutral);
Check(Verifier.Verify(neutralPruned).IsEmpty && new[] { "TPair<T>.Init", "TPair<T>.Assign", "TPair<T>.Done", "$info<T>.Fill" }.All(n => neutralPruned.Functions.Any(f => f.Name == n))
    && !neutralPruned.Functions.Any(f => f.Name is "Stray" or "$info.Integer.Fill") && neutralPruned.Globals.Single(g => g.Name == "$info.Integer").Initializer is null,
    "pruning keeps the hooks, and a fact of a type whose entry has no information reaches no other entry's: " + string.Join("; ", Verifier.Verify(neutralPruned)));
Module Asking(ImmutableArray<string> data, params HType[] types) =>
    Neutral("Main", f => f with { Body = Block.Of([.. types.Select(t => (Stmt)new Assign(new LocalRef("p"), new TypeFact(TypeFactKind.TypeInfo, t))), new Return(new Const(0, HType.I32))]) })
    with { DataInitializers = data };
string InfoKept(Module pruned) => string.Join(" ", new[] { "$info.Integer.Fill", "$info<T>.Fill" }.Where(n => pruned.Functions.Any(f => f.Name == n)));
var askedInteger = Pruning.Prune(Asking(neutral.DataInitializers, HType.I32));
var askedPair = Pruning.Prune(Asking([], pairOfInt));
var askedOther = Pruning.Prune(Asking([], HType.I64));
var askedOpen = Pruning.Prune(Neutral("Use", f => f with { Locals = [.. f.Locals, new Local("q", voidPointer)],
    Body = Block.Of(new Assign(new LocalRef("q"), new TypeFact(TypeFactKind.TypeInfo, tT)), new Return(new Const(0, HType.I32))) }) with { DataInitializers = [] });
Check(Verifier.Verify(askedInteger).IsEmpty && InfoKept(askedInteger) == "$info.Integer.Fill $info<T>.Fill"
    && Verifier.Verify(askedPair).IsEmpty && InfoKept(askedPair) == "$info<T>.Fill" && askedPair.Globals.Single(g => g.Name == "$info.Integer").Initializer is null
    && Verifier.Verify(askedOther).IsEmpty && InfoKept(askedOther) == "$info<T>.Fill"
    && Verifier.Verify(askedOpen).IsEmpty && InfoKept(askedOpen) == "$info.Integer.Fill $info<T>.Fill",
    $"a closed fact reaches its own entry's initializer (i32: {InfoKept(askedInteger)}), its definition's generic entry's (TPair<i32>: {InfoKept(askedPair)}), the catch-all's"
    + $" (i64: {InfoKept(askedOther)}); an open one every entry's (T: {InfoKept(askedOpen)}): "
    + string.Join("; ", new[] { askedInteger, askedPair, askedOther, askedOpen }.SelectMany(m => Verifier.Verify(m))));
var unasked = Pruning.Prune(Neutral("Main", f => f with { Body = Block.Of(new Return(new Call("Use", [new Const(1, HType.I32)]) { TypeArguments = [HType.I32] })) }));
Check(Verifier.Verify(unasked).IsEmpty && !unasked.Functions.Any(f => f.Name == "$info.Integer.Fill") && unasked.Globals.Single(g => g.Name == "$info.Integer").Initializer is null,
    "without a fact of information, pruning drops an entry's global's initializer with its name: " + string.Join("; ", Verifier.Verify(unasked)));

// An array of a distinct type (the generics draft's 12.10, item 8; section 12.2 as amended on 2026-11-21 for TArray<T>; TO-DO "Platform: An
// Array of a Distinct Type as a Generic's Type Argument"): Pascal's TArray<TCount>, Unit.TCount[], at any depth of arrays, wherever a distinct
// type may be (a call's and a constructed type's type argument, a type fact's and a type name's type, an entry of type information), its
// values arrays of the underlying type; the arrays' generic entry, T[]. Still NCP0042 where a value has the type: a local's or a parameter's,
// a new array's element, an array's element under a pointer, a distinct type's underlying type, and after the pass.
var countArray = new ArrayType(tCount);
var countArrays = new ArrayType(countArray);
var intArray = new ArrayType(HType.I32);
var intArrays = new ArrayType(intArray);
var shadeOver = new DistinctType("Unit.TShade", shade);
var mapCount = new Dictionary<string, HType> { ["T"] = tCount };
Check(Generic.SubstituteArgument(new ArrayType(tT), mapCount).Equals(countArray) && Generic.SubstituteArgument(new ArrayType(new ArrayType(tT)), mapCount).Equals(countArrays)
    && Generic.Substitute(new ArrayType(tT), mapCount).Equals(intArray) && Generic.Substitute(new ArrayType(new ArrayType(tT)), mapCount).Equals(intArrays)
    && Generic.Substitute(tT, new Dictionary<string, HType> { ["T"] = countArrays }).Equals(intArrays)
    && Generic.Substitute(new ArrayType(tT), new Dictionary<string, HType> { ["T"] = countArray }).Equals(intArrays)
    && Generic.Substitute(pairOfT, new Dictionary<string, HType> { ["T"] = countArray }).Equals(new StructType("TPair<T>") { TypeArguments = [countArray] })
    && Generic.Valued(countArrays).Equals(intArrays) && Generic.Valued(new ArrayType(shadeOver)).Equals(new ArrayType(shade)) && Generic.Plain(countArrays).Equals(intArrays)
    && Generic.Plain(shadeOver).Equals(shade) && Generic.Plain(tCount).Equals(HType.I32),
    "an array of a distinct type keeps it as a type argument (T[] at T := Unit.TCount is Unit.TCount[]) and is an array of its underlying type as a value's type, at any depth");
var mapShade = new Dictionary<string, HType> { ["T"] = shade };
var intArrayType = new ArrayType(HType.I32);
Check(Generic.SubstituteArgument(new ArrayType(new ArrayType(tT)), mapShade).Equals(new ArrayType(new ArrayType(shade))) && Generic.Substitute(new ArrayType(tT), mapShade).Equals(new ArrayType(shade))
    && ReferenceEquals(Generic.Valued(intArrayType), intArrayType) && ReferenceEquals(Generic.Plain(intArrayType), intArrayType),
    "an enum element keeps its identity in an array as before, and an array with nothing to change is itself");
var arrayInfo = new TypeInfoEntry(new ArrayType(tT)) { Global = "$info<T>", Kind = 8, Name = "System.TArray<{0:d}>", TypeParameters = overT };
Check(arrayInfo.Key == TypeInfoEntry.ArrayKey && TypeInfoEntry.GenericKey(countArrays) == TypeInfoEntry.ArrayKey && TypeInfoEntry.ArgumentsOf(countArrays).SequenceEqual(new HType[] { countArray })
    && TypeInfoEntry.ExactKey(countArray) == "Unit.TCount[]" && new TypeInfoEntry(intArray).Key == "i32[]",
    "the arrays' generic entry T[] describes every array, bound to its element, and an array's own entry it alone");
var arraysMain = new Function("Main", FunctionKind.Static, null, [], HType.I32,
    [new Local("p", voidPointer), new Local("pair", new StructType("TPair<T>") { TypeArguments = [countArrays] }), new Local("s", HType.String)], Block.Of(
    new ExprStmt(new Call("Use", [new Default(intArray)]) { TypeArguments = [countArray] }),
    new ExprStmt(new Call("Use", [new Default(intArrays)]) { TypeArguments = [countArrays] }),
    new Assign(new FieldRef(new LocalRef("pair"), "TPair<T>", "A"), new Default(intArrays)),
    new Assign(new LocalRef("p"), new TypeFact(TypeFactKind.TypeInfo, countArray)),
    new Assign(new LocalRef("s"), new NativeCompiler.Hnir.TypeName(countArrays)),
    new Return(new Const(0, HType.I32))));
var arrays = neutral with
{
    Capabilities = neutral.Capabilities.Union([Capabilities.Arrays, Capabilities.Strings]),
    Functions = [.. neutral.Functions.Select(f => f.Name == "Main" ? arraysMain : f)],
    TypeInfos = [.. neutral.TypeInfos, arrayInfo, new TypeInfoEntry(countArray) { Kind = 8, Name = "System.TArray<Unit.TCount>" }],
};
Check(Verifier.Verify(arrays).IsEmpty, "arrays of a distinct type as type arguments, a constructed type's, a fact's and a type name's types and an entry's, and the arrays' entry, verify: "
    + string.Join("; ", Verifier.Verify(arrays)));
Module ArraysIn(string function, Func<Function, Function> change) => arrays with { Functions = [.. arrays.Functions.Select(f => f.Name == function ? change(f) : f)] };
Module ArraysMain(params Stmt[] body) => ArraysIn("Main", f => f with { Locals = [.. f.Locals, new Local("ia", intArray)], Body = Block.Of([.. body, new Return(new Const(0, HType.I32))]) });
Rejects(ArraysIn("Use", f => f with { Locals = [.. f.Locals, new Local("w", countArray)] }), "NCP0042", "an array of a distinct type as a local's type");
Rejects(ArraysIn("Main", f => f with { Locals = [.. f.Locals, new Local("w", countArrays)] }), "NCP0042", "an array of arrays of a distinct type as a local's type");
Rejects(ArraysIn("Stray", f => f with { Parameters = [new Parameter("q", countArray)] }), "NCP0042", "an array of a distinct type as a parameter's type");
Rejects(ArraysMain(new Assign(new LocalRef("ia"), new NewArray(tCount, new Const(1, HType.I32)))), "NCP0042", "a new array of a distinct type");
Rejects(ArraysMain(new ExprStmt(new Call("Use", [new Default(new ArrayType(new PointerType(HType.I32)))]) { TypeArguments = [new ArrayType(new PointerType(tCount))] })), "NCP0042",
    "a distinct type under a pointer in an array as a type argument");
Rejects(ArraysMain(new ExprStmt(new Call("Use", [new Default(intArray)]) { TypeArguments = [new DistinctType("Unit.TCounts", countArray)] })), "NCP0042",
    "a distinct type over an array of a distinct type");
Rejects(arrays with { TypeInfos = [.. arrays.TypeInfos, new TypeInfoEntry(new ArrayType(new ArrayType(tT))) { Global = "$info<T>", TypeParameters = overT }] }, "NCP0042",
    "a generic entry of the arrays of arrays of its parameter");
Rejects(arrays with { TypeInfos = [.. arrays.TypeInfos, arrayInfo with { Kind = 9 }] }, "NCP0042", "two entries of the arrays");
Rejects(WithMain(Block.Of(new ExprStmt(new NativeCompiler.Hnir.TypeName(countArray)), new Return(new Const(0, HType.I32))))
    with { Capabilities = hooksOnly.Union([Capabilities.Arrays, Capabilities.Strings]) }, "NCP0042", "an array of a distinct type in a module without templates, as after the pass");
var describedArrays = described with
{
    Capabilities = hooksOnly.Add(Capabilities.Arrays),
    TypeInfos = [.. described.TypeInfos, new TypeInfoEntry(countArray) { Kind = 8, Name = "System.TArray<Unit.TCount>" }],
};
Check(Verifier.Verify(describedArrays).IsEmpty, "type information of an array of a distinct type in a module without templates verifies: " + string.Join("; ", Verifier.Verify(describedArrays)));
var arraysListing = HnirText.Write(arrays);
foreach (var expected in new[] { "call Use<distinct(Unit.TCount: i32)[]>(", "call Use<distinct(Unit.TCount: i32)[][]>(", "  local pair: TPair<T>[distinct(Unit.TCount: i32)[][]]\n",
    "p = type-fact-typeinfo(distinct(Unit.TCount: i32)[])\n", "  type-info T[] global $info<T> kind 8 name \"System.TArray<{0:d}>\"\n    type-parameter T\n",
    "  type-info distinct(Unit.TCount: i32)[] kind 8 name \"System.TArray<Unit.TCount>\"\n" })
    Check(arraysListing.Contains(expected, StringComparison.Ordinal), $"the listing writes '{expected.Trim()}':\n" + arraysListing);
var arraysBack = HnirBinary.ReadModule(HnirBinary.Write(arrays));
Check(Same(arraysBack, arrays) && HnirText.Write(arraysBack) == arraysListing, "the bytes keep arrays of a distinct type as they are, at format " + HnirBinary.FormatVersion);

// A parameter passed in place where in memory (Parameter.InPlaceWhereInMemory; Documents/architecture/generics-v1-draft.md, section 12.10, item
// 9; TO-DO-PAS "Platform: A const Parameter Passed in Place Where Its Type Lives in Memory, Resolved per Instance"): read, its address taken, passed
// by value, passed on as one passed so, an Assign hook's source, a receiver of a call constrained to a class: accepted; in a module that declares
// parameters.in-place-where-in-memory only, which the specialization pass resolves, never by reference nor a receiver; NCP0043 for what may write
// it (a store into it or its field, an argument by reference, a writable reference bound to it or returned, an atomic write, a string made its
// own, a resize, a hook's place, a receiver of a call not constrained to a class) and for a function of it where its passing must be known before
// the pass (a delegate's, its address, an import, an export); its code taken, which the pass resolves as a delegate type's (ATLAS DevTools'
// decision (a) of 2026-11-29); an override must agree (NCP0015); listed, and kept by the bytes.
var triple = new StructType("Triple");
Parameter InPlaceOf(string name, HType type) => new(name, type) { InPlaceWhereInMemory = true };
ImmutableArray<Local> readerLocals = [new Local("p", new PointerType(triple)), new Local("t", triple), new Local("rl", triple) { ByRef = true }];
Function Reader(string name, ImmutableArray<Parameter> parameters, params Stmt[] body) =>
    new(name, FunctionKind.Static, null, parameters, HType.I32, readerLocals, Block.Of(body));
var zero = new Return(new Const(0, HType.I32));
var readTriple = Reader("ReadTriple", [InPlaceOf("x", triple)],
    new Assign(new LocalRef("p"), new AddressOf(new ParamRef("x"))),
    new Assign(new LocalRef("t"), new ParamRef("x")),
    new ExprStmt(new Call("ByValue", [new ParamRef("x")])),
    new Return(new Binary(BinaryOp.Add, new FieldRef(new ParamRef("x"), "Triple", "a"), new Call("ReadOn", [new ParamRef("x")]))));
var readOn = Reader("ReadOn", [InPlaceOf("y", triple)], new Return(new FieldRef(new ParamRef("y"), "Triple", "b")));
var takesByValue = Reader("ByValue", [new Parameter("v", triple)], zero);
var takesByRef = Reader("ByRef", [new Parameter("r", triple) { ByRef = true }], zero);
var readInt = new Function("ReadInt", FunctionKind.Static, null, [InPlaceOf("n", HType.I32)], HType.I32, [],
    Block.Of(new Return(new Atomic(AtomicOp.Read, new ParamRef("n"), null, null))));
var readText = new Function("ReadText", FunctionKind.Static, null, [InPlaceOf("s", HType.String), InPlaceOf("a", new ArrayType(HType.I32))], HType.I32,
    [new Local("q", new PointerType(HType.Char))], Block.Of(new Return(new StringLength(new ParamRef("s")))));
var inPlaceMain = new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("c", counterType), new Local("t", triple)], Block.Of(
    new ExprStmt(new Call("ReadTriple", [new LocalRef("t")])),
    new ExprStmt(new Call("ReadTriple", [new Default(triple)])),
    new ExprStmt(new Call("ReadInt", [new Const(3, HType.I32)])),
    new Return(new Call("ReadText", [new Const("abc", HType.String), new Const(null, HType.Null)]))));
var inPlace = valid with
{
    Capabilities = valid.Capabilities.Union([Capabilities.InPlaceParameters, Capabilities.Strings, Capabilities.Arrays, Capabilities.Delegates]),
    Structs = [new StructDef("Triple", [new Field("a", HType.I32), new Field("b", HType.I32), new Field("c", HType.I32)])],
    Functions = [.. valid.Functions.Where(f => f.Name != "Main"), inPlaceMain, readTriple, readOn, takesByValue, takesByRef, readInt, readText],
};
Check(Verifier.Verify(inPlace).IsEmpty, "parameters passed in place where in memory, read, their addresses taken, passed by value and passed on, verify: "
    + string.Join("; ", Verifier.Verify(inPlace)));
Module InPlaceIn(string function, Func<Function, Function> change) => inPlace with { Functions = [.. inPlace.Functions.Select(f => f.Name == function ? change(f) : f)] };
Module Reading(params Stmt[] body) => InPlaceIn("ReadTriple", f => f with { Body = Block.Of([.. body, zero]) });
Module ReadingText(params Stmt[] body) => InPlaceIn("ReadText", f => f with { Body = Block.Of([.. body, zero]) });
Rejects(inPlace with { Capabilities = inPlace.Capabilities.Remove(Capabilities.InPlaceParameters) }, "NCP0043", "a parameter passed in place where in memory without the capability, as after the pass");
Rejects(InPlaceIn("ReadOn", f => f with { Parameters = [InPlaceOf("y", triple) with { ByRef = true }] }), "NCP0043", "a parameter passed in place where in memory and by reference");
Rejects(InPlaceIn("Counter.Get", f => f with { Parameters = [InPlaceOf("this", counterType)] }), "NCP0043", "a receiver passed in place where in memory");
Rejects(Reading(new Assign(new ParamRef("x"), new Default(triple))), "NCP0043", "a store into a parameter passed in place where in memory");
Rejects(Reading(new Assign(new FieldRef(new ParamRef("x"), "Triple", "a"), new Const(1, HType.I32))), "NCP0043", "a store into its field");
Rejects(Reading(new ExprStmt(new Call("ByRef", [new ParamRef("x")]))), "NCP0043", "it passed to a parameter by reference");
Rejects(Reading(new BindRef("rl", new ParamRef("x"))), "NCP0043", "a writable reference bound to it");
Rejects(InPlaceIn("ReadInt", f => f with { Body = Block.Of(new ExprStmt(new Atomic(AtomicOp.Write, new ParamRef("n"), new Const(1, HType.I32), null)), zero) }), "NCP0043",
    "an atomic write of it");
Rejects(ReadingText(new Assign(new LocalRef("q"), new UniqueString(new ParamRef("s"), null))), "NCP0043", "a string passed in place where in memory made its own");
Rejects(ReadingText(new ExprStmt(new ResizeArray(new ParamRef("a"), new Const(2, HType.I32)))), "NCP0043", "an array passed in place where in memory resized");
Rejects(inPlace with { Functions = inPlace.Functions.Add(new Function("Back", FunctionKind.Static, null, [InPlaceOf("x", triple)], triple, [],
    Block.Of(new Return(new ParamRef("x")))) { ReturnsByRef = true }) }, "NCP0043", "a reference to it returned");
Rejects(InPlaceIn("ReadTriple", f => f with { Locals = [.. f.Locals, new Local("d", new DelegateType([triple], HType.I32) { ByRef = [true] })],
    Body = Block.Of(new ExprStmt(new Invoke(new LocalRef("d"), [new ParamRef("x")])), zero) }), "NCP0043", "it passed by reference to a delegate");
Module InPlaceMain(Expr made, HType type) => InPlaceIn("Main", f => f with { Locals = [.. f.Locals, new Local("m", type)], Body = Block.Of(new Assign(new LocalRef("m"), made), zero) });
// A delegate of a function of one is taken where a delegate type's parameter meets it as the rule passes it (below); not where the rule passes
// it in place (a Triple of 12 bytes) and the delegate type by value.
Rejects(InPlaceMain(new MakeDelegate("ReadTriple", null, new DelegateType([triple], HType.I32)), new DelegateType([triple], HType.I32)), "NCP0043",
    "a delegate of a function of one that the rule passes in place, of a delegate type that passes it by value");
Rejects(InPlaceMain(new FunctionAddress("ReadInt"), voidPointer), "NCP0043", "the address of a function of one");
// Its code (FunctionCode) taken, a closed function's that takes a target first (ATLAS DevTools' decision (a) of 2026-11-29; TO-DO-PAS "Native
// Pascal: A Template Method's Code, a Pointer Cast to a Generic Procedural Type and a TMethod's Method Pointer in Templates"): the pass resolves
// its parameter by the rule that resolves a delegate type's, the code's pairing with a delegate type the program's own, as for any DelegateOf.
var closedCoding = InPlaceMain(new FunctionCode("ReadTargeted"), voidPointer);
closedCoding = closedCoding with
{
    Capabilities = closedCoding.Capabilities.Add(Capabilities.DelegateParts),
    Functions = closedCoding.Functions.Add(Reader("ReadTargeted", [new Parameter("target", voidPointer), InPlaceOf("x", triple)], zero)),
};
Check(Verifier.Verify(closedCoding).IsEmpty, "the code of a function of one: " + string.Join("; ", Verifier.Verify(closedCoding)));
Rejects(inPlace with { Functions = inPlace.Functions.Add(new Function("Imported", FunctionKind.Static, null, [InPlaceOf("n", HType.I32)], HType.I32, [], Block.Of())
    { ImportLibrary = "kernel32", ImportName = "GetTickCount" }) }, "NCP0043", "an import of one");
Rejects(inPlace with { Exports = [new Export("ReadInt", "ReadInt", 0)], EntryPoint = null }, "NCP0043", "an export of one");
var takeBase = new Function("Base.Take", FunctionKind.Virtual, "Base", [new Parameter("this", new ClassType("Base")), new Parameter("n", HType.I32)], HType.I32, [], Block.Of(zero));
var takeDerived = new Function("Derived.Take", FunctionKind.Virtual, "Derived", [new Parameter("this", new ClassType("Derived")), InPlaceOf("n", HType.I32)], HType.I32, [], Block.Of(zero))
    { Overrides = "Base.Take" };
Module Overriding(Function over, Function overridden) => inPlace with
{
    Classes = [.. inPlace.Classes, new ClassDef("Base", null, [], []), new ClassDef("Derived", "Base", [], [])],
    Functions = [.. inPlace.Functions, overridden, over],
};
Check(Verifier.Verify(Overriding(takeDerived, takeBase with { Parameters = [takeBase.Parameters[0], InPlaceOf("n", HType.I32)] })).IsEmpty,
    "an override of a function of one passed in place where in memory, passed so too");
Rejects(Overriding(takeDerived, takeBase), "NCP0015", "an override passing in place where in memory what it overrides passes by value");
// A template's: an Assign hook's source, read; a hook's place, written. A receiver of a call constrained to a class, a reference; not one
// constrained otherwise, which a struct's implementation takes by reference.
var inPlaceNeutral = neutral with { Capabilities = neutral.Capabilities.Add(Capabilities.InPlaceParameters), Functions = [.. neutral.Functions.Select(f => f.Name == "Use" ? f with { Parameters = [InPlaceOf("v", tT)] } : f)] };
Check(Verifier.Verify(inPlaceNeutral).IsEmpty, "a template's parameter of T passed in place where in memory, an Assign hook's source: " + string.Join("; ", Verifier.Verify(inPlaceNeutral)));
Rejects(inPlaceNeutral with { Functions = [.. inPlaceNeutral.Functions.Select(f => f.Name == "Use" ? f with { Body = Block.Of(Hooks(ValueHookKind.Initialize, new ParamRef("v")), zero) } : f)] },
    "NCP0043", "a value hook's place passed in place where in memory");
var constrainedInPlace = constrainedCall with { Parameters = [InPlaceOf("c", tC)] };
Module ConstrainedIn(Function f) => Templates(genericMain, genericLocals, f) with { Capabilities = valid.Capabilities.Union([Capabilities.GenericTemplates, Capabilities.InPlaceParameters]), RootClass = "Counter" };
Check(Verifier.Verify(ConstrainedIn(constrainedInPlace)).IsEmpty, "a receiver passed in place where in memory of a call constrained to a class: "
    + string.Join("; ", Verifier.Verify(ConstrainedIn(constrainedInPlace))));
Rejects(ConstrainedIn(constrainedInPlace with { TypeParameters = [new TypeParameterDef("C")] }), "NCP0043", "a receiver passed in place where in memory of a call not constrained to a class");
var inPlaceListing = HnirText.Write(inPlace);
Check(inPlaceListing.Contains("func static ReadTriple(in-place-where-in-memory x: Triple): i32", StringComparison.Ordinal) && !plainListing.Contains("in-place", StringComparison.Ordinal),
    "the listing writes a parameter passed in place where in memory, and a module without one none:\n" + inPlaceListing);
var inPlaceBack = HnirBinary.ReadModule(HnirBinary.Write(inPlace));
Check(Same(inPlaceBack, inPlace) && HnirText.Write(inPlaceBack) == inPlaceListing && inPlaceBack.Functions.Single(f => f.Name == "ReadTriple").Parameters[0].InPlaceWhereInMemory,
    "the bytes keep a parameter passed in place where in memory, at format " + HnirBinary.FormatVersion);

// A delegate type's parameter passed in place where in memory (DelegateType.InPlaceWhereInMemory; the generics draft's section 12.10, item 10;
// TO-DO-PAS "Platform: A Delegate Type's const Parameter Passed in Place Where in Memory"): part of the type, written, kept by a substitution, listed
// and kept by the bytes. Accepted: a function of one made a delegate of a delegate type of one, static, a closure, virtual and an interface's method;
// a side without it where the rule passes the other as it is passed, by value and by reference, at a type with no type parameter, in MakeDelegate
// and in a Convert; an Invoke's argument for one a place, a constant and one passed on; a delegate's code of one at a closed type, and of one at a
// type parameter, and a delegate made of code of one at a type parameter; a template's routine of one made a delegate in the template and at its
// instance. NCP0043: one by reference too, a flag array not one for each parameter, one in a module without the capability (as after the pass), a
// side without it at a type parameter or where the rule passes the other otherwise, in MakeDelegate and in a Convert, a delegate of native code of
// one, and a delegate's target taken by one.
DelegateType InPlaceDelegate(HType parameter, HType result) => new([parameter], result) { InPlaceWhereInMemory = [true] };
var flaggedTriple = InPlaceDelegate(triple, HType.I32);
var flaggedInt = InPlaceDelegate(HType.I32, HType.I32);
var plainInt = new DelegateType([HType.I32], HType.I32);
var byValueTriple = new DelegateType([triple], HType.I32);
var refTriple = byValueTriple with { ByRef = [true] };
var refInt = plainInt with { ByRef = [true] };
Check(flaggedInt != plainInt && flaggedInt == InPlaceDelegate(HType.I32, HType.I32) && flaggedInt.GetHashCode() == plainInt.GetHashCode() && flaggedTriple != refTriple
    && flaggedInt.ToString() == "delegate(in-place-where-in-memory i32) -> i32"
    && Generic.Substitute(InPlaceDelegate(tT, HType.I32), new Dictionary<string, HType> { ["T"] = HType.I32 }) == flaggedInt,
    "a delegate type's parameter passed in place where in memory is part of its type, written, and kept by a substitution");
var taker = new ClassType("Taker");
var iTake = new InterfaceType("ITake");
var takeSlot = new Function("Taker.Take", FunctionKind.Virtual, "Taker", [new Parameter("this", taker), InPlaceOf("x", triple)], HType.I32, [], Block.Of(zero));
var iTakeSlot = new Function("ITake.Take", FunctionKind.Virtual, "ITake", [new Parameter("this", iTake), InPlaceOf("x", triple)], HType.I32, [], Block.Of()) { IsAbstract = true };
var closure = Reader("Closure", [new Parameter("frame", counterType), InPlaceOf("x", triple)], zero);
var plainRead = new Function("PlainRead", FunctionKind.Static, null, [new Parameter("n", HType.I32)], HType.I32, [], Block.Of(new Return(new ParamRef("n"))));
var passOn = Reader("PassOn", [InPlaceOf("x", triple), new Parameter("d", flaggedTriple)], new Return(new Invoke(new ParamRef("d"), [new ParamRef("x")])));
ImmutableArray<Local> delegatingLocals = [new Local("t", triple), new Local("k", taker), new Local("i", iTake), new Local("c", counterType), new Local("d", flaggedTriple),
    new Local("e", flaggedInt), new Local("f", plainInt), new Local("r", refTriple), new Local("ri", refInt), new Local("g", new DelegateType([], HType.I32)), new Local("q", voidPointer)];
Function DelegatingMain(params Stmt[] body) => new("Main", FunctionKind.Static, null, [], HType.I32, delegatingLocals, Block.Of([.. body, zero]));
var delegating = inPlace with
{
    Capabilities = inPlace.Capabilities.Union([Capabilities.DelegateParts]),
    Classes = [.. inPlace.Classes, new ClassDef("Taker", null, [], [])],
    Interfaces = [new InterfaceDef("ITake", ["ITake.Take"])],
    Functions = [.. inPlace.Functions.Where(f => f.Name != "Main"), takeSlot, iTakeSlot, closure, plainRead, passOn, DelegatingMain(
        new Assign(new LocalRef("d"), new MakeDelegate("ReadTriple", null, flaggedTriple)),
        new Assign(new LocalRef("d"), new MakeDelegate("Closure", new LocalRef("c"), flaggedTriple)),
        new Assign(new LocalRef("d"), new MakeDelegate("Taker.Take", new LocalRef("k"), flaggedTriple)),
        new Assign(new LocalRef("d"), new MakeDelegate("ITake.Take", new LocalRef("i"), flaggedTriple)),
        // Without the flag on one side: a Triple (12 bytes) by reference, an i32 by value, as the rule passes them.
        new Assign(new LocalRef("d"), new MakeDelegate("ByRef", null, flaggedTriple)),
        new Assign(new LocalRef("e"), new MakeDelegate("PlainRead", null, flaggedInt)),
        new Assign(new LocalRef("f"), new MakeDelegate("ReadInt", null, plainInt)),
        new Assign(new LocalRef("r"), new MakeDelegate("ReadTriple", null, refTriple)),
        new Assign(new LocalRef("d"), new HConvert(new LocalRef("r"), flaggedTriple)),
        new ExprStmt(new Invoke(new LocalRef("d"), [new LocalRef("t")])),
        new ExprStmt(new Invoke(new LocalRef("d"), [new Default(triple)])),
        new ExprStmt(new Invoke(new LocalRef("e"), [new Const(3, HType.I32)])),
        new ExprStmt(new Call("PassOn", [new LocalRef("t"), new LocalRef("d")])),
        new Assign(new LocalRef("q"), new DelegateCode(new LocalRef("d"))))],
};
Check(Verifier.Verify(delegating).IsEmpty, "delegate types' parameters passed in place where in memory, met by functions' passed so and by sides without it where the rule agrees, "
    + "invoked: " + string.Join("; ", Verifier.Verify(delegating)));
Module DelegatingWith(params Stmt[] body) => delegating with { Functions = [.. delegating.Functions.Select(f => f.Name == "Main" ? DelegatingMain(body) : f)] };
Module DelegatingLocal(HType type) => delegating with { Functions = [.. delegating.Functions.Select(f => f.Name == "Main" ? f with { Locals = [.. f.Locals, new Local("odd", type)] } : f)] };
Rejects(DelegatingLocal(byValueTriple with { ByRef = [true], InPlaceWhereInMemory = [true] }), "NCP0043", "a delegate type's parameter passed in place where in memory and by reference");
Rejects(DelegatingLocal(new DelegateType([HType.I32, HType.I32], HType.I32) { InPlaceWhereInMemory = [true] }), "NCP0043", "a delegate type's flags not one for each parameter");
Rejects(valid with { Capabilities = valid.Capabilities.Add(Capabilities.Delegates), Functions = [.. valid.Functions.Select(f => f.Name == "Main" ? f with { Locals = [.. f.Locals, new Local("e", flaggedInt)] } : f)] },
    "NCP0043", "a delegate type's parameter passed in place where in memory in a module without the capability, as one left after the pass");
Rejects(DelegatingWith(new Assign(new LocalRef("d"), new MakeDelegate("ByValue", null, flaggedTriple))), "NCP0043",
    "a function's parameter by value of a Triple, which the rule passes in place, for a delegate type's passed in place where in memory");
Rejects(DelegatingWith(new Assign(new LocalRef("ri"), new MakeDelegate("ReadInt", null, refInt))), "NCP0043",
    "a function's parameter of an i32 passed in place where in memory, which the rule passes by value, for a delegate type's by reference");
Rejects(DelegatingWith(new Assign(new LocalRef("d"), new HConvert(new MakeDelegate("ByValue", null, byValueTriple), flaggedTriple))), "NCP0043",
    "a delegate type's parameter by value of a Triple converted to one passed in place where in memory, which the rule passes in place");
Rejects(DelegatingWith(new Assign(new LocalRef("e"), new HConvert(new LocalRef("q"), flaggedInt))), "NCP0043", "a delegate of native code of a delegate type of one");
Rejects(DelegatingWith(new Assign(new LocalRef("g"), new MakeDelegate("ReadTriple", new LocalRef("t"), new DelegateType([], HType.I32)))), "NCP0043",
    "a delegate's target taken by a parameter passed in place where in memory");
// A struct with value hooks (ATLAS DevTools' decision of 2026-11-29; the generics draft's section 12.10, item 9; TO-DO-PAS "Native Pascal: A Small
// or Empty Custom Managed Record Through a Generic Procedural Type or a Template, as dcc64"): the rule passes it in place at every size but 0 and by
// value at 0, a struct holding one as it is, so that a function's parameter of one passed in place where in memory meets a delegate type's by
// reference at 4 bytes (Hooked, a finalizer) and at a holder of 4 bytes naming no hook (HookedHolder), and by value at no bytes (Hollow, a
// finalizer), and a delegate type by reference at Hooked converts to one passed in place where in memory: accepted. The other way round, each
// refused (NCP0043).
var hooked = new StructType("Hooked");
var hookedHolder = new StructType("HookedHolder");
var hollow = new StructType("Hollow");
Function HookEnd(string name, StructType type) => new(name, FunctionKind.Static, null, [new Parameter("p", type) { ByRef = true }], HType.Void, [], Block.Of(new Return(null)));
Function HookedReader(string name, HType type) => new(name, FunctionKind.Static, null, [InPlaceOf("x", type)], HType.I32, [], Block.Of(zero));
DelegateType ByRefOf(HType type) => new([type], HType.I32) { ByRef = [true] };
DelegateType ByValueOf(HType type) => new([type], HType.I32);
Function HookedMain(params Stmt[] body) => new("Main", FunctionKind.Static, null, [], HType.I32,
    [new Local("rh", ByRefOf(hooked)), new Local("rk", ByRefOf(hookedHolder)), new Local("vo", ByValueOf(hollow)), new Local("fh", InPlaceDelegate(hooked, HType.I32)),
        new Local("vh", ByValueOf(hooked)), new Local("ro", ByRefOf(hollow))], Block.Of([.. body, zero]));
var hookedDelegating = inPlace with
{
    Capabilities = inPlace.Capabilities.Union([Capabilities.StructFinalizers]),
    Structs = [.. inPlace.Structs, new StructDef("Hooked", [new Field("n", HType.I32)]) { Finalizer = "EndHooked" },
        new StructDef("HookedHolder", [new Field("h", hooked)]), new StructDef("Hollow", []) { Finalizer = "EndHollow" }],
    Functions = [.. inPlace.Functions.Where(f => f.Name != "Main"), HookEnd("EndHooked", hooked), HookEnd("EndHollow", hollow),
        HookedReader("ReadHooked", hooked), HookedReader("ReadHolder", hookedHolder), HookedReader("ReadHollow", hollow), HookedMain(
            new Assign(new LocalRef("rh"), new MakeDelegate("ReadHooked", null, ByRefOf(hooked))),
            new Assign(new LocalRef("rk"), new MakeDelegate("ReadHolder", null, ByRefOf(hookedHolder))),
            new Assign(new LocalRef("vo"), new MakeDelegate("ReadHollow", null, ByValueOf(hollow))),
            new Assign(new LocalRef("fh"), new HConvert(new LocalRef("rh"), InPlaceDelegate(hooked, HType.I32))))],
};
Check(Verifier.Verify(hookedDelegating).IsEmpty, "structs with value hooks passed in place where in memory meeting delegate types by reference at 4 bytes and at a holder,"
    + " by value at no bytes: " + string.Join("; ", Verifier.Verify(hookedDelegating)));
Module HookedWith(params Stmt[] body) => hookedDelegating with { Functions = [.. hookedDelegating.Functions.Select(f => f.Name == "Main" ? HookedMain(body) : f)] };
Rejects(HookedWith(new Assign(new LocalRef("vh"), new MakeDelegate("ReadHooked", null, ByValueOf(hooked)))), "NCP0043",
    "a function's parameter passed in place where in memory of a struct with value hooks of 4 bytes, which the rule passes in place, for a delegate type's by value");
Rejects(HookedWith(new Assign(new LocalRef("ro"), new MakeDelegate("ReadHollow", null, ByRefOf(hollow)))), "NCP0043",
    "a function's parameter passed in place where in memory of a struct with value hooks of no bytes, which the rule passes by value, for a delegate type's by reference");
Rejects(HookedWith(new Assign(new LocalRef("fh"), new HConvert(new LocalRef("vh"), InPlaceDelegate(hooked, HType.I32)))), "NCP0043",
    "a delegate type by value of a struct with value hooks of 4 bytes converted to one passed in place where in memory");
var delegatingListing = HnirText.Write(delegating);
Check(delegatingListing.Contains("d: delegate(in-place-where-in-memory Triple) -> i32", StringComparison.Ordinal) && !plainListing.Contains("in-place", StringComparison.Ordinal),
    "the listing writes a delegate type's parameter passed in place where in memory:\n" + delegatingListing);
var delegatingBack = HnirBinary.ReadModule(HnirBinary.Write(delegating));
Check(Same(delegatingBack, delegating) && HnirText.Write(delegatingBack) == delegatingListing
    && delegatingBack.Functions.Single(f => f.Name == "PassOn").Parameters[1].Type is DelegateType { InPlaceWhereInMemory: [true] },
    "the bytes keep a delegate type's parameter passed in place where in memory, at format " + HnirBinary.FormatVersion);
// In a template: its routine of one made a delegate of its delegate type of one, invoked, and at its instance in closed code.
var flaggedT = InPlaceDelegate(tT, HType.I32);
var look = Over("Look<T>(T)", HType.I32, new Return(new Const(0, HType.I32)), new TypeParameterDef("T"), InPlaceOf("x", tT));
var pickT = Over("Pick<T>(T, F)", HType.I32, new Return(new Binary(BinaryOp.Add, new Invoke(new ParamRef("cmp"), [new ParamRef("a")]),
    new Invoke(new MakeDelegate("Look<T>(T)", null, flaggedT) { TypeArguments = [tT] }, [new ParamRef("a")]))),
    new TypeParameterDef("T"), InPlaceOf("a", tT), new Parameter("cmp", flaggedT));
var pickMain = Block.Of(new Return(new Call("Pick<T>(T, F)", [new Const(3, HType.I32), new MakeDelegate("Look<T>(T)", null, flaggedInt) { TypeArguments = [HType.I32] }])
    { TypeArguments = [HType.I32] }));
Module Picking(params Function[] more) => Templates(pickMain, genericLocals, [look, pickT, .. more]) with
    { Capabilities = valid.Capabilities.Union([Capabilities.GenericTemplates, Capabilities.InPlaceParameters, Capabilities.Delegates, Capabilities.DelegateParts]) };
Check(Verifier.Verify(Picking()).IsEmpty, "a template's routine of a parameter passed in place where in memory made a delegate of its delegate type of one, in the template and at "
    + "its instance: " + string.Join("; ", Verifier.Verify(Picking())));
Function OfT(string name, ImmutableArray<Parameter> parameters, HType result, params Stmt[] body) =>
    new(name, FunctionKind.Static, null, parameters, result, [new Local("h", flaggedT)], Block.Of(body)) { TypeParameters = [new TypeParameterDef("T")] };
Rejects(Picking(OfT("Plain<T>(T)", [new Parameter("y", tT)], HType.I32,
    new Return(new Invoke(new MakeDelegate("Look<T>(T)", null, new DelegateType([tT], HType.I32)) { TypeArguments = [tT] }, [new ParamRef("y")])))), "NCP0043",
    "a template's function's parameter of T passed in place where in memory for a delegate type's without it, whose passing only each instance knows");
Rejects(Picking(OfT("Flag<T>()", [], HType.I32, new ExprStmt(new MakeDelegate("Id<U>(U)", null, InPlaceDelegate(tT, tT)) { TypeArguments = [tT] }), zero)), "NCP0043",
    "a template's function's parameter of T without it for a delegate type's passed in place where in memory");
Rejects(Picking(OfT("Conv<T>(G)", [new Parameter("g", new DelegateType([tT], HType.I32))], HType.I32, new Assign(new LocalRef("h"), new HConvert(new ParamRef("g"), flaggedT)), zero)),
    "NCP0043", "a template's delegate type without it converted to one passed in place where in memory of T");
// A delegate's code and a delegate made of code of one of T (TO-DO "Generics: A Delegate's Code in a Template Whose In-Place Parameter Is of a
// Type Parameter"): taken in the template, as the pass closes the type and resolves the flag by the rule, as at a closed type.
var codingT = Picking(OfT("Code<T>(G)", [new Parameter("g", flaggedT)], voidPointer, new Return(new DelegateCode(new ParamRef("g")))),
    OfT("Of<T>(P)", [new Parameter("p", voidPointer)], HType.I32, new Assign(new LocalRef("h"), new DelegateOf(new ParamRef("p"), new ParamRef("p"), flaggedT)), zero));
Check(Verifier.Verify(codingT).IsEmpty, "a delegate's code and a delegate made of code of a delegate type of one of T, in a template: " + string.Join("; ", Verifier.Verify(codingT)));
// A function's code of one of T (ATLAS DevTools' decision (a) of 2026-11-29; TO-DO-PAS "Native Pascal: A Template Method's Code, a Pointer Cast to
// a Generic Procedural Type and a TMethod's Method Pointer in Templates"): taken open, in a template with its own T, and at its instance in closed
// code, made a delegate of a delegate type of one by DelegateOf; the pass resolves the function's parameter by the rule that resolves the delegate
// type's. NCP0006's check of what a delegate calls stays: a static function without a target first.
var targetedT = Over("Targeted<T>(P, T)", HType.I32, zero, new TypeParameterDef("T"), new Parameter("target", voidPointer), InPlaceOf("x", tT));
var functionCodedT = Picking(targetedT,
    OfT("Coded<T>(T)", [InPlaceOf("a", tT)], HType.I32,
        new Assign(new LocalRef("h"), new DelegateOf(new FunctionCode("Targeted<T>(P, T)") { TypeArguments = [tT] }, new Default(voidPointer), flaggedT)),
        new Return(new Invoke(new LocalRef("h"), [new ParamRef("a")]))),
    new Function("CodedInt()", FunctionKind.Static, null, [], voidPointer, [],
        Block.Of(new Return(new FunctionCode("Targeted<T>(P, T)") { TypeArguments = [HType.I32] }))));
Check(Verifier.Verify(functionCodedT).IsEmpty, "a function's code of one of T, in a template and at its instance: " + string.Join("; ", Verifier.Verify(functionCodedT)));
Rejects(Picking(Over("RefFirst<T>(R, T)", HType.I32, zero, new TypeParameterDef("T"), new Parameter("r", voidPointer) { ByRef = true }, InPlaceOf("x", tT)),
    new Function("CodeOfRefFirst()", FunctionKind.Static, null, [], voidPointer, [],
        Block.Of(new Return(new FunctionCode("RefFirst<T>(R, T)") { TypeArguments = [HType.I32] })))), "NCP0006",
    "the code of a static function of one whose first parameter, by reference, takes no target");
var pickingBack = HnirBinary.ReadModule(HnirBinary.Write(Picking()));
Check(Same(pickingBack, Picking()) && HnirText.Write(pickingBack) == HnirText.Write(Picking())
    && HnirText.Write(Picking()).Contains("cmp: delegate(in-place-where-in-memory T) -> i32", StringComparison.Ordinal),
    "a template's delegate type of one listed and kept by the bytes");

// Take, a move out of a place (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"): of any place an
// assignment may write (a local, a parameter by value and by reference, a class's field, a struct's field in a place, a global, an element, a
// pointer's target), of its type, and in a template of a type parameter: accepted. NCP0006 for a value that is not a place, and for its value
// given where another type is expected; NCP0043 for a parameter passed in place where in memory; NCP0020 in a module whose lifetimes are explicit,
// as the lifetime lowering's result is. Listed `take place`, and kept by the bytes.
var takeArray = new ArrayType(HType.String);
var takeTaker = new Function("Taker", FunctionKind.Static, null, [new Parameter("s", HType.String), new Parameter("r", HType.String) { ByRef = true }], HType.String,
    [new Local("text", HType.String), new Local("t", triple), new Local("a", takeArray), new Local("p", new PointerType(HType.I32)), new Local("k", counterType),
        new Local("n", HType.I32)],
    Block.Of(
        new Assign(new LocalRef("text"), new Take(new ParamRef("s"))),
        new Assign(new LocalRef("text"), new Take(new ParamRef("r"))),
        new Assign(new LocalRef("n"), new Take(new FieldRef(new LocalRef("k"), "Counter", "count"))),
        new Assign(new LocalRef("n"), new Take(new FieldRef(new LocalRef("t"), "Triple", "a"))),
        new Assign(new LocalRef("n"), new Take(new GlobalRef("taken"))),
        new Assign(new LocalRef("text"), new Take(new ArrayElement(new LocalRef("a"), new Const(0, HType.I32)))),
        new Assign(new LocalRef("n"), new Take(new Deref(new LocalRef("p")))),
        new Assign(new LocalRef("t"), new Take(new LocalRef("t"))),
        new Return(new Take(new LocalRef("text")))));
var takeOfT = new Function("TakeOf<T>(T)", FunctionKind.Static, null, [new Parameter("v", tT)], tT, [new Local("x", tT)],
    Block.Of(new Assign(new LocalRef("x"), new ParamRef("v")), new Return(new Take(new LocalRef("x"))))) { TypeParameters = [new TypeParameterDef("T")] };
var taking = valid with
{
    Capabilities = valid.Capabilities.Union([Capabilities.Strings, Capabilities.Arrays, Capabilities.GenericTemplates]),
    Structs = [new StructDef("Triple", [new Field("a", HType.I32), new Field("b", HType.I32), new Field("c", HType.I32)])],
    Globals = [new Global("taken", HType.I32)],
    Functions = [.. valid.Functions.Where(f => f.Name != "Main"), takeTaker, takeOfT,
        new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("c", counterType), new Local("s", HType.String)], Block.Of(
            new Assign(new LocalRef("s"), new Call("Taker", [new Const("abc", HType.String), new LocalRef("s")])),
            new Return(new Call("TakeOf<T>(T)", [new Const(7, HType.I32)]) { TypeArguments = [HType.I32] })))],
};
Check(Verifier.Verify(taking).IsEmpty, "takes of a local, parameters by value and by reference, a class's field, a struct's field in a place, a global, an element, a "
    + "pointer's target and a template's T verify: " + string.Join("; ", Verifier.Verify(taking)));
Module Taking(params Stmt[] body) => taking with { Functions = [.. taking.Functions.Select(f => f.Name == "Taker" ? f with { Body = Block.Of([.. body, new Return(new Const("", HType.String))]) } : f)] };
Rejects(Taking(new Assign(new LocalRef("text"), new Take(new Const("abc", HType.String)))), "NCP0006", "a take of a constant");
Rejects(Taking(new Assign(new LocalRef("text"), new Take(new Call("Taker", [new LocalRef("text"), new LocalRef("text")])))), "NCP0006", "a take of a call's result");
Rejects(Taking(new Assign(new LocalRef("n"), new Take(new LocalRef("text")))), "NCP0006", "a take of a string given to an int");
Rejects(ReadingText(new ExprStmt(new Take(new ParamRef("s")))), "NCP0043", "a take of a string passed in place where in memory");
Rejects(Reading(new ExprStmt(new Take(new FieldRef(new ParamRef("x"), "Triple", "a")))), "NCP0043", "a take of a field of a parameter passed in place where in memory");
Rejects(taking with { LifetimesExplicit = true }, "NCP0020", "a take in a module whose lifetimes are explicit, as after the lifetime lowering");
var takingListing = HnirText.Write(taking);
Check(takingListing.Contains("text = take s\n", StringComparison.Ordinal) && takingListing.Contains("n = take k.Counter::count", StringComparison.Ordinal)
    && takingListing.Contains("text = take a[0]", StringComparison.Ordinal) && takingListing.Contains("n = take *p", StringComparison.Ordinal)
    && takingListing.Contains("return take x", StringComparison.Ordinal) && !plainListing.Contains("take ", StringComparison.Ordinal),
    "the listing writes take place:\n" + takingListing);
var takingBack = HnirBinary.ReadModule(HnirBinary.Write(taking));
Check(Same(takingBack, taking) && HnirText.Write(takingBack) == takingListing, "the bytes keep a take, at format " + HnirBinary.FormatVersion);

// Results with value hooks given by the caller (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9; TO-DO "Platform: Results
// With Value Hooks Given by the Caller (HNIR Format 37, Object ABI 9)"). The rule (section 9.1): a result of a struct with value hooks, or of
// a struct that holds one directly, through a fixed buffer or a distinct type, is given; a reference to one, a struct that holds one only
// through a pointer, and a plain struct are not.
var heldType = new StructType("Held");
var heldDef = new StructDef("Held", [new Field("n", HType.I32)]) { ValueInitializer = "Held.Init", Finalizer = "Held.Done" };
Function HeldHook(string name) => new(name, FunctionKind.Static, null, [new Parameter("p", heldType) { ByRef = true }], HType.Void, [], Block.Of());
var heldRule = new GivenResults([heldDef, new StructDef("Outer", [new Field("h", heldType)]), new StructDef("Buffered", [new Field("b", new FixedBufferType(heldType, 2))]),
    new StructDef("Pointing", [new Field("p", new PointerType(heldType))]), new StructDef("Plain", [new Field("n", HType.I32)]),
    new StructDef("Box<T>", [new Field("v", tT)]) { TypeParameters = [new TypeParameterDef("T")] }]);
Check(heldRule.IsGiven(heldType) && heldRule.IsGiven(new StructType("Outer")) && heldRule.IsGiven(new StructType("Buffered"))
    && heldRule.IsGiven(new DistinctType("Unit.THeld", heldType)) && heldRule.IsGiven(new StructType("Box<T>") { TypeArguments = [heldType] })
    && !heldRule.IsGiven(new StructType("Box<T>") { TypeArguments = [HType.I32] }) && !heldRule.IsGiven(new StructType("Pointing"))
    && !heldRule.IsGiven(new StructType("Plain")) && !heldRule.IsGiven(HType.I32) && !heldRule.IsGiven(HType.String)
    && !heldRule.IsGiven(new Function("Ref", FunctionKind.Static, null, [], heldType, [], Block.Of()) { ReturnsByRef = true })
    && heldRule.IsGiven(new DelegateType([], heldType)),
    "the rule of given results: a struct with value hooks, one held directly, through a fixed buffer, a distinct type or a type argument; not through a pointer, a plain struct, a reference");
// ResultPlace (section 9.2): before the lowering of given results, in a function whose result is neither void nor a reference, of its result
// type, a return without a value returning its value; a given call bare. Listed result-place, kept by the bytes at format 38.
var makeHeld = new Function("MakeHeld", FunctionKind.Static, null, [new Parameter("n", HType.I32)], heldType, [], Block.Of(
    new Assign(new FieldRef(new ResultPlace(), "Held", "n"), new ParamRef("n")), new Return(null)));
var twiceByPlace = new Function("Twice", FunctionKind.Static, null, [new Parameter("n", HType.I32)], HType.I32, [], Block.Of(
    new Assign(new ResultPlace(), new Binary(BinaryOp.Add, new ParamRef("n"), new ParamRef("n"))), new Return(null)));
var heldRef = new LocalRef("h");
var nRefGiven = new LocalRef("n");
Module Giving(Function twiceFunction, params Stmt[] body) => valid with
{
    Capabilities = valid.Capabilities.Union([Capabilities.StructFinalizers, Capabilities.GenericTypeFacts]),
    Structs = [heldDef],
    Functions = [.. valid.Functions.Where(f => f.Name != "Main"), HeldHook("Held.Init"), HeldHook("Held.Done"), makeHeld, twiceFunction,
        new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("h", heldType), new Local("n", HType.I32)], Block.Of([.. body, new Return(new Const(0, HType.I32))]))],
};
var giving = Giving(twiceByPlace, new Assign(heldRef, new Call("MakeHeld", [new Const(3, HType.I32)])), new Assign(nRefGiven, new Call("Twice", [new Const(2, HType.I32)])));
Check(Verifier.Verify(giving).IsEmpty, "before the lowering of given results, ResultPlace and returns without a value in a given and an int function, and a given call bare, verify: "
    + string.Join("; ", Verifier.Verify(giving)));
Module GivingIn(Function changed) => giving with { Functions = [.. giving.Functions.Select(f => f.Name == changed.Name ? changed : f)] };
Rejects(GivingIn(twiceByPlace with { Return = HType.Void, Body = Block.Of(new Assign(new ResultPlace(), new Const(1, HType.I32)), new Return(null)) }), "NCP0044", "the result's place in a void function");
var byRefPlace = new Function("Twice", FunctionKind.Static, null, [new Parameter("n", HType.I32) { ByRef = true }], HType.I32, [], Block.Of(
    new Assign(new ResultPlace(), new Const(1, HType.I32)), new Return(new ParamRef("n")))) { ReturnsByRef = true };
Rejects(GivingIn(byRefPlace), "NCP0044", "the result's place in a function that returns a reference");
Rejects(GivingIn(byRefPlace with { Body = Block.Of(new Return(null)) }), "NCP0006", "a return without a value from a function that returns a reference");
Rejects(GivingIn(twiceByPlace with { Body = Block.Of(new Assign(new ResultPlace(), new Const(true, HType.Bool)), new Return(null)) }), "NCP0006", "a bool stored at an int's result place");
var givingListing = HnirText.Write(giving);
var givingBack = HnirBinary.ReadModule(HnirBinary.Write(giving));
Check(givingListing.Contains("result-place.Held::n = n\n", StringComparison.Ordinal) && givingListing.Contains("result-place = (n + n)\n", StringComparison.Ordinal)
    && HnirText.Write(givingBack) == givingListing && Same(givingBack, giving), "the listing writes result-place and the bytes keep it:\n" + givingListing);
// GivenCall and ResultsGiven (section 9.3), what only the lowering of given results writes: a statement giving a call its storage, a local
// of its result type or the given result's own place; in a module whose results are given, every call of a given result one, its function's
// returns without a value, ResultPlace only in such a function. Listed given storage <- call and results-given, kept by the bytes.
var twicePlain = twiceByPlace with { Body = Block.Of(new Return(new Binary(BinaryOp.Add, new ParamRef("n"), new ParamRef("n")))) };
var remade = new Function("Remade", FunctionKind.Static, null, [], heldType, [], Block.Of(
    new ExprStmt(new GivenCall(new Call("MakeHeld", [new Const(4, HType.I32)]), new ResultPlace())), new Return(null)));
Module Given(params Stmt[] body) => Giving(twicePlain, body) with { ResultsGiven = true, Functions = [.. Giving(twicePlain, body).Functions, remade] };
var given = Given(new ExprStmt(new GivenCall(new Call("MakeHeld", [new Const(3, HType.I32)]), heldRef)), new Assign(nRefGiven, new Call("Twice", [new Const(2, HType.I32)])));
Check(Verifier.Verify(given).IsEmpty, "after the lowering of given results, given calls into a local and into the result's place verify: " + string.Join("; ", Verifier.Verify(given)));
Rejects(Given(new Assign(heldRef, new Call("MakeHeld", [new Const(3, HType.I32)]))), "NCP0044", "a given result's call without its storage, in a module whose results are given");
Rejects(Given(new ExprStmt(new GivenCall(new Call("MakeHeld", [new Const(3, HType.I32)]), heldRef))) with { ResultsGiven = false }, "NCP0044", "a given call in a module whose results are not given");
Rejects(Given(new Assign(nRefGiven, new Sequence([], new GivenCall(new Call("MakeHeld", [new Const(3, HType.I32)]), heldRef)))), "NCP0044", "a given call used as a value");
Rejects(Given(new ExprStmt(new GivenCall(new Call("Twice", [new Const(2, HType.I32)]), nRefGiven))), "NCP0044", "a given call of a function whose result is not given");
Rejects(Given(new ExprStmt(new GivenCall(new Call("MakeHeld", [new Const(3, HType.I32)]), nRefGiven))), "NCP0044", "a given call whose storage is of another type");
Rejects(Given(new ExprStmt(new GivenCall(new Call("MakeHeld", [new Const(3, HType.I32)]), new Default(heldType)))), "NCP0044", "a given call whose storage is not a local or the result's place");
Rejects(Given() with { Functions = [.. Given().Functions.Select(f => f.Name == "Twice" ? twiceByPlace : f)] }, "NCP0044", "the result's place in a function whose result is not given, in a module whose results are given");
Rejects(Given() with { Functions = [.. Given().Functions.Select(f => f.Name == "Twice" ? twicePlain with { Body = Block.Of(new Return(null)) } : f)] }, "NCP0044",
    "a return without a value from a function whose result is not given, in a module whose results are given");
Rejects(Given() with { Functions = [.. Given().Functions.Select(f => f.Name == "Remade" ? remade with { Locals = [new Local("k", heldType)], Body = Block.Of(new Return(new LocalRef("k"))) } : f)] }, "NCP0044",
    "a return with a value from a function whose result is given, in a module whose results are given");
var givenListing = HnirText.Write(given);
var givenBack = HnirBinary.ReadModule(HnirBinary.Write(given));
Check(givenListing.Contains("[results-given]", StringComparison.Ordinal) && givenListing.Contains("given h <- call MakeHeld(3)\n", StringComparison.Ordinal)
    && givenListing.Contains("given result-place <- call MakeHeld(4)\n", StringComparison.Ordinal) && !givingListing.Contains("results-given", StringComparison.Ordinal)
    && HnirText.Write(givenBack) == givenListing && Same(givenBack, given) && givenBack.ResultsGiven,
    "the listing writes given storage <- call and the module's results-given, and the bytes keep them:\n" + givenListing);
// A fixed-length array (StructDef.FixedArray; section 9.3): its fields its elements, of one type, or a long array's parts, each a fixed array
// of one innermost element type (NCP0044); its result never given its target itself, so a given call of one into the result's place is
// refused, one into a temporary then assigned to the place verifies. Listed fixed-array, kept by the bytes.
var pairType = new StructType("Pair");
var pairDef = new StructDef("Pair", [new Field("e0", heldType), new Field("e1", heldType)]) { FixedArray = true };
var singleDef = new StructDef("Single", [new Field("e0", heldType)]) { FixedArray = true };
var longDef = new StructDef("Long", [new Field("p0", pairType), new Field("p1", new StructType("Single"))]) { FixedArray = true };
var intsDef = new StructDef("Ints", [new Field("e0", HType.I32), new Field("e1", HType.I32)]) { FixedArray = true };
var arrayRule = new GivenResults([heldDef, pairDef]);
Check(arrayRule.IsFixedArray(pairType) && arrayRule.IsFixedArray(new DistinctType("Unit.TPair", pairType)) && arrayRule.IsGiven(pairType)
    && !arrayRule.IsFixedArray(heldType) && !arrayRule.IsFixedArray(HType.I32),
    "the rule's fixed arrays: a struct marked so and a distinct type over one, a struct of value hooks not, an int not");
Module Arrayed(params StructDef[] structs) => giving with { Structs = [heldDef, .. structs] };
var arrayed = Arrayed(pairDef, singleDef, longDef, intsDef);
Check(Verifier.Verify(arrayed).IsEmpty, "fixed arrays of one element type and a long one of parts of one innermost element type verify: " + string.Join("; ", Verifier.Verify(arrayed)));
Rejects(Arrayed(pairDef with { Fields = [] }), "NCP0044", "a fixed array without fields");
Rejects(Arrayed(pairDef with { Fields = [new Field("e0", heldType), new Field("e1", HType.I32)] }), "NCP0044", "a fixed array whose fields are of different types");
Rejects(Arrayed(pairDef, intsDef, longDef with { Fields = [new Field("p0", pairType), new Field("p1", new StructType("Ints"))] }), "NCP0044",
    "a fixed array of parts whose innermost element types differ");
var makePair = new Function("MakePair", FunctionKind.Static, null, [], pairType, [], Block.Of(new Return(null)));
var pairBack = new Function("PairBack", FunctionKind.Static, null, [], pairType, [new Local("t", pairType)], Block.Of(
    new ExprStmt(new GivenCall(new Call("MakePair", []), new LocalRef("t"))), new Assign(new ResultPlace(), new LocalRef("t")), new Return(null)));
Module ArrayGiven(Function back) => Given() with { Structs = [heldDef, pairDef], Functions = [.. Given().Functions, makePair, back] };
Check(Verifier.Verify(ArrayGiven(pairBack)).IsEmpty, "a fixed array's result given a temporary, then assigned to the result's place, verifies: "
    + string.Join("; ", Verifier.Verify(ArrayGiven(pairBack))));
Rejects(ArrayGiven(pairBack with { Locals = [], Body = Block.Of(new ExprStmt(new GivenCall(new Call("MakePair", []), new ResultPlace())), new Return(null)) }), "NCP0044",
    "a given call of a fixed array's result into the result's place");
var arrayedListing = HnirText.Write(arrayed);
var arrayedBack = HnirBinary.ReadModule(HnirBinary.Write(arrayed));
Check(arrayedListing.Contains("struct Pair\n  fixed-array\n", StringComparison.Ordinal) && !givenListing.Contains("fixed-array", StringComparison.Ordinal)
    && HnirText.Write(arrayedBack) == arrayedListing && Same(arrayedBack, arrayed) && arrayedBack.Structs.Single(s => s.Name == "Pair").FixedArray
    && !arrayedBack.Structs.Single(s => s.Name == "Held").FixedArray,
    "the listing writes a fixed array's fixed-array and the bytes keep it:\n" + arrayedListing);
// A parameter by value given to a call as its storage (section 9.3), the function's own copy after the specialization pass: verifies, listed
// given h <- call; one by reference, or passed in place where in memory, is refused (NCP0044).
Function Regiven(Parameter parameter) => new("Regiven", FunctionKind.Static, null, [parameter], HType.I32, [], Block.Of(
    new ExprStmt(new GivenCall(new Call("MakeHeld", [new Const(5, HType.I32)]), new ParamRef("h"))), new Return(new FieldRef(new ParamRef("h"), "Held", "n"))));
Module ParameterGiven(Parameter parameter) => Given() with
{
    Capabilities = Given().Capabilities.Union([Capabilities.InPlaceParameters]),
    Functions = [.. Given().Functions, Regiven(parameter)],
};
var parameterGiven = ParameterGiven(new Parameter("h", heldType));
Check(Verifier.Verify(parameterGiven).IsEmpty && HnirText.Write(parameterGiven).Contains("given h <- call MakeHeld(5)\n", StringComparison.Ordinal),
    "a given call into a parameter by value verifies: " + string.Join("; ", Verifier.Verify(parameterGiven)));
foreach (var (refused, how) in new[] { (new Parameter("h", heldType) { ByRef = true }, "by reference"), (new Parameter("h", heldType) { InPlaceWhereInMemory = true }, "passed in place where in memory") })
{
    var parameterErrors = Verifier.Verify(ParameterGiven(refused));
    Check(parameterErrors.Any(e => e.Code == "NCP0044" && e.Message.Contains("the parameter 'h', is by reference or passed in place where in memory", StringComparison.Ordinal)),
        $"a given call into a parameter {how}: expected NCP0044, got [{string.Join("; ", parameterErrors)}]");
}

// Globals of constant bytes (Global.Data, Global.ReadOnly; Documents/architecture/core-math-library-v1-draft.md, sections 5.2 to 5.4): a
// read-only u16[n] and a struct whose only field is a buffer, read through their addresses and the struct's field, the struct's written
// through a pointer, verify with globals.data; NCP0045 for data on a global of another type or of another length, with an initial value,
// an initializer, a copy per thread or type parameters, a read-only global without data, and each use that may write a read-only global
// or a part of it; NCP0002 for data without the capability. Listed by their count and hash, kept by the bytes, named by their content,
// and pruned where no kept function names them.
static ImmutableArray<byte> DataOf(params byte[] bytes) => [.. bytes];
var dataWords = new StructDef("DataWords", [new Field("items", new FixedBufferType(HType.U32, 2))]);
var dataWordsType = new StructType("DataWords");
var dataTable = new Global("table", new FixedBufferType(HType.U16, 4)) { Data = DataOf(1, 0, 2, 0, 3, 0, 4, 0), ReadOnly = true };
var dataWordsGlobal = new Global("words", dataWordsType) { Data = DataOf(10, 0, 0, 0, 20, 0, 0, 0) };
var dataFrozen = new Global("frozen", dataWordsType) { Data = DataOf(5, 0, 0, 0, 6, 0, 0, 0), ReadOnly = true };
Expr TableElement(string global, int index) => new Deref(new Binary(BinaryOp.Add, new AddressOf(new GlobalRef(global)), new Const(index, HType.I32)));
Expr WordsElement(string global, int index) =>
    new Deref(new Binary(BinaryOp.Add, new AddressOf(new FieldRef(new GlobalRef(global), "DataWords", "items")), new Const(index, HType.I32)));
Module DataModule(ImmutableArray<Global> globals, params Stmt[] body) => valid with
{
    Capabilities = valid.Capabilities.Add(Capabilities.GlobalData),
    Structs = [dataWords],
    Globals = globals,
    Functions = [.. valid.Functions.Where(f => f.Name != "Main"),
        new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("c", counterType), new Local("n", HType.I32), new Local("w", dataWordsType),
            new Local("r", dataWordsType) { ByRef = true }], Block.Of([.. body, new Return(new Const(0, HType.I32))])),
        new Function("Bump", FunctionKind.Static, null, [new Parameter("x", dataWordsType) { ByRef = true }], HType.Void, [], Block.Of())],
};
var dataGlobals = ImmutableArray.Create(dataTable, dataWordsGlobal, dataFrozen);
var dataReads = DataModule(dataGlobals,
    new Assign(new LocalRef("n"), new HConvert(TableElement("table", 3), HType.I32)),
    new Assign(new LocalRef("n"), new HConvert(WordsElement("words", 1), HType.I32)),
    new Assign(new LocalRef("n"), new HConvert(WordsElement("frozen", 0), HType.I32)),
    new Assign(new LocalRef("w"), new GlobalRef("frozen")),
    new Assign(WordsElement("words", 0), new HConvert(TableElement("table", 1), HType.U32)),
    new Assign(new GlobalRef("words"), new GlobalRef("frozen")),
    new Assign(new FieldRef(new GlobalRef("words"), "DataWords", "items"), new FieldRef(new GlobalRef("frozen"), "DataWords", "items")));
Check(Verifier.Verify(dataReads).IsEmpty, "a read-only u16[4] and structs of one buffer, read-only and writable, read and the writable one written, verify: "
    + string.Join("; ", Verifier.Verify(dataReads)));
Module DataWith(Global changed) => DataModule([.. dataGlobals.Select(g => g.Name == changed.Name ? changed : g)]);
Rejects(dataReads with { Capabilities = dataReads.Capabilities.Remove(Capabilities.GlobalData) }, "NCP0002", "data without globals.data");
Rejects(DataModule([new Global("table", HType.I32) { Data = DataOf(1, 0, 0, 0) }]), "NCP0045", "data on a global of an int");
Rejects(DataModule([new Global("table", new PointerType(HType.U16)) { Data = DataOf(1, 0, 0, 0, 0, 0, 0, 0) }]), "NCP0045", "data on a global of a pointer");
Rejects(DataModule([new Global("table", new StructType("Triple")) { Data = DataOf(new byte[12]) }]) with
    { Structs = [dataWords, new StructDef("Triple", [new Field("a", HType.I32), new Field("b", HType.I32), new Field("c", HType.I32)])] }, "NCP0045",
    "data on a global of a struct of three fields");
Rejects(DataWith(dataTable with { Data = DataOf(1, 0, 2, 0, 3, 0) }), "NCP0045", "data of 6 bytes on a u16[4]");
Rejects(DataWith(dataWordsGlobal with { Data = DataOf(new byte[9]) }), "NCP0045", "data of 9 bytes on a struct of a u32[2]");
Rejects(DataWith(dataTable with { Initial = new Const(0, HType.I32) }), "NCP0045", "data and an initial value");
Rejects(DataWith(dataTable with { Initializer = "Counter.Get" }), "NCP0045", "data and an initializer");
Rejects(DataWith(dataTable with { ThreadLocal = true }), "NCP0045", "data and a copy per thread");
Rejects(DataWith(dataTable with { TypeParameters = [new TypeParameterDef("T")] }), "NCP0045", "data and type parameters");
Rejects(DataModule([new Global("table", new FixedBufferType(HType.U16, 4)) { ReadOnly = true }]), "NCP0045", "a read-only global without data");
Rejects(DataModule(dataGlobals, new Assign(new GlobalRef("frozen"), new GlobalRef("words"))), "NCP0045", "an assignment of a read-only global");
Rejects(DataModule(dataGlobals, new Assign(new FieldRef(new GlobalRef("frozen"), "DataWords", "items"), new FieldRef(new GlobalRef("words"), "DataWords", "items"))),
    "NCP0045", "an assignment of a read-only global's field");
Rejects(DataModule(dataGlobals, new ExprStmt(new Call("Bump", [new GlobalRef("frozen")]))), "NCP0045", "a read-only global as a by-reference argument");
Rejects(DataModule(dataGlobals, new BindRef("r", new GlobalRef("frozen"))), "NCP0045", "a reference bound to a read-only global");
Rejects(DataModule(dataGlobals, new Assign(new LocalRef("w"), new Take(new GlobalRef("frozen")))), "NCP0045", "a take of a read-only global");
Rejects(DataModule(dataGlobals, new ExprStmt(new Atomic(AtomicOp.Exchange, new FieldRef(new GlobalRef("frozen"), "DataWords", "items"), new FieldRef(new GlobalRef("words"), "DataWords", "items"), null))),
    "NCP0045", "an atomic exchange of a read-only global's field");
Rejects(DataModule(dataGlobals) is var frozenReturned ? frozenReturned with { Functions = frozenReturned.Functions.Add(
    new Function("Frozen", FunctionKind.Static, null, [], dataWordsType, [], Block.Of(new Return(new GlobalRef("frozen")))) { ReturnsByRef = true }) } : frozenReturned,
    "NCP0045", "a read-only global returned by reference");
var dataListing = HnirText.Write(dataReads);
Check(dataListing.Contains("global table: u16[4] readonly data 8 bytes sha256 " + SourceFiles.Checksum([1, 0, 2, 0, 3, 0, 4, 0]) + "\n", StringComparison.Ordinal)
    && dataListing.Contains("global words: DataWords data 8 bytes sha256 ", StringComparison.Ordinal) && !plainListing.Contains(" data ", StringComparison.Ordinal),
    "the listing writes a global's data by its count and hash, and readonly:\n" + dataListing);
var dataBack = HnirBinary.ReadModule(HnirBinary.Write(dataReads));
Check(Same(dataBack, dataReads) && HnirText.Write(dataBack) == dataListing && dataBack.Globals.Select(g => g.ReadOnly).SequenceEqual([true, false, true])
    && dataBack.Globals.Zip(dataGlobals).All(p => p.First.Data.SequenceEqual(p.Second.Data)),
    "the bytes keep globals' data and read-only flags unchanged, at format " + HnirBinary.FormatVersion);
Check(Global.DataName(HType.U16, DataOf(1, 0, 2, 0)) == Global.DataName(HType.U16, DataOf(1, 0, 2, 0))
    && Global.DataName(HType.U16, DataOf(1, 0, 2, 0)) != Global.DataName(HType.U16, DataOf(1, 0, 2, 1))
    && Global.DataName(HType.U16, DataOf(1, 0, 2, 0)) != Global.DataName(HType.I16, DataOf(1, 0, 2, 0))
    && Global.DataName(HType.U16, DataOf(1, 0)) is { Length: 22 } dataName && dataName.StartsWith(Global.DataPrefix, StringComparison.Ordinal),
    "a data global's name by its content: one for one element type and bytes, another where either differs, $data. and 16 hex digits");
var dataUnnamed = new Global("unnamed", new FixedBufferType(HType.U8, 3)) { Data = DataOf(7, 8, 9), ReadOnly = true };
var dataPruned = Pruning.Prune(DataModule([.. dataGlobals.Take(2), dataUnnamed, new Global("plain", HType.I32)],
    new Assign(new LocalRef("n"), new HConvert(TableElement("table", 0), HType.I32))) with { EntryPoint = "Main" });
Check(dataPruned.Globals.Select(g => g.Name).SequenceEqual(["table", "plain"]),
    "pruning drops the globals of data that no kept function names, and keeps the others: " + string.Join(", ", dataPruned.Globals.Select(g => g.Name)));

// Library pruning (everyEnum: true) keeps uncalled virtual methods and interface implementations of made classes and
// mentioned generic classes so exported tables and symbols never expose FailFast stubs to clients.
var libBoxT = new TypeParameterType("T");
var libBox = new ClassType("Box") { TypeArguments = [libBoxT] };
var libModule = Samples.Counter() with
{
    Capabilities = [Capabilities.Exceptions, Capabilities.OwnershipFree, Capabilities.VirtualDispatch],
    EntryPoint = "Main",
    Interfaces = [new InterfaceDef("IClear", ["IClear.Clear()"])],
    Classes =
    [
        .. Samples.Counter().Classes,
        new ClassDef("Box", null, [new Field("item", libBoxT)], [])
        {
            TypeParameters = [new TypeParameterDef("T")],
            Interfaces = ["IClear"],
            Implementations = [new Implementation("IClear.Clear()", "Box.Clear")],
        },
    ],
    Functions =
    [
        .. Samples.Counter().Functions,
        new Function("IClear.Clear()", FunctionKind.Virtual, "IClear", [new Parameter("this", new InterfaceType("IClear"))], HType.Void, [], Block.Of()) { IsAbstract = true },
        new Function("Box.Clear", FunctionKind.Instance, "Box", [new Parameter("this", libBox)], HType.Void, [], Block.Of()) { TypeParameters = [new TypeParameterDef("T")] },
        new Function("HoldBox", FunctionKind.Static, null, [new Parameter("b", new ClassType("Box") { TypeArguments = [HType.I32] })], HType.Void, [], Block.Of()),
    ],
};
var libAsExe = Pruning.Prune(libModule, ["HoldBox"], everyEnum: false);
var libAsDll = Pruning.Prune(libModule, ["HoldBox"], everyEnum: true);
Check(libAsExe.Functions.Single(f => f.Name == "Counter.Describe").Body.Statements.Any(s => s is FailFast)
    && libAsExe.Functions.Single(f => f.Name == "Box.Clear").Body.Statements.Any(s => s is FailFast)
    && !libAsDll.Functions.Single(f => f.Name == "Counter.Describe").Body.Statements.Any(s => s is FailFast)
    && !libAsDll.Functions.Single(f => f.Name == "Box.Clear").Body.Statements.Any(s => s is FailFast),
    "library pruning keeps uncalled virtuals and interface implementations on made classes and mentioned generic classes");

// The listing, the bytes and pruning of a fault's constructor (the module faulting, above).
var faultListing = HnirText.Write(faulting);
Check(faultListing.Contains("failure NullReference Counter Counter.ctor fault Counter.fault\n", StringComparison.Ordinal)
    && faultListing.Contains("failure AccessViolation Counter Counter.ctor fault Counter.fault\n", StringComparison.Ordinal)
    && !HnirText.Write(failing).Contains(" fault ", StringComparison.Ordinal), "the listing writes a fault's constructor after its failure's class:\n" + faultListing);
var faultBack = HnirBinary.ReadModule(HnirBinary.Write(faulting));
Check(Same(faultBack, faulting) && HnirText.Write(faultBack) == faultListing && faultBack.Failures[Failure.AccessViolation].FaultConstructor == "Counter.fault",
    "the bytes keep AccessViolation and a fault's constructor, at format " + HnirBinary.FormatVersion);
var faultPruned = Pruning.Prune(faulting with { EntryPoint = "Main" });
Check(faultPruned.Functions.Any(f => f.Name == "Counter.fault" && f.Body.Statements.IsEmpty) && faultPruned.Failures[Failure.NullReference].FaultConstructor == "Counter.fault",
    "pruning keeps a fault's constructor with its class: " + string.Join(", ", faultPruned.Functions.Select(f => f.Name)));

// Invariant 11: the HNIR assembly references only .NET.
var references = typeof(Module).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "").ToArray();
Check(references.All(n => n.StartsWith("System", StringComparison.Ordinal) || n == "netstandard" || n == "mscorlib"),
    "NativeCompiler.HNIR references only .NET: " + string.Join(", ", references));

// Function.PreserveNone and Invoke { Direct: true, PreserveNone: true } (format 39): verified, listed, and preserved through HnirBinary.
{
    var sig = new DelegateType([new ClassType("Counter"), HType.I32], HType.I32);
    var tailFn = new Function("TailStep", FunctionKind.Static, null,
        [new Parameter("c", new ClassType("Counter")), new Parameter("n", HType.I32)], HType.I32, [],
        Block.Of(new Return(new Invoke(new HConvert(new FunctionAddress("TailStep"), sig), [new ParamRef("c"), new ParamRef("n")]) { Direct = true, PreserveNone = true })))
    { PreserveNone = true };
    var tailMod = valid with { Capabilities = [.. valid.Capabilities, Capabilities.Delegates], Functions = [.. valid.Functions, tailFn] };
    var tailDiags = Verifier.Verify(tailMod);
    var tailListing = HnirText.Write(tailMod);
    var tailBack = HnirBinary.ReadModule(HnirBinary.Write(tailMod));
    Check(tailDiags.IsEmpty && tailListing.Contains("preserve-none", StringComparison.Ordinal)
        && tailListing.Contains("invoke-direct-pn", StringComparison.Ordinal)
        && HnirText.Write(tailBack) == tailListing && Same(tailBack, tailMod),
        "PreserveNone tail handler and direct preserve-none Invoke verify, list and round-trip through bytes: " + string.Join("; ", tailDiags));
}

// StoreUncounted (Documents/architecture/uncounted-reference-store-v1-draft.md; format 41; capability ownership.uncounted-store):
// stores a value bitwise through a typed pointer T* (T not void) without retaining Value or releasing *Pointer; verified, listed,
// round-tripped through bytes, allowed inside Sequence, pruned properly, and refused without the capability (NCP0002), in a module
// with explicit lifetimes (NCP0020), for a non-pointer or void* target (NCP0006), for an unassignable value (NCP0006), and for a COM
// reference into object* (NCP0032).
{
    Check(Verifier.PlatformCapabilities.Contains(Capabilities.UncountedStore) && Capabilities.UncountedStore == "ownership.uncounted-store",
        "the platform provides ownership.uncounted-store");
    var thingInterface = new InterfaceType("IThing");
    var comInterface = new InterfaceType("IComStore");
    var thingClass = new ClassType("Thing");
    var thingImpl = new ClassDef("Thing", null, [new Field("rc", HType.I32)], ["IThing", "IComStore"])
    {
        Implementations =
        [
            new Implementation("IThing.AddRef", "Thing.AddRef"),
            new Implementation("IThing.Release", "Thing.Release"),
        ],
    };
    var thingCtor = new Function("Thing.ctor", FunctionKind.Constructor, "Thing", [new Parameter("this", thingClass)], HType.Void, [],
        Block.Of(new Assign(new FieldRef(new ParamRef("this"), "Thing", "rc"), new Const(0, HType.I32))));
    var thingAddRef = new Function("Thing.AddRef", FunctionKind.Instance, "Thing", [new Parameter("this", thingClass)], HType.I32, [], Block.Of(new Return(new Const(1, HType.I32))));
    var thingRelease = new Function("Thing.Release", FunctionKind.Instance, "Thing", [new Parameter("this", thingClass)], HType.I32, [], Block.Of(new Return(new Const(0, HType.I32))));
    var iThingAddRef = new Function("IThing.AddRef", FunctionKind.Virtual, "IThing", [new Parameter("this", thingInterface)], HType.I32, [], Block.Of()) { IsAbstract = true };
    var iThingRelease = new Function("IThing.Release", FunctionKind.Virtual, "IThing", [new Parameter("this", thingInterface)], HType.I32, [], Block.Of()) { IsAbstract = true };
    var reachedHelper = new Function("ReachedHelper", FunctionKind.Static, null, [], thingInterface, [],
        Block.Of(new Return(new HConvert(new New("Thing", "Thing.ctor", []), thingInterface))));
    var ptrI = new PointerType(thingInterface);
    var ptrCom = new PointerType(comInterface);
    var ptrStr = new PointerType(HType.String);
    var ptrObj = new PointerType(HType.Object);
    var ptrVoid = new PointerType(HType.Void);

    Module StoreModule(ImmutableHashSet<string> capabilities, bool explicitLifetimes, ImmutableArray<Local> locals, params Stmt[] body) =>
        new Module("StoreUncountedSample", "native-pascal", Verifier.PlatformContract, capabilities,
            Classes: [thingImpl],
            Structs: [],
            Interfaces:
            [
                new InterfaceDef("IThing", ["IThing.AddRef", "IThing.Release"]) { Counted = true, Retain = "IThing.AddRef", Release = "IThing.Release" },
                new InterfaceDef("IComStore", []) { ComId = "6A3F0C2E-1B7D-4E5A-9C3B-2D8E7F1A4B77" },
            ],
            Functions:
            [
                thingCtor, thingAddRef, thingRelease, iThingAddRef, iThingRelease, reachedHelper,
                new Function("Main", FunctionKind.Static, null, [], HType.I32, locals, new Block([.. body, new Return(new Const(0, HType.I32))])),
            ])
        { EntryPoint = "Main", LifetimesExplicit = explicitLifetimes };

    ImmutableHashSet<string> storeCaps = [Capabilities.UncountedStore, Capabilities.Strings, Capabilities.Arrays, Capabilities.ComInterfaces, Capabilities.VirtualDispatch];
    var validStore = StoreModule(storeCaps, false,
        [new Local("pi", ptrI), new Local("pc", ptrCom), new Local("ps", ptrStr), new Local("po", ptrObj), new Local("x", HType.I32)],
        new StoreUncounted(new LocalRef("pi"), new HConvert(new New("Thing", "Thing.ctor", []), thingInterface)),
        new StoreUncounted(new LocalRef("pi"), new New("Thing", "Thing.ctor", [])),
        new StoreUncounted(new LocalRef("pi"), new Const(null, HType.Null)),
        new StoreUncounted(new LocalRef("pc"), new HConvert(new New("Thing", "Thing.ctor", []), comInterface)),
        new StoreUncounted(new LocalRef("ps"), new Const("hi", HType.String)),
        new Assign(new LocalRef("x"), new Sequence([new StoreUncounted(new LocalRef("pi"), new Call("ReachedHelper", []))], new Const(7, HType.I32))));
    var validStoreDiags = Verifier.Verify(validStore);
    var validStoreListing = HnirText.Write(validStore);
    var validStoreBack = HnirBinary.ReadModule(HnirBinary.Write(validStore));
    Check(validStoreDiags.IsEmpty && validStoreListing.Contains("store-uncounted *pi = convert(new Thing Thing.ctor() → IThing)\n", StringComparison.Ordinal)
        && validStoreListing.Contains("sequence { store-uncounted *pi = call ReachedHelper() } => 7", StringComparison.Ordinal)
        && HnirText.Write(validStoreBack) == validStoreListing && Same(validStoreBack, validStore),
        "StoreUncounted verifies (block and sequence, interfaces, COM, strings, null), lists and round-trips through bytes: "
        + string.Join("; ", validStoreDiags));

    var prunedStore = Pruning.Prune(validStore);
    Check(prunedStore.Functions.Any(f => f.Name == "ReachedHelper" && f.Body.Statements.Length > 0)
        && prunedStore.Functions.Any(f => f.Name == "Thing.ctor" && f.Body.Statements.Length > 0),
        "Pruning reaches functions and constructors referenced only inside StoreUncounted");

    // Negative verifier checks: NCP0002, NCP0020, NCP0006 (non-pointer, untyped null, void*, type mismatch), NCP0032 (COM into object*).
    Rejects(validStore with { Capabilities = storeCaps.Remove(Capabilities.UncountedStore) }, "NCP0002",
        "StoreUncounted without declaring ownership.uncounted-store");
    Rejects(StoreModule(storeCaps, true, [new Local("ps", ptrStr)], new StoreUncounted(new LocalRef("ps"), new Const("hi", HType.String))), "NCP0020",
        "StoreUncounted in a module whose lifetimes are explicit");
    Rejects(StoreModule(storeCaps, false, [new Local("x", HType.I32)], new StoreUncounted(new LocalRef("x"), new Const(1, HType.I32))), "NCP0006",
        "StoreUncounted with a non-pointer target");
    Rejects(StoreModule(storeCaps, false, [], new StoreUncounted(new Const(null, HType.Null), new Const(1, HType.I32))), "NCP0006",
        "StoreUncounted with an untyped null pointer target");
    Rejects(StoreModule(storeCaps, false, [new Local("pv", ptrVoid)], new StoreUncounted(new LocalRef("pv"), new Const(1, HType.I32))), "NCP0006",
        "StoreUncounted with a void* target");
    Rejects(StoreModule(storeCaps, false, [new Local("ps", ptrStr)], new StoreUncounted(new LocalRef("ps"), new Const(1, HType.I32))), "NCP0006",
        "StoreUncounted with a value not assignable to the pointer's element type");
    Rejects(StoreModule(storeCaps, false, [new Local("po", ptrObj), new Local("c", comInterface)], new StoreUncounted(new LocalRef("po"), new LocalRef("c"))), "NCP0032",
        "StoreUncounted of a COM reference into object*");
}

// ExceptionModel and ExceptionHooks (format 42, "Across" slice 8): verified, listed, round-tripped through bytes,
// cleared by Pruning, and invalid references refused with NCP0037.
{
    var exCls = new ClassDef("System.Exception", null,
        [new Field("_message", HType.String), new Field("_inner", new ClassType("System.Exception"))], []);
    var subCls = new ClassDef("System.ArgEx", "System.Exception", [], []);
    var toStr = new Function("System.Exception.ToString", FunctionKind.Virtual, "System.Exception",
        [new Parameter("this", new ClassType("System.Exception"))], HType.String, [], Block.Of(new Return(new Const("ex", HType.String))));
    var msgGet = new Function("System.Exception.get_Message", FunctionKind.Virtual, "System.Exception",
        [new Parameter("this", new ClassType("System.Exception"))], HType.String, [], Block.Of(new Return(new Const("m", HType.String))));
    var baseGet = new Function("System.Exception.GetBase", FunctionKind.Virtual, "System.Exception",
        [new Parameter("this", new ClassType("System.Exception"))], new ClassType("System.Exception"), [], Block.Of(new Return(new ParamRef("this"))));
    var stackGet = new Function("System.Exception.get_Stack", FunctionKind.Virtual, "System.Exception",
        [new Parameter("this", new ClassType("System.Exception"))], HType.String, [], Block.Of(new Return(new Const("", HType.String))));
    var hookFn = new Function("Lifetime.Thrown", FunctionKind.Static, null,
        [new Parameter("e", new ClassType("System.Exception")), new Parameter("at", HType.I64)], HType.Void, [], Block.Of(new Return(null)));
    var clearFn = new Function("Lifetime.Clear", FunctionKind.Static, null,
        [new Parameter("e", HType.Object)], HType.Void, [], Block.Of(new Return(null)));
    var em = new ExceptionModel("System.Exception")
    {
        MessageField = "_message",
        MessageGetter = "System.Exception.get_Message",
        InnerField = "_inner",
        ToStringMethod = "System.Exception.ToString",
        GetBaseExceptionMethod = "System.Exception.GetBase",
        StackTraceGetter = "System.Exception.get_Stack",
        SharedClasses = [new SharedExceptionClass("Argument", "System.ArgEx")],
    };
    var eh = new ExceptionHooks { Thrown = "Lifetime.Thrown", ClearRaised = "Lifetime.Clear" };
    var exMod = valid with
    {
        Capabilities = [.. valid.Capabilities, Capabilities.Strings],
        Classes = [.. valid.Classes, exCls, subCls],
        Functions = [.. valid.Functions, toStr, msgGet, baseGet, stackGet, hookFn, clearFn],
        ExceptionModel = em,
        ExceptionHooks = eh,
    };
    var exDiags = Verifier.Verify(exMod);
    var exListing = HnirText.Write(exMod);
    var exBack = HnirBinary.ReadModule(HnirBinary.Write(exMod));
    Check(exDiags.IsEmpty && exListing.Contains("exception-model System.Exception", StringComparison.Ordinal)
        && exListing.Contains("shared-exception Argument System.ArgEx", StringComparison.Ordinal)
        && exListing.Contains("exception-hooks", StringComparison.Ordinal)
        && HnirText.Write(exBack) == exListing && Same(exBack, exMod),
        "ExceptionModel and ExceptionHooks verify, list and round-trip through bytes: " + string.Join("; ", exDiags));
    var prunedEx = Pruning.Prune(exMod with { EntryPoint = "Main" });
    Check(prunedEx.ExceptionModel is null && prunedEx.ExceptionHooks is null,
        "Pruning clears ExceptionModel and ExceptionHooks after the join has consumed them");

    var badModelClass = exMod with { ExceptionModel = new ExceptionModel("NoSuchEx") };
    var badModelField = exMod with { ExceptionModel = em with { MessageField = "noField" } };
    var badModelMethod = exMod with { ExceptionModel = em with { ToStringMethod = "NoSuchFn" } };
    var dupSharedRole = exMod with { ExceptionModel = em with { SharedClasses = [new("Argument", "System.ArgEx"), new("Argument", "System.ArgEx")] } };
    var badHook = exMod with { ExceptionHooks = new ExceptionHooks { Thrown = "NoSuchHook" } };
    Check(Verifier.Verify(badModelClass).Any(d => d.Code == "NCP0037")
        && Verifier.Verify(badModelField).Any(d => d.Code == "NCP0037")
        && Verifier.Verify(badModelMethod).Any(d => d.Code == "NCP0037")
        && Verifier.Verify(dupSharedRole).Any(d => d.Code == "NCP0037")
        && Verifier.Verify(badHook).Any(d => d.Code == "NCP0037"),
        "invalid ExceptionModel (class, field, method, duplicate shared role) and ExceptionHooks are refused with NCP0037");
}

// StructDef.Alignment (TO-DO-PAS "Platform: Structs Aligned Beyond Their Fields"; format 43; NCP0046):
// 0 (natural alignment, omitted in listing) or a power of two up to 16 (1, 2, 4, 8, 16); listed `alignment N`; round-tripped through bytes.
{
    var alignedStructs = new Module("StructAlignmentSample", "native-pascal", Verifier.PlatformContract, [],
        [], [
            new StructDef("Natural", [new Field("a", HType.U8)]),
            new StructDef("Align1", [new Field("a", HType.U8)]) { Alignment = 1 },
            new StructDef("Align2", [new Field("a", HType.U8)]) { Alignment = 2 },
            new StructDef("Align4", [new Field("a", HType.U8)]) { Alignment = 4 },
            new StructDef("Align8", [new Field("a", HType.U8)]) { Alignment = 8 },
            new StructDef("Align16", [new Field("a", HType.U8)]) { Alignment = 16 },
        ], [], []);
    var alignedDiags = Verifier.Verify(alignedStructs);
    var alignedListing = HnirText.Write(alignedStructs);
    var alignedBack = HnirBinary.ReadModule(HnirBinary.Write(alignedStructs));
    Check(alignedDiags.IsEmpty
        && alignedListing.Contains("  alignment 16\n", StringComparison.Ordinal)
        && alignedListing.Contains("  alignment 8\n", StringComparison.Ordinal)
        && alignedListing.Contains("  alignment 4\n", StringComparison.Ordinal)
        && alignedListing.Contains("  alignment 2\n", StringComparison.Ordinal)
        && alignedListing.Contains("  alignment 1\n", StringComparison.Ordinal)
        && !alignedListing.Contains("alignment 0", StringComparison.Ordinal)
        && HnirText.Write(alignedBack) == alignedListing && Same(alignedBack, alignedStructs),
        "StructDef.Alignment (0, 1, 2, 4, 8, 16) verifies, lists and round-trips through bytes: " + string.Join("; ", alignedDiags));
    foreach (var bad in new[] { -1, -16, 3, 5, 6, 12, 24, 32, 64 })
        Rejects(alignedStructs with { Structs = [new StructDef("BadAlign", [new Field("a", HType.U8)]) { Alignment = bad }] },
            "NCP0046", $"StructDef.Alignment {bad} rejected");
}

if (failures > 0)
{
    Console.Error.WriteLine($"FAIL: {failures} of {checks} checks failed");
    return 1;
}
// Win32 Part 1: HNIR CallConvention verification, binary round-trip, listing, and 32-bit pointer-width rules.
{
    var stdDel = new DelegateType([HType.I32], HType.I32) { CallingConvention = CallConvention.StdCall };
    var cdeclDel = new DelegateType([HType.I32], HType.I32) { CallingConvention = CallConvention.Cdecl };
    Check(stdDel != cdeclDel && stdDel.ToString()!.Contains("[stdcall]"), "DelegateType includes CallingConvention in equality and ToString");
    var stdFn = new Function("ApiFn", FunctionKind.Static, null, [new Parameter("x", HType.I32)], HType.I32, [], Block.Of(new Return(new ParamRef("x"))))
        { CallingConvention = CallConvention.StdCall };
    var ccModule = valid with
    {
        Capabilities = valid.Capabilities.Add(Capabilities.Delegates),
        Functions = valid.Functions.Add(stdFn).Select(f => f.Name == "Main"
            ? f with { Locals = [new Local("d", stdDel)], Body = Block.Of(new Assign(new LocalRef("d"), new MakeDelegate("ApiFn", null, stdDel)), new Return(new Invoke(new LocalRef("d"), [new Const(7, HType.I32)]))) }
            : f).ToImmutableArray(),
    };
    var ccErrors = Verifier.Verify(ccModule);
    Check(ccErrors.IsEmpty, "CallConvention stdcall function and matching delegate verify: " + string.Join("; ", ccErrors));
    var ccText = HnirText.Write(ccModule);
    Check(ccText.Contains("cc=stdcall") && ccText.Contains("delegate[stdcall]"), "HnirText prints non-default CallConvention");
    var ccRoundTrip = HnirBinary.ReadModule(HnirBinary.Write(ccModule));
    Check(HnirText.Write(ccRoundTrip) == ccText, "CallConvention round-trips through HnirBinary");
    var badCcDelegate = ccModule with
    {
        Functions = ccModule.Functions.Select(f => f.Name == "Main"
            ? f with { Locals = [new Local("d", cdeclDel)], Body = Block.Of(new Assign(new LocalRef("d"), new MakeDelegate("ApiFn", null, cdeclDel)), new Return(new Const(0, HType.I32))) }
            : f).ToImmutableArray(),
    };
    Rejects(badCcDelegate, "NCP0006", "MakeDelegate with mismatched CallingConvention");
    Rejects(valid with { Functions = valid.Functions.Add(stdFn with { PreserveNone = true }) }, "NCP0006", "PreserveNone combined with non-default CallingConvention");
    Check(VectorType.ElementBytes(HType.Primitive(PrimitiveKind.NInt), 4) == 4 && VectorType.ElementBytes(HType.Primitive(PrimitiveKind.NInt), 8) == 8,
        "VectorType.ElementBytes respects pointerSize for nint");
    Check(new ArrayType(HType.Primitive(PrimitiveKind.NInt)).ConvertKindFor(4) == HType.I32
        && new ArrayType(HType.Primitive(PrimitiveKind.NInt)).ConvertKindFor(8) == HType.I64,
        "ArrayType.ConvertKindFor maps nint to i32 on 32-bit and i64 on 64-bit");
    Check(DelegateType.PassesAlike(HType.Primitive(PrimitiveKind.NInt), HType.I32, 4)
        && !DelegateType.PassesAlike(HType.Primitive(PrimitiveKind.NInt), HType.I64, 4)
        && DelegateType.PassesAlike(HType.Primitive(PrimitiveKind.NInt), HType.I64, 8),
        "DelegateType.PassesAlike respects pointerSize");
    Check(InPlaceParameters.Layout(new PointerType(HType.Void), _ => (0, 1), _ => false, pointerSize: 4) == (4, 4)
        && InPlaceParameters.Layout(new InterfaceType("IFoo"), _ => (0, 1), _ => false, pointerSize: 4) == (8, 4)
        && InPlaceParameters.Layout(new InterfaceType("ICom"), _ => (0, 1), _ => true, pointerSize: 4) == (4, 4),
        "InPlaceParameters.Layout respects 32-bit pointerSize");
}

// C-ABI struct-by-value verification (TO-DO "Platform: C-ABI Struct-by-Value Lowering"):
// unmanaged blittable structs (including nested structs) are accepted by value in imports, exports,
// FunctionAddress callbacks and native delegates; structs with managed/counted fields or hooks are rejected.
{
    var ptType = new StructType("CGPoint");
    var rectType = new StructType("CGRect");
    var managedType = new StructType("ManagedBox");
    var boolStructType = new StructType("HasBool");
    var finalizedType = new StructType("HasFin");
    ImmutableArray<StructDef> cabiStructs =
    [
        new StructDef("CGPoint", [new Field("X", HType.F64), new Field("Y", HType.F64)]),
        new StructDef("CGRect", [new Field("Origin", ptType), new Field("Size", ptType)]),
        new StructDef("ManagedBox", [new Field("Text", HType.String)]),
        new StructDef("HasBool", [new Field("Flag", HType.Bool)]),
        new StructDef("HasFin", [new Field("X", HType.I32)]) { Finalizer = "Fin" },
    ];
    var finFn = new Function("Fin", FunctionKind.Static, null, [new Parameter("v", finalizedType) { ByRef = true }], HType.Void, [], Block.Of());
    var impOk = new Function("ImpRect", FunctionKind.Static, null, [new Parameter("r", rectType), new Parameter("p", ptType)], rectType, [], Block.Of())
        { ImportLibrary = "cabi", ImportName = "imp_rect" };
    var cbOk = new Function("CbRect", FunctionKind.Static, null, [new Parameter("r", rectType)], ptType, [], Block.Of(new Return(new FieldRef(new ParamRef("r"), "CGRect", "Origin"))));
    var cbDel = new DelegateType([rectType], ptType);
    var cabiValid = WithMain(Block.Of(
        new ExprStmt(new FunctionAddress("CbRect")),
        new ExprStmt(new HConvert(new HConvert(new Const(0L, HType.I64), new PointerType(HType.Void)), cbDel)),
        new Return(new Const(0, HType.I32)))) with
    {
        Capabilities = valid.Capabilities.Add(Capabilities.Delegates).Add(Capabilities.Strings).Add(Capabilities.StructFinalizers),
        Structs = cabiStructs,
        Functions = valid.Functions.Add(finFn).Add(impOk).Add(cbOk),
        Exports = [new Export("CbRect", "cb_rect", 0)],
    };
    var cabiErrs = Verifier.Verify(cabiValid);
    Check(cabiErrs.IsEmpty, "unmanaged nested structs accepted by value in imports, exports, FunctionAddress, and native delegates: " + string.Join("; ", cabiErrs));

    // Reject managed/counted structs, finalized structs, and bool-field structs in imports.
    var impManaged = impOk with { Name = "ImpManaged", Parameters = [new Parameter("m", managedType)] };
    Rejects(cabiValid with { Functions = cabiValid.Functions.Add(impManaged) }, "NCP0015", "import taking managed struct by value");
    var impBool = impOk with { Name = "ImpBool", Parameters = [new Parameter("b", boolStructType)] };
    Rejects(cabiValid with { Functions = cabiValid.Functions.Add(impBool) }, "NCP0015", "import taking struct with bool field by value");
    var impFin = impOk with { Name = "ImpFin", Return = finalizedType };
    Rejects(cabiValid with { Functions = cabiValid.Functions.Add(impFin) }, "NCP0015", "import returning struct with finalizer by value");

    var cbManaged = new Function("CbManaged", FunctionKind.Static, null, [new Parameter("m", managedType)], HType.I32, [], Block.Of(new Return(new Const(0, HType.I32))));
    Rejects(cabiValid with { Functions = cabiValid.Functions.Add(cbManaged), Exports = [new Export("CbManaged", "cb_m", 0)] }, "NCP0030", "export taking managed struct by value");
    var faManaged = WithMain(Block.Of(new ExprStmt(new FunctionAddress("CbManaged")), new Return(new Const(0, HType.I32))));
    Rejects(faManaged with { Capabilities = cabiValid.Capabilities, Structs = cabiStructs, Functions = faManaged.Functions.Add(finFn).Add(cbManaged) },
        "NCP0027", "FunctionAddress of function taking managed struct by value");
    var delManaged = WithMain(Block.Of(new ExprStmt(new HConvert(new HConvert(new Const(0L, HType.I64), new PointerType(HType.Void)), new DelegateType([managedType], HType.I32))), new Return(new Const(0, HType.I32))));
    Rejects(delManaged with { Capabilities = cabiValid.Capabilities, Structs = cabiStructs, Functions = delManaged.Functions.Add(finFn) },
        "NCP0014", "native delegate taking managed struct by value");
}
Console.WriteLine($"PASS: {checks} checks: valid module, contract versions, capabilities, NCP0003 to NCP0046, class handles, atomics, debug data, the generics' neutral forms, parameters passed in place where in memory, arrays of a distinct type, takes, results given by the caller, globals of data, struct alignment, no frontend references, the listing, the walk of nodes, HNIR as bytes");
return 0;

static class Samples
{
    /// <summary>
    /// class Error { }  class Counter { int count; Counter() { } void Increment() { count = count + 1; } int Get() => count; }
    /// static int Main() { var c = new Counter(); try { c.Increment(); c.Increment(); return 40 + c.Get(); } finally { Free(c); } }
    /// </summary>
    public static Module Counter()
    {
        var counter = new ClassType("Counter");
        var self = new ParamRef("this");
        var count = new FieldRef(self, "Counter", "count");
        return new Module("CounterSample", "native-csharp", Verifier.PlatformContract,
            [Capabilities.Exceptions, Capabilities.OwnershipFree, Capabilities.VirtualDispatch],
            Classes:
            [
                new ClassDef("Counter", null, [new Field("count", HType.I32)], []),
                new ClassDef("Error", null, [], []),
            ],
            Structs: [], Interfaces: [],
            Functions:
            [
                new Function("Counter.ctor", FunctionKind.Constructor, "Counter", [new Parameter("this", counter)], HType.Void, [],
                    Block.Of(new Assign(count, new Const(0, HType.I32)))),
                new Function("Error.ctor", FunctionKind.Constructor, "Error", [new Parameter("this", new ClassType("Error"))], HType.Void, [],
                    Block.Of()),
                new Function("Counter.Increment", FunctionKind.Instance, "Counter", [new Parameter("this", counter)], HType.Void, [],
                    Block.Of(new Assign(count, new Binary(BinaryOp.Add, count, new Const(1, HType.I32))))),
                new Function("Counter.Get", FunctionKind.Instance, "Counter", [new Parameter("this", counter)], HType.I32, [],
                    Block.Of(new Return(count))),
                new Function("Counter.Describe", FunctionKind.Virtual, "Counter", [new Parameter("this", counter)], HType.I32, [],
                    Block.Of(new Return(new HConvert(new Const(7, HType.I32), HType.I32)))),
                new Function("Main", FunctionKind.Static, null, [], HType.I32, [new Local("c", counter)],
                    Block.Of(
                        new Assign(new LocalRef("c"), new New("Counter", "Counter.ctor", [])),
                        new Try(
                            Block.Of(
                                new ExprStmt(new Call("Counter.Increment", [new LocalRef("c")])),
                                new ExprStmt(new Call("Counter.Increment", [new LocalRef("c")])),
                                new Return(new Binary(BinaryOp.Add, new Const(40, HType.I32), new Call("Counter.Get", [new LocalRef("c")])))),
                            [],
                            Block.Of(new Free(new LocalRef("c")))))),
            ]);
    }
}
