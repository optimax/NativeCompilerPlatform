// The checks of the .nlib container (TO-DO "Modules: The .nlib Container"; Documents/architecture/nlib-v1-draft.md,
// sections 3 and 8): a .nlib written and read back, in memory and as a file, the same bytes whatever order its inputs
// come in; each hash moving only with what it covers; every changed byte and every truncation refused with NlibException;
// other versions refused, before anything else is checked; sections of kinds the reader does not know kept unread; a
// build that only binds never reading the code; what the writer refuses; and the HNIR of a program the Native C# frontend
// lowered, through a .nlib and back, its listing unchanged; and the join of libraries' code into a program's module
// (NlibJoin); and the declarations' records of format 3.0 read back as written, their listing, damage and truncation; and a
// library read once for a build (NlibLibrary), served to a reader that opens it by path (LibrarySet.Serve), and the libraries'
// dependencies a build does not name found in folders (LibraryFolder); and the rule by which one of two libraries of one name
// names its own names under its module's prefix (NlibOwnNames).
// Returns 1 if any check fails.
using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativeCSharp.Frontend;

int checks = 0, failures = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok) { failures++; Console.Error.WriteLine("CHECK failed: " + what); }
}

var manifest = new NlibManifest
{
    Name = "Words", Version = "1.2.0", LanguageId = "native-csharp", Dialect = "native", LanguageVersion = "14", ContractVersion = "1.0",
    Target = "win-x64", PointerSize = 8,
    Capabilities = ["exceptions", "atomics", "exceptions"], Defines = ["RELEASE", "NATIVE"], References = ["System.Runtime", "System.Linq"],
    Dependencies = [new("NativeCore", Hash('a')), new("Collections", Hash('b'))], Image = "Words.dll", LayoutHash = Hash('c'), Source = Hash('d'),
};
List<NlibSection> Sections() =>
[
    new(Nlib.Code, Nlib.Platform, B("the code")),
    new(Nlib.View, "native-pascal", B("the Pascal view")),
    new(Nlib.Declarations, Nlib.Platform, B("the declarations")),
    new(Nlib.View, "native-csharp", B("the C# view")),
    new(Nlib.Symbols, Nlib.Platform, B("the symbols")),
    new(Nlib.Notices, Nlib.Platform, B("the notices")),
];
List<NlibSection> With(string kind, string owner, string text) => [.. Sections().Where(s => !(s.Kind == kind && s.Owner == owner)), new(kind, owner, B(text))];

// 1. Written and read back: the same bytes whatever order the sections and the manifest's lists come in.
var written = Nlib.Write(manifest, Sections());
var reordered = Nlib.Write(manifest with
{
    Capabilities = ["atomics", "exceptions"], Defines = ["NATIVE", "RELEASE"], References = ["System.Linq", "System.Runtime"],
    Dependencies = [manifest.Dependencies[1], manifest.Dependencies[0]],
}, Enumerable.Reverse(Sections()));
Check(written.Bytes.AsSpan().SequenceEqual(reordered.Bytes), "the same inputs in another order give the same bytes");
Check(written.Bytes.AsSpan().SequenceEqual(Nlib.Write(manifest, Sections()).Bytes), "writing again gives the same bytes");
using (var reader = NlibReader.Read(written.Bytes))
{
    Check(Show(reader.Manifest) == Show(written.Manifest), "the manifest reads back as written: " + Show(reader.Manifest));
    Check(reader.Manifest.Capabilities.SequenceEqual(["atomics", "exceptions"]) && reader.Manifest.Defines.SequenceEqual(["NATIVE", "RELEASE"])
        && reader.Manifest.Dependencies.Select(d => d.Name).SequenceEqual(["Collections", "NativeCore"]), "the manifest's lists are sorted, without duplicates");
    Check(Nlib.IsHash(reader.Manifest.DeclarationsHash) && Nlib.IsHash(reader.Manifest.CodeHash) && Nlib.IsHash(reader.Manifest.Identity),
        "the manifest has its three hashes");
    var order = string.Join(" ", reader.Entries.Select(e => e.Kind + "/" + e.Owner));
    Check(order == "manifest/platform declarations/platform view/native-csharp view/native-pascal symbols/platform notices/platform code/platform",
        "the sections are in the format's order: " + order);
    foreach (var section in Sections())
        Check(reader.Section(section.Kind, section.Owner) is { } bytes && bytes.AsSpan().SequenceEqual(section.Bytes), $"the {section.Kind} section ({section.Owner}) reads back as written");
    Check(reader.Section("tables") is null && !reader.Has(Nlib.View, "native-basic"), "a section the .nlib does not have is null");
    Check(reader.FormatMinor == Nlib.FormatMinor, "the file's minor version is the writer's");
}
var path = Path.Combine(AppContext.BaseDirectory, "words.nlib");
File.WriteAllBytes(path, written.Bytes);
using (var reader = NlibReader.Open(path))
    Check(Show(reader.Manifest) == Show(written.Manifest) && reader.Section(Nlib.Code) is { } code && code.AsSpan().SequenceEqual(B("the code")),
        "a .nlib written to a file reads back from it");
Check(Outcome(Nlib.Write(manifest, []).Bytes) == "read", "a .nlib of a manifest alone reads");

// 2. A build that only binds reads the manifest and the declarations, never the code.
var watched = new Watched(written.Bytes);
using (var reader = NlibReader.Read(watched, "words.nlib"))
{
    reader.Section(Nlib.Declarations);
    reader.Section(Nlib.View, "native-csharp");
    var code = reader.Find(Nlib.Code)!;
    bool CodeRead() => watched.Reads.Any(r => r.From < code.Offset + code.Length && r.To > code.Offset);
    Check(!CodeRead(), "a build that only binds reads the manifest and the declarations, and not a byte of the code");
    reader.Section(code);
    Check(CodeRead(), "the code is read when asked for");
}

// 3. Each hash moves with what it covers, and only with that; the identity moves with everything.
var basis = Hashes(manifest, Sections());
void Moves(string what, (string Declarations, string Code, string Identity) hashes, bool declarations, bool code) =>
    Check((hashes.Declarations != basis.Declarations) == declarations && (hashes.Code != basis.Code) == code && hashes.Identity != basis.Identity,
        $"{what}: the declarations' hash {(declarations ? "changes" : "stays")}, the code's {(code ? "changes" : "stays")}, the identity changes");
Check(Hashes(manifest, Sections()) == basis, "the same inputs give the same hashes");
Moves("other declarations", Hashes(manifest, With(Nlib.Declarations, Nlib.Platform, "other declarations")), true, false);
Moves("another C# view", Hashes(manifest, With(Nlib.View, "native-csharp", "another C# view")), true, false);
Moves("a view of another language", Hashes(manifest, With(Nlib.View, "native-basic", "a BASIC view")), true, false);
Moves("other code", Hashes(manifest, With(Nlib.Code, Nlib.Platform, "other code")), false, true);
Moves("other symbols", Hashes(manifest, With(Nlib.Symbols, Nlib.Platform, "other symbols")), false, false);
Moves("other notices", Hashes(manifest, With(Nlib.Notices, Nlib.Platform, "other notices")), false, false);
Moves("a section of a kind the platform does not define", Hashes(manifest, With("tables", Nlib.Platform, "tables")), false, false);
Moves("a dependency of another identity", Hashes(manifest with { Dependencies = [new("NativeCore", Hash('c')), new("Collections", Hash('b'))] }, Sections()), false, false);
Moves("another version", Hashes(manifest with { Version = "1.2.1" }, Sections()), false, false);
Moves("other defines", Hashes(manifest with { Defines = ["RELEASE"] }, Sections()), false, false);
Moves("another source hash", Hashes(manifest with { Source = Hash('e') }, Sections()), false, false);

// 4. Every byte changed, but the minor version's, and every truncation, refused with NlibException and nothing else.
var undetected = new List<int>();
var crashes = new List<string>();
var problems = new SortedSet<string>(StringComparer.Ordinal);
for (int i = 0; i < written.Bytes.Length; i++)
{
    if (i is 6 or 7) continue;
    foreach (var bit in new byte[] { 0x01, 0x80 })
    {
        var damaged = (byte[])written.Bytes.Clone();
        damaged[i] ^= bit;
        var outcome = Outcome(damaged);
        if (outcome == "read") undetected.Add(i);
        else if (outcome.StartsWith("crash", StringComparison.Ordinal)) crashes.Add($"{i}: {outcome}");
        else problems.Add(outcome);
    }
}
Check(undetected.Count == 0 && crashes.Count == 0, $"each bit of {written.Bytes.Length} bytes changed is refused ({string.Join(", ", problems)})"
    + (undetected.Count == 0 ? "" : ": undetected at " + string.Join(", ", undetected.Take(10))) + (crashes.Count == 0 ? "" : ": " + string.Join("; ", crashes.Take(5))));
var wrong = new List<string>();
for (int length = 0; length < written.Bytes.Length; length++)
{
    var outcome = Outcome(written.Bytes[..length]);
    if (outcome != (length < 4 ? "NotAnNlib" : "Truncated")) wrong.Add($"{length} bytes: {outcome}");
}
Check(wrong.Count == 0, "every truncation is refused, as not a .nlib before the magic's end and as truncated after it" + (wrong.Count == 0 ? "" : ": " + string.Join("; ", wrong.Take(5))));
Check(Outcome([.. written.Bytes, 0]) == "Damaged", "a byte after the last section is refused as damage");
Check(Outcome(B("MZ, a program and not a library")) == "NotAnNlib", "a file that is not a .nlib is refused as such");

// 5. Versions: another major format refused, a later minor read; HNIR and ABI of other versions refused, and before
// anything else in the manifest is checked.
Check(Nlib.FormatMajor == 7 && Outcome(Patched(4, 8)) == "UnsupportedFormat" && Message(Patched(4, 8)).Contains("format 8.0", StringComparison.Ordinal),
    "the format is 7, and a .nlib of format 8 is refused, its message naming the format: " + Message(Patched(4, 8)));
// Format 2's declarations are not format 3's (NlibDeclarations; "Across" slice 2, Documents/architecture/
// pascal-csharp-across-draft.md, section 4), format 3's manifest has no source hash (format 4; "Across" slice 3, the
// draft's section 5.5), format 4's declarations no interface's GUID (format 5; "Across" slice 5, the draft's section 7.3),
// format 5's no distinct type, whose kind its reader refuses (format 6; the draft's section 6.14), and format 6's manifest has
// no target or pointer size (format 7; win32-target-v1-draft.md): a library of any of them is refused before anything else is
// read, its message saying it must be built again.
foreach (var earlier in new byte[] { 2, 3, 4, 5, 6 })
    Check(Outcome(Patched(4, earlier)) == "UnsupportedFormat" && Message(Patched(4, earlier)).Contains($"format {earlier}.0, which this compiler no longer reads", StringComparison.Ordinal)
        && Message(Patched(4, earlier)).Contains("built again", StringComparison.Ordinal), $"a .nlib of format {earlier} is refused, to be built again: " + Message(Patched(4, earlier)));
using (var reader = NlibReader.Read(Patched(6, 1)))
    Check(reader.FormatMinor == 1 && Show(reader.Manifest) == Show(written.Manifest), "a .nlib of a later minor version is read");
var otherHnir = Nlib.Write(manifest with { HnirFormat = HnirBinary.FormatVersion + 1 }, Sections()).Bytes;
Check(Outcome(otherHnir) == "UnsupportedHnir" && Message(otherHnir).Contains($"format {HnirBinary.FormatVersion + 1}", StringComparison.Ordinal),
    "HNIR of another format is refused: " + Message(otherHnir));
Check(Outcome(Nlib.Write(manifest with { AbiVersion = Nlib.AbiVersion + 1 }, Sections()).Bytes) == "UnsupportedAbi", "another ABI version is refused");
// ABI version 9 (TO-DO "Platform: Results With Value Hooks Given by the Caller (HNIR Format 37, Object ABI 9)"; object-abi-v1-draft.md,
// section 7): a .nlib of version 8, whose functions return a struct with value hooks as any other struct, where version 9's give its
// storage as a last parameter, is refused; so is one of version 7, whose classes' allocators (word -48) take only the handle, where version 8's take the memory
// too, is refused; so is one of version 6, whose interface tables have no slot below their bases' tables, which an interface comparison
// reads (TO-DO-PAS "Platform: An Interface Reference's Slot, Compared as Delphi's"), one of version 5, whose classes' class-side slots start at word -56, where version 6 has the constructor table (TO-DO
// "Platform: A Constructor That Is Not Virtual, Called Through a Handle of a C# Class"), one of version 4, whose classes' word -16 leaves
// out the hidden COM fields (TO-DO "Platform: Classes Laid Out by the Platform's Rules, InstanceSize Included"), and one of version 3,
// whose classes' descriptors have no class side (Documents/architecture/object-model-v1-draft.md, section 4.1).
foreach (var earlierAbi in new[] { 3, 4, 5, 6, 7, 8 })
{
    var abiEarlier = Nlib.Write(manifest with { AbiVersion = earlierAbi }, Sections()).Bytes;
    Check(Nlib.AbiVersion == 9 && Outcome(abiEarlier) == "UnsupportedAbi" && Message(abiEarlier).Contains($"ABI version {earlierAbi}; this compiler's is 9", StringComparison.Ordinal),
        $"the ABI is version 9, and a .nlib of version {earlierAbi} is refused: " + Message(abiEarlier));
}
otherHnir[^1] ^= 1;
Check(Outcome(otherHnir) == "UnsupportedHnir", "the HNIR's version is refused before the damaged code is found");
// So is HNIR of the format before this one (16, before a class's sealed flag: TO-DO "Native C#: A Sealed Class's Type Test as One Comparison").
var previousHnir = Nlib.Write(manifest with { HnirFormat = HnirBinary.FormatVersion - 1 }, Sections()).Bytes;
Check(Outcome(previousHnir) == "UnsupportedHnir"
    && Message(previousHnir).Contains($"format {HnirBinary.FormatVersion - 1}; this compiler reads format {HnirBinary.FormatVersion}", StringComparison.Ordinal),
    "HNIR of the format before this one is refused: " + Message(previousHnir));
// A sealed class's layout hash is not the same class's unsealed (NlibLayout): a client tests an object against it by its descriptor alone.
Module Layout(bool isSealed) => new("Layout", "native-test", Verifier.PlatformContract, [], [new ClassDef("Leaf", null, [], []) { Sealed = isSealed }], [], [], []);
HashSet<string> leafExported = ["Leaf"];
Check(NlibLayout.Hash(Layout(true), leafExported) != NlibLayout.Hash(Layout(false), leafExported), "a class's layout hash says whether it is sealed");
// ABI version 4 (the object model draft, section 4.1): a class's class-side virtual functions, in their slots' order, and an
// interface's GUID move the layout hash; a class and an interface without them write their lines as before.
Module Sided(ImmutableArray<Function> functions, string? guid) =>
    new("Layout", "native-test", Verifier.PlatformContract, [], [new ClassDef("Leaf", null, [], [])], [], [new InterfaceDef("ILeaf", []) { Guid = guid }], functions);
Function ClassSide(string name) =>
    new(name, FunctionKind.Virtual, "Leaf", [new Parameter("self", new ClassHandleType("Leaf"))], HType.I32, [], Block.Of(new Return(new Const(0, HType.I32))));
HashSet<string> sidedExported = ["Leaf", "ILeaf"];
string SidedHash(ImmutableArray<Function> functions, string? guid = null) => NlibLayout.Hash(Sided(functions, guid), sidedExported);
var plainLayout = SidedHash([]);
Check(plainLayout == Nlib.Hex(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes("class Leaf :  {} [] ()\ninterface ILeaf () []\n")))
    && plainLayout != SidedHash([ClassSide("Leaf.Kind")]) && SidedHash([ClassSide("Leaf.Kind"), ClassSide("Leaf.Size")]) != SidedHash([ClassSide("Leaf.Size"), ClassSide("Leaf.Kind")])
    && plainLayout != SidedHash([], "6B29FC40-CA47-1067-B31D-00DD010662DA") && SidedHash([], "6B29FC40-CA47-1067-B31D-00DD010662DA") != SidedHash([], "6B29FC40-CA47-1067-B31D-00DD010662DB"),
    "a class's class-side functions in their slots' order and an interface's GUID move the layout hash, a class and an interface without them hashed as before: "
    + string.Join(" ", plainLayout, SidedHash([ClassSide("Leaf.Kind")]), SidedHash([ClassSide("Leaf.Kind"), ClassSide("Leaf.Size")]), SidedHash([ClassSide("Leaf.Size"), ClassSide("Leaf.Kind")]),
        SidedHash([], "6B29FC40-CA47-1067-B31D-00DD010662DA"), SidedHash([], "6B29FC40-CA47-1067-B31D-00DD010662DB")));
// Win32 Part 1: Target and PointerSize tagging in NlibManifest, LibrarySet mismatch refusal, and NlibLayout 32-bit/CC hashing.
Check(plainLayout != NlibLayout.Hash(Sided([], null), sidedExported, pointerSize: 4), "a 32-bit layout hash differs from a 64-bit layout hash");
Module CalledWith(CallConvention cc) => new("Layout", "native-test", Verifier.PlatformContract, [], [], [], [],
    [new Function("Api", FunctionKind.Static, null, [new Parameter("x", HType.I32)], HType.I32, [], Block.Of(new Return(new ParamRef("x")))) { CallingConvention = cc }]);
HashSet<string> apiExported = ["Api"];
Check(NlibLayout.Hash(CalledWith(CallConvention.StdCall), apiExported) != NlibLayout.Hash(CalledWith(CallConvention.Cdecl), apiExported)
    && NlibLayout.Hash(CalledWith(CallConvention.StdCall), apiExported) != NlibLayout.Hash(CalledWith(CallConvention.Default), apiExported),
    "calling convention moves NlibLayout.Hash");
