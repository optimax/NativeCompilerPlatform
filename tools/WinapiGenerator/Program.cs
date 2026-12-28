// TO-DO-PAS "Compile VCL: Microsoft's Windows Metadata and the Winapi Units Generated From It": writes Native Pascal's
// Windows units from Microsoft's Windows metadata. See README.md.
//
//   dotnet run -c Release --project tools/WinapiGenerator [-- --winmd <file>] [--out <folder>] [--roots-from <npas.log>]
//
// It reads units.txt (the units, in the order they may use one another, and the metadata's namespaces each holds),
// roots\<unit>.txt (the names each unit declares), manual\<unit>.interface.pas and manual\<unit>.implementation.pas (what
// the metadata lacks, written for Native Pascal), and the run-time library's System and System.Types (whose names it never
// declares again); it writes <out>\<unit>.pas for each unit, <out> the run-time library's folder unless --out names
// another, and out\report.md beside itself. --roots-from adds the names an npas log's
// E2003 diagnostics name that the metadata has, each to the roots of the unit its namespace maps to, and rewrites those
// roots files.
using System.Text.RegularExpressions;
using WinapiGenerator;

const string Version = "71.0.45-preview";
var tool = FindToolFolder();
var repo = Path.GetFullPath(Path.Combine(tool, "..", ".."));
string winmd = Path.Combine(tool, "packages", Version, "Windows.Win32.winmd");
// The run-time library's units, where the generated units go (the user's answer (a) to the task's question).
var rtl = Path.Combine(repo, "src", "frontends", "pascal", "NativePascal.Helpers", "Units");
string output = rtl;
string? rootsFrom = null;
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--winmd": winmd = args[++i]; break;
        case "--out": output = args[++i]; break;
        case "--roots-from": rootsFrom = args[++i]; break;
        default:
            Console.Error.WriteLine($"unknown argument {args[i]}");
            return 2;
    }
}
if (!File.Exists(winmd))
{
    Console.Error.WriteLine($"no metadata at {winmd}: see README.md for fetching Microsoft.Windows.SDK.Win32Metadata {Version}");
    return 2;
}

var units = ReadUnits(Path.Combine(tool, "units.txt"));
foreach (var unit in units)
{
    var roots = Path.Combine(tool, "roots", unit.Name + ".txt");
    if (File.Exists(roots)) unit.Roots.AddRange(ReadNames(roots));
    var manualInterface = Path.Combine(tool, "manual", unit.Name + ".interface.pas");
    var manualImplementation = Path.Combine(tool, "manual", unit.Name + ".implementation.pas");
    if (File.Exists(manualInterface))
    {
        unit.ManualInterface = File.ReadAllText(manualInterface);
        foreach (var name in DeclaredNames(unit.ManualInterface).Concat(EnumerationMembers(unit.ManualInterface))) unit.ManualNames.Add(name);
    }
    if (File.Exists(manualImplementation)) unit.ManualImplementation = File.ReadAllText(manualImplementation);
    var manualTypes = Path.Combine(tool, "manual", unit.Name + ".types.pas");
    if (File.Exists(manualTypes))
    {
        unit.ManualTypes = File.ReadAllText(manualTypes);
        foreach (var name in DeclaredNames(unit.ManualTypes).Concat(EnumerationMembers(unit.ManualTypes))) unit.ManualNames.Add(name);
    }
    var manualInterfaceTypes = Path.Combine(tool, "manual", unit.Name + ".interfacetypes.pas");
    if (File.Exists(manualInterfaceTypes))
    {
        unit.ManualInterfaceTypes = File.ReadAllText(manualInterfaceTypes);
        foreach (var name in DeclaredNames(unit.ManualInterfaceTypes).Concat(EnumerationMembers(unit.ManualInterfaceTypes))) unit.ManualNames.Add(name);
    }
    // The run-time library's own units it uses (Winapi.ActiveX), not System and System.Types (read below for every unit)
    // nor the units the generator writes: the names their interfaces declare are theirs, never generated for this unit.
    foreach (var used in unit.Uses)
    {
        if (used is "System" or "System.Types" || units.Any(u => string.Equals(u.Name, used, StringComparison.OrdinalIgnoreCase))) continue;
        var path = Path.Combine(rtl, used + ".pas");
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"{unit.Name} uses {used}, which the run-time library does not have and the generator does not write");
            return 2;
        }
        var interfacePart = Regex.Split(File.ReadAllText(path), @"^implementation\b", RegexOptions.Multiline)[0];
        foreach (var name in DeclaredNames(interfacePart)) unit.ForeignNames.TryAdd(name, used);
    }
}

var systemNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "Integer", "Cardinal", "ShortInt", "SmallInt", "LongInt", "Int64", "Byte", "Word", "LongWord", "UInt64", "NativeInt",
    "NativeUInt", "Char", "AnsiChar", "WideChar", "Boolean", "ByteBool", "WordBool", "LongBool", "Single", "Double",
    "Extended", "Real", "Currency", "Comp", "String", "AnsiString", "WideString", "UnicodeString", "ShortString", "Pointer",
    "PChar", "PAnsiChar", "PWideChar", "Variant", "OleVariant", "TObject", "TClass", "IInterface", "IUnknown", "TGUID",
    // The compiler's own routines, which System does not declare: a constant DELETE (an access right) would hide Delete
    // in every unit that uses the Windows unit, as Delphi's _DELETE avoids.
    "Abs", "Addr", "Append", "Assert", "Assign", "Assigned", "AssignFile", "BlockRead", "BlockWrite", "Break", "Chr", "Close",
    "CloseFile", "Concat", "Continue", "Copy", "Dec", "Default", "Delete", "Dispose", "Eof", "Eoln", "Erase", "Exclude",
    "Exit", "FilePos", "FileSize", "FillChar", "Finalize", "Flush", "FreeMem", "GetMem", "Halt", "Hi", "High", "Inc",
    "Include", "Initialize", "Insert", "Length", "Lo", "Low", "Move", "New", "Odd", "Ord", "Pos", "Pred", "Ptr", "Read",
    "ReadLn", "ReallocMem", "Rename", "Reset", "Rewrite", "Round", "Seek", "SeekEof", "SeekEoln", "SetLength", "SetString",
    "SizeOf", "Slice", "Sqr", "Sqrt", "Str", "Succ", "Swap", "Trunc", "Truncate", "TypeInfo", "TypeOf", "Val", "Write",
    "WriteLn", "Exp", "Ln", "Sin", "Cos", "ArcTan", "Frac", "Int", "Random", "Randomize", "UpCase", "Self", "Result",
};
foreach (var file in new[] { "System.pas", "System.Types.pas" })
{
    var path = Path.Combine(rtl, file);
    if (!File.Exists(path)) continue;
    var text = File.ReadAllText(path);
    var interfacePart = Regex.Split(text, @"^implementation\b", RegexOptions.Multiline)[0];
    foreach (var name in DeclaredNames(interfacePart)) systemNames.Add(name);
}

using var metadata = new Winmd(winmd, archMask: 2);
using var metadata32 = new Winmd(winmd, archMask: 1);

if (rootsFrom is not null) AddRootsFromLog(rootsFrom, metadata, units, tool);

// overrides.txt: Function.parameter, then its mode (var, const, out, or - for a value) and its type (- for an untyped one).
var overrides = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
var overridesFile = Path.Combine(tool, "overrides.txt");
if (File.Exists(overridesFile))
    foreach (var line in ReadNames(overridesFile))
    {
        var parts = line.Split((char[]?)null, 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3) overrides[parts[0]] = (parts[1] == "-" ? "" : parts[1], parts[2] == "-" ? "" : parts[2]);
    }
// recordnames.txt: a struct's name in the metadata, then the name Delphi gives its record (its pointer's the same with P).
var recordNames = new Dictionary<string, string>(StringComparer.Ordinal);
var recordNamesFile = Path.Combine(tool, "recordnames.txt");
if (File.Exists(recordNamesFile))
    foreach (var line in ReadNames(recordNamesFile))
    {
        var parts = line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2) recordNames[parts[0]] = parts[1].Trim();
    }
// fieldnames.txt: a struct's name in the metadata and its field's, Struct.field, then the name Delphi gives the field.
var fieldNames = new Dictionary<string, string>(StringComparer.Ordinal);
var fieldNamesFile = Path.Combine(tool, "fieldnames.txt");
if (File.Exists(fieldNamesFile))
    foreach (var line in ReadNames(fieldNamesFile))
    {
        var parts = line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2) fieldNames[parts[0]] = parts[1].Trim();
    }
