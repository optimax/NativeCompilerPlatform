// The .nlib native library file (Documents/architecture/nlib-v1-draft.md, sections 3 and 8; TO-DO "Modules: The .nlib
// Container"), shared by every frontend: a header, a table of hashed sections, and the sections' bytes. All numbers are
// little-endian:
//
//     "NLIB"  u16 major  u16 minor  u32 sections
//     per section: u8 length, kind; u8 length, owner; u64 offset; u64 length; SHA-256 of its bytes (32 bytes)
//     the sections' bytes, in the table's order, with nothing between them or after them
//
// The manifest is the first section: its identity's 32 bytes, then its fields as HnirBinary values. Every hash the
// manifest holds is over the table's hashes of the sections it covers, so a reader checks them all from the table and the
// manifest alone, and a build that only binds never reads the code. The writer puts the sections in one order whatever
// order they are given in, and sorts the manifest's lists, so that the same inputs give the same bytes. Nothing here uses
// reflection or Encoding, so the compiler built natively reads and writes .nlibs as Stage 0 does.
using System.Collections.Immutable;
using System.Security.Cryptography;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>The .nlib format's constants, and its writer.</summary>
public static class Nlib
{
    /// <summary>The container's major version, in the header: a reader refuses another. 2: the manifest names a library's
    /// DLL and its layout hash (TO-DO "Modules: ncs Builds a DLL"); 3: the declarations' records say what each language needs
    /// to use another's (NlibDeclarations; "Across" slice 2, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 4); 4: the manifest records the hash of the module's source (NlibManifest.Source; "Across" slice 3, the draft's
    /// section 5.5); 5: a declared interface records its GUID (NlibType.Guid; "Across" slice 5, the draft's section 7.3); 6: a
    /// declared type may be a distinct type (NlibTypeKind.Distinct; the draft's section 6.14), a kind a reader of format 5 refuses;
    /// 7: the manifest records the target platform and pointer size (NlibManifest.Target, NlibManifest.PointerSize; win32-target-v1-draft.md).</summary>
    public const int FormatMajor = 7;

    /// <summary>The container's minor version, in the header: a later minor version adds kinds of section, which a reader
    /// of an earlier one keeps unread, and changes nothing else; a new manifest field is a new major version.</summary>
    public const int FormatMinor = 0;

    /// <summary>The ABI version in the manifest and a DLL's __nc_abi (the object ABI draft, sections 10 and 13): 1 is the
    /// frozen v1; 2 passes a struct beyond 256 bytes by value as the address of the caller's copy and returns one through the
    /// address of the caller's place, a last parameter (TO-DO "Platform: Large Structs by Value"); 3 adds to each counted
    /// descriptor a word after its element word, an array's element type's record (TO-DO "Native C#: Array's Forms of System.Array");
    /// 4 adds to each class descriptor its class side below word 0 (map, instance size, type information, interface table, message
    /// table, allocator, class-side slots) and to each interface descriptor its GUID and kind (Documents/architecture/object-model-v1-draft.md,
    /// section 4.1); 5 makes a class descriptor's word -16, the instance size, the bytes the platform allocates for an object of the
    /// class, its hidden COM fields included (TO-DO "Platform: Classes Laid Out by the Platform's Rules, InstanceSize Included");
    /// 6 adds a class descriptor's word -56, its table of the constructors a handle makes its objects by, the class-side slots
    /// moving down to -64 (TO-DO "Platform: A Constructor That Is Not Virtual, Called Through a Handle of a C# Class");
    /// 7 adds to each interface table a word below its bases' tables, its slot, which an interface comparison reads (TO-DO-PAS
    /// "Platform: An Interface Reference's Slot, Compared as Delphi's"); 8 gives a class descriptor's allocator (word -48) a second
    /// parameter, the memory to begin the object in, null where it takes its own (Documents/architecture/object-model-v1-draft.md,
    /// section 6.5, part A: BeginInstance); 9 returns a result of a struct with value hooks of any size but 0 through the address of
    /// the storage its caller gives, begun, a last parameter, the function returning void (Documents/architecture/strings-and-lifetime-v1-draft.md,
    /// section 9.4; TO-DO "Platform: Results With Value Hooks Given by the Caller (HNIR Format 37, Object ABI 9)").
    /// A reader refuses another version (NlibProblem.UnsupportedAbi), so a .nlib of version 8 is built again.</summary>
    public const int AbiVersion = 9;