Check(Refused(() => Nlib.Write(manifest with { PointerSize = 2 }, Sections())), "invalid pointer size in manifest is refused");
var win32NlibPath = Path.Combine(AppContext.BaseDirectory, "words-win32.nlib");
var neutralNlibPath = Path.Combine(AppContext.BaseDirectory, "words-neutral.nlib");
File.WriteAllBytes(win32NlibPath, Nlib.Write(manifest with { Name = "Words32", Capabilities = [Capabilities.Exceptions], Target = "win-x86", PointerSize = 4 }, Sections()).Bytes);
File.WriteAllBytes(neutralNlibPath, Nlib.Write(manifest with { Name = "WordsNeutral", Capabilities = [Capabilities.Exceptions], Target = "", PointerSize = 0 }, Sections()).Bytes);
var mismatchSet = LibrarySet.Read([win32NlibPath], null, target: "win-x64", pointerSize: 8);
Check(mismatchSet.Libraries.IsEmpty && mismatchSet.Refusals.Length == 1 && mismatchSet.Refusals[0].Problem == LibraryProblem.Target,
    "LibrarySet refuses a win-x86 .nlib in a win-x64 build");
var okWin32Set = LibrarySet.Read([win32NlibPath, neutralNlibPath], null, target: "win-x86", pointerSize: 4);
Check(okWin32Set.Refusals.IsEmpty && okWin32Set.Libraries.Length == 2,
    "LibrarySet accepts a matching win-x86 .nlib and a target-neutral .nlib");
Check(TargetDescription.ParsePlatform("win-x86") == TargetDescription.WindowsX86 && TargetDescription.WindowsX86.PointerSize == 4
    && TargetDescription.WindowsX86.Arch == TargetArch.X86 && TargetDescription.WindowsX86.Abi == CallingAbi.Win32
    && TargetDescription.WindowsX86.Exceptions == TargetExceptionModel.WindowsSeh32 && TargetDescription.WindowsX86.Cpu == "pentium4",
    "TargetDescription.WindowsX86 parses and has expected 32-bit properties");

// 6. Sections of kinds this reader does not know: kept, listed, unread, and out of the declarations' and the code's hashes.
var extended = Nlib.Write(manifest, [.. Sections(), new("tables", Nlib.Platform, B("tables")), new("units", "native-pascal", B("unit order"))]);
using (var reader = NlibReader.Read(extended.Bytes))
{
    var kinds = string.Join(" ", reader.Entries.Select(e => e.Kind));
    Check(kinds == "manifest declarations view view symbols notices tables units code", "kinds the platform does not define go after the notices and before the code: " + kinds);
    Check(reader.Manifest.DeclarationsHash == written.Manifest.DeclarationsHash && reader.Manifest.CodeHash == written.Manifest.CodeHash
        && reader.Manifest.Identity != written.Manifest.Identity, "they change neither the declarations' hash nor the code's, but the identity");
    Check(reader.Section(Nlib.Code) is { } code && code.AsSpan().SequenceEqual(B("the code"))
        && reader.Section("units", "native-pascal") is { } units && units.AsSpan().SequenceEqual(B("unit order")), "the reader reads the sections it knows, and keeps the others");
}

// 7. What the writer refuses.
Check(Refused(() => Nlib.Write(manifest, [.. Sections(), new(Nlib.Manifest, Nlib.Platform, B("x"))])), "a manifest section given is refused");
Check(Refused(() => Nlib.Write(manifest, [.. Sections(), new(Nlib.Code, Nlib.Platform, B("more code"))])), "two code sections are refused");
Check(Refused(() => Nlib.Write(manifest, [new(Nlib.View, Nlib.Platform, B("x"))])), "a view owned by the platform is refused");
Check(Refused(() => Nlib.Write(manifest with { LayoutHash = "layout" }, Sections())) && Refused(() => Nlib.Write(manifest with { Image = @"bin\Words.dll" }, Sections())),
    "a layout hash that is not a SHA-256, and an image that is not a file name, are refused");
Check(Refused(() => Nlib.Write(manifest with { Source = "source" }, Sections())) && Outcome(Nlib.Write(manifest with { Source = "" }, Sections()).Bytes) == "read",
    "a source hash that is not a SHA-256 is refused; none is empty");
Check(Refused(() => Nlib.Write(manifest, [new(Nlib.Code, "native-csharp", B("x"))])), "code owned by a language is refused");
foreach (var name in new[] { "", "View", "two words", new string('a', 65), "caf\u00e9" })
    Check(Refused(() => Nlib.Write(manifest, [new(name, Nlib.Platform, B("x"))])), $"the kind '{name}' is refused");
Check(Refused(() => Nlib.Write(manifest with { Dependencies = [new("NativeCore", "not a hash")] }, [])), "a dependency whose identity is not a hash is refused");
Check(Refused(() => Nlib.Write(manifest with { Dependencies = [new("A", Hash('a')), new("A", Hash('b'))] }, [])), "a dependency named twice is refused");
Check(Refused(() => Nlib.Write(manifest with { Name = "" }, [])), "a manifest without its module's name is refused");

// 8. A program the Native C# frontend lowered, its HNIR (the native core's with it) through a .nlib and back.
const string program = """
    using System;
    using System.Collections.Generic;
    static class Program
    {
        static int Main()
        {
            var words = new List<string> { "pear", "apple", "fig" };
            words.Sort(string.CompareOrdinal);
            Console.WriteLine(string.Join(", ", words));
            return words.Count;
        }
    }
    """;
var frontend = new CSharpFrontend();
var result = FrontendHost.Compile(frontend, new SourceModule("Words", [new SourceDocument("words.cs", program)]));
Check(result.Module is not null, "the program lowers: " + string.Join("; ", result.Diagnostics));
if (result.Module is { } module)
{
    var hnir = HnirBinary.Write(module);
    var descriptor = frontend.Descriptor;
    var real = Nlib.Write(new NlibManifest
    {
        Name = "Words", Version = "1.0", LanguageId = descriptor.LanguageId, Dialect = descriptor.Dialect, LanguageVersion = "14",
        ContractVersion = descriptor.Contract.ToString(), Capabilities = [.. module.Capabilities],
    }, [new(Nlib.Code, Nlib.Platform, hnir)]);
    var file = Path.Combine(AppContext.BaseDirectory, "program.nlib");
    File.WriteAllBytes(file, real.Bytes);
    var clock = Stopwatch.StartNew();
    using var reader = NlibReader.Open(file);
    var opened = clock.Elapsed;
    var back = HnirBinary.ReadModule(reader.Section(Nlib.Code)!);
    Check(HnirText.Write(back) == HnirText.Write(module),
        $"the HNIR of a program the frontend lowered goes through a .nlib file and back, its listing unchanged ({hnir.Length:N0} bytes, {module.Functions.Length:N0} functions)");
    Check(reader.Manifest.LanguageId == descriptor.LanguageId && reader.Manifest.ContractVersion == descriptor.Contract.ToString()
        && reader.Manifest.Capabilities.SequenceEqual(module.Capabilities.Order(StringComparer.Ordinal)), "the manifest records the frontend's descriptor and the module's capabilities");
    Console.WriteLine($"program.nlib: {real.Bytes.Length:N0} bytes, opened and its manifest checked in {opened.TotalMilliseconds:N1} ms");
}

// 9. NlibJoin (the "Across" draft's slice 1, section 4): libraries' code joined into a program's module by name, in
// their order. A definition the module joined so far has too is kept once where its listing is the same, else a conflict, in the
// order met; a whole-program function is merged, by the language's rule (MergeTests: the library's new tests first, then the
// longer end), or by the one given; a library with a prefix keeps its own copy of what differs; a function a library names repeatable
// that differs, its signature the same, is kept once, the one joined already; the libraries' initializers run
// before the program's, their finalizers after the program's, the last library's first; capabilities are joined; the program's
// root class is kept, else the first a library names; the module's tables are joined, each entry once.
Function Static(string name, params Stmt[] body) => new(name, FunctionKind.Static, null, [], HType.Void, [], Block.Of(body));
Stmt Test(string callee) => new If(new Const(true, HType.Bool), Block.Of(new ExprStmt(new Call(callee, []))), null);
Stmt Done() => new Return(null);
Module Code(string name, IEnumerable<ClassDef> classes, IEnumerable<Function> functions, IEnumerable<Global> globals) =>
    new(name, "native-test", Verifier.PlatformContract, [], [.. classes], [], [], [.. functions]) { Globals = [.. globals] };
var root = new ClassDef("Root", null, [], []);
var host = Code("Program", [root, new ClassDef("A", "Root", [], [])],
    [Static("Shared()", Done()), Static("Mine()", new ExprStmt(new Call("Shared()", []))), Static("TestA()", Done()), Static("$free", Test("TestA()"), Done()),
        Static("Program.init", Done()), Static("Program.fin", Done())],
    [new Global("G1", HType.I32)]) with { Initializers = ["Program.init"], Finalizers = ["Program.fin"], RootClass = "Root" };
var first = Code("First", [root, new ClassDef("B", "Root", [], [])],
    [Static("Shared()", Done()), Static("TestB()", Done()), Static("$free", Test("TestA()"), Test("TestB()"), Done()), Static("First.init", Done()), Static("First.fin", Done())],
    [new Global("G1", HType.I32), new Global("G2", HType.I64)]) with
    { Initializers = ["First.init"], Finalizers = ["First.fin"], RootClass = "Root", Capabilities = [Capabilities.Strings] };
var second = Code("Second", [new ClassDef("B", "Root", [new Field("x", HType.I32)], [])],
    [Static("Shared()", new ExprStmt(new Call("TestB()", [])), Done()), Static("Second.start", Done()), Static("Second.ignored", Done()), Static("Second.fin", Done())], [])
    with { Initializers = ["Second.ignored"], Finalizers = ["Second.fin"] };
NlibJoinPart[] parts = [new("First", first), new("Second", second) { Initializers = ["Second.start"] }];
var joined = NlibJoin.Join(host, parts, ["$free"]);
var j = joined.Module;
string Names<T>(IEnumerable<T> items, Func<T, string> name) => string.Join(" ", items.Select(name));
Check(Names(joined.Conflicts, c => c.Part + ":" + c.Name) == "Second:B Second:Shared()",
    "what differs from what is joined already is a conflict, in the order met: " + Names(joined.Conflicts, c => c.Part + ":" + c.Name));
Check(Names(j.Classes, c => c.Name) == "Root A B" && j.Classes.Single(c => c.Name == "B").Fields.IsEmpty, "a class is kept once, the first library's where it differs: " + Names(j.Classes, c => c.Name));
Check(Names(j.Functions, f => f.Name) == "Shared() Mine() TestA() $free Program.init Program.fin TestB() First.init First.fin Second.start Second.ignored Second.fin",
    "the program's functions, then the libraries' new ones in their order: " + Names(j.Functions, f => f.Name));
Check(j.Functions.Single(f => f.Name == "Shared()").Body.Statements is [Return], "the program's own kept where a library's differs");
var free = j.Functions.Single(f => f.Name == "$free");
Check(free.Body.Statements is [If { Then.Statements: [ExprStmt { Expression: Call { Function: "TestB()" } }] }, If { Then.Statements: [ExprStmt { Expression: Call { Function: "TestA()" } }] }, Return],
    "a whole-program function's tests merged, the library's new one first: " + HnirText.Write(Code("free", [], [free], [])));
Check(Names(j.Globals, g => g.Name) == "G1 G2", "a global is kept once: " + Names(j.Globals, g => g.Name));
Check(string.Join(" ", j.Initializers) == "First.init Second.start Program.init", "the libraries' initializers before the program's, a library's own list given in place of its code's: " + string.Join(" ", j.Initializers));
Check(string.Join(" ", j.Finalizers) == "Program.fin Second.fin First.fin", "the finalizers in the reverse order of the initialization: " + string.Join(" ", j.Finalizers));
Check(j.Capabilities.Contains(Capabilities.Strings) && j.RootClass == "Root", "the capabilities joined, the program's root kept");
Check(NlibJoin.Join(host with { RootClass = null }, parts).Module.RootClass == "Root" && NlibJoin.Join(host with { RootClass = null }, [new("Second", second)]).Module.RootClass is null,
    "a program that names no root takes the first a library names");
Check(ReferenceEquals(NlibJoin.Join(host, []).Module, host) && NlibJoin.Join(host, []).Conflicts.IsEmpty, "without libraries, the program's module itself");
Check(NlibJoin.Join(host, parts, ["$free"], (mine, theirs) => mine with { Body = Block.Of(Done()) }).Module.Functions.Single(f => f.Name == "$free").Body.Statements is [Return],
    "the language's merge of a whole-program function, where given");
Check(NlibJoin.Join(host, parts).Conflicts.Any(c => c.Name == "$free"), "a function not named whole-program is compared, not merged");
var joinedFirst = NlibJoin.Join(host, [new("First", first)], ["$free"]);
Check(joinedFirst.Conflicts.IsEmpty && Verifier.Verify(joinedFirst.Module).IsEmpty, "a program joined with a library verifies: "
    + string.Join("; ", joinedFirst.Conflicts.Select(c => c.Name).Concat(Verifier.Verify(joinedFirst.Module).Select(e => e.ToString()))));
// A library of a shared name: its Shared() differs, so its own copy is Other::Shared(), which its code calls; what is the same stays joined.
var other = Code("Other", [root], [Static("Shared()", new ExprStmt(new Call("TestB()", [])), Done()), Static("TestB()", Done()), Static("Other.call", new ExprStmt(new Call("Shared()", [])))], [])
    with { Initializers = ["Other.call"] };
var apart = NlibJoin.Join(host, [new("Other", other) { Prefix = "Other" }]);
Check(apart.Conflicts.IsEmpty && Names(apart.Module.Functions, f => f.Name) == "Shared() Mine() TestA() $free Program.init Program.fin Other::Shared() TestB() Other.call"
    && apart.Module.Functions.Single(f => f.Name == "Other.call").Body.Statements is [ExprStmt { Expression: Call { Function: "Other::Shared()" } }]
    && apart.Module.Functions.Single(f => f.Name == "Mine()").Body.Statements is [ExprStmt { Expression: Call { Function: "Shared()" } }]
    && Names(apart.Module.Classes, c => c.Name) == "Root A",
    "a library with a prefix keeps its own copy of what differs, its references renamed, the program's untouched: " + Names(apart.Module.Functions, f => f.Name));
Check(NlibJoin.Join(host, [new("Other", other)]).Conflicts.Single().Name == "Shared()", "without its prefix, the same library's difference is a conflict");
// A repeatable function (NlibJoinPart.Repeatable: a Pascal generic instance, which each module that uses it makes for itself): a
// library's that differs from the one joined already, its signature the same, is kept once, the program's, else the first
// library's, and is not renamed apart under a prefix; one whose signature differs, and a function not named repeatable, stay conflicts.
var instance = Code("Instance", [root], [Static("Shared()", new ExprStmt(new Call("TestB()", [])), Done()), Static("TestB()", Done())], []);
var repeated = NlibJoin.Join(host, [new("Instance", instance) { Repeatable = ["Shared()"] }]);
Check(repeated.Conflicts.IsEmpty && Names(repeated.Module.Functions, f => f.Name) == "Shared() Mine() TestA() $free Program.init Program.fin TestB()"
    && repeated.Module.Functions.Single(f => f.Name == "Shared()").Body.Statements is [Return] && Verifier.Verify(repeated.Module).IsEmpty,
    "a repeatable function a library makes otherwise is kept once, the program's: " + Names(repeated.Conflicts, c => c.Name) + " | " + Names(repeated.Module.Functions, f => f.Name));
var bare = Code("Program", [root], [], []);
var firstKept = NlibJoin.Join(bare, [new("First", Code("First", [root], [Static("Shared()", Done())], [])) { Repeatable = ["Shared()"] }, new("Instance", instance) { Repeatable = ["Shared()"] }]);
Check(firstKept.Conflicts.IsEmpty && Names(firstKept.Module.Functions, f => f.Name) == "Shared() TestB()" && firstKept.Module.Functions.Single(f => f.Name == "Shared()").Body.Statements is [Return],
    "a repeatable function the program does not make is kept once, the first library's: " + Names(firstKept.Conflicts, c => c.Name) + " | " + Names(firstKept.Module.Functions, f => f.Name));
var repeatedApart = NlibJoin.Join(host, [new("Instance", instance) { Prefix = "Instance", Repeatable = ["Shared()"] }]);
Check(repeatedApart.Conflicts.IsEmpty && Names(repeatedApart.Module.Functions, f => f.Name) == "Shared() Mine() TestA() $free Program.init Program.fin TestB()",
    "a repeatable function is not renamed apart under a library's prefix: " + Names(repeatedApart.Module.Functions, f => f.Name));
var otherSignature = Code("Instance", [root], [new Function("Shared()", FunctionKind.Static, null, [], HType.I32, [], Block.Of(new Return(new Const(1, HType.I32))))], []);
Check(NlibJoin.Join(host, [new("Instance", otherSignature) { Repeatable = ["Shared()"] }]).Conflicts.SingleOrDefault() is { Part: "Instance", Name: "Shared()" },
    "a repeatable function whose signature differs is a conflict");
Check(NlibJoin.Join(host, [new("Instance", instance) { Repeatable = ["TestB()"] }]).Conflicts.SingleOrDefault() is { Part: "Instance", Name: "Shared()" },
    "a function the library does not name repeatable that differs is a conflict");
