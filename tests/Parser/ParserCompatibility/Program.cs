using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

// Produces reproducible baseline snapshots of syntax structure and diagnostics.
// The parser is whichever Roslyn the project references (ParserCompatibility.csproj): the package, the
// assemblies built from the pinned source, or reduced ones. The JSON is written with Utf8JsonWriter rather
// than reflection-based serialization, so that a trimmed build behaves the same. The corpus is parsed as C# 14,
// Native C#'s language and the newest the pinned Roslyn supports (Preview there is C# Next).
if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: ParserCompatibility <corpus-directory> <output-json>");
    return 2;
}

var corpus = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
var buffer = new MemoryStream();
int count = 0;
using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true }))
{
    json.WriteStartArray();
    foreach (var file in Directory.EnumerateFiles(corpus, "*.cs", SearchOption.AllDirectories)
                                  .OrderBy(x => x, StringComparer.Ordinal))
    {
        var text = File.ReadAllText(file, Encoding.UTF8);
        var tree = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(
            languageVersion: LanguageVersion.CSharp14), path: Path.GetRelativePath(corpus, file));
        var root = tree.GetRoot();
        json.WriteStartObject();
        json.WriteString("file", Path.GetRelativePath(corpus, file).Replace('\\', '/'));
        json.WriteString("sha256", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        json.WriteStartArray("nodeTokenKinds");
        foreach (var node in root.DescendantNodesAndSelf())
            json.WriteStringValue(node.RawKind.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var token in root.DescendantTokens(descendIntoTrivia: true))
            json.WriteStringValue("T:" + token.RawKind.ToString(System.Globalization.CultureInfo.InvariantCulture));
        json.WriteEndArray();
        json.WriteStartArray("diagnostics");
        foreach (var d in tree.GetDiagnostics())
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
Console.WriteLine($"Wrote {count} parser snapshots to {output}");
return 0;
