using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

// Produces reproducible snapshots of what binding reports: each corpus file compiled on its own, as a library,
// against the given reference assemblies, and CSharpCompilation.GetDiagnostics (parsing, declarations, method
// bodies and flow analysis; no emit). The binder audit (tools/RoslynDependencyAudit/run-parser-audit.sh) trims
// Roslyn to what this program reaches. As in tests/Parser/ParserCompatibility, the Roslyn is whichever the
// project references, the corpus is parsed as C# 14, and the JSON is written without reflection.
if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: BinderCompatibility <corpus-directory> <reference-assembly-directory> <output-json>");
    return 2;
}

var corpus = Path.GetFullPath(args[0]);
var references = Directory.EnumerateFiles(Path.GetFullPath(args[1]), "*.dll").Order(StringComparer.Ordinal)
    .Select(f => MetadataReference.CreateFromFile(f)).ToArray();
var output = Path.GetFullPath(args[2]);
var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable,
    allowUnsafe: true);
var buffer = new MemoryStream();
int count = 0;
using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
{
    json.WriteStartArray();
    foreach (var file in Directory.EnumerateFiles(corpus, "*.cs", SearchOption.AllDirectories)
                                  .OrderBy(x => x, StringComparer.Ordinal))
    {
        var text = File.ReadAllText(file, Encoding.UTF8);
        var name = Path.GetRelativePath(corpus, file).Replace('\\', '/');
        var tree = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.CSharp14), path: name);
        var compilation = CSharpCompilation.Create(Path.GetFileNameWithoutExtension(file), [tree], references, options);
        json.WriteStartObject();
        json.WriteString("file", name);
        json.WriteString("sha256", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        json.WriteStartArray("diagnostics");
        foreach (var d in compilation.GetDiagnostics().OrderBy(d => d.Location.SourceSpan.Start).ThenBy(d => d.Id, StringComparer.Ordinal))
        {
            json.WriteStartObject();
            json.WriteString("code", d.Id);
            json.WriteString("severity", d.Severity.ToString());
            json.WriteNumber("start", d.Location.SourceSpan.Start);
            json.WriteNumber("length", d.Location.SourceSpan.Length);
            json.WriteEndObject();
        }
        json.WriteEndArray();
        json.WriteEndObject();
        count++;
    }
    json.WriteEndArray();
}
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllBytes(output, buffer.ToArray());
Console.WriteLine($"Wrote {count} binder snapshots to {output}");
return 0;