// The object model's part 1 (Documents/architecture/object-model-v1-draft.md, section 4.2): a class's descriptor data, its type
// information, message methods and delegations, kept by the join; a class two codes define with other data a conflict.
var described = new ClassDef("D", "Root", [], []) { TypeInfo = "G1", Messages = [new MessageMethod(7, "TestA()")], Delegations = [new InterfaceDelegation("I", "Mine()")] };
var describing = Code("Described", [root, described], [], []);
var keptData = NlibJoin.Join(host, [new("Described", describing)]);
var keptClass = keptData.Module.Classes.Single(c => c.Name == "D");
Check(keptData.Conflicts.IsEmpty && keptClass.TypeInfo == "G1" && keptClass.Messages.SequenceEqual([new MessageMethod(7, "TestA()")])
    && keptClass.Delegations.SequenceEqual([new InterfaceDelegation("I", "Mine()")]), "the join keeps a class's type information, message methods and delegations");
foreach (var (what, otherwise) in new (string, ClassDef)[] { ("type information", described with { TypeInfo = "G2" }),
    ("message methods", described with { Messages = [new MessageMethod(8, "TestA()")] }), ("delegations", described with { Delegations = [] }) })
{
    var differing = NlibJoin.Join(host, [new("Described", describing), new("Other", Code("Other", [otherwise], [], []))]);
    Check(differing.Conflicts.SingleOrDefault() is { Part: "Other", Name: "D" }, $"a class two codes define with other {what} is a conflict: " + Names(differing.Conflicts, c => c.Part + ":" + c.Name));
}
// The module's tables (the driver draft's slice 7, Documents/architecture/native-compiler-platform-driver-draft.md, section 4):
// each entry once by what it is for, the program's first, and one for the same but different a conflict named by its kind; the
// initializers that may run on first use each once; for each failure, the program's class, else the first library's.
var tabled = host with
{
    FirstUseInitializers = ["Program.init"],
    ValueMethods = [new ValueMethod(HType.I32, "object.ToString()", "Mine()")],
    Failures = ImmutableDictionary<Failure, FailureClass>.Empty.Add(Failure.NullReference, new FailureClass("A", "Mine()")),
};
var tablePart = first with
{
    FirstUseInitializers = ["Program.init", "First.init"],
    ValueMethods = [new ValueMethod(HType.I32, "object.ToString()", "Mine()"), new ValueMethod(HType.I64, "object.ToString()", "TestB()")],
    ArrayInterfaces = [new ArrayInterface("I", [new Implementation("I.M()", "TestB()")])],
    Failures = ImmutableDictionary<Failure, FailureClass>.Empty.Add(Failure.NullReference, new FailureClass("B", "TestB()")).Add(Failure.DivideByZero, new FailureClass("B", "TestB()")),
};
var tables = NlibJoin.Join(tabled, [new("First", tablePart)], ["$free"]);
Check(tables.Conflicts.IsEmpty && string.Join(" ", tables.Module.FirstUseInitializers) == "Program.init First.init"
    && Names(tables.Module.ValueMethods, v => v.Function) == "Mine() TestB()" && tables.Module.ArrayInterfaces.Length == 1
    && tables.Module.Failures[Failure.NullReference].Class == "A" && tables.Module.Failures[Failure.DivideByZero].Class == "B",
    "the tables joined: each entry once, the program's first; for a failure the program's class, else the library's: "
    + string.Join(" ", tables.Module.FirstUseInitializers) + " | " + Names(tables.Module.ValueMethods, v => v.Function) + " | " + Names(tables.Conflicts, c => c.Name));
var clashing = NlibJoin.Join(tabled, [new("First", tablePart with { ValueMethods = [new ValueMethod(HType.I32, "object.ToString()", "TestB()")] })], ["$free"]);
Check(clashing.Conflicts.Any(c => c.Part == "First" && c.Name.StartsWith("value-method ", StringComparison.Ordinal)),
    "a library's value method for what the program's is for, but another, is a conflict: " + Names(clashing.Conflicts, c => c.Name));
// The type information of the codes' types (Documents/architecture/generics-v1-draft.md, section 12.5): unioned, one entry for one type
// kept once where the entries are equal, as only the module that declares a type writes its entry; one of another kind, global or name
// for a type joined already a conflict named type-info; a generic entry and the catch-all by their keys.
var countType = new DistinctType("Unit.TCount", HType.I32);
TypeInfoEntry integerEntry = new(HType.I32) { Kind = 1, Name = "System.Integer" };
TypeInfoEntry boxEntry = new(new ClassType("Box<T>") { TypeArguments = [new TypeParameterType("T")] }) { Kind = 7, Name = "Box<{0:d}>", TypeParameters = [new TypeParameterDef("T")] };
var typeInformed = NlibJoin.Join(tabled with { TypeInfos = [integerEntry] }, [new("First", tablePart with { TypeInfos = [integerEntry, boxEntry] }),
    new("Third", tablePart with { TypeInfos = [new TypeInfoEntry(countType) { Kind = 1, Name = "Unit.TCount" }, boxEntry] })], ["$free"]);
Check(typeInformed.Conflicts.IsEmpty && Names(typeInformed.Module.TypeInfos, e => e.Key) == "i32 class Box<T>`1 distinct Unit.TCount",
    "type information joined, each type's entry once: " + Names(typeInformed.Module.TypeInfos, e => e.Key) + " | " + Names(typeInformed.Conflicts, c => c.Name));
var misdescribed = NlibJoin.Join(tabled with { TypeInfos = [integerEntry] }, [new("First", tablePart with { TypeInfos = [integerEntry with { Kind = 2 }] })], ["$free"]);
Check(misdescribed.Conflicts.SingleOrDefault() is { Part: "First", Name: "type-info i32" } && misdescribed.Module.TypeInfos.Single().Kind == 1,
    "a library's entry for a type the program describes otherwise is a conflict: " + Names(misdescribed.Conflicts, c => c.Part + ":" + c.Name));
// A library with a prefix whose class differs from the program's of its name, each with its entry named as the class is (a twin
// unit's Awesome.Text.TGreeter beside another's): the library's class renamed apart under its prefix, its entry's type with it, the
// entry keeping the name it was written with, so both entries are kept (TO-DO-PAS "Platform: A Definition Renamed Apart Keeps Its
// Type Entry's Name").
var greeterClass = new ClassDef("Awesome.Text.TGreeter", "Root", [new Field("Tag", HType.I32)], []);
TypeInfoEntry greeterEntry = new(new ClassType("Awesome.Text.TGreeter")) { Kind = 7, Name = "Awesome.Text.TGreeter" };
var greetersApart = NlibJoin.Join(host with { Classes = host.Classes.Add(greeterClass), TypeInfos = [greeterEntry] },
    [new("VendorB", Code("VendorB", [root, greeterClass with { Fields = [] }], [], []) with { TypeInfos = [greeterEntry] }) { Prefix = "VendorB" }]);
var greeterEntries = Names(greetersApart.Module.TypeInfos, e => e.Key + "=" + e.Name);
Check(greetersApart.Conflicts.IsEmpty && Names(greetersApart.Module.Classes, c => c.Name) == "Root A Awesome.Text.TGreeter VendorB::Awesome.Text.TGreeter"
    && greeterEntries == "class Awesome.Text.TGreeter=Awesome.Text.TGreeter class VendorB::Awesome.Text.TGreeter=Awesome.Text.TGreeter",
    "a library's class renamed apart under its prefix keeps its entry's name, the program's and the library's entries both kept: " + greeterEntries + " | "
    + Names(greetersApart.Module.Classes, c => c.Name) + " | " + Names(greetersApart.Conflicts, c => c.Part + ":" + c.Name));
// "Across" slice 3 (the draft's section 5.2): the data initializers joined as the initializers are, before the program's; the
// program places what it names, an entry of its own list not added from a library, and each entry runs once.
var placing = host with
{
    Functions = host.Functions.Add(Static("Program.data", Done())),
    DataInitializers = ["Program.data"], Initializers = ["First.init", "Program.init"], Finalizers = ["Program.fin", "First.fin"],
};
var firstData = first with { Functions = first.Functions.Add(Static("First.data", Done())), DataInitializers = ["First.data"] };
var third = Code("Third", [], [Static("Third.data", Done()), Static("Third.init", Done()), Static("Third.fin", Done())], []) with
{
    DataInitializers = ["First.data", "Third.data"], Initializers = ["Third.init", "First.init"], Finalizers = ["Third.fin", "First.fin"],
};
var placed = NlibJoin.Join(placing, [new("First", firstData), new("Third", third)], ["$free"]).Module;
Check(string.Join(" ", placed.DataInitializers) == "First.data Third.data Program.data", "the libraries' data initializers before the program's, each once: " + string.Join(" ", placed.DataInitializers));
Check(string.Join(" ", placed.Initializers) == "Third.init First.init Program.init", "an initializer the program lists runs where it puts it: " + string.Join(" ", placed.Initializers));
Check(string.Join(" ", placed.Finalizers) == "Program.fin First.fin Third.fin", "a finalizer the program lists runs where it puts it, the others reversed: " + string.Join(" ", placed.Finalizers));
Check(Verifier.Verify(NlibJoin.Join(placing, [new("First", firstData)], ["$free"]).Module).IsEmpty, "a program joined with a library's data initializers verifies");
Check(string.Join(" ", NlibJoin.Join(host, [new("First", firstData) { DataInitializers = [] }], ["$free"]).Module.DataInitializers) == "",
    "a library's own list of data initializers given in place of its code's");
// The whole-program functions a code names (Module.WholeProgram; the draft's section 5.5): merged as those the frontend names.
var fromCode = NlibJoin.Join(host, [new("First", first with { WholeProgram = ["$free"] })]);
Check(fromCode.Conflicts.IsEmpty && fromCode.Module.WholeProgram.SequenceEqual(["$free"])
    && fromCode.Module.Functions.Single(f => f.Name == "$free").Body.Statements is [If { Then.Statements: [ExprStmt { Expression: Call { Function: "TestB()" } }] }, If, Return],
    "a whole-program function a library's code names is merged, and the joined module names it: " + Names(fromCode.Conflicts, c => c.Name));
var fromProgram = NlibJoin.Join(host with { WholeProgram = ["$free"] }, [new("First", first)]);
Check(fromProgram.Conflicts.IsEmpty && fromProgram.Module.WholeProgram.SequenceEqual(["$free"]) && Verifier.Verify(fromProgram.Module).IsEmpty,
    "a whole-program function the program's code names is merged, and the joined module verifies");
// "Across" slice 6 (the draft's section 8.10): C#'s program functions from each code's list, the frontend naming none, as a join
// that npas asks for, or one of .nlib files alone, has them. A program that names and defines none (Pascal's) joins the core's
// code, which lists every program function, a C# library's, which lists those it defines, and one written before the codes listed
// them, which defines one and lists none: each merged into the first code's, the later code's new tests first, and the joined
// module names each once and verifies. Without the core's list, the old library's function is compared, and is a conflict.
var pascalLike = Code("Pascal", [], [Static("Program.Main()", Done())], []) with { EntryPoint = "Program.Main()" };
var coreCode = Code("NativeCore", [], [Static("Resource", Test("CoreR()"), Done()), Static("Assembly", Test("CoreA()"), Done()), Static("CoreR()", Done()), Static("CoreA()", Done())], [])
    with { WholeProgram = ["Resource", "Assembly"] };
var listingLibrary = Code("Listing", [], [Static("Resource", Test("ListingR()"), Done()), Static("ListingR()", Done())], []) with { WholeProgram = ["Resource"] };
var unlistedLibrary = Code("Unlisted", [], [Static("Assembly", Test("UnlistedA()"), Done()), Static("UnlistedA()", Done())], []);
var csharpParts = new NlibJoinPart[] { new("NativeCore", coreCode), new("Listing", listingLibrary), new("Unlisted", unlistedLibrary) };
var fromLists = NlibJoin.Join(pascalLike, csharpParts);
bool FirstTests(Module module, string function, params string[] callees) =>
    module.Functions.Single(f => f.Name == function).Body.Statements.OfType<If>().Select(s => s.Then.Statements is [ExprStmt { Expression: Call call }] ? call.Function : "").SequenceEqual(callees);
Check(fromLists.Conflicts.IsEmpty && fromLists.Module.WholeProgram.SequenceEqual(["Resource", "Assembly"]) && FirstTests(fromLists.Module, "Resource", "ListingR()", "CoreR()")
    && FirstTests(fromLists.Module, "Assembly", "UnlistedA()", "CoreA()") && Verifier.Verify(fromLists.Module).IsEmpty,
    "C#'s program functions merged from each code's list without the frontend's, a library written before the lists among them, into a program that has none: "
    + Names(fromLists.Conflicts, c => c.Part + ":" + c.Name) + " | " + string.Join(" ", fromLists.Module.WholeProgram));
Check(NlibJoin.Join(pascalLike, [new("NativeCore", coreCode with { WholeProgram = ["Resource"] }), new("Listing", listingLibrary), new("Unlisted", unlistedLibrary)]).Conflicts.SingleOrDefault()
    is { Part: "Unlisted", Name: "Assembly" }, "a program function no code lists is compared, and an old library's other body is a conflict");
// The initialization order of a build's libraries (NlibJoin.InitializationOrder): depth first from the order given, each after
// those its code's InitializeAfter names, then its manifest's dependencies; a unit met again while it is placed is left (units that
// use each other: C's implementation uses A); a library that names none (D, as C#'s) after its dependencies; names ignore case.
NlibManifest Unit(string name, string declarations, string source, params string[] dependencies) => new()
{
    Name = name, Version = "1", LanguageId = "native-pascal", DeclarationsHash = declarations, Source = source,
    Dependencies = [.. dependencies.Select(d => new NlibDependency(d.Split('=')[0], d.Contains('=') ? d.Split('=')[1] : Hash('0')))],
};
(NlibManifest, Module) Library(NlibManifest unit, params string[] after) => (unit, Code(unit.Name, [], [], []) with { InitializeAfter = [.. after] });
var system = Library(Unit("System", Hash('1'), ""));
var unitA = Library(Unit("A", Hash('2'), "", "System", "B", "C"), "system", "B", "C");
var unitB = Library(Unit("B", Hash('3'), "", "System", "C"), "System", "c");
var unitC = Library(Unit("C", Hash('4'), "", "System", "A"), "System", "A");
var csharp = Library(Unit("D", Hash('5'), "", "B"));
(NlibManifest Manifest, Module Code)[] build = [unitA, csharp, unitC, unitB, system];
var initialization = NlibJoin.InitializationOrder(build);
Check(string.Join(" ", initialization.Select(i => build[i].Manifest.Name)) == "System C B A D",
    "the libraries in the order of their uses clauses, units that use each other once each: " + string.Join(" ", initialization.Select(i => build[i].Manifest.Name)));
// A unit reached only through units that use each other, which its manifest names (S's implementation uses R, whose implementation
// uses X, whose interface uses S): placed by the uses clauses alone, X after S, as Pascal starts them from R.
var cycleR = Library(Unit("R", Hash('a'), "", "System", "S", "X", "L"), "System", "S", "X");
var cycleS = Library(Unit("S", Hash('b'), "", "System", "L", "R", "X"), "System", "L", "R");
var cycleX = Library(Unit("X", Hash('c'), "", "System", "S", "L", "R"), "System", "S", "L");
var cycleL = Library(Unit("L", Hash('d'), "", "System"), "System");
(NlibManifest Manifest, Module Code)[] cycle = [cycleR, cycleX, cycleL, cycleS, system];
var cycleOrder = string.Join(" ", NlibJoin.InitializationOrder(cycle).Select(i => cycle[i].Manifest.Name));
Check(cycleOrder == "System L S X R", "a unit its manifest names only through units that use each other placed by the uses clauses, after the unit it uses: " + cycleOrder);
// Units of one name from two modules: each naming library's the one whose declarations' hash or source hash its manifest records.
var unitU1 = Library(Unit("U", Hash('6'), Hash('7')));
var unitU2 = Library(Unit("U", Hash('8'), ""));
var unitX = Library(Unit("X", Hash('9'), "", "U=" + Hash('8')), "U");
var unitY = Library(Unit("Y", Hash('a'), "", "U=" + Hash('7')), "U");
(NlibManifest Manifest, Module Code)[] twins = [unitX, unitY, unitU1, unitU2];
var twinOrder = NlibJoin.InitializationOrder(twins);
Check(string.Join(" ", twinOrder) == "3 0 2 1", "a unit of a name two modules have is the one whose hash the naming unit records: " + string.Join(" ", twinOrder));
Check(NlibJoin.InitializationOrder([]).IsEmpty && NlibJoin.InitializationOrder([unitC]).SequenceEqual([0]), "no libraries, none; a library naming one not in the build, itself");
// A C# library built against two units of one name records each as Prefix::Name with its hash (the draft's section 6.12, question
// 8's answer (a)), and comes after each, the one of that name whose hash it records.
var prefixedClient = Library(Unit("Z", Hash('b'), "", "VendorA::U=" + Hash('6'), "VendorB::U=" + Hash('8')));
(NlibManifest Manifest, Module Code)[] prefixedBuild = [prefixedClient, unitU1, unitU2];
var prefixedOrder = NlibJoin.InitializationOrder(prefixedBuild);
Check(string.Join(" ", prefixedOrder) == "1 2 0", "a library's dependency recorded as Prefix::Name comes before it, by its name and hash: " + string.Join(" ", prefixedOrder));

// "Across" slice 5 (Documents/architecture/pascal-csharp-across-draft.md, section 7.10): the values' root (C#'s System.Object, which the
// core's code names so) is the joined module's root whichever code names it, every other root rebased onto it (Pascal's TObject); the
// root methods of every code joined, each once by its class and role, another for the same a conflict; a rebased root's ToString and
// GetHashCode override the values' root's, its Equals of a class parameter through an adapter that gives false for an object of another
// hierarchy; and a class's implementations completed from its base's where two roots are joined. The interface finder's tests are gone
// with the finder (the object model's part 3).
Function Virtual(string name, string owner, HType result, params Parameter[] more) =>
    new(name, FunctionKind.Virtual, owner, [new Parameter("this", new ClassType(owner)), .. more], result, [], Block.Of(new Return(new Default(result))));
