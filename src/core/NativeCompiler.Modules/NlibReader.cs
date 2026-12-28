// A .nlib read (Documents/architecture/nlib-v1-draft.md, sections 3 and 8): its header and table, then its manifest,
// checked in the draft's order (the container's version, then the HNIR and ABI versions, then the manifest's hashes
// against the table); every other section is read only when asked for, its bytes checked against its hash. A section of
// a kind this reader does not know is listed and kept, never interpreted.
using System.Collections.Immutable;
using System.Security.Cryptography;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>A .nlib open for reading. Throws NlibException for a file it refuses, with the reason.</summary>
public sealed class NlibReader : IDisposable
{
    /// <summary>The longest section read: .NET's longest byte array (Array.MaxLength, which the native core has not).</summary>
    const long MaxSection = 0x7FFFFFC7;

    readonly Stream _stream;
    readonly bool _owned;
    readonly string _name;

    /// <summary>The file's minor format version, which may be later than Nlib.FormatMinor.</summary>
    public int FormatMinor { get; }

    /// <summary>The table: every section, the manifest first, in the file's order.</summary>
    public ImmutableArray<NlibEntry> Entries { get; }

    /// <summary>The manifest, its hashes checked against the table.</summary>
    public NlibManifest Manifest { get; }

    /// <summary>
    /// For the checks: called with a .nlib's path, as given, each time one is opened from its file (Open, NlibLibrary.Read), so
    /// that they can count that a build reads each library once (the driver draft's slice 4, Documents/architecture/
    /// native-compiler-platform-driver-draft.md, section 4).
    /// </summary>
    public static Action<string>? FileOpened { get; set; }

