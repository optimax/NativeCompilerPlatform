// What two links of the same objects write differently (the root implementation.md, section 4, "Deterministic rebuilds keep the
// link's timestamp"; TO-DO "Platform: Reproducible Executables and the Core's Cache Keyed by Content"): lld-link gets no /Brepro,
// so it writes the moment of the link into the image, and two builds of the same program differ there. A check that compares two
// executables leaves these ranges out (tests\SelfHost, Stage 2's and Stage 3's ncs.exe), and so does the hash of a compiler's
// content that the native core's cache is keyed by (the C# frontend's NativeCoreLibrary), so that a compiler built again from the
// same source is the same compiler there.
using System.Security.Cryptography;

namespace NativeCompiler.Linker;

/// <summary>A range of an image that the link writes from the moment it runs: what it is, its offset in the file, and its length.</summary>
public sealed record LinkStamp(string What, long Offset, int Length);

public static class LinkStamps
{
    /// <summary>The parts ContentHash hashes at once, and how many at most.</summary>
    const int PartSize = 4 << 20, PartsAtOnce = 8;

    /// <summary>
    /// The stamps the link wrote in a PE image, found from its headers; none where the stream is no PE image: the COFF header's
    /// TimeDateStamp, and in an image linked with debug information (/debug; Documents/architecture/native-debug-info-v1-draft.md,
    /// section 6) the TimeDateStamp of each entry of its debug directory (IMAGE_DEBUG_DIRECTORY's, at 4 in each 28-byte entry, which
    /// the optional header's data directory 6 locates through the section table) and the 8 bytes of the PDB's GUID that lld-link
    /// hashes from the PDB, which records the moment (the first 8 of the GUID after "RSDS" in the CodeView record an entry of type 2
    /// points to; its last 8 are "LLD PDB.").
    /// </summary>
    public static LinkStamp[] Of(Stream image)
    {
        // Mach-O thin (MH_MAGIC_64: 0xFEEDFACF) and universal fat (FAT_MAGIC: 0xCAFEBABE, FAT_MAGIC_64: 0xCAFEBABF) images:
        // mask each slice's 16-byte LC_UUID load command (cmd 0x1B) if present.
        var magic = new byte[4];
        image.Position = 0;
        if (image.ReadAtLeast(magic, 4, throwOnEndOfStream: false) == 4)
        {
            uint le = UInt32(magic, 0);
            if (le == 0xFEEDFACFu) return MachOStamps(image, 0);
            uint be = UInt32BE(magic, 0);
            if (be is 0xCAFEBABEu or 0xCAFEBABFu) return MachOFatStamps(image, be == 0xCAFEBABFu);
        }

        // The DOS header begins "MZ" and gives the offset of "PE\0\0" at 0x3C; the COFF header follows that signature:
        // Machine (2 bytes), NumberOfSections (2), TimeDateStamp (4), PointerToSymbolTable (4), NumberOfSymbols (4),
        // SizeOfOptionalHeader (2), Characteristics (2); the optional header follows it, then the section table.
        var dos = new byte[64];
        image.Position = 0;
        if (image.ReadAtLeast(dos, dos.Length, throwOnEndOfStream: false) < dos.Length || dos[0] != (byte)'M' || dos[1] != (byte)'Z') return [];
        long pe = (uint)(dos[0x3C] | dos[0x3D] << 8 | dos[0x3E] << 16 | dos[0x3F] << 24);
        var header = new byte[24];
        if (pe + 24 > image.Length) return [];
        image.Position = pe;
        if (image.ReadAtLeast(header, 24, throwOnEndOfStream: false) < 24 || header[0] != (byte)'P' || header[1] != (byte)'E' || header[2] != 0 || header[3] != 0)
            return [];
        var stamps = new List<LinkStamp> { new("the COFF header's TimeDateStamp", pe + 8, 4) };
        int sections = header[6] | header[7] << 8, optionalSize = header[20] | header[21] << 8;
        var optional = new byte[optionalSize];
        if (image.ReadAtLeast(optional, optionalSize, throwOnEndOfStream: false) < optionalSize || optionalSize < 2) return [.. stamps];
        // PE32+ (0x20B) has its data directories at 112, PE32 (0x10B) at 96, after NumberOfRvaAndSizes; the debug directory is the 7th.
        var directories = (optional[0] | optional[1] << 8) == 0x20B ? 112 : 96;
        if (directories + 7 * 8 > optionalSize || UInt32(optional, directories - 4) < 7) return [.. stamps];
        uint debugRva = UInt32(optional, directories + 6 * 8), debugSize = UInt32(optional, directories + 6 * 8 + 4);
        if (debugRva == 0 || debugSize == 0) return [.. stamps];
        var table = new byte[sections * 40];
        if (image.ReadAtLeast(table, table.Length, throwOnEndOfStream: false) < table.Length) return [.. stamps];
        // An address's offset in the file: in the section that holds it (VirtualSize at 8, VirtualAddress at 12, SizeOfRawData at
        // 16, PointerToRawData at 20 in each 40-byte header); -1 for none.
        long FileOffset(uint rva)
        {
            for (int s = 0; s < sections; s++)
            {
                uint size = Math.Max(UInt32(table, s * 40 + 8), UInt32(table, s * 40 + 16)), address = UInt32(table, s * 40 + 12);
                if (rva >= address && rva - address < size) return UInt32(table, s * 40 + 20) + (long)(rva - address);
            }
            return -1;
        }
        var directory = FileOffset(debugRva);
        if (directory < 0 || directory + debugSize > image.Length) return [.. stamps];
        var entries = new byte[debugSize];
        image.Position = directory;
        image.ReadExactly(entries, 0, entries.Length);
        for (int e = 0; e + 28 <= entries.Length; e += 28)
        {
            stamps.Add(new LinkStamp("the debug directory's TimeDateStamp", directory + e + 4, 4));
            // Type at 12 (IMAGE_DEBUG_TYPE_CODEVIEW: 2), SizeOfData at 16, PointerToRawData at 24: "RSDS", the GUID, the age, the PDB's name.
            long record = UInt32(entries, e + 24);
            if (UInt32(entries, e + 12) != 2 || UInt32(entries, e + 16) < 24 || record + 24 > image.Length) continue;
            var signature = new byte[4];
            image.Position = record;
            image.ReadExactly(signature, 0, 4);
            if (signature[0] == (byte)'R' && signature[1] == (byte)'S' && signature[2] == (byte)'D' && signature[3] == (byte)'S')
                stamps.Add(new LinkStamp("the hashed 8 bytes of the CodeView record's GUID", record + 4, 8));
        }
        return [.. stamps];
    }

