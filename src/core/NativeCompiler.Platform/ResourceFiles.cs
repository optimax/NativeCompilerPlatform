// The program's resources (TO-DO "M3: Resources and Encodings", the user's answer (a)): the driver reads the .resx
// files beside its sources and gives the frontend their strings (C#'s CSharpFrontend.Resources), which the core's
// ResourceManager finds by name, the invariant culture's only.
using System.Collections.Immutable;
using System.Xml.Linq;
using NativeCompiler.FrontendContract;

namespace NativeCompiler.Platform;

public static class ResourceFiles
{
    /// <summary>
    /// A .resx file's strings, under the base name ResourceManager knows them by: the project's root namespace and the
    /// file's name (`Microsoft.CodeAnalysis.CSharp.CSharpResources`). Entries of another type (files, images) are left out.
    /// </summary>
    public static SourceResource Read(string path, string baseName)
    {
        var strings = XDocument.Load(path).Root!.Elements("data")
            .Where(d => d.Attribute("type") is null && d.Attribute("mimetype") is null && d.Attribute("name") is not null)
            .Select(d => new ResourceString(d.Attribute("name")!.Value, d.Element("value")?.Value ?? ""));
        return new SourceResource(baseName, [.. strings]);
    }
}