var valuesCode = Code("Core", [new ClassDef("object", null, [], [])],
    [Virtual("object.ToString()", "object", HType.String), Virtual("object.Equals(object)", "object", HType.Bool, new Parameter("obj", HType.Object)),
        Virtual("object.GetHashCode()", "object", HType.I32)], []) with
{
    SourceLanguage = "native-csharp", RootClass = "object", ValuesRoot = true, Capabilities = [Capabilities.Strings, Capabilities.VirtualDispatch],
    RootMethods = [new RootMethod("object", RootRoles.ToStringMethod, "object.ToString()"), new RootMethod("object", RootRoles.EqualsMethod, "object.Equals(object)"),
        new RootMethod("object", RootRoles.GetHashCodeMethod, "object.GetHashCode()")],
};
var tObject = new ClassType("System.TObject");
var pascalSystem = Code("System", [new ClassDef("System.TObject", null, [], []), new ClassDef("System.TShape", "System.TObject", [], [])],
    [Virtual("System.TObject.ToString", "System.TObject", HType.String), Virtual("System.TObject.Equals", "System.TObject", HType.Bool, new Parameter("Obj", tObject)),
        Virtual("System.TObject.GetHashCode", "System.TObject", HType.I32),
        new Function("System.TObject.Free", FunctionKind.Instance, "System.TObject", [new Parameter("Self", tObject)], HType.Void, [], Block.Of(new Free(new ParamRef("Self")) { InstanceOnly = true }))], []) with
{
    SourceLanguage = "native-pascal", RootClass = "System.TObject", Capabilities = [Capabilities.Strings, Capabilities.VirtualDispatch, Capabilities.OwnershipFree],
    RootMethods = [new RootMethod("System.TObject", RootRoles.ToStringMethod, "System.TObject.ToString"), new RootMethod("System.TObject", RootRoles.EqualsMethod, "System.TObject.Equals"),
        new RootMethod("System.TObject", RootRoles.GetHashCodeMethod, "System.TObject.GetHashCode"), new RootMethod("System.TObject", RootRoles.Free, "System.TObject.Free")],
};
var csharpProgram = Code("Program", [new ClassDef("Program.Circle", "System.TShape", [], [])], [], []) with { SourceLanguage = "native-csharp" };
foreach (var order in new[] { new[] { "Core", "System" }, ["System", "Core"] })
{
    var rebased = NlibJoin.Join(csharpProgram, [.. order.Select(n => new NlibJoinPart(n, n == "Core" ? valuesCode : pascalSystem))]);
    var r = rebased.Module;
    var function = r.Functions.ToDictionary(f => f.Name);
    var adapter = function.GetValueOrDefault("System.TObject.$root.System.TObject.Equals");
    Check(rebased.Conflicts.IsEmpty && r.RootClass == "object" && r.ValuesRoot && r.Classes.Single(c => c.Name == "System.TObject").Base == "object"
        && function["System.TObject.ToString"].Overrides == "object.ToString()" && function["System.TObject.GetHashCode"].Overrides == "object.GetHashCode()"
        && function["System.TObject.Equals"].Overrides is null && adapter is { Kind: FunctionKind.Virtual, Owner: "System.TObject", Overrides: "object.Equals(object)" }
        && adapter.Parameters is [{ Type: ClassType { Name: "System.TObject" } }, { Type: ObjectType }] && r.RootMethods.Length == 7,
        $"the values' root is the joined root, parts {string.Join(", ", order)}; TObject rebased onto it, its ToString and GetHashCode overriding object's, its Equals through an adapter: "
        + HnirText.Write(r with { Functions = [.. r.Functions.Where(f => f.Name.Contains("$root", StringComparison.Ordinal))] }));
    Check(Verifier.Verify(r).IsEmpty, "the rebased module verifies: " + string.Join("; ", Verifier.Verify(r)));
}
var adapterText = HnirText.Write(NlibJoin.Join(csharpProgram, [new("Core", valuesCode), new("System", pascalSystem)]).Module, new HnirTextOptions { Spans = false });
Check(adapterText.Contains("if (((obj == (null)null) || (obj is System.TObject)))", StringComparison.Ordinal) || adapterText.Contains("System.TObject.$root.System.TObject.Equals", StringComparison.Ordinal),
    "the adapter tests its argument against the rebased root");
var equalsCaller = pascalSystem with
{
    Functions = pascalSystem.Functions.Add(new Function("System.CompareObjs", FunctionKind.Static, null,
        [new Parameter("A", tObject), new Parameter("B", tObject)], HType.Bool, [],
        Block.Of(new Return(new VirtualCall("System.TObject.Equals", [new ParamRef("A"), new ParamRef("B")]))))),
};
var redirected = NlibJoin.Join(csharpProgram, [new("Core", valuesCode), new("System", equalsCaller)]).Module;
var redirectedCaller = redirected.Functions.Single(f => f.Name == "System.CompareObjs");
var redirectedAdapter = redirected.Functions.Single(f => f.Name == "System.TObject.$root.System.TObject.Equals");
Check(redirectedCaller.Body.Statements is [Return { Value: VirtualCall { Function: "object.Equals(object)" } }]
    && HnirText.Write(redirected with { Functions = [redirectedAdapter] }).Contains("System.TObject.Equals", StringComparison.Ordinal)
    && Verifier.Verify(redirected).IsEmpty,
    "virtual calls to an adapted rebased-root method redirect to the values' root slot outside the adapter and verify: "
    + string.Join("; ", Verifier.Verify(redirected)));
// A Pascal program joining C# code (slice 6): the part's values' root is the root, the program's rebased onto it.
var pascalProgram = NlibJoin.Join(pascalSystem, [new("Core", valuesCode)]).Module;
Check(pascalProgram.RootClass == "object" && pascalProgram.Classes.Single(c => c.Name == "System.TObject").Base == "object" && Verifier.Verify(pascalProgram).IsEmpty,
    "a program whose root is not the values' root joining one that is: rebased onto it: " + string.Join("; ", Verifier.Verify(pascalProgram)));
// No values' root: as before, the program's root kept, no root rebased.
var noValues = NlibJoin.Join(pascalSystem, [new("Other", pascalSystem with { Name = "Other" })]).Module;
Check(noValues.RootClass == "System.TObject" && !noValues.ValuesRoot && noValues.Classes.Single(c => c.Name == "System.TObject").Base is null && noValues.RootMethods.Length == 4,
    "without a values' root, the program's root kept, nothing rebased, the root methods once each");
// A rebased root that names no roles (a Pascal unit built before the Pascal part): rebased, nothing overridden, no adapter.
var roleless = NlibJoin.Join(csharpProgram, [new("Core", valuesCode), new("System", pascalSystem with { RootMethods = [] })]).Module;
Check(roleless.Classes.Single(c => c.Name == "System.TObject").Base == "object" && roleless.Functions.All(f => !f.Name.Contains("$root", StringComparison.Ordinal))
    && roleless.Functions.Single(f => f.Name == "System.TObject.ToString").Overrides is null && Verifier.Verify(roleless).IsEmpty,
    "a rebased root without root methods: rebased, nothing overridden: " + string.Join("; ", Verifier.Verify(roleless)));
// Another function for a class's role than a code joined before named: a conflict named by its kind.
var otherRole = pascalSystem with
{
    Name = "System2", Functions = [.. pascalSystem.Functions, Virtual("System.TObject.Describe", "System.TObject", HType.String)],
    RootMethods = [new RootMethod("System.TObject", RootRoles.ToStringMethod, "System.TObject.Describe")],
};
Check(NlibJoin.Join(csharpProgram, [new("Core", valuesCode), new("System", pascalSystem), new("System2", otherRole)]).Conflicts.Any(c => c.Part == "System2" && c.Name == "root-method System.TObject ToString"),
    "another function for a class's role is a conflict");
// A class's implementations completed from its base's (the draft's section 7.8): the C# class lists only what its own methods implement;
// its Pascal base's code has the rest, through two levels, an interface's base's methods too.
var iInterface = new InterfaceType("System.IInterface");
var iShape = new InterfaceType("Shapes.IShape");
var counted = pascalSystem with
{
    Classes = [.. pascalSystem.Classes, new ClassDef("System.TInterfacedObject", "System.TObject", [], ["System.IInterface"])
        { Implementations = [new Implementation("System.IInterface._AddRef", "System.TInterfacedObject.$intf._AddRef")] },
        new ClassDef("Shapes.TMid", "System.TInterfacedObject", [], [])],
    Interfaces = [new InterfaceDef("System.IInterface", ["System.IInterface._AddRef"]), new InterfaceDef("Shapes.IShape", ["Shapes.IShape.Area"]) { Bases = [iInterface], Guid = "A1B2C3D4-0001-0002-0304-050607080910" }],
    Functions = [.. pascalSystem.Functions,
        new Function("System.IInterface._AddRef", FunctionKind.Virtual, "System.IInterface", [new Parameter("this", iInterface)], HType.I32, [], Block.Of()) { IsAbstract = true },
        new Function("Shapes.IShape.Area", FunctionKind.Virtual, "Shapes.IShape", [new Parameter("this", iShape)], HType.F64, [], Block.Of()) { IsAbstract = true },
        new Function("System.TInterfacedObject.$intf._AddRef", FunctionKind.Instance, "System.TInterfacedObject", [new Parameter("Self", new ClassType("System.TInterfacedObject"))], HType.I32, [],
            Block.Of(new Return(new Const(1, HType.I32))))],
};
var circle = new ClassDef("Program.Circle", "Shapes.TMid", [], ["Shapes.IShape"]) { Implementations = [new Implementation("Shapes.IShape.Area", "Program.Circle.Area()")] };
var implementing = csharpProgram with
{
    Classes = [circle, new ClassDef("Program.Ring", "Program.Circle", [], [])],
    Functions = [new Function("Program.Circle.Area()", FunctionKind.Instance, "Program.Circle", [new Parameter("this", new ClassType("Program.Circle"))], HType.F64, [],
        Block.Of(new Return(new Const(2.0, HType.F64))))],
};
var completed = NlibJoin.Join(implementing, [new("Core", valuesCode), new("System", counted)]).Module;
var circleJoined = completed.Classes.Single(c => c.Name == "Program.Circle");
Check(circleJoined.Implementations.Any(i => i.InterfaceMethod == "System.IInterface._AddRef" && i.Function == "System.TInterfacedObject.$intf._AddRef")
    && circleJoined.Implementations.Any(i => i.InterfaceMethod == "Shapes.IShape.Area" && i.Function == "Program.Circle.Area()")
    && completed.Classes.Single(c => c.Name == "Shapes.TMid").Implementations.Length == 1 && completed.Classes.Single(c => c.Name == "Program.Ring").Implementations.Length == 2,
    "a class's implementations completed from its base's, through two levels: " + string.Join(", ", circleJoined.Implementations.Select(i => i.InterfaceMethod + "=" + i.Function)));
Check(Verifier.Verify(completed).IsEmpty, "the module with its implementations completed verifies: " + string.Join("; ", Verifier.Verify(completed)));
// The interface finder is gone (the object model's part 3, Documents/architecture/object-model-v1-draft.md, section 4.8): an interface is
// found by its GUID through the classes' descriptors, for a class of any language, so a join of a C# class that lists a Pascal interface
// with a GUID writes nothing for it, every function of the joined module the program's or a part's but the rebase's adapters.
var givenFunctions = implementing.Functions.Concat(valuesCode.Functions).Concat(counted.Functions).Select(f => f.Name).ToHashSet(StringComparer.Ordinal);
var madeByJoin = completed.Functions.Where(f => !givenFunctions.Contains(f.Name)).Select(f => f.Name).ToList();
Check(madeByJoin.All(name => name.Contains(".$root.", StringComparison.Ordinal)) && !HnirText.Write(completed).Contains("interface-finder", StringComparison.Ordinal),
    "a join writes nothing to find an interface by its GUID, no finder and no test: made by the join " + string.Join(", ", madeByJoin));

// 10. The declarations (NlibDeclarations, format 3.0; the "Across" draft's slice 2, section 4): every record with
// every field set reads back as written, in the order written, and writes again to the same bytes; the listing shows what each
// language needs to use another's; every truncation, and every changed bit that does not read, is InvalidDataException.
var counter = new ClassType("Awesome.Text.TCounter");
var color = new EnumType("Awesome.Text.TColor", (PrimitiveType)HType.U8);
ImmutableArray<NlibType> declared =
[
    new(NlibTypeKind.Enum, "Awesome.Text", "TColor", "Awesome.Text.TColor", NlibModifiers.None)
    {
        Underlying = HType.U8,
        Members = [new(NlibMemberKind.Constant, "Red", "", NlibModifiers.Static, color) { Value = (byte)0 }, new(NlibMemberKind.Constant, "Blue", "", NlibModifiers.Static, color) { Value = (byte)4 }],
    },
    new(NlibTypeKind.Struct, "Awesome.Text", "TPair", "Awesome.Text.TPair", NlibModifiers.None)
    {
        Members = [new(NlibMemberKind.Field, "Key", "Awesome.Text.TPair.Key", NlibModifiers.None, HType.I32), new(NlibMemberKind.Field, "", "Awesome.Text.TPair.$pad", NlibModifiers.None, HType.I32)],
    },
    new(NlibTypeKind.Class, "Awesome.Text", "TCounter", "Awesome.Text.TCounter", NlibModifiers.None)
    {
        TypeParameters = [new("T", ["class", "new()"])],
        Base = new ClassType("System.TObject"),
        Interfaces = [new InterfaceType("Awesome.Text.ICounted")],
        Members =
        [
            new(NlibMemberKind.Constructor, "Create", "Awesome.Text.TCounter.Create(i32)", NlibModifiers.None, HType.Void)
                { Parameters = [new("Start", HType.I32, NlibPassing.Value) { HasDefault = true, Default = 1 }], Maker = "$make.Awesome.Text.TCounter.Create(i32)" },
            new(NlibMemberKind.Property, "Count", "", NlibModifiers.Published, HType.I32)
                { Accessors = ["Awesome.Text.TCounter.FCount", "Awesome.Text.TCounter.SetCount(i32)"], FieldAccessors = NlibFieldAccessors.Get },
            new(NlibMemberKind.Property, "Items", "", NlibModifiers.Default, HType.String)
                { Parameters = [new("Index", HType.I32, NlibPassing.Value)], Accessors = ["Awesome.Text.TCounter.GetItem(i32, i32)", ""], Index = 2 },
            new(NlibMemberKind.Method, "Add", "Awesome.Text.TCounter.Add(f64, string, decimal, i32[])", NlibModifiers.Virtual, HType.Bool)
            {
                Parameters =
                [
                    new("Amount", HType.F64, NlibPassing.In) { HasDefault = true, Default = 0.5 },
                    new("Name", HType.String, NlibPassing.Value) { HasDefault = true },
                    new("Price", new StructType("System.Decimal"), NlibPassing.Value) { HasDefault = true, Default = 1.25m },
                    new("Rest", new ArrayType(HType.I32), NlibPassing.Value) { Params = true },
                ],
            },
            new(NlibMemberKind.Method, "Take", "Awesome.Text.TCounter.Take(i32&)", NlibModifiers.None, HType.Void)
                { Parameters = [new("Taken", HType.I32, NlibPassing.Out)], Only = new("native-pascal", "a routine of an untyped parameter") },
        ],
    },
    new(NlibTypeKind.Struct, "Awesome.Text", "TColors", "Awesome.Text.TColors", NlibModifiers.None) { Only = new("native-pascal", "a set of TColor") },
    // An interface's GUID (format 5.0; "Across" slice 5, the draft's section 7.3).
    new(NlibTypeKind.Interface, "Awesome.Text", "ICounted", "Awesome.Text.ICounted", NlibModifiers.None)
    {
        Guid = "A1B2C3D4-0001-0002-0304-050607080910",
        Members = [new(NlibMemberKind.Method, "Count", "Awesome.Text.ICounted.Count", NlibModifiers.Abstract, HType.I32)],
    },
    new(NlibTypeKind.Unit, "Awesome.Text", "Unit", "", NlibModifiers.Static)
    {
        Members =
        [
            new(NlibMemberKind.Constant, "Limit", "", NlibModifiers.Static, HType.String) { Value = "ten" },
            new(NlibMemberKind.Field, "Total", "Awesome.Text.Total", NlibModifiers.Static, HType.I64),
            new(NlibMemberKind.Method, "Paint", "Awesome.Text.Paint(u8, char)", NlibModifiers.Static, HType.Void)
                { Parameters = [new("Color", color, NlibPassing.Value) { HasDefault = true, Default = (byte)4 }, new("Mark", HType.Char, NlibPassing.Ref)] },
        ],
    },
];
var declarations = NlibDeclarations.Write(declared);
var readBack = NlibDeclarations.Read(declarations);
Check(Deep(readBack) == Deep(declared), "the declarations read back as written, every field: " + Deep(readBack));
Check(NlibDeclarations.Write(readBack).AsSpan().SequenceEqual(declarations), "the declarations read back write again to the same bytes");
var declaredListing = NlibDeclarations.Listing(readBack);
Check(string.Join(" ", readBack.Select(t => t.Name)) == "TColor TPair TCounter TColors ICounted Unit"
    && string.Join(" ", readBack[2].Members.Select(m => m.Name)) == "Create Count Items Add Take", "the types and members are in the order written");