// overloads.txt: a function's name in the metadata, then for each parameter the overload passes otherwise its name, mode
// and type as overrides.txt gives them: another declaration of the function under each name it is declared by, all of
// them overload; one with a string parameter calls the first with PChar.
var overloads = new Dictionary<string, List<List<(string Parameter, string Mode, string Type)>>>(StringComparer.Ordinal);
var overloadsFile = Path.Combine(tool, "overloads.txt");
if (File.Exists(overloadsFile))
    foreach (var line in ReadNames(overloadsFile))
    {
        var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4 || (parts.Length - 1) % 3 != 0)
        {
            Console.Error.WriteLine($"overloads.txt: '{line}' is not a function's name and its parameters' names, modes and types");
            return 2;
        }
        var changed = new List<(string, string, string)>();
        for (int i = 1; i < parts.Length; i += 3)
            changed.Add((parts[i], parts[i + 1] == "-" ? "" : parts[i + 1], parts[i + 2] == "-" ? "" : parts[i + 2]));
        if (!overloads.TryGetValue(parts[0], out var list)) overloads[parts[0]] = list = [];
        list.Add(changed);
    }
// callbacks.txt: a callback's name in the metadata, written as a procedural type rather than a Pointer, then optionally
// Delphi's name for the type (TEditStreamCallBack) and its result's type (- for the metadata's); its parameters' modes and
// types are overrides.txt's, Callback.parameter.
var callbacks = new Dictionary<string, (string Delphi, string Result)>(StringComparer.Ordinal);
var callbacksFile = Path.Combine(tool, "callbacks.txt");
if (File.Exists(callbacksFile))
    foreach (var line in ReadNames(callbacksFile))
    {
        var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 3)
        {
            Console.Error.WriteLine($"callbacks.txt: '{line}' is not a callback's name, Delphi's name for it and its result's type");
            return 2;
        }
        callbacks[parts[0]] = (parts.Length > 1 && parts[1] != "-" ? parts[1] : "", parts.Length > 2 && parts[2] != "-" ? parts[2] : "");
    }
// constants.txt: the names the Windows SDK defines as constants that the metadata also gives an enumeration, which is then
// never declared, its uses its integer type, so that the name is the constant (CFE_UNDERLINE).
var constantNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var constantNamesFile = Path.Combine(tool, "constants.txt");
if (File.Exists(constantNamesFile)) constantNames.UnionWith(ReadNames(constantNamesFile));
// unsigned.txt: the names Delphi's units give unsigned values where the metadata gives negative 32-bit ones: a constant
// written as its 32 bits (CLR_NONE $FFFFFFFF), an enumeration as Cardinal (SIGDN).
var unsignedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var unsignedNamesFile = Path.Combine(tool, "unsigned.txt");
if (File.Exists(unsignedNamesFile)) unsignedNames.UnionWith(ReadNames(unsignedNamesFile));
var generator32 = new Generator(metadata32, units, systemNames, Version, overrides, recordNames, fieldNames, overloads, callbacks, constantNames,
    unsignedNames, pointerSize: 4);
var generator = new Generator(metadata, units, systemNames, Version, overrides, recordNames, fieldNames, overloads, callbacks, constantNames,
    unsignedNames, pointerSize: 8, alt32: generator32);
var outputs = generator.Generate();
Directory.CreateDirectory(output);
// A unit an earlier run wrote that this one does not (units.txt changed) would be compiled or staged still; the other
// units of the folder (the run-time library's own) are not the generator's.
foreach (var stale in Directory.GetFiles(output, "*.pas"))
    if (!outputs.ContainsKey(Path.GetFileNameWithoutExtension(stale)) && IsGenerated(stale)) File.Delete(stale);
int lines = 0;
foreach (var (name, text) in outputs)
{
    File.WriteAllText(Path.Combine(output, name + ".pas"), text.ReplaceLineEndings("\r\n"));
    lines += text.Split('\n').Length;
}
// The report is the generator's own, beside it and git-ignored, wherever the units go.
var reportFolder = Path.Combine(tool, "out");
Directory.CreateDirectory(reportFolder);
var reportPath = Path.Combine(reportFolder, "report.md");
using (var report = new StreamWriter(reportPath))
{
    report.WriteLine("# The Windows Units Generated From the Metadata");
    report.WriteLine();
    report.WriteLine($"From {winmd} ({Version}): {string.Join(", ", outputs.Select(o => $"{o.Key} ({o.Value.Split('\n').Length} lines)"))}.");
    report.WriteLine();
    report.WriteLine($"## Roots the metadata does not have: {generator.Unresolved.Count}");
    report.WriteLine();
    foreach (var name in generator.Unresolved) report.WriteLine("- " + name);
    report.WriteLine();
    report.WriteLine($"## Declarations left out or renamed: {generator.Skipped.Count}");
    report.WriteLine();
    foreach (var line in generator.Skipped.Distinct()) report.WriteLine("- " + line);
}
Console.WriteLine($"winapi: {outputs.Count} units, {lines} lines, in {output}, {generator.Unresolved.Count} roots unresolved, {generator.Skipped.Count} declarations left out; report in {reportPath}");
return 0;

