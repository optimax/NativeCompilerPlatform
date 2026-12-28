// The names of one of two modules' libraries of one name, under its module's prefix (TO-DO "Modules: Units of One Name From Two
// Modules" and TO-DO "Native C#: Two C# Libraries of One Name, Told Apart by NAME= and extern alias"; Documents/architecture/
// pascal-csharp-across-draft.md, section 6.3; nlib-v1-draft.md, section 4, rule 4). Two vendors' libraries of one name define
// their own names alike (a Pascal unit's Awesome.Text.DoThis, a C# library's Awesome.Text.Greeter.Greet(string)), and so do the
// names their frontends derive from them (Native Pascal's makers $make.Awesome.Text.TGreeter.Awesome.Text.TGreeter.Create, its
// interface thunks $intf.Awesome.Text.TGreeter.Greet.Awesome.Text.IGreeter.Greet, and $deleg., $as., $asinto., $comqi., $comas.,
// $comasinto., $comquery., $address., $method., $native. with a delegate type's parameters in parentheses, and the type
// information's $typinfo. and $rtti. after a $, every kind of which breaks between twins; Native C#'s iterators, closures,
// $default: bodies, explicit implementations and generic arguments). One rule renames them all, language-neutral, for every
// frontend that joins such a library (the C# frontend's DeclaredViews.Codes for a Pascal unit, its NamedLibraries for a C#
// library; Native Pascal's UnitLibrary.OwnNames by ForUnit and Own): each of the library's own names (stems: a unit's name and
// a dot, a C# library's types as its code names them) is put under the prefix wherever it begins a name within a name, as a
// client of the renamed library names it (VendorB::Awesome.Text.DoThis, $intf.VendorB::Awesome.Text.TGreeter.Greet.
// VendorB::Awesome.Text.IGreeter.Greet), so that every name its code defines that is its own, however derived, has a name of its
// own, and what its clients call by the rule is what its code defines. The names a code defines but shares with the build's
// other code (the core's copies in a C# library's code) and its whole-program functions, which the join merges (NlibJoin), keep
// theirs (Renamings); and a name a constant of its code holds (HnirRenaming.Constants) is the caller's to weigh, since renaming
// the name renames the constant: Map keeps its name, but those the caller says its code gives as values too (a C# type's runtime
// name), and Native Pascal refuses it.
using System.Text;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>The rule by which one of two libraries of one name names its own names under its module's prefix (Renamed).</summary>
public sealed class NlibOwnNames
{
    readonly (string Stem, bool Own)[] _stems;

