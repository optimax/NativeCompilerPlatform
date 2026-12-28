// TrimReport: what of Roslyn does a harness keep, at member level?
//
// Compares Roslyn assemblies built from the pinned source with the same assemblies after ILLink trimmed them
// to what a harness reaches (tools/RoslynDependencyAudit/run-parser-audit.sh): the parser harness, or with
// --name binder the binder harness. A method is kept if one with the same declaring type, name and decoded
// signature survives trimming. The full assemblies' embedded portable PDBs map each method to its source file
// and lines, so the result is reported by source area.
using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;

var a = args.Chunk(2).ToDictionary(p => p[0].TrimStart('-'), p => p[1]);
var roslynRoot = Path.GetFullPath(a["roslyn"]);
var assemblies = a["assemblies"].Split(',');
var outDir = Directory.CreateDirectory(a["out"]).FullName;
var subject = a.GetValueOrDefault("name", "parser");   // names the reports: <name>-trimmed.md and the rest

var rows = new List<AreaRow>();
var totals = new List<object>();
foreach (var name in assemblies)
{
    var full = Methods.Read(Path.Combine(a["full"], name + ".dll"), withPdb: true);
    var trimmed = Methods.Read(Path.Combine(a["trimmed"], name + ".dll"), withPdb: false);
    var kept = trimmed.All.Select(m => m.Key).ToHashSet();
    var keptTypes = trimmed.All.Select(m => m.Type).ToHashSet();
    totals.Add(new
    {
        assembly = name,
        bytes = new { full = new FileInfo(Path.Combine(a["full"], name + ".dll")).Length, trimmed = new FileInfo(Path.Combine(a["trimmed"], name + ".dll")).Length },
        types = new { full = full.TypeCount, trimmed = trimmed.TypeCount },
        methods = new { full = full.All.Count, trimmed = full.All.Count(m => kept.Contains(m.Key)) },
        ilBytes = new { full = full.All.Sum(m => m.IlBytes), trimmed = full.All.Where(m => kept.Contains(m.Key)).Sum(m => m.IlBytes) },
        unmatchedTrimmed = trimmed.All.Count(m => !full.ByKey.ContainsKey(m.Key)),
    });
    foreach (var g in full.All.Where(m => m.File is not null).GroupBy(m => Area(m.File!)))
    {
        var keptHere = g.Where(m => kept.Contains(m.Key)).ToArray();
        rows.Add(new AreaRow(name, g.Key,
            g.Count(), keptHere.Length,
            g.Sum(m => m.IlBytes), keptHere.Sum(m => m.IlBytes),
            g.Select(m => m.File!).Distinct().Count(), keptHere.Select(m => m.File!).Distinct().Count(),
            g.SelectMany(m => m.Lines).Distinct().Count(), keptHere.SelectMany(m => m.Lines).Distinct().Count()));
    }
    File.WriteAllLines(Path.Combine(outDir, $"{subject}-trimmed-files-{name}.txt"),
        full.All.Where(m => kept.Contains(m.Key) && m.File is not null).Select(m => Relative(m.File!)).Distinct()
            .OrderBy(f => f, StringComparer.Ordinal));

    // For ParserExtract: the kept types (metadata names), fields, and the source lines of the kept methods.
    if (a.TryGetValue("kept-out", out var keptOut))
    {
        Directory.CreateDirectory(keptOut);
        File.WriteAllText(Path.Combine(keptOut, $"kept-{name}.json"), JsonSerializer.Serialize(new
        {
            types = trimmed.TypeNames.Select(t => t.Replace('/', '+')).OrderBy(t => t, StringComparer.Ordinal).ToArray(),
            fields = trimmed.FieldKeys.Select(f => f.Replace('/', '+')).OrderBy(f => f, StringComparer.Ordinal).ToArray(),
            methods = full.All.Where(m => kept.Contains(m.Key) && m.File is not null)
                .SelectMany(m => m.Lines).Distinct().OrderBy(l => l, StringComparer.Ordinal).ToArray(),
            // Kept interface implementations: "Type::Interface", open generic names.
            interfaces = trimmed.InterfaceKeys.Select(k => k.Replace('/', '+')).Distinct().OrderBy(k => k, StringComparer.Ordinal).ToArray(),
            // Kept methods without IL (interface, abstract, extern): "Type::Name/ParameterCount".
            bodiless = trimmed.All.Where(m => m.IlBytes == 0).Select(m => m.Bodiless.Replace('/', '+').Replace("++", "/"))
                .Distinct().OrderBy(b => b, StringComparer.Ordinal).ToArray(),
        }));
    }
}