foreach (var line in new[]
{
    "enum Awesome.Text.TColor : u8  [Awesome.Text.TColor]",
    "    static constant Blue: Awesome.Text.TColor = 4  []",
    "    field (unnamed): i32  [Awesome.Text.TPair.$pad]",
    "class Awesome.Text.TCounter<T : class new()> : System.TObject, Awesome.Text.ICounted  [Awesome.Text.TCounter]",
    "    constructor Create(i32 Start = 1): void  [Awesome.Text.TCounter.Create(i32); maker $make.Awesome.Text.TCounter.Create(i32)]",
    "    published property Count: i32  [field Awesome.Text.TCounter.FCount | Awesome.Text.TCounter.SetCount(i32)]",
    "    default property Items(i32 Index): string index 2  [Awesome.Text.TCounter.GetItem(i32, i32)]",
    "    virtual method Add(in f64 Amount = 0.5, string Name = default, System.Decimal Price = 1.25, params i32[] Rest): bool  [Awesome.Text.TCounter.Add(f64, string, decimal, i32[])]",
    "    method Take(out i32 Taken): void (only native-pascal: a routine of an untyped parameter)  [Awesome.Text.TCounter.Take(i32&)]",
    "struct Awesome.Text.TColors (only native-pascal: a set of TColor)  [Awesome.Text.TColors]",
    "interface Awesome.Text.ICounted guid A1B2C3D4-0001-0002-0304-050607080910  [Awesome.Text.ICounted]",
    "static unit Awesome.Text.Unit  []",
    "    static constant Limit: string = \"ten\"  []",
    "    static method Paint(Awesome.Text.TColor Color = 4, ref char Mark): void  [Awesome.Text.Paint(u8, char)]",
})
    Check(declaredListing.Contains(line + "\n", StringComparison.Ordinal), $"the listing has [{line}]: " + declaredListing);
// A declaration as format 2 wrote it, with none of format 3's fields set, reads back with them unset.
ImmutableArray<NlibType> plain = [new(NlibTypeKind.Class, "Awesome", "Awesome", "Awesome", NlibModifiers.Static)
    { Members = [new(NlibMemberKind.Method, "Run", "Awesome.Run(i32)", NlibModifiers.Static, HType.Void) { Parameters = [new("N", HType.I32, NlibPassing.Ref)] }] }];
Check(Deep(NlibDeclarations.Read(NlibDeclarations.Write(plain))) == Deep(plain) && NlibDeclarations.Read(NlibDeclarations.Write(plain))[0].Members[0] is { Maker: "", Only: null, Index: null, FieldAccessors: NlibFieldAccessors.None }
    && NlibDeclarations.Read(NlibDeclarations.Write(plain))[0].Members[0].Parameters[0] is { HasDefault: false, Params: false, Default: null }
    && NlibDeclarations.Read(NlibDeclarations.Write(plain))[0].Guid is null, "a declaration without format 3's and format 5's fields reads back without them");
var declarationTruncations = new List<string>();
for (int length = 0; length < declarations.Length; length++)
    if (DeclarationsOutcome(declarations[..length]) != "refused") declarationTruncations.Add($"{length} bytes: {DeclarationsOutcome(declarations[..length])}");
Check(declarationTruncations.Count == 0, $"every truncation of the declarations' {declarations.Length} bytes is InvalidDataException" + (declarationTruncations.Count == 0 ? "" : ": " + string.Join("; ", declarationTruncations.Take(5))));
var (declarationsRead, declarationsRefused, declarationCrashes) = (0, 0, new List<string>());
for (int i = 0; i < declarations.Length; i++)
    foreach (var bit in new byte[] { 0x01, 0x80 })
    {
        var damaged = (byte[])declarations.Clone();
        damaged[i] ^= bit;
        var outcome = DeclarationsOutcome(damaged);
        if (outcome == "read") declarationsRead++;
        else if (outcome == "refused") declarationsRefused++;
        else declarationCrashes.Add($"{i}^{bit:x2}: {outcome}");
    }
Check(declarationCrashes.Count == 0, $"each changed bit of the declarations reads ({declarationsRead}) or is InvalidDataException ({declarationsRefused}), nothing else"
    + (declarationCrashes.Count == 0 ? "" : ": " + string.Join("; ", declarationCrashes.Take(5))));
Check(DeclarationsOutcome([.. declarations, 0]) == "refused", "a byte after the declarations' end is InvalidDataException");
// A distinct type (format 6.0; the across draft's section 6.14): Pascal's ByteBool, its integer i8, HNIR's EnumType of its name in its
// members' types, with its two conversions: written as the last kind, 6, read back as written, written again to the same bytes, and listed.
var byteBool = new EnumType("System.ByteBool", (PrimitiveType)HType.I8);
ImmutableArray<NlibType> distinct =
[
    new(NlibTypeKind.Distinct, "System", "ByteBool", "System.ByteBool", NlibModifiers.None)
    {
        Underlying = HType.I8,
        Members =
        [
            new(NlibMemberKind.Conversion, "op_Implicit", "System.ByteBool.$toBoolean", NlibModifiers.Static, HType.Bool) { Parameters = [new("Value", byteBool, NlibPassing.Value)] },
            new(NlibMemberKind.Conversion, "op_Implicit", "System.ByteBool.$ofBoolean", NlibModifiers.Static, byteBool) { Parameters = [new("Value", HType.Bool, NlibPassing.Value)] },
        ],
    },
];
var distinctBytes = NlibDeclarations.Write(distinct);
var distinctRead = NlibDeclarations.Read(distinctBytes);
var distinctReader = new HnirBinary.Reader(distinctBytes);
var (distinctCount, distinctKind) = (distinctReader.Int(), distinctReader.Int());
var distinctListing = NlibDeclarations.Listing(distinctRead);
Check((int)NlibTypeKind.Distinct == 6 && distinctCount == 1 && distinctKind == 6 && Deep(distinctRead) == Deep(distinct)
    && NlibDeclarations.Write(distinctRead).AsSpan().SequenceEqual(distinctBytes)
    && distinctListing == "distinct System.ByteBool : i8  [System.ByteBool]\n    static conversion op_Implicit(System.ByteBool Value): bool  [System.ByteBool.$toBoolean]\n"
        + "    static conversion op_Implicit(bool Value): System.ByteBool  [System.ByteBool.$ofBoolean]\n",
    $"a distinct type is the last kind ({distinctKind}), read back as written, written again to the same bytes, and listed with its integer and its conversions:\n" + distinctListing);
// A .NET type whose values are an HNIR type of their own, as the native core declares String and the primitive types (Documents/architecture/
// pascal-csharp-across-draft.md, 8.10, the block after its list): that HNIR type as its Underlying, in format 6's records, read back as written.
ImmutableArray<NlibType> valueTypes =
[
    new(NlibTypeKind.Class, "System", "String", "System.String", NlibModifiers.Sealed) { Underlying = HType.String },
    new(NlibTypeKind.Struct, "System", "Int32", "System.Int32", NlibModifiers.ReadOnly) { Underlying = HType.I32 },
];
var valueTypesBytes = NlibDeclarations.Write(valueTypes);
var valueTypesRead = NlibDeclarations.Read(valueTypesBytes);
var valueTypesListing = NlibDeclarations.Listing(valueTypesRead);
Check(Deep(valueTypesRead) == Deep(valueTypes) && NlibDeclarations.Write(valueTypesRead).AsSpan().SequenceEqual(valueTypesBytes)
    && valueTypesListing == "sealed class System.String : string  [System.String]\nreadonly struct System.Int32 : i32  [System.Int32]\n",
    "a class and a struct whose values are an HNIR type of their own carry it as their underlying type, read back as written and listed:\n" + valueTypesListing);
// Counted class modifier round-trips and lists cleanly (gui-framework-v1.md, Prereq P1).
ImmutableArray<NlibType> countedTypes = [new(NlibTypeKind.Class, "Demo", "Font", "Demo.Font", NlibModifiers.Sealed | NlibModifiers.Counted)];
var countedBytes = NlibDeclarations.Write(countedTypes);
var countedRead = NlibDeclarations.Read(countedBytes);
var countedListing = NlibDeclarations.Listing(countedRead);
Check(Deep(countedRead) == Deep(countedTypes) && NlibDeclarations.Write(countedRead).AsSpan().SequenceEqual(countedBytes)
    && countedListing == "sealed counted class Demo.Font  [Demo.Font]\n",
    "a counted class declaration round-trips and lists its counted modifier:\n" + countedListing);
// Values a format 6 reader refuses: a kind of type, a modifier and a passing the format does not define.
Check(DeclarationsOutcome(NlibDeclarations.Write([declared[1] with { Kind = (NlibTypeKind)7 }])) == "refused"
    && DeclarationsOutcome(NlibDeclarations.Write([declared[1] with { Modifiers = (NlibModifiers)1024 }])) == "refused"
    && DeclarationsOutcome(NlibDeclarations.Write([declared[5] with { Members = [declared[5].Members[2] with { Parameters = [new("Color", color, (NlibPassing)4)] }] }])) == "refused",
    "a kind, a modifier or a passing format 6 does not define is InvalidDataException");

// 11. A library read once for a build (NlibLibrary, LibrarySet; the driver draft's slice 4, Documents/architecture/
// native-compiler-platform-driver-draft.md, section 4): its manifest, table and sections as the reader's, a damaged section
// refused when asked for, in the reader's words; and, served on its thread, NlibReader.Open of a path the set was given gives
// the library read without opening the file again, or throws again what reading it threw, its kind and its words; outside the
// serving, the file is opened.
var libraryPath = Path.Combine(AppContext.BaseDirectory, "library.nlib");
File.WriteAllBytes(libraryPath, written.Bytes);
var libraryDamagedPath = Path.Combine(AppContext.BaseDirectory, "library-damaged.nlib");
File.WriteAllBytes(libraryDamagedPath, [.. written.Bytes[..^1], (byte)(written.Bytes[^1] ^ 1)]);
var libraryMissingPath = Path.Combine(AppContext.BaseDirectory, "library-missing.nlib");
var opens = new List<string>();
NlibReader.FileOpened = opened => opens.Add(opened);
var library = NlibLibrary.Read(libraryPath);
Check(Show(library.Manifest) == Show(written.Manifest) && library.Entries.Length == Sections().Count + 1 && library.FormatMinor == Nlib.FormatMinor
    && Sections().All(s => library.Section(s.Kind, s.Owner) is { } bytes && bytes.AsSpan().SequenceEqual(s.Bytes)) && library.Section("tables") is null
    && library.ModuleName == "Words" && opens.Count == 1,
    "a library read once: its manifest, table and sections as the reader's, its module its manifest's name");
string SectionOutcome(NlibLibrary read, string kind, string owner)
{
    try
    {
        read.Section(kind, owner);
        return "read";
    }
    catch (NlibException e)
    {
        return e.Problem + ": " + e.Message;
    }
}
var libraryDamaged = NlibLibrary.Read(libraryDamagedPath);
Check(SectionOutcome(libraryDamaged, Nlib.View, "native-csharp") == "read"
    && SectionOutcome(libraryDamaged, Nlib.Code, Nlib.Platform) == $"Damaged: '{libraryDamagedPath}' is damaged: its code section (platform) does not match its hash",
    "a library whose code is damaged is read, its code refused when asked for, in the reader's words: " + SectionOutcome(libraryDamaged, Nlib.Code, Nlib.Platform));
string OpenOutcome(string opened)
{
    try
    {
        using var reader = NlibReader.Open(opened);
        return reader.Manifest.Name + ", " + reader.Section(Nlib.View, "native-csharp")?.Length;
    }
    catch (Exception e) when (e is NlibException or IOException)
    {
        return e.GetType().Name + ": " + e.Message;
    }
}
var unserved = new[] { libraryPath, libraryMissingPath }.Select(OpenOutcome).ToList();
var libraryTwice = LibrarySet.Read([libraryPath, libraryMissingPath, libraryPath], ImmutableHashSet.Create("exceptions", "atomics"));
opens.Clear();
List<string> served;
using (libraryTwice.Serve()) served = [.. new[] { libraryPath, libraryMissingPath }.Select(OpenOutcome)];
var afterServing = OpenOutcome(libraryPath);
Check(served.SequenceEqual(unserved) && opens.Count == 1 && afterServing == unserved[0] && libraryTwice.Paths.Length == 3 && libraryTwice.Libraries.Length == 1
    && libraryTwice.Refusals.Select(r => r.Problem).SequenceEqual([LibraryProblem.NotFound, LibraryProblem.Twin]),
    $"served, a library read is opened as read, and one not found is not found, as unserved; the file opened again only after: {string.Join(" | ", served)}"
    + $" (unserved: {string.Join(" | ", unserved)}; after: {afterServing}); opened {opens.Count}; refused {string.Join(", ", libraryTwice.Refusals.Select(r => r.Problem))}");

// The libraries' dependencies that a build does not name, found in folders (LibrarySet.Read with LibraryFolder; the driver draft's
// slice 6, section 2.4, item 4; the "Across" draft's section 6.4): by name and either hash, in the folders' order, from the folder's
// module, each before the library that needs it and after those it needs; a library of the name the build has with another hash
// leaves nothing to look for; a library named from a folder that names a module is from it; what is not found is left to the
// frontend; each folder's manifests read once; and a found library served by its path.
var searchRoot = Path.Combine(AppContext.BaseDirectory, "search");
if (Directory.Exists(searchRoot)) Directory.Delete(searchRoot, true);
string SearchFolder(string name) => Directory.CreateDirectory(Path.Combine(searchRoot, name)).FullName;
var (rtlFolder, otherFolder, userFolder) = (SearchFolder("rtl"), SearchFolder("other"), SearchFolder("user"));
NlibManifest Placed(string folder, string name, string declarations, string source, params NlibDependency[] dependencies)
{
    var placedWritten = Nlib.Write(new NlibManifest { Name = name, Version = "1", LanguageId = "native-pascal", Source = source, Dependencies = [.. dependencies] },
        [new(Nlib.Declarations, Nlib.Platform, B(declarations)), new(Nlib.Code, Nlib.Platform, B("the code of " + name))]);
    File.WriteAllBytes(Path.Combine(folder, name + ".nlib"), placedWritten.Bytes);
    return placedWritten.Manifest;
}
var foundSystem = Placed(rtlFolder, "System", "system's declarations", Hash('1'));
var foundUtils = Placed(rtlFolder, "System.Utils", "utils' declarations", "", new NlibDependency("System", foundSystem.DeclarationsHash), new NlibDependency("System.Extra", Hash('2')));
var foundExtra = Placed(rtlFolder, "System.Extra", "extra's declarations", Hash('2'), new NlibDependency("system", Hash('1')), new NlibDependency("System.Utils", foundUtils.DeclarationsHash));
var shadowUtils = Placed(otherFolder, "System.Utils", "utils' declarations", "", new NlibDependency("System", foundSystem.DeclarationsHash));
var userUnit = Placed(userFolder, "Shapes", "shapes' declarations", Hash('3'), new NlibDependency("System.Utils", foundUtils.DeclarationsHash), new NlibDependency("NativeCore", Hash('4')));
var userClient = Placed(userFolder, "Client", "client's declarations", "", new NlibDependency("Shapes", Hash('3')));
string Listed(LibrarySet set) => string.Join(" ", set.Libraries.Select(l => l.Manifest.Name + (l.Module is null ? "" : "@" + l.Module)));
var searchOpens = new List<string>();
NlibReader.FileOpened = opened => searchOpens.Add(opened);
var searched = LibrarySet.Read([(Path.Combine(userFolder, "Client.nlib"), null), (Path.Combine(userFolder, "Shapes.nlib"), null)], null,
    [new LibraryFolder(rtlFolder, "NativePascal"), new LibraryFolder(otherFolder)]);
var rtlOpens = searchOpens.Count(o => o.StartsWith(rtlFolder, StringComparison.OrdinalIgnoreCase));
var otherOpens = searchOpens.Count(o => o.StartsWith(otherFolder, StringComparison.OrdinalIgnoreCase));
Check(Listed(searched) == "Client System@NativePascal System.Extra@NativePascal System.Utils@NativePascal Shapes" && searched.Refusals.IsEmpty
    && searched.Paths.Length == 5 && rtlOpens == 3 + 3 && otherOpens == 1,
    "a library's dependencies found in the first folder that has them, by the declarations' hash or the source hash and their names ignoring case, from its module,"
    + $" before the library that needs them and after those they need; units that use each other once each; one found nowhere left: {Listed(searched)};"
    + $" each folder's manifests read once, and each library found read whole: {rtlOpens} and {otherOpens} opened");
using (searched.Serve())
{
    searchOpens.Clear();
    using var servedReader = NlibReader.Open(Path.Combine(rtlFolder, "System.nlib"));
    Check(servedReader.Manifest.Name == "System" && searchOpens.Count == 0, "a library found in a folder is served by its path, its file not opened again");
}
var preferred = LibrarySet.Read([(Path.Combine(userFolder, "Shapes.nlib"), null)], null, [new LibraryFolder(otherFolder), new LibraryFolder(rtlFolder, "NativePascal")]);
Check(Listed(preferred) == "System@NativePascal System.Utils Shapes",
    "the folders in their order: a dependency found in the first that has it, from that folder's module (none: its manifest's name): " + Listed(preferred));
