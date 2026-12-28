// HNIR names replaced throughout a module (TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"). A unit given as a
// .nlib that shares its name with another unit of the build has its definitions renamed under its module's prefix
// (Native Pascal's UnitSymbol.CodePrefix), and every reference to them with them, before its code is used; joining a library's
// code renames what differs from what is joined already so too (NativeCompiler.Modules' NlibJoin; "Across" slice 1,
// Documents/architecture/pascal-csharp-across-draft.md, section 4, which moved this here from the Pascal frontend).
//
// Without reflection, which the compiler built natively has not over the model (NativeCompiler.Hnir.Nodes): the module goes
// through HnirBinary, which writes each string once, where it is first used, and then by its place among the strings
// written. A name written there anew is the name everywhere the module uses it. A string is written as a zero, its length
// and its UTF-16 units, each a zigzag number; within a string's units no byte is zero (a unit's number is twice the unit),
// so the strings to replace are found where a zero starts a string that the map has, and replaced by that writing of the
// new name (HnirBinary.Writer's own), and the module is read back. Constants share the strings: a constant's value equal to
// a name to replace would be replaced with it, so the callers leave those names alone (Constants). Spans' documents are renamed
// apart, by the writer itself (RenameDocuments), which tells a span's document from any other string. Every name the model
// holds goes so, those of the generics' neutral forms with them (Documents/architecture/generics-v1-draft.md, section 12): a
// DistinctType's, a TypeInfoEntry's type and global, a struct's ValueInitializer and Assigner. An entry's Name is the type's
// name in its language's terms (Awesome.Text.TGreeter), which a template's runtime name pattern reads ({N:d}), not a
// definition's: Rename gives each entry back its Name as written, so that a definition of that name is renamed apart (a twin
// unit's class, VendorB::Awesome.Text.TGreeter, its entry's type with it) while its entry keeps the name (TO-DO-PAS "Platform:
// A Definition Renamed Apart Keeps Its Type Entry's Name").
namespace NativeCompiler.Hnir;

public static class HnirRenaming
{
    /// <summary>
    /// The module with every name the map has replaced, where it is defined and where it is used, but its type information's
    /// names (TypeInfoEntry.Name), which keep theirs (EntryNamesKept); the module itself where the map is empty.
    /// </summary>
    public static Module Rename(Module module, IReadOnlyDictionary<string, string> map)
    {
        if (map.Count == 0) return module;
        var bytes = HnirBinary.Write(module);
        var output = new List<byte>(bytes.Length + map.Count * 16);
        int copied = 0;
        for (int i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] != 0 || !TryString(bytes, i + 1, out var text, out var end) || !map.TryGetValue(text, out var renamed)) continue;
            for (int j = copied; j < i; j++) output.Add(bytes[j]);
            var writer = new HnirBinary.Writer();
            writer.String(renamed);
            output.AddRange(writer.ToArray());
            copied = end;
            i = end - 1;
        }
        if (copied == 0) return module;
        for (int j = copied; j < bytes.Length; j++) output.Add(bytes[j]);
        return EntryNamesKept(module, HnirBinary.ReadModule([.. output]));
    }

    /// <summary>
    /// The renamed module with each of its type information's entries named as the module renamed had it: an entry's Name shares
    /// its string with a definition of that name in the bytes, which Rename renames, and is the type's name in its language's terms,
    /// which a template's {N:d} reads, so it keeps the name it was written with. The entries are in the same order in both.
    /// </summary>
    static Module EntryNamesKept(Module module, Module renamed)
    {
        var written = module.TypeInfos;
        if (written.IsEmpty || renamed.TypeInfos.Length != written.Length) return renamed;
        TypeInfoEntry[]? entries = null;
        for (int i = 0; i < written.Length; i++)
        {
            var entry = renamed.TypeInfos[i];
            if (string.Equals(entry.Name, written[i].Name, StringComparison.Ordinal)) continue;
            entries ??= [.. renamed.TypeInfos];
            entries[i] = entry with { Name = written[i].Name };
        }
        return entries is null ? renamed : renamed with { TypeInfos = [.. entries] };
    }

    /// <summary>
    /// The module with its spans' documents that the map has renamed, and nothing else (Documents/architecture/native-debug-info-v1-draft.md,
    /// section 4.3: a join's library file of another version than the program's): written through HnirBinary with the writer's
    /// Documents, which renames only spans' documents, and read back, so a constant equal to a document (C#'s CallerFilePath) stays as
    /// it is. Its source files' entries are the caller's to rename. The module itself where the map is empty.
    /// </summary>
    public static Module RenameDocuments(Module module, IReadOnlyDictionary<string, string> map)
    {
        if (map.Count == 0) return module;
        var writer = new HnirBinary.Writer { Documents = map };
        writer.Node(module);
        return HnirBinary.ReadModule(writer.ToArray());
    }

    /// <summary>
    /// The string values of the module's constants (Const), which Rename must not be given as names to replace. Its type
    /// information's names (TypeInfoEntry.Name) are not among them: Rename keeps those (EntryNamesKept).
    /// </summary>
    public static HashSet<string> Constants(Module module)
    {
        var constants = new HashSet<string>(StringComparer.Ordinal);
        var pending = new List<object> { module };
        while (pending.Count > 0)
        {
            var node = pending[^1];
            pending.RemoveAt(pending.Count - 1);
            if (node is Const { Value: string value }) constants.Add(value);
            else Nodes.AddChildren(node, pending);
        }
        return constants;
    }

    /// <summary>A string's length and units at a place, as HnirBinary writes a string the first time (after its zero); false where they are not one.</summary>
    static bool TryString(byte[] bytes, int at, out string text, out int end)
    {
        text = "";
        end = at;
        if (!TryNumber(bytes, ref end, out var length) || length <= 0 || length > 4096) return false;
        var units = new char[length];
        for (int i = 0; i < length; i++)
        {
            if (!TryNumber(bytes, ref end, out var unit) || unit <= 0 || unit > char.MaxValue) return false;
            units[i] = (char)unit;
        }
        text = new string(units);
        return true;
    }

    /// <summary>A zigzag number of 7-bit groups, low first, as HnirBinary.Writer.Long writes one.</summary>
    static bool TryNumber(byte[] bytes, ref int at, out long value)
    {
        ulong bits = 0;
        value = 0;
        for (int shift = 0; shift < 64; shift += 7)
        {
            if (at >= bytes.Length) return false;
            var b = bytes[at++];
            bits |= (ulong)(b & 0x7F) << shift;
            if (b < 0x80)
            {
                value = (long)(bits >> 1) ^ -(long)(bits & 1);
                return true;
            }
        }
        return false;
    }
}