// The .NET surface the kept code uses: type references from the trimmed assemblies into other assemblies.
var external = assemblies.SelectMany(name => ExternalTypes(Path.Combine(a["trimmed"], name + ".dll")))
    .Where(t => !assemblies.Contains(t.Assembly)).Distinct().OrderBy(t => t.Type, StringComparer.Ordinal).ToArray();
string[] flaggedPrefixes = ["System.WeakReference", "System.Runtime.CompilerServices.ConditionalWeakTable", "System.GC",
    "System.Runtime.InteropServices.SafeHandle", "System.Runtime.InteropServices.GCHandle", "System.Threading.", "System.Reflection.",
    "System.Runtime.CompilerServices.Unsafe", "System.Runtime.InteropServices.MemoryMarshal"];
var flagged = external.Where(t => flaggedPrefixes.Any(f => t.Type.StartsWith(f, StringComparison.Ordinal))).ToArray();

File.WriteAllText(Path.Combine(outDir, $"{subject}-trimmed.json"), JsonSerializer.Serialize(new
    {
        totals, areas = rows,
        externalTypes = external.Select(t => t.Assembly + "|" + t.Type).ToArray(),
        flagged = flagged.Select(t => t.Type).ToArray(),
    },
    new JsonSerializerOptions { WriteIndented = true }) + "\n");

var md = new StringBuilder();
md.AppendLine($"# Roslyn {subject}, trimmed to what it needs");
md.AppendLine();
md.AppendLine($"Generated by `tools/RoslynDependencyAudit/TrimReport` from the source-built assemblies and the same assemblies trimmed by ILLink (`TrimMode=full`) for the {subject} harness; method, file and line counts come from the full assemblies' embedded PDBs. The method is in `tools/RoslynDependencyAudit/README.md`.");
md.AppendLine();
md.AppendLine("| Assembly | Bytes | Types | Methods | IL bytes |");
md.AppendLine("|---|---:|---:|---:|---:|");
foreach (dynamic t in totals)
    md.AppendLine($"| `{t.assembly}` | {t.bytes.trimmed:N0} of {t.bytes.full:N0} | {t.types.trimmed:N0} of {t.types.full:N0} | {t.methods.trimmed:N0} of {t.methods.full:N0} | {t.ilBytes.trimmed:N0} of {t.ilBytes.full:N0} |");
md.AppendLine();
md.AppendLine("## By source area");
md.AppendLine();
md.AppendLine("Kept of total, in the full assembly. Lines are the distinct source lines with sequence points.");
md.AppendLine();
md.AppendLine("| Assembly | Area | Methods | IL bytes | Files | Lines |");
md.AppendLine("|---|---|---:|---:|---:|---:|");
foreach (var r in rows.OrderBy(r => r.Assembly, StringComparer.Ordinal).ThenByDescending(r => r.KeptIl))
    md.AppendLine($"| {r.Assembly.Replace("Microsoft.CodeAnalysis", "MCA")} | {r.Area} | {r.KeptMethods:N0} / {r.Methods:N0} | {r.KeptIl:N0} / {r.Il:N0} | {r.KeptFiles} / {r.Files} | {r.KeptLines:N0} / {r.Lines:N0} |");
md.AppendLine();
md.AppendLine("## .NET types the kept code uses");
md.AppendLine();
md.AppendLine($"{external.Length} types from {external.Select(t => t.Assembly).Distinct().Count()} assemblies, by namespace:");
md.AppendLine();
md.AppendLine("| Namespace | Types |");
md.AppendLine("|---|---:|");
foreach (var g in external.GroupBy(t => t.Type.LastIndexOf('.') is var d and > 0 ? t.Type[..d] : "").OrderByDescending(g => g.Count()))
    md.AppendLine($"| `{g.Key}` | {g.Count()} |");