    /// <summary>A little-endian 32-bit number at an offset of a buffer.</summary>
    static uint UInt32(byte[] bytes, int offset) => (uint)(bytes[offset] | bytes[offset + 1] << 8 | bytes[offset + 2] << 16 | bytes[offset + 3] << 24);

    /// <summary>A big-endian 32-bit number at an offset of a buffer (Mach-O universal fat headers).</summary>
    static uint UInt32BE(byte[] bytes, int offset) => (uint)(bytes[offset] << 24 | bytes[offset + 1] << 16 | bytes[offset + 2] << 8 | bytes[offset + 3]);

    /// <summary>Finds LC_UUID stamps in a 64-bit little-endian Mach-O slice at <paramref name="sliceOffset"/>.</summary>
    static LinkStamp[] MachOStamps(Stream image, long sliceOffset)
    {
        var header = new byte[32];
        if (sliceOffset + 32 > image.Length) return [];
        image.Position = sliceOffset;
        if (image.ReadAtLeast(header, 32, throwOnEndOfStream: false) < 32 || UInt32(header, 0) != 0xFEEDFACFu) return [];
        uint ncmds = UInt32(header, 16), sizeofcmds = UInt32(header, 20);
        if (sliceOffset + 32 + sizeofcmds > image.Length) return [];
        var cmds = new byte[sizeofcmds];
        if (image.ReadAtLeast(cmds, cmds.Length, throwOnEndOfStream: false) < cmds.Length) return [];
        var stamps = new List<LinkStamp>();
        int pos = 0;
        for (uint i = 0; i < ncmds && pos + 8 <= cmds.Length; i++)
        {
            uint cmd = UInt32(cmds, pos), cmdsize = UInt32(cmds, pos + 4);
            if (cmdsize < 8 || pos + cmdsize > cmds.Length) break;
            if (cmd == 0x1Bu && cmdsize >= 24)
                stamps.Add(new LinkStamp("Mach-O LC_UUID", sliceOffset + 32 + pos + 8, 16));
            pos += (int)cmdsize;
        }
        return [.. stamps];
    }