    /// <summary>
    /// The rule for a library of the prefix (its module's name) whose own names are the stems: each a name that begins every name
    /// of one of its declarations, a Pascal unit's name and a dot (Awesome.Text.), a C# library's type (Awesome.Text.Greeter,
    /// Awesome.Text.Box&lt;T&gt;, its runtime name Awesome.Text.Box`1). The others are the stems of the build's other libraries
    /// (each other unit's name and a dot), whose names keep theirs where one of its own stems is in them: a unit within its name
    /// (Awesome.Text.Sub. beside Awesome.Text.), or one whose name ends with it (MyApp.Awesome.Text.).
    /// </summary>
    public NlibOwnNames(string prefix, IEnumerable<string> stems, IEnumerable<string>? others = null)
    {
        // ArgumentException.ThrowIfNullOrEmpty's checks, which the native core does not declare (ncs builds this file natively).
        ArgumentNullException.ThrowIfNull(prefix);
        if (prefix.Length == 0) throw new ArgumentException("The value cannot be an empty string.", nameof(prefix));
        Prefix = prefix;
        var own = stems.Where(s => s.Length > 0).ToHashSet(StringComparer.Ordinal);
        var foreign = (others ?? []).Where(o => o.Length > 0 && !own.Contains(o)).ToHashSet(StringComparer.Ordinal);
        // The longest first, so that a nested type's name is taken whole before its outer type's, and another unit's before its own.
        _stems = [.. own.Select(s => (s, true)).Concat(foreign.Select(o => (o, false))).OrderByDescending(s => s.Item1.Length).ThenBy(s => s.Item1, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The rule for a unit of one name from two modules (a Pascal unit, a library whose names begin with its name and a dot): its
    /// name and a dot its stem, the build's other units' names (units, any of them may be the unit's own) and a dot the others.
    /// </summary>
    public static NlibOwnNames ForUnit(string prefix, string unit, IEnumerable<string>? units = null) =>
        new(prefix, [unit + "."], (units ?? []).Select(u => u + "."));

    /// <summary>The prefix, the module's name: a name under it is Prefix::name.</summary>
    public string Prefix { get; }

    /// <summary>The library's own names, the longest first.</summary>
    public IReadOnlyList<string> Stems => [.. _stems.Where(s => s.Own).Select(s => s.Stem)];

    /// <summary>
    /// A name as the library's code names it under the prefix: each stem in it put under the prefix (Prefix::stem) where it begins
    /// a name (at the start, or after a character no name has: a dot, `$`, `:`, `(`, `,`, `&lt;`, a space) and ends one (a stem
    /// whose last character is a name's is followed by the end or by a character no name has), unless it is under a prefix (::)
    /// already or within another library's stem (one of the others, the longest there, which is passed over); the name itself
    /// where no stem is in it.
    /// </summary>
    public string Renamed(string name)
    {
        StringBuilder? text = null;
        int copied = 0;
        for (int at = 0; at < name.Length; at++)
        {
            if (at > 0 && InName(name[at - 1]) || at > 1 && name[at - 1] == ':' && name[at - 2] == ':' || StemAt(name, at) is not { } found) continue;
            if (!found.Own)
            {
                at += found.Stem.Length - 1;
                continue;
            }
            text ??= new StringBuilder(name.Length + 2 * (Prefix.Length + 2));
            text.Append(name, copied, at - copied).Append(Prefix).Append("::").Append(found.Stem);
            copied = at + found.Stem.Length;
            at = copied - 1;
        }
        return text is null ? name : text.Append(name, copied, name.Length - copied).ToString();
    }

    /// <summary>The longest stem, its own or another library's, at a place of a name that ends a name there (Renamed), or null.</summary>
    (string Stem, bool Own)? StemAt(string name, int at)
    {
        foreach (var (stem, own) in _stems)
            if (string.CompareOrdinal(name, at, stem, 0, stem.Length) == 0
                && (!InName(stem[^1]) || at + stem.Length == name.Length || !InName(name[at + stem.Length]) && name[at + stem.Length] != '`'))
                return (stem, own);
        return null;
    }

    /// <summary>Whether a character is part of a simple name: a letter, a digit or _.</summary>
    static bool InName(char c) => char.IsLetterOrDigit(c) || c == '_';

    /// <summary>The names a module's code defines: its classes', structs', interfaces', functions' and globals'.</summary>
    public static IEnumerable<string> Defined(Module code) =>
        code.Classes.Select(c => c.Name).Concat(code.Structs.Select(s => s.Name)).Concat(code.Interfaces.Select(i => i.Name))
            .Concat(code.Functions.Select(f => f.Name)).Concat(code.Globals.Select(g => g.Name));

    /// <summary>
    /// Each of the names that Renamed changes, to its name under the prefix, but one the build's other code defines too (shared)
    /// and a whole-program function (wholeProgram): a renaming for HnirRenaming.Rename, whose names a constant of the code renamed
    /// may hold (HnirRenaming.Constants), which the caller weighs (Map leaves them out; Native Pascal refuses them).
    /// </summary>
    public Dictionary<string, string> Renamings(IEnumerable<string> names, IReadOnlySet<string>? shared = null, IReadOnlySet<string>? wholeProgram = null)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in names)
            if (!map.ContainsKey(name) && shared?.Contains(name) != true && wholeProgram?.Contains(name) != true && Renamed(name) is var renamed && renamed != name)
                map[name] = renamed;
        return map;
    }

    /// <summary>
    /// The renaming of a library's own code (code), or of a client's (client: the code of a library built against it, which
    /// refers to its names and defines names of its own derived from them, a maker of its class, a query of its interface): what
    /// the library's code defines and the client's code too that the rule changes (Renamings, Defined), as Native Pascal's
    /// UnitLibrary.OwnNames(prefix, client) gives it; a constant of the code renamed that holds one of them is the caller's to
    /// weigh (HnirRenaming.Constants).
    /// </summary>
    public Dictionary<string, string> Own(Module code, Module? client = null, IReadOnlySet<string>? wholeProgram = null) =>
        Renamings(client is null ? Defined(code) : Defined(code).Concat(Defined(client)), wholeProgram: wholeProgram);

    /// <summary>
    /// The renaming of a code (HnirRenaming.Rename) by the rule: each of the names (what the library's code defines, Defined, and
    /// what else of it the caller names, a C# type's runtime name) that Renamed changes (Renamings, without shared and
    /// whole-program names), but one a constant of the code's functions holds, which keeps its name, but the whole-program
    /// functions' constants (whose tests compare names, and take them renamed) and where the caller names it (values: a name the
    /// code gives as a value as well, a type's runtime name). Without wholeProgram, every function's constants keep their names.
    /// </summary>
    public Dictionary<string, string> Map(Module code, IEnumerable<string> names, IReadOnlySet<string>? shared = null, IReadOnlySet<string>? wholeProgram = null,
        IReadOnlySet<string>? values = null)
    {
        var map = Renamings(names, shared, wholeProgram);
        if (map.Count == 0) return map;
        var constants = HnirRenaming.Constants(wholeProgram is null ? code : code with { Functions = [.. code.Functions.Where(f => !wholeProgram.Contains(f.Name))] });
        foreach (var constant in constants)
            if (values?.Contains(constant) != true) map.Remove(constant);
        return map;
    }
}