md.AppendLine();
md.AppendLine("### Facilities that assume a garbage collector or a managed runtime (Plan §8.4)");
md.AppendLine();
foreach (var f in flagged) md.AppendLine($"- `{f.Type}`");
if (flagged.Length == 0) md.AppendLine("- none");
File.WriteAllText(Path.Combine(outDir, $"{subject}-trimmed.md"), md.ToString());

static IEnumerable<(string Assembly, string Type)> ExternalTypes(string dll)
{
    using var pe = new PEReader(File.OpenRead(dll));
    var md = pe.GetMetadataReader();
    var names = new SignatureNames(md);
    var list = new List<(string, string)>();
    foreach (var h in md.TypeReferences)
    {
        var r = md.GetTypeReference(h);
        var scope = r.ResolutionScope;
        while (scope.Kind == HandleKind.TypeReference) scope = md.GetTypeReference((TypeReferenceHandle)scope).ResolutionScope;
        if (scope.Kind != HandleKind.AssemblyReference) continue;
        var assembly = md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)scope).Name);
        list.Add((assembly, names.GetTypeFromReference(md, h, 0)));
    }
    return list;
}
foreach (dynamic t in totals)
    Console.WriteLine($"{t.assembly}: methods {t.methods.trimmed}/{t.methods.full}, IL {t.ilBytes.trimmed}/{t.ilBytes.full}, unmatched trimmed methods {t.unmatchedTrimmed}");
return 0;

string Relative(string path) => Path.GetRelativePath(roslynRoot, path).Replace('\\', '/');

string Area(string path)
{
    var rel = Relative(path);
    string[] prefixes = ["src/Compilers/Core/Portable/", "src/Compilers/CSharp/Portable/", "src/Compilers/", "src/Dependencies/"];
    string[] labels = ["Core/", "CSharp/", "Compilers/", "Dependencies/"];
    for (int i = 0; i < prefixes.Length; i++)
        if (rel.StartsWith(prefixes[i], StringComparison.Ordinal))
        {
            var rest = rel[prefixes[i].Length..].Split('/');
            return labels[i] + (rest.Length > 1 ? rest[0] : "(root)");
        }
    // Outside Roslyn's tree: above its root, or on another drive (the relative path is then the absolute one).
    return rel.Contains("/obj/", StringComparison.Ordinal) || rel.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(rel)
        ? "generated or external" : rel.Split('/')[0];
}

sealed record AreaRow(string Assembly, string Area, int Methods, int KeptMethods, long Il, long KeptIl,
    int Files, int KeptFiles, int Lines, int KeptLines);

sealed record MethodInfo(string Key, string Type, int IlBytes, string? File, string[] Lines, string Bodiless);

sealed class Methods
{
    public required List<MethodInfo> All { get; init; }
    public required Dictionary<string, MethodInfo> ByKey { get; init; }
    public required int TypeCount { get; init; }
    public required string[] TypeNames { get; init; }
    public required string[] FieldKeys { get; init; }
    public required string[] InterfaceKeys { get; init; }