var namedSystem = Placed(userFolder, "System", "another system's declarations", "");
var namedFirst = LibrarySet.Read([(Path.Combine(userFolder, "System.nlib"), null), (Path.Combine(userFolder, "Shapes.nlib"), null)], null, [new LibraryFolder(rtlFolder, "NativePascal")]);
var fromFolder = LibrarySet.Read([(Path.Combine(rtlFolder, "System.nlib"), null), (Path.Combine(rtlFolder, "System.Extra.nlib"), "Named")], null, [new LibraryFolder(rtlFolder, "NativePascal")]);
var noFolders = LibrarySet.Read([(Path.Combine(userFolder, "Shapes.nlib"), null)]);
Check(Listed(namedFirst) == "System System.Extra@NativePascal System.Utils@NativePascal Shapes" && Listed(fromFolder) == "System@NativePascal System.Utils@NativePascal System.Extra@Named"
    && Listed(noFolders) == "Shapes" && LibraryFolder.Parse("NativePascal=C:/rtl") == new LibraryFolder("C:/rtl", "NativePascal")
    && LibraryFolder.Parse("C:/rtl") == new LibraryFolder("C:/rtl") && LibraryFolder.Parse("a b=C:/x") == new LibraryFolder("a b=C:/x"),
    $"a library of the dependency's name the build names, of another hash, is the frontend's to refuse: nothing found in its place ({Listed(namedFirst)}); one named from a folder"
    + $" that names a module is from it, unless the build names another ({Listed(fromFolder)}); without folders, nothing looked for ({Listed(noFolders)}); [NAME=]folder parsed");
NlibReader.FileOpened = null;

// 12. NlibOwnNames (TO-DO "Native C#: Two C# Libraries of One Name, Told Apart by NAME= and extern alias"; the "Across" draft's
// section 6.3): the rule by which one of two libraries of one name puts its own names under its module's prefix. Each of its stems
// that begins and ends a name within a name, however the name is derived (Native Pascal's makers and thunks, Native C#'s members,
// default bodies and runtime names), but where it is under a prefix already or within another unit's name; and the renaming of a
// code by it (Map): what the code defines that the rule changes, its uses with it, but a name the build's other code defines too, a
// whole-program function and a constant's value, unless the caller names that value; a type entry's name is no constant's value,
// and keeps its name while the definition of that name is renamed.
var unitRule = NlibOwnNames.ForUnit("VendorB", "Awesome.Text", ["Awesome.Text", "Awesome.Text.Sub", "MyApp.Awesome.Text", "System"]);
(string Name, string Renamed)[] unitNames =
[
    ("Awesome.Text.DoThis", "VendorB::Awesome.Text.DoThis"),
    ("$make.Awesome.Text.TGreeter.Awesome.Text.TGreeter.Create", "$make.VendorB::Awesome.Text.TGreeter.VendorB::Awesome.Text.TGreeter.Create"),
    ("$makeof.Awesome.Text.TGreeter.Create", "$makeof.VendorB::Awesome.Text.TGreeter.Create"),
    ("$intf.Awesome.Text.TGreeter.Greet.Awesome.Text.IGreeter.Greet", "$intf.VendorB::Awesome.Text.TGreeter.Greet.VendorB::Awesome.Text.IGreeter.Greet"),
    ("$intf.Awesome.Text.TGreeter._AddRef.System.IInterface._AddRef", "$intf.VendorB::Awesome.Text.TGreeter._AddRef.System.IInterface._AddRef"),
    ("$deleg.Awesome.Text.TOuter.Inner.Awesome.Text.IGreeter.Greet", "$deleg.VendorB::Awesome.Text.TOuter.Inner.VendorB::Awesome.Text.IGreeter.Greet"),
    ("$as.Awesome.Text.IGreeter", "$as.VendorB::Awesome.Text.IGreeter"),
    ("$address.Awesome.Text.DoThis", "$address.VendorB::Awesome.Text.DoThis"),
    ("$method.Awesome.Text.TGreeter.Greet", "$method.VendorB::Awesome.Text.TGreeter.Greet"),
    ("$comqi.Awesome.Text.TGreeter", "$comqi.VendorB::Awesome.Text.TGreeter"),
    ("$asinto.Awesome.Text.IGreeter", "$asinto.VendorB::Awesome.Text.IGreeter"),
    ("$comas.Awesome.Text.ISides.Awesome.Text.ICorners", "$comas.VendorB::Awesome.Text.ISides.VendorB::Awesome.Text.ICorners"),
    ("$comasinto.Awesome.Text.ISides.System.IUnknown", "$comasinto.VendorB::Awesome.Text.ISides.System.IUnknown"),
    ("$comquery.Awesome.Text.TSquare", "$comquery.VendorB::Awesome.Text.TSquare"),
    ("$native.Awesome.Text.TNotify(Awesome.Text.TGreeter,Integer).TNativeNotify", "$native.VendorB::Awesome.Text.TNotify(VendorB::Awesome.Text.TGreeter,Integer).TNativeNotify"),
    ("$typinfo.get.Name$Awesome.Text.TGreeter", "$typinfo.get.Name$VendorB::Awesome.Text.TGreeter"),
    ("$rtti.class.3$Awesome.Text.TGreeter$2", "$rtti.class.3$VendorB::Awesome.Text.TGreeter$2"),
    ("System.Generics.Collections.TList<Awesome.Text.TGreeter>.Add", "System.Generics.Collections.TList<VendorB::Awesome.Text.TGreeter>.Add"),
    ("System.Generics.Collections.TDictionary<System.string, Awesome.Text.TGreeter>", "System.Generics.Collections.TDictionary<System.string, VendorB::Awesome.Text.TGreeter>"),
    ("VendorB::Awesome.Text.DoThis", "VendorB::Awesome.Text.DoThis"),
    ("Awesome.Text.Sub.Helper", "Awesome.Text.Sub.Helper"),
    ("MyApp.Awesome.Text.Helper", "MyApp.Awesome.Text.Helper"),
    ("$intf.MyApp.Awesome.Text.TFoo.Greet.Awesome.Text.IGreeter.Greet", "$intf.MyApp.Awesome.Text.TFoo.Greet.VendorB::Awesome.Text.IGreeter.Greet"),
    ("Awesome.Textual.X", "Awesome.Textual.X"),
    ("System.TObject.Free", "System.TObject.Free"),
];
var classRule = new NlibOwnNames("VendorA", ["Awesome.Text.Greeter", "Awesome.Text.Box", "Awesome.Text.Box`1"]);
(string Name, string Renamed)[] classNames =
[
    ("Awesome.Text.Greeter", "VendorA::Awesome.Text.Greeter"),
    ("Awesome.Text.Greeter.Use(Awesome.Text.Box<int>,string)", "VendorA::Awesome.Text.Greeter.Use(VendorA::Awesome.Text.Box<int>,string)"),
    ("Awesome.Text.Box<T>.Get()", "VendorA::Awesome.Text.Box<T>.Get()"),
    ("Awesome.Text.Box`1", "VendorA::Awesome.Text.Box`1"),
    ("$default:Awesome.Text.Greeter.Loud(string)", "$default:VendorA::Awesome.Text.Greeter.Loud(string)"),
    ("Awesome.Text.Greeters.Make()", "Awesome.Text.Greeters.Make()"),
    ("Awesome.Text.Box2", "Awesome.Text.Box2"),
    ("System.Collections.Generic.List<Awesome.Text.Greeter>", "System.Collections.Generic.List<VendorA::Awesome.Text.Greeter>"),
];
var wrongNames = unitNames.Select(n => (n.Name, n.Renamed, Got: unitRule.Renamed(n.Name))).Concat(classNames.Select(n => (n.Name, n.Renamed, Got: classRule.Renamed(n.Name))))
    .Where(n => n.Got != n.Renamed).ToList();
Check(wrongNames.Count == 0 && unitRule.Stems.SequenceEqual(["Awesome.Text."]) && classRule.Stems.SequenceEqual(["Awesome.Text.Greeter", "Awesome.Text.Box`1", "Awesome.Text.Box"]),
    "the rule puts each of a library's stems under its prefix wherever it begins and ends a name within a name, however derived, but under a prefix already or within another"
    + " unit's name: " + string.Join("; ", wrongNames.Select(n => $"{n.Name} gave {n.Got}, not {n.Renamed}")));
var twinCode = Code("Awesome.Text", [new ClassDef("Awesome.Text.TGreeter", null, [], [])],
    [Static("Awesome.Text.DoThis", new ExprStmt(new Call("Awesome.Text.Helper", [])), Done()), Static("Awesome.Text.Helper", Done()),
        Static("$intf.Awesome.Text.TGreeter.Greet.Awesome.Text.IGreeter.Greet", new ExprStmt(new Call("Awesome.Text.DoThis", [])), Done()),
        Static("Awesome.Text.Named", new ExprStmt(new Call("Awesome.Text.Show", [new Const("Awesome.Text.Helper", HType.String)])), Done()), Static("Awesome.Text.Show", Done()),
        Static("System.Shared", Done()), Static("$free", new ExprStmt(new Call("Awesome.Text.DoThis", [])), Done())],
    [new Global("Awesome.Text.Calls", HType.I32)]);
var twinMap = unitRule.Map(twinCode, NlibOwnNames.Defined(twinCode), new HashSet<string>(["Awesome.Text.Show"]), new HashSet<string>(["$free"]));
var renamedTwin = HnirRenaming.Rename(twinCode, twinMap);
var twinMapText = string.Join(" ", twinMap.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => m.Key + "=" + m.Value));
Check(twinMapText == "$intf.Awesome.Text.TGreeter.Greet.Awesome.Text.IGreeter.Greet=$intf.VendorB::Awesome.Text.TGreeter.Greet.VendorB::Awesome.Text.IGreeter.Greet"
        + " Awesome.Text.Calls=VendorB::Awesome.Text.Calls Awesome.Text.DoThis=VendorB::Awesome.Text.DoThis Awesome.Text.Named=VendorB::Awesome.Text.Named"
        + " Awesome.Text.TGreeter=VendorB::Awesome.Text.TGreeter"
    && renamedTwin.Functions.Single(f => f.Name.StartsWith("$intf.", StringComparison.Ordinal)).Body.Statements is [ExprStmt { Expression: Call { Function: "VendorB::Awesome.Text.DoThis" } }, Return]
    && renamedTwin.Functions.Single(f => f.Name == "$free").Body.Statements is [ExprStmt { Expression: Call { Function: "VendorB::Awesome.Text.DoThis" } }, Return]
    && renamedTwin.Functions.Single(f => f.Name == "VendorB::Awesome.Text.Named").Body.Statements is [ExprStmt { Expression: Call { Function: "Awesome.Text.Show", Arguments: [Const { Value: "Awesome.Text.Helper" }] } }, Return]
    && renamedTwin.Functions.Any(f => f.Name == "Awesome.Text.Helper")
    && unitRule.Map(twinCode, ["Awesome.Text.Helper"], values: new HashSet<string>(["Awesome.Text.Helper"])).ContainsKey("Awesome.Text.Helper"),
    "the renaming of a code by the rule: what it defines with its stem in it, however derived, and its uses, but a name the build's other code defines too, a whole-program"
    + $" function and a constant's value, unless the caller names the value: {twinMapText}");
var twinClient = Code("Awesome.Extra", [], [Static("Awesome.Extra.Use", new ExprStmt(new Call("Awesome.Text.DoThis", [])), new ExprStmt(new Call("$as.Awesome.Text.IGreeter", [])), Done()),
    Static("$as.Awesome.Text.IGreeter", Done()), Static("$as.System.IInterface", Done())], []);
var ownTwin = unitRule.Own(twinCode);
var ownClient = unitRule.Own(twinCode, twinClient);
var renamedClient = HnirRenaming.Rename(twinClient, ownClient);
Check(ownTwin.ContainsKey("Awesome.Text.Helper") && ownTwin.ContainsKey("Awesome.Text.Show") && !ownTwin.ContainsKey("System.Shared")
    && ownClient["$as.Awesome.Text.IGreeter"] == "$as.VendorB::Awesome.Text.IGreeter" && ownClient.ContainsKey("Awesome.Text.DoThis")
    && !ownClient.ContainsKey("Awesome.Extra.Use") && !ownClient.ContainsKey("$as.System.IInterface")
    && renamedClient.Functions.Single(f => f.Name == "Awesome.Extra.Use").Body.Statements is
        [ExprStmt { Expression: Call { Function: "VendorB::Awesome.Text.DoThis" } }, ExprStmt { Expression: Call { Function: "$as.VendorB::Awesome.Text.IGreeter" } }, Return],
    "a unit's own renamings for Native Pascal (ForUnit, Own): its code's, a constant's value among them for the caller to weigh, and a client's, its references to the unit and"
    + $" what it derives from the unit's names, not its own: {string.Join(" ", ownClient.Keys)}");
// A definition whose name a type entry's name equals (a twin unit's class and its entry, both Awesome.Text.TGreeter): no constant's
// value, so the map renames it, and the renaming puts it under the prefix, its entry's type and global with it, while the entry keeps
// the name it was written with, its language's, which a template's {N:d} reads (TO-DO-PAS "Platform: A Definition Renamed Apart
// Keeps Its Type Entry's Name").
var entryCode = Code("Awesome.Text", [new ClassDef("Awesome.Text.TGreeter", null, [], []) { TypeInfo = "$typeinfo$Awesome.Text.TGreeter" }],
    [Static("$typeinfo.init$Awesome.Text.TGreeter", Done())],
    [new Global("$typeinfo$Awesome.Text.TGreeter", HType.I64) { Initializer = "$typeinfo.init$Awesome.Text.TGreeter" }]) with
    { TypeInfos = [new TypeInfoEntry(new ClassType("Awesome.Text.TGreeter")) { Global = "$typeinfo$Awesome.Text.TGreeter", Kind = 7, Name = "Awesome.Text.TGreeter" }] };
var entryMap = unitRule.Map(entryCode, NlibOwnNames.Defined(entryCode));
var renamedEntry = HnirRenaming.Rename(entryCode, entryMap);
Check(!HnirRenaming.Constants(entryCode).Contains("Awesome.Text.TGreeter") && entryMap.ContainsKey("Awesome.Text.TGreeter")
    && renamedEntry.Classes is [{ Name: "VendorB::Awesome.Text.TGreeter", TypeInfo: "$typeinfo$VendorB::Awesome.Text.TGreeter" }]
    && renamedEntry.TypeInfos is [{ Type: ClassType { Name: "VendorB::Awesome.Text.TGreeter" }, Global: "$typeinfo$VendorB::Awesome.Text.TGreeter", Kind: 7, Name: "Awesome.Text.TGreeter" }]
    && renamedEntry.Globals is [{ Name: "$typeinfo$VendorB::Awesome.Text.TGreeter", Initializer: "$typeinfo.init$VendorB::Awesome.Text.TGreeter" }]
    && renamedEntry.Functions is [{ Name: "$typeinfo.init$VendorB::Awesome.Text.TGreeter" }],
    "a class whose name its type entry's name equals renamed apart, its entry's type and global with it, the entry keeping its name:\n" + HnirText.Write(renamedEntry));

// 13. Debug information's part 1 (Documents/architecture/native-debug-info-v1-draft.md, sections 4.1, 4.3 and 9): a .nlib keeps a
// module's languages, its functions' own languages, its variables' debug data and its source files; the join gives a library's functions
// of another language theirs and the program's none, keeps a language already set (none where it is the program's), joins the languages'
// entries by ID, and the source files by document: one entry where they agree, a library's file of another version kept under another
// name (its checksum's first 8 hex digits, else a number) with its path and its spans, a constant of the document's text untouched; two
// definitions of one name from two languages are a conflict.
const string unitText = "unit Shapes;\ninterface\nimplementation\nend.\n";
const string olderText = "unit Shapes;\n// an older version\ninterface\nimplementation\nend.\n";
const string programText = "class P { static int Main() => 0; }\n";
SourceFile FileOf(string document, string text) => SourceFiles.Of(document, text, Encoding.UTF8.GetBytes(text));
var unitSpan = new SourceSpan("shapes.pas", 13, 9);
Function Seven() => new("Common.Seven", FunctionKind.Static, null, [], HType.I32, [], Block.Of(new Return(new Const(7, HType.I32))));
Function Named(string name) => new(name, FunctionKind.Static, null, [], HType.String, [], Block.Of(new Return(new Const("shapes.pas", HType.String)) { Span = unitSpan })) { Span = unitSpan };
Module PascalCode(string name, string text, params Function[] functions) => new(name, "native-pascal", Verifier.PlatformContract, [Capabilities.Strings], [], [], [], [.. functions])
    { Languages = [new LanguageInfo("native-pascal", "Pascal83")], SourceFiles = [FileOf("shapes.pas", text)] };
var area = new Function("Shapes.Area", FunctionKind.Static, null, [new Parameter("Side", HType.I32) { Debug = new VariableDebug("Side", unitSpan, null) }], HType.I32,
    [new Local("Result", HType.I32) { Debug = new VariableDebug("Result", unitSpan, new SourceSpan("shapes.pas", 0, 40)) }],
    Block.Of(new Return(new Binary(BinaryOp.Mul, new ParamRef("Side"), new ParamRef("Side"))) { Span = unitSpan })) { Span = unitSpan };
var shapes = PascalCode("Shapes", unitText, area, Named("Shapes.Name"));
var shapesNlib = Nlib.Write(manifest with { Name = "Shapes", LanguageId = "native-pascal" }, [new(Nlib.Code, Nlib.Platform, HnirBinary.Write(shapes))]);
using (var shapesReader = NlibReader.Read(shapesNlib.Bytes))
{
    var shapesBack = HnirBinary.ReadModule(shapesReader.Section(Nlib.Code)!);
    Check(HnirText.Write(shapesBack) == HnirText.Write(shapes) && shapesBack.Languages is [{ Id: "native-pascal", Dwarf: "Pascal83" }]
        && shapesBack.SourceFiles is [{ Document: "shapes.pas" } shapesFile] && shapesFile.Checksum == shapes.SourceFiles[0].Checksum && shapesFile.LineLengths.SequenceEqual([13, 10, 15, 5])
        && shapesBack.Functions[0].Parameters[0].Debug == area.Parameters[0].Debug && shapesBack.Functions[0].Locals[0].Debug == area.Locals[0].Debug,
        "a .nlib keeps the languages, the source files with their lines and the variables' debug data:\n" + HnirText.Write(shapesBack));
}
var csharpCode = new Module("Program", "native-csharp", Verifier.PlatformContract, [Capabilities.Strings], [], [], [],
    [new Function("Program.Main", FunctionKind.Static, null, [], HType.I32, [], Block.Of(new Return(new Call("Shapes.Area", [new Const(3, HType.I32)])) { Span = new SourceSpan("program.cs", 10, 5) }))])
    { EntryPoint = "Program.Main", Languages = [new LanguageInfo("native-csharp", "C_sharp")], SourceFiles = [FileOf("program.cs", programText), FileOf("shapes.pas", unitText)] };