    /// <summary>Finds LC_UUID stamps across every Mach-O slice inside a universal fat binary.</summary>
    static LinkStamp[] MachOFatStamps(Stream image, bool is64)
    {
        var fatHeader = new byte[8];
        image.Position = 0;
        if (image.ReadAtLeast(fatHeader, 8, throwOnEndOfStream: false) < 8) return [];
        uint nfat = UInt32BE(fatHeader, 4);
        int entrySize = is64 ? 32 : 20;
        if (nfat > 16 || 8L + (long)nfat * entrySize > image.Length) return [];
        var entries = new byte[nfat * entrySize];
        if (image.ReadAtLeast(entries, entries.Length, throwOnEndOfStream: false) < entries.Length) return [];
        var stamps = new List<LinkStamp>();
        for (uint i = 0; i < nfat; i++)
        {
            int off = (int)(i * entrySize);
            long sliceOffset = is64
                ? ((long)UInt32BE(entries, off + 8) << 32) | UInt32BE(entries, off + 12)
                : UInt32BE(entries, off + 8);
            stamps.AddRange(MachOStamps(image, sliceOffset));
        }
        return [.. stamps];
    }

    /// <summary>
    /// A file's content as a SHA-256 in hex, the stamps the link wrote (Of) taken as zeros and its times not at all, so that two
    /// links of the same objects hash alike and any other change of a byte hashes otherwise: the SHA-256 of its length and of
    /// each 4 MB part's SHA-256 in order, the parts hashed at once (a native ncs hashes its own executable, about 140 MB, at its
    /// first build: in one part, 0.55 s at -O2 and 1.5 s at -O0).
    /// </summary>
    public static string ContentHash(string path)
    {
        long length;
        LinkStamp[] stamps;
        using (var stream = File.OpenRead(path))
        {
            length = stream.Length;
            stamps = Of(stream);
        }
        var parts = (int)((length + PartSize - 1) / PartSize);
        var digests = new byte[parts][];
        Parallel.For(0, parts, new ParallelOptions { MaxDegreeOfParallelism = PartsAtOnce }, p =>
        {
            var start = (long)p * PartSize;
            var bytes = new byte[(int)Math.Min(PartSize, length - start)];
            using (var stream = File.OpenRead(path))
            {
                stream.Position = start;
                stream.ReadExactly(bytes, 0, bytes.Length);
            }
            foreach (var stamp in stamps)
                for (var at = Math.Max(stamp.Offset, start); at < Math.Min(stamp.Offset + stamp.Length, start + bytes.Length); at++) bytes[at - start] = 0;
            digests[p] = SHA256.HashData(bytes);
        });
        var all = new byte[8 + 32 * parts];
        for (int i = 0; i < 8; i++) all[i] = (byte)(length >> (8 * i));
        for (int p = 0; p < parts; p++) Array.Copy(digests[p], 0, all, 8 + 32 * p, 32);
        return Convert.ToHexString(SHA256.HashData(all));
    }
}
