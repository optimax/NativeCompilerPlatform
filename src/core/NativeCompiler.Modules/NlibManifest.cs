// What a .nlib says about itself (Documents/architecture/nlib-v1-draft.md, sections 3 and 8): its manifest, its sections
// as given to the writer and as its table lists them, and what a reader refuses.
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>A module's manifest: its identity, the frontend that produced it, the versions a reader checks first, the build
/// options that change what it holds, and its dependencies. The writer sorts the lists and computes the three hashes; a
/// reader checks them against the sections' table.</summary>
public sealed record NlibManifest
{
    /// <summary>The module's name, as other modules name it.</summary>
    public required string Name { get; init; }

    /// <summary>The module's version, as its producer gives it.</summary>
    public required string Version { get; init; }

    /// <summary>The producing frontend's language ID (the frontend contract's), such as native-csharp or native-pascal.</summary>
    public required string LanguageId { get; init; }

    /// <summary>The frontend's dialect, as its descriptor gives it.</summary>
    public string Dialect { get; init; } = "";

    /// <summary>The language's version the module was written in, such as 14 for C#.</summary>
    public string LanguageVersion { get; init; } = "";

    /// <summary>The frontend contract's version the frontend implements, such as 1.0.</summary>
    public string ContractVersion { get; init; } = "";

    /// <summary>The platform capabilities the module's HNIR uses.</summary>
    public ImmutableArray<string> Capabilities { get; init; } = [];

    /// <summary>The version of the HNIR bytes in the code section (HnirBinary.FormatVersion).</summary>
    public int HnirFormat { get; init; } = HnirBinary.FormatVersion;

    /// <summary>The ABI version (Nlib.AbiVersion).</summary>
    public int AbiVersion { get; init; } = Nlib.AbiVersion;

    /// <summary>The target platform the .nlib was built for (such as win-x64, win-x86, linux-x64); empty where target-neutral.</summary>
    public string Target { get; init; } = "";

    /// <summary>The target pointer size in bytes (4 or 8); 0 where target-neutral.</summary>
    public int PointerSize { get; init; }

    /// <summary>The preprocessor symbols the module was built with.</summary>
    public ImmutableArray<string> Defines { get; init; } = [];

    /// <summary>The metadata references the module was built against, by name.</summary>
    public ImmutableArray<string> References { get; init; } = [];

    /// <summary>The modules this one was built against, each by name and the hash of it that it was built against.</summary>
    public ImmutableArray<NlibDependency> Dependencies { get; init; } = [];

    /// <summary>
    /// The file name of the DLL that holds the module's code, for a library built as one (ncs --target library; the object ABI
    /// draft, section 10): its clients import the code from it instead of joining it. Empty for a library whose code they join.
    /// </summary>
    public string Image { get; init; } = "";

    /// <summary>The SHA-256, in hexadecimal, of the DLL's public surface's layout (NlibLayout.Hash); empty without a DLL.</summary>
    public string LayoutHash { get; init; } = "";

    /// <summary>
    /// The SHA-256, in hexadecimal, of the source the module was built from, as its producer computes it (Native Pascal's unit's
    /// text with its included files'; "Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.5): a
    /// module built while this one was compiled from its source names it by this hash rather than by its declarations' hash
    /// (NlibDependency). Empty for none.
    /// </summary>
    public string Source { get; init; } = "";

    /// <summary>The SHA-256, in hexadecimal, of the declarations section and the language views: what a client bound against.</summary>
    public string DeclarationsHash { get; init; } = "";

    /// <summary>The SHA-256, in hexadecimal, of the code section.</summary>
    public string CodeHash { get; init; } = "";

    /// <summary>The SHA-256, in hexadecimal, of everything else in the manifest and of every other section's hash.</summary>
    public string Identity { get; init; } = "";
}

/// <summary>
/// A module a .nlib was built against, by name and a SHA-256 in hexadecimal: a module's declarations' hash (its manifest's
/// DeclarationsHash), what the .nlib bound against, so that a change in that module's code alone leaves it valid (the draft's
/// section 8, rule 1); a module's source hash (its manifest's Source), where it was compiled from its source in the same build;
/// or, for what is not a module, such as the compiler that made a native core, a hash its producer defines.
/// </summary>
public sealed record NlibDependency(string Name, string Hash);

/// <summary>A section given to the writer: its kind, its owner (Nlib.Platform, or the language ID of a view or of a
/// language's extension) and its bytes.</summary>
public sealed record NlibSection(string Kind, string Owner, byte[] Bytes);

/// <summary>A section as a .nlib's table lists it: where its bytes are and their SHA-256, in hexadecimal.</summary>
public sealed record NlibEntry(string Kind, string Owner, long Offset, long Length, string Hash);

/// <summary>What Nlib.Write made: the file's bytes, and the manifest it holds, its lists sorted and its hashes computed.</summary>
public sealed record NlibWritten(byte[] Bytes, NlibManifest Manifest);

/// <summary>Why a reader refuses a .nlib.</summary>
public enum NlibProblem
{
    /// <summary>The file does not begin with NLIB.</summary>
    NotAnNlib,
    /// <summary>The container's major version is not the one this compiler reads.</summary>
    UnsupportedFormat,
    /// <summary>The code's HNIR bytes are of another version.</summary>
    UnsupportedHnir,
    /// <summary>The ABI version is not this compiler's.</summary>
    UnsupportedAbi,
    /// <summary>The file ends before what its header and table say it holds.</summary>
    Truncated,
    /// <summary>The file's bytes do not match its hashes or its table, or its manifest cannot be read.</summary>
    Damaged,
}

/// <summary>A .nlib a reader refuses, and why.</summary>
public sealed class NlibException(NlibProblem problem, string message) : Exception(message)
{
    /// <summary>Why the reader refused it.</summary>
    public NlibProblem Problem { get; } = problem;
}