    /// <summary>
    /// The .nlib at a path; where a library set the build read serves it on this thread (LibrarySet.Serve), the library read,
    /// its file not opened again, or what reading it threw thrown again.
    /// </summary>
    public static NlibReader Open(string path)
    {
        if (LibrarySet.Served(path) is { } served) return served;
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        FileOpened?.Invoke(path);
        try
        {
            return new NlibReader(stream, true, "'" + path + "'");
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>A reader of a library read (NlibLibrary.Reader, LibrarySet.Served): its table and manifest as read, its bytes those read.</summary>
    internal NlibReader(NlibLibrary library, string name)
    {
        _stream = new MemoryStream(library.Bytes, false);
        _owned = true;
        _name = name;
        FormatMinor = library.FormatMinor;
        Entries = library.Entries;
        Manifest = library.Manifest;
    }

    /// <summary>The .nlib of bytes.</summary>
    public static NlibReader Read(byte[] bytes) => new(new MemoryStream(bytes), true, "the .nlib");

    /// <summary>The .nlib in a seekable stream, which the reader does not close; the name is what its messages call it.</summary>
    public static NlibReader Read(Stream stream, string name) => new(stream, false, name);

    NlibReader(Stream stream, bool owned, string name)
    {
        _stream = stream;
        _owned = owned;
        _name = name;
        var length = stream.Length;
        stream.Position = 0;

        var header = new byte[Nlib.HeaderLength];
        var got = ReadUpTo(header);
        if (got < 4 || header[0] != Nlib.Magic[0] || header[1] != Nlib.Magic[1] || header[2] != Nlib.Magic[2] || header[3] != Nlib.Magic[3])
            throw Fail(NlibProblem.NotAnNlib, "is not a .nlib: it does not begin with NLIB");
        if (got < header.Length) throw Fail(NlibProblem.Truncated, "ends within its header");
        int major = header[4] | header[5] << 8, minor = header[6] | header[7] << 8;
        if (major < Nlib.FormatMajor)
            throw Fail(NlibProblem.UnsupportedFormat, $"is in .nlib format {major}.{minor}, which this compiler no longer reads: it reads format {Nlib.FormatMajor}, so the library must be built again");
        if (major != Nlib.FormatMajor)
            throw Fail(NlibProblem.UnsupportedFormat, $"is in .nlib format {major}.{minor}; this compiler reads format {Nlib.FormatMajor}");
        FormatMinor = minor;
        var count = (uint)(header[8] | header[9] << 8 | header[10] << 16 | header[11] << 24);
        if (count == 0 || count > Nlib.MaxSections) throw Fail(NlibProblem.Damaged, $"is damaged: its table lists {count} sections");

        var entries = ImmutableArray.CreateBuilder<NlibEntry>((int)count);
        var hashes = new List<byte[]>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < count; i++)
        {
            var kind = Name();
            var owner = Name();
            var fixedPart = Take(8 + 8 + Nlib.HashLength);
            var offset = U64(fixedPart, 0);
            var size = U64(fixedPart, 8);
            if (offset > long.MaxValue || size > long.MaxValue) throw Fail(NlibProblem.Damaged, $"is damaged: its {kind} section is placed beyond any file");
            var hash = fixedPart[16..];
            if (i == 0 && (kind != Nlib.Manifest || owner != Nlib.Platform)) throw Fail(NlibProblem.Damaged, "is damaged: its table does not begin with its manifest");
            if (Nlib.OwnerProblem(kind, owner) is { } problem) throw Fail(NlibProblem.Damaged, "is damaged: " + problem);
            if (!seen.Add(kind + " " + owner)) throw Fail(NlibProblem.Damaged, $"is damaged: its table lists two {kind} sections owned by '{owner}'");
            entries.Add(new NlibEntry(kind, owner, (long)offset, (long)size, Nlib.Hex(hash)));
            hashes.Add(hash);
        }
        long expected = stream.Position;
        foreach (var entry in entries)
        {
            if (entry.Offset != expected) throw Fail(NlibProblem.Damaged, $"is damaged: its {entry.Kind} section is not where its table says");
            if (entry.Length > long.MaxValue - expected) throw Fail(NlibProblem.Damaged, $"is damaged: its {entry.Kind} section is placed beyond any file");
            expected += entry.Length;
        }
        if (expected > length) throw Fail(NlibProblem.Truncated, $"ends before its sections do: it has {length} bytes, its table {expected}");
        if (expected < length) throw Fail(NlibProblem.Damaged, $"is damaged: it has {length - expected} bytes after its last section");
        Entries = entries.MoveToImmutable();

        var manifestBytes = Section(Entries[0]);
        if (manifestBytes.Length < Nlib.HashLength) throw Fail(NlibProblem.Damaged, "is damaged: its manifest is too short");
        var identity = manifestBytes[..Nlib.HashLength];
        var fields = manifestBytes[Nlib.HashLength..];
        var manifest = DecodeManifest(fields) with { Identity = Nlib.Hex(identity) };
        var others = Enumerable.Range(1, Entries.Length - 1).Select(i => (Entries[i].Kind, Entries[i].Owner, Hash: hashes[i])).ToList();
        if (Nlib.Hex(Nlib.EntriesHash(others.Where(e => e.Kind is Nlib.Declarations or Nlib.View))) != manifest.DeclarationsHash)
            throw Fail(NlibProblem.Damaged, "is damaged: its manifest's declarations hash is not that of its declarations and views");
        if (Nlib.Hex(Nlib.EntriesHash(others.Where(e => e.Kind == Nlib.Code))) != manifest.CodeHash)
            throw Fail(NlibProblem.Damaged, "is damaged: its manifest's code hash is not that of its code");
        if (Nlib.Hex(Nlib.IdentityOf(fields, others)) != manifest.Identity)
            throw Fail(NlibProblem.Damaged, "is damaged: its identity is not that of its manifest and sections");
        Manifest = manifest;
    }

    /// <summary>Whether the .nlib has a section of this kind and owner.</summary>
    public bool Has(string kind, string owner = Nlib.Platform) => Find(kind, owner) is not null;

    /// <summary>The table's entry of a section, or null.</summary>
    public NlibEntry? Find(string kind, string owner = Nlib.Platform)
    {
        foreach (var entry in Entries)
            if (entry.Kind == kind && entry.Owner == owner) return entry;
        return null;
    }

    /// <summary>The bytes of a section, checked against its hash, or null if the .nlib has none of this kind and owner.</summary>
    public byte[]? Section(string kind, string owner = Nlib.Platform) => Find(kind, owner) is { } entry ? Section(entry) : null;

    /// <summary>The bytes of a section of the table, checked against its hash.</summary>
    public byte[] Section(NlibEntry entry)
    {
        if (entry.Length > MaxSection) throw Fail(NlibProblem.Damaged, $"is damaged: its {entry.Kind} section is larger than this compiler reads");
        var bytes = new byte[entry.Length];
        _stream.Position = entry.Offset;
        if (ReadUpTo(bytes) < bytes.Length) throw Fail(NlibProblem.Truncated, $"ends within its {entry.Kind} section");
        if (Nlib.Hex(SHA256.HashData(bytes)) != entry.Hash)
            throw Fail(NlibProblem.Damaged, $"is damaged: its {entry.Kind} section ({entry.Owner}) does not match its hash");
        return bytes;
    }

    public void Dispose()
    {
        if (_owned) _stream.Dispose();
    }

    /// <summary>The manifest's fields: the versions first, refused before anything else is read, then the rest.</summary>
    NlibManifest DecodeManifest(byte[] fields)
    {
        var r = new HnirBinary.Reader(fields);
        try
        {
            var hnir = r.Int();
            var abi = r.Int();
            if (hnir != HnirBinary.FormatVersion)
                throw Fail(NlibProblem.UnsupportedHnir, $"holds HNIR of format {hnir}; this compiler reads format {HnirBinary.FormatVersion}");
            if (abi != Nlib.AbiVersion) throw Fail(NlibProblem.UnsupportedAbi, $"is of ABI version {abi}; this compiler's is {Nlib.AbiVersion}");
            var name = Text(r);
            var version = Text(r);
            var languageId = Text(r);
            var dialect = Text(r);
            var languageVersion = Text(r);
            var contractVersion = Text(r);
            var capabilities = Texts(r, fields.Length);
            var defines = Texts(r, fields.Length);
            var references = Texts(r, fields.Length);
            var count = Count(r, fields.Length);
            var dependencies = ImmutableArray.CreateBuilder<NlibDependency>(count);
            for (int i = 0; i < count; i++)
            {
                var dependency = Text(r);
                var hash = Text(r);
                if (!Nlib.IsHash(hash)) throw Fail(NlibProblem.Damaged, $"is damaged: its dependency '{dependency}' has no hash");
                dependencies.Add(new NlibDependency(dependency, hash));
            }
            var image = Text(r);
            var layoutHash = Text(r);
            if (layoutHash.Length > 0 && !Nlib.IsHash(layoutHash)) throw Fail(NlibProblem.Damaged, "is damaged: its layout hash is not a hash");
            var source = Text(r);
            if (source.Length > 0 && !Nlib.IsHash(source)) throw Fail(NlibProblem.Damaged, "is damaged: its source hash is not a hash");
            var declarationsHash = Text(r);
            var codeHash = Text(r);
            var target = Text(r);
            var pointerSize = r.Int();
            if (pointerSize is not (0 or 4 or 8))
                throw Fail(NlibProblem.Damaged, $"is damaged: its manifest has pointer size {pointerSize}");
            if (!r.AtEnd) throw Fail(NlibProblem.Damaged, "is damaged: its manifest has more than this format's fields");
            return new NlibManifest
            {
                Name = name, Version = version, LanguageId = languageId, Dialect = dialect, LanguageVersion = languageVersion,
                ContractVersion = contractVersion, Capabilities = capabilities, HnirFormat = hnir, AbiVersion = abi, Target = target,
                PointerSize = pointerSize, Defines = defines, References = references, Dependencies = dependencies.MoveToImmutable(),
                Image = image, LayoutHash = layoutHash, Source = source, DeclarationsHash = declarationsHash, CodeHash = codeHash,
            };
        }
        catch (Exception e) when (e is InvalidDataException or IndexOutOfRangeException or ArgumentOutOfRangeException or OverflowException or OutOfMemoryException)
        {
            throw Fail(NlibProblem.Damaged, "is damaged: its manifest cannot be read");
        }
    }

    string Text(HnirBinary.Reader r) => r.String() ?? throw Fail(NlibProblem.Damaged, "is damaged: its manifest has a null text");

    int Count(HnirBinary.Reader r, int limit)
    {
        var count = r.Int();
        if (count < 0 || count > limit) throw Fail(NlibProblem.Damaged, "is damaged: its manifest has a list longer than itself");
        return count;
    }

    ImmutableArray<string> Texts(HnirBinary.Reader r, int limit)
    {
        var count = Count(r, limit);
        var texts = ImmutableArray.CreateBuilder<string>(count);
        for (int i = 0; i < count; i++) texts.Add(Text(r));
        return texts.MoveToImmutable();
    }

    /// <summary>A kind or an owner of the table.</summary>
    string Name()
    {
        var length = Take(1)[0];
        var bytes = Take(length);
        var chars = new char[length];
        for (int i = 0; i < length; i++) chars[i] = (char)bytes[i];
        var name = new string(chars);
        if (!Nlib.IsName(name)) throw Fail(NlibProblem.Damaged, "is damaged: its table has a section of a kind or owner that is not a name");
        return name;
    }

    byte[] Take(int count)
    {
        var bytes = new byte[count];
        if (ReadUpTo(bytes) < count) throw Fail(NlibProblem.Truncated, "ends within its table");
        return bytes;
    }

    int ReadUpTo(byte[] bytes)
    {
        int got = 0;
        while (got < bytes.Length)
        {
            var n = _stream.Read(bytes, got, bytes.Length - got);
            if (n <= 0) break;
            got += n;
        }
        return got;
    }

    static ulong U64(byte[] bytes, int at)
    {
        ulong value = 0;
        for (int i = 7; i >= 0; i--) value = value << 8 | bytes[at + i];
        return value;
    }

    NlibException Fail(NlibProblem problem, string text) => new(problem, _name + " " + text);
}