    public static Methods Read(string path, bool withPdb)
    {
        using var pe = new PEReader(File.OpenRead(path));
        var md = pe.GetMetadataReader();
        MetadataReader? pdb = null;
        MetadataReaderProvider? pdbProvider = null;
        if (withPdb)
        {
            var entry = pe.ReadDebugDirectory().FirstOrDefault(e => e.Type == DebugDirectoryEntryType.EmbeddedPortablePdb);
            if (entry.DataSize == 0) throw new InvalidOperationException("no embedded portable PDB in " + path);
            pdbProvider = pe.ReadEmbeddedPortablePdbDebugDirectoryData(entry);
            pdb = pdbProvider.GetMetadataReader();
        }
        var names = new SignatureNames(md);
        var list = new List<MethodInfo>();
        var typeNames = new List<string>();
        var fieldKeys = new List<string>();
        var interfaceKeys = new List<string>();
        foreach (var th in md.TypeDefinitions)
        {
            var typeName = names.TypeName(th);
            var type = md.GetTypeDefinition(th);
            typeNames.Add(typeName);
            foreach (var fh in type.GetFields())
                fieldKeys.Add(typeName + "::" + md.GetString(md.GetFieldDefinition(fh).Name));
            foreach (var ih in type.GetInterfaceImplementations())
            {
                var handle = md.GetInterfaceImplementation(ih).Interface;
                var iface = handle.Kind switch
                {
                    HandleKind.TypeDefinition => names.TypeName((TypeDefinitionHandle)handle),
                    HandleKind.TypeReference => names.GetTypeFromReference(md, (TypeReferenceHandle)handle, 0),
                    _ => names.GetTypeFromSpecification(md, null, (TypeSpecificationHandle)handle, 0),
                };
                var lt = iface.IndexOf('<');
                interfaceKeys.Add(typeName + "::" + (lt < 0 ? iface : iface[..lt]));
            }
            foreach (var mh in type.GetMethods())
            {
                var m = md.GetMethodDefinition(mh);
                var sig = m.DecodeSignature(names, null);
                var key = $"{typeName}::{md.GetString(m.Name)}`{sig.GenericParameterCount}({string.Join(",", sig.ParameterTypes)}):{sig.ReturnType}";
                int il = m.RelativeVirtualAddress == 0 ? 0 : pe.GetMethodBody(m.RelativeVirtualAddress).Size;
                string? file = null;
                string[] lines = [];
                if (pdb is not null)
                {
                    var info = pdb.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(mh)));
                    var points = info.SequencePointsBlob.IsNil ? [] : info.GetSequencePoints().Where(p => !p.IsHidden).ToArray();
                    if (points.Length > 0)
                    {
                        file = pdb.GetString(pdb.GetDocument(points[0].Document).Name);
                        lines = points.Select(p => pdb.GetString(pdb.GetDocument(p.Document).Name) + ":" + p.StartLine).Distinct().ToArray();
                    }
                }
                // Type and name joined by "::"; nested types use "/" in typeName, the separator "//" marks the count.
                list.Add(new MethodInfo(key, typeName, il, file, lines,
                    $"{typeName}::{md.GetString(m.Name)}//{sig.ParameterTypes.Length}"));
            }
        }
        pdbProvider?.Dispose();
        var byKey = new Dictionary<string, MethodInfo>();
        foreach (var m in list) byKey.TryAdd(m.Key, m);
        return new Methods { All = list, ByKey = byKey, TypeCount = md.TypeDefinitions.Count, TypeNames = typeNames.ToArray(), FieldKeys = fieldKeys.ToArray(), InterfaceKeys = interfaceKeys.ToArray() };
    }
}

/// <summary>Renders signature types as stable names, the same for the full and the trimmed assembly.</summary>
sealed class SignatureNames(MetadataReader md) : ISignatureTypeProvider<string, object?>
{
    public string TypeName(TypeDefinitionHandle h)
    {
        var t = md.GetTypeDefinition(h);
        var name = md.GetString(t.Name);
        var outer = t.GetDeclaringType();
        return outer.IsNil ? Qualify(md.GetString(t.Namespace), name) : TypeName(outer) + "/" + name;
    }

    static string Qualify(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => TypeName(handle);

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var r = reader.GetTypeReference(handle);
        var name = reader.GetString(r.Name);
        return r.ResolutionScope.Kind == HandleKind.TypeReference
            ? GetTypeFromReference(reader, (TypeReferenceHandle)r.ResolutionScope, rawTypeKind) + "/" + name
            : Qualify(reader.GetString(r.Namespace), name);
    }

    public string GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte rawTypeKind) =>
        reader.GetTypeSpecification(handle).DecodeSignature(this, context);

    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + new string(',', shape.Rank - 1) + "]";
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetPinnedType(string elementType) => elementType + " pinned";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? context, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType + (isRequired ? " modreq(" : " modopt(") + modifier + ")";
    public string GetFunctionPointerType(MethodSignature<string> signature) => "fnptr(" + string.Join(",", signature.ParameterTypes) + "):" + signature.ReturnType;
}
