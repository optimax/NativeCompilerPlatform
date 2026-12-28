// The layout hash of a library built as a DLL (TO-DO "Modules: ncs Builds a DLL"; Documents/architecture/object-abi-v1-draft.md,
// section 10): what its clients depend on of its public surface beyond the declarations' names, so that a DLL rebuilt with
// another layout is told from the one a client was built against (the DLL gate checks it, TO-DO "Modules: The DLL Gate (M11)").
using System.Security.Cryptography;
using System.Text;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>The layout hash of a DLL's public surface.</summary>
public static class NlibLayout
{
    /// <summary>
    /// The SHA-256, in hexadecimal, of a line per public type and member of the code, as a DLL's clients depend on it: a
    /// class's base, its fields in order with their types, its interfaces, and its virtual functions in its VMT's order (the
    /// module's) with what each overrides, and whether it is sealed, since a client tests an object against a sealed class by
    /// its descriptor alone (TO-DO "Native C#: A Sealed Class's Type Test as One Comparison"); a struct's fields and
    /// interfaces; an interface's methods and bases; each public function's kind, parameters (their types and passing) and
    /// result; each public global's type. A body does not count. ABI version 4 (Documents/architecture/object-model-v1-draft.md,
    /// section 4.1): a class's class-side virtual functions in their slots' order, after its VMT's, and an interface's GUID,
    /// a COM interface's marked so; a class or an interface without them writes its line as before.
    /// </summary>
    public static string Hash(Module code, IReadOnlySet<string> exported, int pointerSize = 8)
    {
        var text = new StringBuilder();
        if (pointerSize != 8) text.Append("pointer-size ").Append(pointerSize).Append('\n');
        static string Virtual(Function f) => f.Name + (f.Overrides is { } o ? " overrides " + o : "");
        foreach (var c in code.Classes.Where(c => exported.Contains(c.Name)).OrderBy(c => c.Name, StringComparer.Ordinal))
        {
            text.Append("class ").Append(c.Name).Append(c.Sealed ? " sealed" : "").Append(" : ").Append(c.Base ?? "").Append(" {").Append(string.Join("; ", c.Fields.Select(f => f.Name + " " + f.Type)));
            text.Append("} [").Append(string.Join(", ", c.Interfaces)).Append("] (");
            var virtuals = code.Functions.Where(f => f.Owner == c.Name && f.Kind == FunctionKind.Virtual).ToList();
            text.Append(string.Join(", ", virtuals.Where(f => !f.IsClassSide).Select(Virtual)));
            text.Append(')');
            if (virtuals.Any(f => f.IsClassSide)) text.Append(" class (").Append(string.Join(", ", virtuals.Where(f => f.IsClassSide).Select(Virtual))).Append(')');
            text.Append('\n');
        }
        foreach (var s in code.Structs.Where(s => exported.Contains(s.Name)).OrderBy(s => s.Name, StringComparer.Ordinal))
            text.Append("struct ").Append(s.Name).Append(" {").Append(string.Join("; ", s.Fields.Select(f => f.Name + " " + f.Type))).Append("} [")
                .Append(string.Join(", ", s.Interfaces)).Append(']').Append('\n');
        foreach (var i in code.Interfaces.Where(i => exported.Contains(i.Name)).OrderBy(i => i.Name, StringComparer.Ordinal))
        {
            text.Append("interface ").Append(i.Name).Append(" (").Append(string.Join(", ", i.Methods)).Append(") [").Append(string.Join(", ", i.Bases.Select(b => b.ToString())))
                .Append(']');
            if (i.ComId is { } com) text.Append(" com ").Append(com);
            else if (i.Guid is { } guid) text.Append(" guid ").Append(guid);
            text.Append('\n');
        }
        foreach (var f in code.Functions.Where(f => exported.Contains(f.Name)).OrderBy(f => f.Name, StringComparer.Ordinal))
        {
            text.Append("function ").Append(f.Kind.ToString()).Append(' ');
            if (f.CallingConvention != CallConvention.Default) text.Append(f.CallingConvention.ToString().ToLowerInvariant()).Append(' ');
            text.Append(f.Name).Append(" (")
                .Append(string.Join(", ", f.Parameters.Select(p => (p.ByRef ? "ref " : "") + p.Type))).Append(") ").Append(f.Return.ToString()).Append('\n');
        }
        foreach (var g in code.Globals.Where(g => exported.Contains(g.Name)).OrderBy(g => g.Name, StringComparer.Ordinal))
            text.Append("global ").Append(g.Name).Append(' ').Append(g.Type.ToString()).Append('\n');
        return Nlib.Hex(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }
}
