// Helpers (TO-DO-PAS "Native Pascal: Helpers"). A class, record or type helper is in scope where its unit is: the unit
// that declares it, the units its uses clauses name, and System. Of the helpers in scope that extend one type, the
// nearest alone applies, with the helpers it descends from, as dcc64 37.0 applies them (the user's answer to TO-DO-PAS
// "Native Pascal: Two Class Helpers of One Class in Scope", which gave up Native Pascal's earlier rule of every helper at
// once): a member is looked for in the nearest helper of the type, then in the type itself, then in the nearest helper
// of its ancestor and the ancestor, and so on (Binder.FindMember), so that a helper's member is found before its type's
// own of that name and a class's helper before its ancestor's, and a member only a farther helper of the type gives is
// E2003, as dcc64's.
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

sealed partial class Binder
{
    /// <summary>
    /// The helpers whose units a scope sees, the nearest first, as dcc64 37.0 finds the one it applies: the scope's own
    /// unit's, the last declared first; then its implementation's uses clause's units, then its interface's, each clause
    /// from its last unit, though another of its units uses that one; System's last.
    /// </summary>
    List<TypeSymbol> HelpersInScope(Scope scope)
    {
        if (compilation.Helpers.Count == 0) return [];
        var units = new List<UnitSymbol>();
        for (Scope? current = scope; current is not null; current = current.Parent)
        {
            if (current.Owner is UnitSymbol unit && !units.Contains(unit)) units.Add(unit);
            if (current is UsesScope uses)
                foreach (var used in uses.Units.Reverse())
                    if (!units.Contains(used)) units.Add(used);
        }
        if (!units.Contains(compilation.System)) units.Add(compilation.System);
        var helpers = new List<(TypeSymbol Helper, int Unit, int Declared)>();
        for (int i = 0; i < compilation.Helpers.Count; i++)
        {
            int rank = compilation.Helpers[i].Unit is { } unit ? units.IndexOf(unit) : -1;
            if (rank >= 0) helpers.Add((compilation.Helpers[i], rank, i));
        }
        return [.. helpers.OrderBy(helper => helper.Unit).ThenByDescending(helper => helper.Declared).Select(helper => helper.Helper)];
    }

    /// <summary>
    /// The helpers' members a type's member scope finds by a bare name (TO-DO-PAS "Native Pascal: A Class Helper's Methods
    /// Named Bare in a Descendant's Methods"): in a method of the type or of a descendant, and in a with statement on a
    /// value of the type, a name is looked for as FindMember looks for it on Self, so that a helper's member is found
    /// before the type's own of that name and before the names outside, as dcc64 does; a nearer descendant's own member
    /// still comes first. Null where no helper the scope sees extends the type or an ancestor, and for a helper, whose own
    /// scope finds its extended type's members already.
    /// </summary>
    Func<string, List<Symbol>?>? HelperMembersOf(TypeSymbol type, Scope outer)
    {
        if (type.TypeKind == TypeKind.Helper) return null;
        var helpers = HelpersInScope(outer);
        var ancestry = new List<TypeSymbol>();
        int guard = 0;
        for (TypeSymbol? current = type; current is not null && guard < 256; current = current.BaseType, guard++)
        {
            ancestry.Add(current);
            if (current.TypeKind is not (TypeKind.Class or TypeKind.Interface) && !current.IsObject) break;
        }
        helpers = [.. helpers.Where(helper => ancestry.Exists(ancestor => Extends(helper, ancestor)))];
        if (helpers.Count == 0) return null;
        return name => FindMemberAmong(type, name, helpers) is [{ Container: TypeSymbol { TypeKind: TypeKind.Helper } }, ..] found ? found : null;
    }

    /// <summary>Whether a helper extends a type: the type it names, or an alias of it.</summary>
    static bool Extends(TypeSymbol helper, TypeSymbol type) =>
        helper.ElementType is { } extended && ReferenceEquals(TypeRelations.Root(extended), TypeRelations.Root(type));
}