static bool IsGenerated(string path) =>
    File.ReadLines(path).Take(4).Any(line => line.Contains(Generator.GeneratedMark, StringComparison.Ordinal));

static string FindToolFolder()
{
    for (var folder = AppContext.BaseDirectory; folder is not null; folder = Path.GetDirectoryName(folder))
        if (File.Exists(Path.Combine(folder, "WinapiGenerator.csproj"))) return folder;
    return Directory.GetCurrentDirectory();
}

static List<UnitSpec> ReadUnits(string path)
{
    // [Unit.Name] starts a unit; "uses A, B" its fixed uses; "pointermath" its interface under {$POINTERMATH ON}; any
    // other line a namespace (a trailing * the ones below too).
    var units = new List<UnitSpec>();
    foreach (var raw in File.ReadAllLines(path))
    {
        var line = raw.Split('#')[0].Trim();
        if (line.Length == 0) continue;
        if (line.StartsWith('[') && line.EndsWith(']')) units.Add(new UnitSpec { Name = line[1..^1].Trim() });
        else if (line.StartsWith("uses ", StringComparison.Ordinal)) units[^1].Uses.AddRange(line[5..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        else if (line == "pointermath") units[^1].PointerMath = true;
        else units[^1].Namespaces.Add(line);
    }
    return units;
}

static IEnumerable<string> ReadNames(string path) =>
    File.ReadAllLines(path).Select(l => l.Split('#')[0].Trim()).Where(l => l.Length > 0);

static IEnumerable<string> DeclaredNames(string pascal)
{
    // Type, constant and variable names declared two spaces in (not records' fields, four in), and routines' names at the
    // start of a line (not methods).
    foreach (Match match in Regex.Matches(pascal, @"^ {2}(\w+)\s*(?:[=:]|<)", RegexOptions.Multiline))
        yield return match.Groups[1].Value;
    foreach (Match match in Regex.Matches(pascal, @"^(?:function|procedure)\s+(\w+)", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        yield return match.Groups[1].Value;
}

static IEnumerable<string> EnumerationMembers(string pascal)
{
    // The members of the enumerated types a manual part declares two spaces in, each a name with its value or without
    // (Winapi.ShellScaling's MONITOR_DPI_TYPE = (MDT_EFFECTIVE_DPI = 0, ...)), which the metadata's enumeration of the type's
    // name would give as constants.
    const string member = @"\s*\w+(?:\s*=\s*[^,()]+)?\s*";
    foreach (Match match in Regex.Matches(pascal, @"^ {2}\w+\s*=\s*\(((?:" + member + ",)*" + member + @")\)\s*;", RegexOptions.Multiline))
        foreach (var item in match.Groups[1].Value.Split(','))
            yield return item.Split('=')[0].Trim();
}

static void AddRootsFromLog(string log, Winmd metadata, List<UnitSpec> units, string tool)
{
    var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var line in File.ReadLines(log))
    {
        var match = Regex.Match(line, @"E2003: Undeclared identifier: '([^']+)'");
        if (match.Success) names.Add(match.Groups[1].Value);
    }
    var existing = units.SelectMany(u => u.Roots).ToHashSet(StringComparer.OrdinalIgnoreCase);
    var added = new Dictionary<UnitSpec, List<string>>();
    foreach (var name in names)
    {
        if (existing.Contains(name) || units.Any(u => u.ManualNames.Contains(name))) continue;
        // The metadata's name, a function's W form, or a type's under Delphi's prefixes (TDIBSection, PWindowPos).
        var (declarations, _) = Generator.Resolve(metadata, name);
        if (declarations.Count == 0) continue;
        var unit = units[Generator.MappedUnit(units, declarations[0].Namespace)];
        unit.Roots.Add(name);
        if (!added.TryGetValue(unit, out var list)) added[unit] = list = [];
        list.Add(name);
    }
    foreach (var (unit, list) in added)
    {
        var path = Path.Combine(tool, "roots", unit.Name + ".txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.AppendAllLines(path, list);
        Console.WriteLine($"winapi: {list.Count} roots added to roots\\{unit.Name}.txt from {log}");
    }
}