var older = PascalCode("Older", olderText, Named("Older.Name"));
var olderAgain = PascalCode("OlderAgain", olderText, Named("OlderAgain.Name"));
var unknownCode = PascalCode("Unknown", "unit Shapes;\n", Named("Unknown.Name"));
var unknown = unknownCode with { SourceFiles = [unknownCode.SourceFiles[0] with { Checksum = "" }] };
var debugJoin = NlibJoin.Join(csharpCode, [new("Shapes", shapes), new("Older", older), new("OlderAgain", olderAgain), new("Unknown", unknown)]);
var dj = debugJoin.Module;
string FunctionLanguage(string name) => dj.Functions.Single(f => f.Name == name).Language ?? "none";
string DocumentOf(string name) => dj.Functions.Single(f => f.Name == name).Span?.Document ?? "none";
var olderName = "shapes.pas#" + older.SourceFiles[0].Checksum[..8];
Check(debugJoin.Conflicts.IsEmpty && Verifier.Verify(dj).IsEmpty, "a C# program joined with Pascal code verifies: " + string.Join("; ", debugJoin.Conflicts.Select(c => c.Name).Concat(Verifier.Verify(dj).Select(e => e.ToString()))));
Check(FunctionLanguage("Program.Main") == "none" && FunctionLanguage("Shapes.Area") == "native-pascal" && FunctionLanguage("Older.Name") == "native-pascal",
    "a library's functions of another language than the program's say theirs, the program's none");
Check(string.Join(" ", dj.Languages.Select(l => l.Id + "=" + l.Dwarf)) == "native-csharp=C_sharp native-pascal=Pascal83", "the languages' entries, each once: " + string.Join(" ", dj.Languages.Select(l => l.Id)));
Check(string.Join(" ", dj.SourceFiles.Select(f => f.Document + (f.Path is null ? "" : "<" + f.Path))) == $"program.cs shapes.pas {olderName}<shapes.pas shapes.pas#2<shapes.pas",
    "the source files once by document: a library's that agrees once, one of another version under its checksum's digits, again once, and one without a checksum under a number: "
    + string.Join(" ", dj.SourceFiles.Select(f => f.Document)));
Check(DocumentOf("Shapes.Area") == "shapes.pas" && DocumentOf("Older.Name") == olderName && DocumentOf("OlderAgain.Name") == olderName && DocumentOf("Unknown.Name") == "shapes.pas#2"
    && dj.Functions.Single(f => f.Name == "Older.Name").Body.Statements is [Return { Span.Document: var returned, Value: Const { Value: "shapes.pas" } }] && returned == olderName,
    "a library's spans follow its file's name, a constant of the document's text untouched");
Check(dj.Functions.Single(f => f.Name == "Shapes.Area") is { Parameters: [{ Debug.Name: "Side" }], Locals: [{ Debug.Scope: { Document: "shapes.pas" } }] },
    "the join keeps the variables' debug data");
Check(HnirText.Write(dj, new HnirTextOptions { Spans = false }).Contains("func static Shapes.Area(Side: i32): i32\n  language native-pascal\n", StringComparison.Ordinal),
    "the listing without spans writes a joined function's language");
var marked = PascalCode("Marked", unitText, area with { Language = "native-csharp" }, Named("Shapes.Name") with { Language = "native-other" });
var markedJoin = NlibJoin.Join(csharpCode, [new("Marked", marked)]).Module;
Check(markedJoin.Functions.Single(f => f.Name == "Shapes.Area").Language is null && markedJoin.Functions.Single(f => f.Name == "Shapes.Name").Language == "native-other",
    "a language already set is kept, none where it is the program's");
var clash = NlibJoin.Join(csharpCode with { Functions = [.. csharpCode.Functions, Seven()] }, [new("Shapes", shapes with { Functions = [.. shapes.Functions, Seven()] })]);
var sameLanguage = NlibJoin.Join(csharpCode with { Functions = [.. csharpCode.Functions, Seven()] }, [new("Lib", csharpCode with { Name = "Lib", EntryPoint = null, Functions = [Seven()] })]);
Check(clash.Conflicts.Select(c => c.Name).SequenceEqual(["Common.Seven"]) && sameLanguage.Conflicts.IsEmpty && sameLanguage.Module.Functions.Single(f => f.Name == "Common.Seven").Language is null,
    "two definitions of one name from two languages are a conflict, from one language kept once");
Check(ReferenceEquals(NlibJoin.Join(csharpCode, []).Module, csharpCode) && NlibJoin.Join(csharpCode, [new("Lib", csharpCode with { Name = "Lib", EntryPoint = null, Functions = [Seven()] })]).Module
    .SourceFiles.Length == 2, "a code of the program's language changes no language, and adds no file it agrees with");
// Debug information's part 5 (the draft's section 4.2): the enums the variables' debug types name, each once by its name, the program's first.
var shade = new EnumDef("Shade", (PrimitiveType)HType.I32, [new EnumMember("Red", 0), new EnumMember("Green", 5)]);
var enumsJoined = NlibJoin.Join(csharpCode with { Enums = [shade] },
    [new("Shapes", shapes with { Enums = [shade with { Members = [] }, new EnumDef("Kind", (PrimitiveType)HType.U8, [new EnumMember("Round", 1)])] })]).Module;
Check(enumsJoined.Enums is [{ Name: "Shade", Members.Length: 2 }, { Name: "Kind" }] && Verifier.Verify(enumsJoined).IsEmpty,
    "the join keeps the enums once by name, the program's first: " + string.Join(", ", enumsJoined.Enums.Select(e => e.Name + "/" + e.Members.Length)));

// Invariant 11, as for HNIR: the container references only .NET and HNIR.
var references = typeof(Nlib).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "").ToArray();
Check(references.All(n => n.StartsWith("System", StringComparison.Ordinal) || n == "NativeCompiler.HNIR"),
    "NativeCompiler.Modules references only .NET and NativeCompiler.HNIR: " + string.Join(", ", references));