    /// <summary>The owner of the platform's sections; a language's view, or a language's own kind of section, is owned
    /// by its language ID.</summary>
    public const string Platform = "platform";

    /// <summary>The kinds of section the platform defines.</summary>
    public const string Manifest = "manifest", Declarations = "declarations", Code = "code", Symbols = "symbols", View = "view", Notices = "notices";

    internal static readonly byte[] Magic = [(byte)'N', (byte)'L', (byte)'I', (byte)'B'];
    internal const int HeaderLength = 12, HashLength = 32, MaxNameLength = 64, MaxSections = 4096;

    /// <summary>A .nlib of the manifest and the sections: the sections in the format's order (the declarations, the views by
    /// language, the symbols, the notices, the other kinds by kind and owner, the code last), the manifest's lists sorted,
    /// its three hashes computed. Throws ArgumentException for a section the format does not allow: a manifest section
    /// (the manifest is written from the manifest), two of one kind and owner, a platform kind owned by a language or a
    /// view owned by the platform, or a kind or owner that is not 1 to 64 lower-case ASCII letters, digits, '-' and '.'.</summary>
    public static NlibWritten Write(NlibManifest manifest, IEnumerable<NlibSection> sections)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(sections);
        var list = new List<NlibSection>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in sections)
        {
            if (section is null || section.Bytes is null) throw new ArgumentException("a section without bytes", nameof(sections));
            if (!IsName(section.Kind) || !IsName(section.Owner))
                throw new ArgumentException($"a section's kind and owner are 1 to {MaxNameLength} lower-case ASCII letters, digits, '-' and '.', not '{section.Kind}' and '{section.Owner}'", nameof(sections));
            if (section.Kind == Manifest) throw new ArgumentException("the manifest section is written from the manifest, not given", nameof(sections));
            if (OwnerProblem(section.Kind, section.Owner) is { } problem) throw new ArgumentException(problem, nameof(sections));
            if (!seen.Add(section.Kind + " " + section.Owner)) throw new ArgumentException($"two {section.Kind} sections owned by '{section.Owner}'", nameof(sections));
            list.Add(section);
        }
        if (list.Count + 1 > MaxSections) throw new ArgumentException($"more than {MaxSections} sections", nameof(sections));
        list.Sort(Compare);

        var entries = list.Select(s => (s.Kind, s.Owner, Hash: SHA256.HashData(s.Bytes))).ToList();
        var written = Canonical(manifest) with
        {
            DeclarationsHash = Hex(EntriesHash(entries.Where(e => e.Kind is Declarations or View))),
            CodeHash = Hex(EntriesHash(entries.Where(e => e.Kind == Code))),
            Identity = "",
        };
        var fields = EncodeManifest(written);
        var identity = IdentityOf(fields, entries);
        var manifestBytes = Concat(identity, fields);
        entries.Insert(0, (Manifest, Platform, SHA256.HashData(manifestBytes)));
        list.Insert(0, new NlibSection(Manifest, Platform, manifestBytes));

        var table = new Buffer();
        table.Add(Magic);
        table.U16(FormatMajor);
        table.U16(FormatMinor);
        table.U32((uint)entries.Count);
        long offset = HeaderLength + entries.Sum(e => (long)EntryLength(e.Kind, e.Owner));
        for (int i = 0; i < entries.Count; i++)
        {
            table.Name(entries[i].Kind);
            table.Name(entries[i].Owner);
            table.U64((ulong)offset);
            table.U64((ulong)list[i].Bytes.LongLength);
            table.Add(entries[i].Hash);
            offset += list[i].Bytes.LongLength;
        }
        var head = table.ToArray();
        var bytes = new byte[offset];
        Array.Copy(head, bytes, head.Length);
        int at = head.Length;
        foreach (var section in list)
        {
            Array.Copy(section.Bytes, 0, bytes, at, section.Bytes.Length);
            at += section.Bytes.Length;
        }
        return new NlibWritten(bytes, written with { Identity = Hex(identity) });
    }

    /// <summary>Bytes as lower-case hexadecimal, as the manifest and diagnostics show hashes.</summary>
    public static string Hex(byte[] bytes)
    {
        const string digits = "0123456789abcdef";
        var chars = new char[bytes.Length * 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            chars[2 * i] = digits[bytes[i] >> 4];
            chars[2 * i + 1] = digits[bytes[i] & 15];
        }
        return new string(chars);
    }

    /// <summary>Whether a string is a SHA-256 as Hex writes it.</summary>
    public static bool IsHash(string? text)
    {
        if (text is null || text.Length != 2 * HashLength) return false;
        foreach (var c in text)
            if (!(c is >= '0' and <= '9' or >= 'a' and <= 'f')) return false;
        return true;
    }

    internal static bool IsName(string? name)
    {
        if (name is null || name.Length == 0 || name.Length > MaxNameLength) return false;
        foreach (var c in name)
            if (!(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '.')) return false;
        return true;
    }

    /// <summary>Why a kind may not have this owner: the platform's kinds are the platform's, a view a language's.</summary>
    internal static string? OwnerProblem(string kind, string owner)
    {
        if (kind is Manifest or Declarations or Code or Symbols or Notices && owner != Platform) return $"the {kind} section is owned by '{Platform}', not '{owner}'";
        if (kind == View && owner == Platform) return $"a view is owned by a language ID, not by '{Platform}'";
        return null;
    }

    static int Rank(string kind) => kind switch { Manifest => 0, Declarations => 1, View => 2, Symbols => 3, Notices => 4, Code => 6, _ => 5 };

    static int Compare(NlibSection a, NlibSection b)
    {
        var rank = Rank(a.Kind).CompareTo(Rank(b.Kind));
        if (rank != 0) return rank;
        var kind = string.CompareOrdinal(a.Kind, b.Kind);
        return kind != 0 ? kind : string.CompareOrdinal(a.Owner, b.Owner);
    }

    static int EntryLength(string kind, string owner) => 1 + kind.Length + 1 + owner.Length + 8 + 8 + HashLength;

    /// <summary>The manifest with its lists sorted, after checking what the format needs of it.</summary>
    static NlibManifest Canonical(NlibManifest m)
    {
        if (string.IsNullOrEmpty(m.Name)) throw new ArgumentException("a .nlib's manifest names its module", "manifest");
        if (m.Version is null || m.LanguageId is null || m.Dialect is null || m.LanguageVersion is null || m.ContractVersion is null)
            throw new ArgumentException("a manifest's texts are not null", "manifest");
        var dependencies = m.Dependencies.IsDefault ? [] : m.Dependencies;
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var d in dependencies)
        {
            if (d is null || string.IsNullOrEmpty(d.Name)) throw new ArgumentException("a dependency without a name", "manifest");
            if (!IsHash(d.Hash)) throw new ArgumentException($"the dependency '{d.Name}' has the hash '{d.Hash}', not a SHA-256 in lower-case hexadecimal", "manifest");
            if (!names.Add(d.Name)) throw new ArgumentException($"the dependency '{d.Name}' is named twice", "manifest");
        }
        if (m.Image is null || m.LayoutHash is null) throw new ArgumentException("a manifest's image and layout hash are text", "manifest");
        if (m.LayoutHash.Length > 0 && !IsHash(m.LayoutHash))
            throw new ArgumentException($"the layout hash '{m.LayoutHash}' is not a SHA-256 in lower-case hexadecimal", "manifest");
        if (m.Image.IndexOfAny(['/', '\\', ':']) >= 0) throw new ArgumentException($"the image '{m.Image}' is not a file name", "manifest");
        if (m.Source is null || m.Source.Length > 0 && !IsHash(m.Source))
            throw new ArgumentException($"the source hash '{m.Source}' is not a SHA-256 in lower-case hexadecimal", "manifest");
        if (m.Target is null) throw new ArgumentException("a manifest's target is text", "manifest");
        if (m.PointerSize is not (0 or 4 or 8))
            throw new ArgumentException($"a manifest's pointer size is 0, 4 or 8, not {m.PointerSize}", "manifest");
        return m with
        {
            Capabilities = Sorted(m.Capabilities),
            Defines = Sorted(m.Defines),
            References = Sorted(m.References),
            Dependencies = [.. dependencies.OrderBy(d => d.Name, StringComparer.Ordinal)],
        };
    }

    static ImmutableArray<string> Sorted(ImmutableArray<string> items)
    {
        if (items.IsDefault) return [];
        if (items.Any(i => i is null)) throw new ArgumentException("a manifest's lists hold no null");
        return [.. items.Distinct(StringComparer.Ordinal).OrderBy(i => i, StringComparer.Ordinal)];
    }

    /// <summary>The manifest's fields but its identity, as HnirBinary values: the versions a reader checks first, then
    /// the texts, the lists and the two hashes.</summary>
    internal static byte[] EncodeManifest(NlibManifest m)
    {
        var w = new HnirBinary.Writer();
        w.Int(m.HnirFormat);
        w.Int(m.AbiVersion);
        w.String(m.Name);
        w.String(m.Version);
        w.String(m.LanguageId);
        w.String(m.Dialect);
        w.String(m.LanguageVersion);
        w.String(m.ContractVersion);
        Texts(w, m.Capabilities);
        Texts(w, m.Defines);
        Texts(w, m.References);
        w.Int(m.Dependencies.Length);
        foreach (var d in m.Dependencies)
        {
            w.String(d.Name);
            w.String(d.Hash);
        }
        w.String(m.Image);
        w.String(m.LayoutHash);
        w.String(m.Source);
        w.String(m.DeclarationsHash);
        w.String(m.CodeHash);
        w.String(m.Target);
        w.Int(m.PointerSize);
        return w.ToArray();
    }

    static void Texts(HnirBinary.Writer w, ImmutableArray<string> texts)
    {
        w.Int(texts.Length);
        foreach (var t in texts) w.String(t);
    }

    /// <summary>The SHA-256 of sections' kinds, owners and hashes, in the table's order.</summary>
    internal static byte[] EntriesHash(IEnumerable<(string Kind, string Owner, byte[] Hash)> entries) => SHA256.HashData(EncodeEntries(entries));

    /// <summary>The identity: the SHA-256 of the manifest's other fields and of every other section's kind, owner and hash.</summary>
    internal static byte[] IdentityOf(byte[] fields, IEnumerable<(string Kind, string Owner, byte[] Hash)> entries) => SHA256.HashData(Concat(fields, EncodeEntries(entries)));

    static byte[] EncodeEntries(IEnumerable<(string Kind, string Owner, byte[] Hash)> entries)
    {
        var b = new Buffer();
        foreach (var (kind, owner, hash) in entries)
        {
            b.Name(kind);
            b.Name(owner);
            b.Add(hash);
        }
        return b.ToArray();
    }

    internal static byte[] Concat(byte[] a, byte[] b)
    {
        var bytes = new byte[a.Length + b.Length];
        Array.Copy(a, bytes, a.Length);
        Array.Copy(b, 0, bytes, a.Length, b.Length);
        return bytes;
    }

    /// <summary>Bytes written in order, little-endian.</summary>
    sealed class Buffer
    {
        byte[] _bytes = new byte[256];
        int _length;

        public void Add(byte b)
        {
            if (_length == _bytes.Length) Array.Resize(ref _bytes, _bytes.Length * 2);
            _bytes[_length++] = b;
        }

        public void Add(byte[] bytes)
        {
            foreach (var b in bytes) Add(b);
        }

        public void U16(int value)
        {
            Add((byte)value);
            Add((byte)(value >> 8));
        }

        public void U32(uint value)
        {
            for (int i = 0; i < 4; i++) Add((byte)(value >> (8 * i)));
        }

        public void U64(ulong value)
        {
            for (int i = 0; i < 8; i++) Add((byte)(value >> (8 * i)));
        }

        /// <summary>A kind or an owner: its length, then its ASCII characters.</summary>
        public void Name(string name)
        {
            Add((byte)name.Length);
            foreach (var c in name) Add((byte)c);
        }

        public byte[] ToArray()
        {
            var bytes = new byte[_length];
            Array.Copy(_bytes, bytes, _length);
            return bytes;
        }
    }
}