// Cross-language exception unification at a join ("Across" slice 8, Documents/architecture/pascal-csharp-across-draft.md,
// section 10): rebasing System.Exception onto TObject, merging fields/methods, unifying shared failures with C#'s parent
// chain, copying accessed lost-ancestor fields, unsealing subclassed failure classes, wiring lifetime/stack-trace hooks,
// silencing CaughtElsewhere, and leaving single-language joins untouched.
{
    var objType = new ClassType("object");
    var csExType = new ClassType("System.Exception");
    var tObjType = new ClassType("System.TObject");
    var pasExType = new ClassType("System.SysUtils.Exception");
    var pasAvType = new ClassType("System.SysUtils.EAccessViolation");
    var pasRecordStruct = new StructDef("System.SysUtils.TExceptionRecord", [new Field("Code", HType.I32)]);
    var caps = ImmutableHashSet.Create(Capabilities.Exceptions, Capabilities.Strings, Capabilities.OwnershipFree, Capabilities.VirtualDispatch, Capabilities.ExceptionFaults);

    var csCore = new Module("NativeCore", "native-csharp", Verifier.PlatformContract, caps,
        [
            new ClassDef("object", null, [], []),
            new ClassDef("System.Exception", "object", [new Field("_message", HType.String), new Field("_innerException", csExType)], []),
            new ClassDef("System.SystemException", "System.Exception", [], []),
            new ClassDef("System.ArithmeticException", "System.SystemException", [], []),
            new ClassDef("System.DivideByZeroException", "System.ArithmeticException", [], []),
            new ClassDef("System.InvalidCastException", "System.SystemException", [], []),
            new ClassDef("System.NullReferenceException", "System.SystemException", [], []) { Sealed = true },
            new ClassDef("System.ArgumentException", "System.SystemException", [], []),
        ],
        [], [],
        [
            new Function("object.ToString()", FunctionKind.Virtual, "object", [new Parameter("this", objType)], HType.String, [], Block.Of(new Return(new Const("object", HType.String)))),
            new Function("System.Exception..ctor()", FunctionKind.Constructor, "System.Exception", [new Parameter("this", csExType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("System.Exception.ToString()", FunctionKind.Virtual, "System.Exception", [new Parameter("this", csExType)], HType.String, [], Block.Of(new Return(new FieldRef(new ParamRef("this"), "System.Exception", "_message")))) { Overrides = "object.ToString()" },
            new Function("System.Exception.GetBaseException()", FunctionKind.Virtual, "System.Exception", [new Parameter("this", csExType)], csExType, [], Block.Of(new Return(new ParamRef("this")))),
            new Function("System.Exception.get_Message()", FunctionKind.Virtual, "System.Exception", [new Parameter("this", csExType)], HType.String, [], Block.Of(new Return(new FieldRef(new ParamRef("this"), "System.Exception", "_message")))),
            new Function("System.Exception.get_StackTrace()", FunctionKind.Virtual, "System.Exception", [new Parameter("this", csExType)], HType.String, [], Block.Of(new Return(new Const("cs-stack", HType.String)))),
            new Function("System.DivideByZeroException.$raised()", FunctionKind.Constructor, "System.DivideByZeroException", [new Parameter("this", new ClassType("System.DivideByZeroException"))], HType.Void, [], Block.Of(new Return(null))),
            new Function("System.InvalidCastException.$raised()", FunctionKind.Constructor, "System.InvalidCastException", [new Parameter("this", new ClassType("System.InvalidCastException"))], HType.Void, [], Block.Of(new Return(null))),
            new Function("System.NullReferenceException.$raised()", FunctionKind.Constructor, "System.NullReferenceException", [new Parameter("this", new ClassType("System.NullReferenceException"))], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.Thrown", FunctionKind.Static, null, [new Parameter("e", csExType), new Parameter("at", HType.I64)], csExType, [], Block.Of(new Return(new ParamRef("e")))),
            new Function("Lifetime.Caught", FunctionKind.Static, null, [new Parameter("e", csExType), new Parameter("at", HType.I64)], csExType, [], Block.Of(new Return(new ParamRef("e")))),
            new Function("Lifetime.Released", FunctionKind.Static, null, [new Parameter("e", csExType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.AcquireObject", FunctionKind.Static, null, [new Parameter("e", csExType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.UnacquireObject", FunctionKind.Static, null, [new Parameter("e", csExType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.NotifyCaught", FunctionKind.Static, null, [new Parameter("taken", HType.Object)], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.CaughtElsewhere", FunctionKind.Static, null, [new Parameter("taken", HType.Object)], HType.Void, [], Block.Of(new ExprStmt(new Call("Lifetime.NotifyCaught", [new ParamRef("taken")])), new Return(null))),
            new Function("Main", FunctionKind.Static, null, [], HType.I32, [], Block.Of(new Return(new Const(0, HType.I32)))),
        ])
    {
        EntryPoint = "Main",
        RootClass = "object",
        ValuesRoot = true,
        RootMethods = [new("object", RootRoles.ToStringMethod, "object.ToString()"), new("object", RootRoles.Caught, "Lifetime.CaughtElsewhere")],
        Failures = new Dictionary<Failure, FailureClass>
        {
            [Failure.DivideByZero] = new("System.DivideByZeroException", "System.DivideByZeroException.$raised()"),
            [Failure.InvalidCast] = new("System.InvalidCastException", "System.InvalidCastException.$raised()"),
            [Failure.NullReference] = new("System.NullReferenceException", "System.NullReferenceException.$raised()"),
        }.ToImmutableDictionary(),
        ExceptionModel = new ExceptionModel("System.Exception")
        {
            MessageField = "_message",
            MessageGetter = "System.Exception.get_Message()",
            InnerField = "_innerException",
            ToStringMethod = "System.Exception.ToString()",
            GetBaseExceptionMethod = "System.Exception.GetBaseException()",
            StackTraceGetter = "System.Exception.get_StackTrace()",
            SharedClasses = [new SharedExceptionClass("Argument", "System.ArgumentException")],
        },
        ExceptionHooks = new ExceptionHooks
        {
            Thrown = "Lifetime.Thrown",
            Caught = "Lifetime.Caught",
            Released = "Lifetime.Released",
            Acquired = "Lifetime.AcquireObject",
            Unacquired = "Lifetime.UnacquireObject",
            ClearRaised = "Lifetime.NotifyCaught",
        },
    };

    var pasSystem = new Module("System", "native-pascal", Verifier.PlatformContract, caps,
        [new ClassDef("System.TObject", null, [], [])], [], [],
        [
            new Function("System.TObject.ToString", FunctionKind.Virtual, "System.TObject", [new Parameter("Self", tObjType)], HType.String, [], Block.Of(new Return(new Const("TObject", HType.String)))),
            new Function("System._ExceptionRaised", FunctionKind.Static, null, [new Parameter("E", tObjType), new Parameter("At", HType.I64)], HType.Bool, [], Block.Of(new Return(new Const(false, HType.Bool)))),
            new Function("System._ExceptionCaught", FunctionKind.Static, null, [new Parameter("E", tObjType), new Parameter("At", HType.I64)], HType.Bool, [], Block.Of(new Return(new Const(false, HType.Bool)))),
            new Function("System._ExceptionReleased", FunctionKind.Static, null, [new Parameter("E", tObjType)], HType.Bool, [], Block.Of(new Return(new Const(false, HType.Bool)))),
            new Function("System._ExceptionAcquired", FunctionKind.Static, null, [new Parameter("E", tObjType)], HType.Bool, [], Block.Of(new Return(new Const(false, HType.Bool)))),
            new Function("System._ExceptionUnacquired", FunctionKind.Static, null, [new Parameter("E", tObjType)], HType.Bool, [], Block.Of(new Return(new Const(false, HType.Bool)))),
            new Function("System._ClearRaised", FunctionKind.Static, null, [new Parameter("E", tObjType)], HType.Void, [], Block.Of(new Return(null))),
        ])
    {
        RootClass = "System.TObject",
        RootMethods = [new("System.TObject", RootRoles.ToStringMethod, "System.TObject.ToString")],
        ExceptionHooks = new ExceptionHooks
        {
            Thrown = "System._ExceptionRaised",
            Caught = "System._ExceptionCaught",
            Released = "System._ExceptionReleased",
            Acquired = "System._ExceptionAcquired",
            Unacquired = "System._ExceptionUnacquired",
            ClearRaised = "System._ClearRaised",
        },
    };

    var pasSysUtils = new Module("System.SysUtils", "native-pascal", Verifier.PlatformContract, caps,
        [
            new ClassDef("System.SysUtils.Exception", "System.TObject",
                [new Field("FMessage", HType.String), new Field("FInnerException", pasExType), new Field("FHelpContext", HType.I32)], []),
            new ClassDef("System.SysUtils.EExternal", "System.SysUtils.Exception",
                [new Field("FRecord", new StructType("System.SysUtils.TExceptionRecord")), new Field("ExceptionRecord", new PointerType(new StructType("System.SysUtils.TExceptionRecord")))], []),
            new ClassDef("System.SysUtils.EIntError", "System.SysUtils.EExternal", [], []),
            new ClassDef("System.SysUtils.EDivByZero", "System.SysUtils.EIntError", [], []),
            new ClassDef("System.SysUtils.EInvalidCast", "System.SysUtils.Exception", [], []),
            new ClassDef("System.SysUtils.EAccessViolation", "System.SysUtils.EExternal", [], []),
            new ClassDef("System.SysUtils.EArgumentException", "System.SysUtils.Exception", [], []),
            new ClassDef("MyUnit.EMyAV", "System.SysUtils.EAccessViolation", [], []),
        ],
        [pasRecordStruct], [],
        [
            new Function("System.SysUtils.Exception.ToString", FunctionKind.Virtual, "System.SysUtils.Exception", [new Parameter("Self", pasExType)], HType.String, [], Block.Of(new Return(new FieldRef(new ParamRef("Self"), "System.SysUtils.Exception", "FMessage")))) { Overrides = "System.TObject.ToString" },
            new Function("System.SysUtils.Exception.GetBaseException", FunctionKind.Virtual, "System.SysUtils.Exception", [new Parameter("Self", pasExType)], pasExType, [], Block.Of(new Return(new ParamRef("Self")))),
            new Function("System.SysUtils.Exception.GetMessage", FunctionKind.Virtual, "System.SysUtils.Exception", [new Parameter("Self", pasExType)], HType.String, [], Block.Of(new Return(new FieldRef(new ParamRef("Self"), "System.SysUtils.Exception", "FMessage")))),
            new Function("System.SysUtils._ExceptionStackTrace", FunctionKind.Static, null, [new Parameter("E", pasExType)], HType.String, [], Block.Of(new Return(new Const("", HType.String)))),
            new Function("System.SysUtils._AccessViolation", FunctionKind.Static, null, [new Parameter("E", pasAvType)], HType.Void, [],
                Block.Of(
                    new Assign(new FieldRef(new FieldRef(new ParamRef("E"), "System.SysUtils.EExternal", "FRecord"), "System.SysUtils.TExceptionRecord", "Code"), new Const(5, HType.I32)),
                    new Assign(new FieldRef(new ParamRef("E"), "System.SysUtils.EExternal", "ExceptionRecord"), new AddressOf(new FieldRef(new ParamRef("E"), "System.SysUtils.EExternal", "FRecord"))),
                    new Assign(new FieldRef(new ParamRef("E"), "System.SysUtils.Exception", "FMessage"), new Const("AV", HType.String)),
                    new Return(null))),
            new Function("System.SysUtils.EDivByZero.$failure", FunctionKind.Constructor, "System.SysUtils.EDivByZero", [new Parameter("Self", new ClassType("System.SysUtils.EDivByZero"))], HType.Void, [], Block.Of(new Return(null))),
            new Function("System.SysUtils.EInvalidCast.$failure", FunctionKind.Constructor, "System.SysUtils.EInvalidCast", [new Parameter("Self", new ClassType("System.SysUtils.EInvalidCast"))], HType.Void, [], Block.Of(new Return(null))),
            new Function("System.SysUtils.EAccessViolation.$failure", FunctionKind.Constructor, "System.SysUtils.EAccessViolation", [new Parameter("Self", pasAvType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("System.SysUtils.EAccessViolation.$fault", FunctionKind.Constructor, "System.SysUtils.EAccessViolation",
                [new Parameter("Self", pasAvType), new Parameter("Code", new PointerType(HType.Void)), new Parameter("Data", new PointerType(HType.Void)), new Parameter("Access", HType.I32)], HType.Void, [], Block.Of(new Return(null))),
        ])
    {
        Failures = new Dictionary<Failure, FailureClass>
        {
            [Failure.DivideByZero] = new("System.SysUtils.EDivByZero", "System.SysUtils.EDivByZero.$failure"),
            [Failure.InvalidCast] = new("System.SysUtils.EInvalidCast", "System.SysUtils.EInvalidCast.$failure"),
            [Failure.NullReference] = new("System.SysUtils.EAccessViolation", "System.SysUtils.EAccessViolation.$failure") { FaultConstructor = "System.SysUtils.EAccessViolation.$fault" },
            [Failure.AccessViolation] = new("System.SysUtils.EAccessViolation", "System.SysUtils.EAccessViolation.$failure") { FaultConstructor = "System.SysUtils.EAccessViolation.$fault" },
        }.ToImmutableDictionary(),
        ExceptionModel = new ExceptionModel("System.SysUtils.Exception")
        {
            MessageField = "FMessage",
            MessageGetter = "System.SysUtils.Exception.GetMessage",
            InnerField = "FInnerException",
            ToStringMethod = "System.SysUtils.Exception.ToString",
            GetBaseExceptionMethod = "System.SysUtils.Exception.GetBaseException",
            StackTraceGetter = "System.SysUtils._ExceptionStackTrace",
            SharedClasses = [new SharedExceptionClass("Argument", "System.SysUtils.EArgumentException")],
        },
    };

    var mixed = NlibJoin.Join(csCore, [new("System", pasSystem), new("System.SysUtils", pasSysUtils)]);
    var mixedDiags = Verifier.Verify(mixed.Module);
    Check(mixed.Conflicts.IsEmpty && mixedDiags.IsEmpty,
        "mixed C#+Pascal exception unification joins with 0 conflicts and verifies: " + string.Join("; ", mixedDiags));
    var clsByName = mixed.Module.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
    var fnByName = mixed.Module.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
    Check(clsByName["System.TObject"].Base == "object" && clsByName["System.Exception"].Base == "System.TObject",
        "System.Exception is rebased onto System.TObject which is rebased onto object");
    Check(!clsByName.ContainsKey("System.SysUtils.Exception") && !clsByName.ContainsKey("System.SysUtils.EDivByZero")
        && !clsByName.ContainsKey("System.SysUtils.EInvalidCast") && !clsByName.ContainsKey("System.SysUtils.EAccessViolation")
        && !clsByName.ContainsKey("System.SysUtils.EArgumentException"),
        "absorbed Pascal base/failure/shared exception classes are unified into C#'s classes");
    Check(clsByName["System.Exception"].Fields.Any(f => f.Name == "_message")
        && clsByName["System.Exception"].Fields.Any(f => f.Name == "_innerException")
        && clsByName["System.Exception"].Fields.Any(f => f.Name == "FHelpContext")
        && !clsByName["System.Exception"].Fields.Any(f => f.Name == "FMessage"),
        "System.Exception merges Pascal's extra fields while mapping FMessage/FInnerException onto _message/_innerException");
    var nre = clsByName["System.NullReferenceException"];
    Check(nre.Base == "System.SystemException" && !nre.Sealed
        && nre.Fields.Any(f => f.Name == "FRecord") && nre.Fields.Any(f => f.Name == "ExceptionRecord")
        && clsByName["MyUnit.EMyAV"].Base == "System.NullReferenceException",
        "NullReferenceException takes C#'s parent chain, is unsealed for Pascal subclass EMyAV, and copies accessed EExternal fields");
    Check(mixed.Module.Failures[Failure.AccessViolation].Class == "System.NullReferenceException"
        && clsByName["System.DivideByZeroException"].Base == "System.ArithmeticException",
        "AccessViolation maps to unified System.NullReferenceException and DivideByZeroException keeps ArithmeticException parent");
    var avListing = HnirText.Write(mixed.Module with { Functions = [fnByName["System.SysUtils._AccessViolation"]], EntryPoint = null, RootMethods = [], Failures = ImmutableDictionary<Failure, FailureClass>.Empty, ExceptionModel = null, ExceptionHooks = null });
    Check(avListing.Contains("System.NullReferenceException::FRecord", StringComparison.Ordinal)
        && avListing.Contains("System.NullReferenceException::ExceptionRecord", StringComparison.Ordinal)
        && avListing.Contains("System.Exception::_message", StringComparison.Ordinal),
        "_AccessViolation field accesses are rewritten to System.NullReferenceException and System.Exception._message");
    var hooksListing = HnirText.Write(mixed.Module with
    {
        Functions = [fnByName["System._ExceptionRaised"], fnByName["System._ExceptionCaught"], fnByName["System._ExceptionReleased"],
            fnByName["Lifetime.NotifyCaught"], fnByName["System.SysUtils._ExceptionStackTrace"], fnByName["Lifetime.CaughtElsewhere"]],
        EntryPoint = null, RootMethods = [], Failures = ImmutableDictionary<Failure, FailureClass>.Empty, ExceptionModel = null, ExceptionHooks = null,
    });
    Check(hooksListing.Contains("call Lifetime.Thrown(", StringComparison.Ordinal)
        && hooksListing.Contains("call Lifetime.Caught(", StringComparison.Ordinal)
        && hooksListing.Contains("call Lifetime.Released(", StringComparison.Ordinal)
        && hooksListing.Contains("call System._ClearRaised(", StringComparison.Ordinal)
        && hooksListing.Contains("virtual \"System.Exception.get_StackTrace()\"(", StringComparison.Ordinal)
        && fnByName["Lifetime.CaughtElsewhere"].Body.Statements.IsEmpty,
        "lifetime hooks, NotifyCaught, stack-trace stub are wired and CaughtElsewhere is silenced at a mixed join:\n" + hooksListing);

    // Single-language Pascal-only join leaves System.SysUtils.Exception and its hierarchy completely untouched.
    var pasOnly = NlibJoin.Join(pasSystem, [new("System.SysUtils", pasSysUtils)]);
    var pasCls = pasOnly.Module.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
    Check(pasOnly.Conflicts.IsEmpty && pasCls.ContainsKey("System.SysUtils.Exception")
        && pasCls["System.SysUtils.EAccessViolation"].Base == "System.SysUtils.EExternal"
        && pasCls["System.SysUtils.EDivByZero"].Base == "System.SysUtils.EIntError",
        "Pascal-only join leaves System.SysUtils.Exception and its Delphi hierarchy unchanged");

    // Shared-core join (Across slice 9): NativeCore.dll's Exception base/fields/VMT remain untouched, subclass Destroy
    // overrides become FunctionKind.Destructor, RaisingException is demoted to Instance, unmerged fields become no-ops,
    // RootRoles.Caught is removed, and NotifyCaught/FreeOther hooks are registered dynamically at startup/shutdown.
    var actionObjType = new DelegateType([HType.Object], HType.Void);
    var funcObjBoolType = new DelegateType([HType.Object], HType.Bool);
    var sharedCore = csCore with
    {
        Capabilities = caps.Add(Capabilities.Delegates),
        Functions =
        [
            .. csCore.Functions,
            new Function("Lifetime.RegisterNotifyCaught", FunctionKind.Static, null, [new Parameter("h", actionObjType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.UnregisterNotifyCaught", FunctionKind.Static, null, [new Parameter("h", actionObjType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.RegisterFreeOther", FunctionKind.Static, null, [new Parameter("h", funcObjBoolType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("Lifetime.UnregisterFreeOther", FunctionKind.Static, null, [new Parameter("h", funcObjBoolType)], HType.Void, [], Block.Of(new Return(null))),
        ],
    };
    var sharedPasSystem = pasSystem with
    {
        Functions =
        [
            .. pasSystem.Functions,
            new Function("System.TObject.Destroy", FunctionKind.Virtual, "System.TObject", [new Parameter("Self", tObjType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("System.TObject.Free", FunctionKind.Instance, "System.TObject", [new Parameter("Self", tObjType)], HType.Void, [], Block.Of(new Return(null))),
        ],
        RootMethods = [.. pasSystem.RootMethods, new("System.TObject", RootRoles.Free, "System.TObject.Free")],
    };
    var mySubType = new ClassType("MyUnit.EMySub");
    var sharedPasSysUtils = pasSysUtils with
    {
        Classes =
        [
            .. pasSysUtils.Classes.Where(c => c.Name != "MyUnit.EMyAV"),
            new ClassDef("MyUnit.EMySub", "System.SysUtils.Exception", [new Field("Code", HType.I32)], []),
        ],
        Functions =
        [
            .. pasSysUtils.Functions,
            new Function("System.SysUtils.Exception.Destroy", FunctionKind.Virtual, "System.SysUtils.Exception",
                [new Parameter("Self", pasExType)], HType.Void, [], Block.Of(new Return(null))) { Overrides = "System.TObject.Destroy" },
            new Function("System.SysUtils.Exception.RaisingException", FunctionKind.Virtual, "System.SysUtils.Exception",
                [new Parameter("Self", pasExType)], HType.Void, [], Block.Of(new Return(null))),
            new Function("MyUnit.EMySub.Destroy", FunctionKind.Virtual, "MyUnit.EMySub",
                [new Parameter("Self", mySubType)], HType.Void, [],
                Block.Of(new ExprStmt(new Call("System.SysUtils.Exception.Destroy", [new ParamRef("Self")])), new Return(null)))
                { Overrides = "System.SysUtils.Exception.Destroy" },
            new Function("MyUnit.CallRaising", FunctionKind.Static, null, [new Parameter("E", pasExType)], HType.Void, [],
                Block.Of(new ExprStmt(new VirtualCall("System.SysUtils.Exception.RaisingException", [new ParamRef("E")])),
                    new ExprStmt(new Call("System._ClearRaised", [new ParamRef("E")])),
                    new Return(null))),
        ],
    };
    var shared = NlibJoin.Join(sharedCore, [new("System", sharedPasSystem), new("System.SysUtils", sharedPasSysUtils)], sharedCore: true);
    var sharedDiags = Verifier.Verify(shared.Module);
    Check(shared.Conflicts.IsEmpty && sharedDiags.IsEmpty,
        "shared-core mixed join succeeds with 0 conflicts and verifies: " + string.Join("; ", sharedDiags));
    var shCls = shared.Module.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
    var shFn = shared.Module.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
    Check(shCls["System.Exception"].Base == "object" && !shCls["System.Exception"].Fields.Any(f => f.Name == "FHelpContext"),
        "shared-core leaves System.Exception.Base = object and adds no Pascal-only fields");
    Check(shCls["System.NullReferenceException"].Sealed && !shCls["System.NullReferenceException"].Fields.Any(f => f.Name == "FRecord"),
        "shared-core leaves System.NullReferenceException sealed and adds no EExternal fields");
    Check(!shFn.ContainsKey("System.SysUtils.Exception.Destroy")
        && shFn["MyUnit.EMySub.Destroy"].Kind == FunctionKind.Destructor && shFn["MyUnit.EMySub.Destroy"].Overrides is null,
        "shared-core removes System.SysUtils.Exception.Destroy and converts MyUnit.EMySub.Destroy to FunctionKind.Destructor");
    Check(shFn["System.SysUtils.Exception.RaisingException"].Kind == FunctionKind.Instance
        && !shared.Module.RootMethods.Any(rm => rm.Class == "object" && rm.Role == RootRoles.Caught),
        "shared-core demotes RaisingException to Instance and removes RootRoles.Caught without mutating CaughtElsewhere");
    Check(shared.Module.Initializers.Contains("$registerNotifyCaught.System._ClearRaised")
        && shared.Module.Finalizers.Contains("$unregisterNotifyCaught.System._ClearRaised")
        && shared.Module.Initializers.Contains("$registerFreeOther.System.TObject")
        && shared.Module.Finalizers.Contains("$unregisterFreeOther.System.TObject"),
        "shared-core wires dynamic NotifyCaught and FreeOther registration in Initializers/Finalizers");
}

if (failures > 0)
{
    Console.Error.WriteLine($"FAIL: {failures} of {checks} checks failed");
    return 1;
}
Console.WriteLine($"PASS: {checks} checks: round trips, the format's order, binding without the code, the hashes, damage, truncation, versions, unknown sections, the writer's refusals, a lowered program's HNIR, the join of libraries' code, the declarations' records, a library read once and served, the libraries' dependencies found in folders, a twin's own names under its prefix, C#'s program functions merged from each code's list, the debug data's languages, source files and enums kept and joined");
return 0;

static byte[] B(string text) => Encoding.UTF8.GetBytes(text);

// Declarations as text, every field with its values' types, for comparing what was written with what was read.
static string Deep(ImmutableArray<NlibType> types)
{
    static string Value(object? v) => v is null ? "null" : v.GetType().Name + ":" + System.Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
    static string Only(NlibLanguageOnly? o) => o is null ? "-" : o.Language + "/" + o.What;
    static string Parameters(ImmutableArray<NlibTypeParameter> ps) => string.Join(",", ps.Select(p => p.Name + "{" + string.Join(" ", p.Constraints) + "}"));
    return string.Join("\n", types.Select(t => string.Join("|", t.Kind, t.Container, t.Name, t.HnirName, t.Modifiers, Parameters(t.TypeParameters), t.Base?.ToString() ?? "-",
        string.Join(",", t.Interfaces), t.Underlying?.ToString() ?? "-", Only(t.Only), t.Guid ?? "-", "{" + string.Join(";", t.Members.Select(m => string.Join("|", m.Kind, m.Name, m.HnirName, m.Modifiers, m.Type,
            Parameters(m.TypeParameters), string.Join(",", m.Parameters.Select(p => $"{p.Name}:{p.Type}:{p.Passing}:{p.Params}:{p.HasDefault}:{Value(p.Default)}")),
            string.Join(",", m.Accessors), m.FieldAccessors, m.Index?.ToString() ?? "-", Value(m.Value), m.Maker, Only(m.Only)))) + "}")));
}

// Declarations' bytes read: "read", "refused" (InvalidDataException), or the exception that is not that.
static string DeclarationsOutcome(byte[] bytes)
{
    try
    {
        NlibDeclarations.Read(bytes);
        return "read";
    }
    catch (InvalidDataException)
    {
        return "refused";
    }
    catch (Exception e)
    {
        return $"crash: {e.GetType().Name}: {e.Message}";
    }
}

static string Hash(char c) => new(c, 64);

static string Show(NlibManifest m) => string.Join(" | ", m.Name, m.Version, m.LanguageId, m.Dialect, m.LanguageVersion, m.ContractVersion,
    string.Join(",", m.Capabilities), m.HnirFormat, m.AbiVersion, m.Target, m.PointerSize, string.Join(",", m.Defines), string.Join(",", m.References),
    string.Join(",", m.Dependencies.Select(d => d.Name + "=" + d.Hash)), m.Image, m.LayoutHash, m.Source, m.DeclarationsHash, m.CodeHash, m.Identity);

static (string Declarations, string Code, string Identity) Hashes(NlibManifest manifest, List<NlibSection> sections)
{
    var m = Nlib.Write(manifest, sections).Manifest;
    return (m.DeclarationsHash, m.CodeHash, m.Identity);
}

// A .nlib read whole, every section: "read", the problem it was refused for, or the exception that is not NlibException.
static string Outcome(byte[] bytes)
{
    try
    {
        using var reader = NlibReader.Read(bytes);
        foreach (var entry in reader.Entries) reader.Section(entry);
        return "read";
    }
    catch (NlibException e)
    {
        return e.Problem.ToString();
    }
    catch (Exception e)
    {
        return $"crash: {e.GetType().Name}: {e.Message}";
    }
}

static string Message(byte[] bytes)
{
    try
    {
        using var reader = NlibReader.Read(bytes);
        return "read";
    }
    catch (NlibException e)
    {
        return e.Message;
    }
}

byte[] Patched(int at, byte value)
{
    var bytes = (byte[])written.Bytes.Clone();
    bytes[at] = value;
    return bytes;
}

static bool Refused(Func<NlibWritten> write)
{
    try
    {
        write();
        return false;
    }
    catch (ArgumentException)
    {
        return true;
    }
}

/// <summary>Bytes to read, and the ranges a reader read of them.</summary>
sealed class Watched(byte[] bytes) : MemoryStream(bytes)
{
    public readonly List<(long From, long To)> Reads = [];

    public override int Read(byte[] buffer, int offset, int count)
    {
        var from = Position;
        var n = base.Read(buffer, offset, count);
        Reads.Add((from, from + n));
        return n;
    }
}
