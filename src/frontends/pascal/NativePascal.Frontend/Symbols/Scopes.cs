// Scopes and Delphi's lookup rules (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"). A name is looked up from the
// innermost scope out, and the first scope that declares it decides what it is:
//   a with statement's objects, last first; a routine's locals and parameters, then an enclosing routine's;
//   in a method, its class's members and its ancestors'; for a nested type, the enclosing type's;
//   the unit's implementation section, then its interface section;
//   the units its implementation section uses, the last named first; then those its interface uses, the last named
//   first, System last of all, since every unit uses it first.
// The interface section's own code (a constant, a parameter's type) sees only the interface and the units it uses. So a
// unit's tables are shared by two chains of scopes: the interface's, and the implementation's, which reaches the same
// interface table before the implementation's uses.
using NativePascal.Aster.Syntax;

namespace NativePascal.Frontend.Symbols;

/// <summary>Names declared together, case-insensitive, each with the symbols declared by it in order (overloads, generic arities).</summary>
public sealed class SymbolTable
{
    readonly Dictionary<string, List<Symbol>> entries = new(StringComparer.OrdinalIgnoreCase);
    readonly List<Symbol> symbols = [];

    /// <summary>The symbols in the order they are declared.</summary>
    public IReadOnlyList<Symbol> Symbols => symbols;

    /// <summary>The symbols declared by a name, or null.</summary>
    public List<Symbol>? Find(string name) => entries.TryGetValue(name, out var list) ? list : null;

    /// <summary>
    /// Each symbol with the name that declares it, the names in the order they are first declared: a type a name of another
    /// type declares (type Int32 = Integer) under that name, not its own.
    /// </summary>
    public IEnumerable<(string Name, Symbol Symbol)> Named => entries.SelectMany(entry => entry.Value.Select(symbol => (entry.Key, symbol)));

    internal void Add(Symbol symbol) => Add(symbol.Name, symbol);

    internal void Add(string name, Symbol symbol)
    {
        if (!entries.TryGetValue(name, out var list))
        {
            list = [];
            entries.Add(name, list);
        }
        list.Add(symbol);
        symbols.Add(symbol);
    }

    /// <summary>
    /// A symbol declared again by a name the table has, which takes the name from the symbols declared by it before, as
    /// dcc64 37.0 lets a later declaration take it after its E2004 (Binder.Declare); those stay among Symbols.
    /// </summary>
    internal void Replace(Symbol symbol)
    {
        entries[symbol.Name] = [symbol];
        symbols.Add(symbol);
    }
}

/// <summary>One link of a lookup chain: a table of names, and the scope searched after it.</summary>
internal class Scope
{
    public Scope(SymbolTable? table, Scope? parent, Symbol? owner = null)
    {
        Table = table;
        Parent = parent;
        Owner = owner;
    }

    public SymbolTable? Table { get; }
    public Scope? Parent { get; }
    /// <summary>The unit, routine or type whose scope it is.</summary>
    public Symbol? Owner { get; }
    /// <summary>
    /// A with statement's scope over an object whose type the binder does not know (an expression it cannot type yet): a
    /// name found nowhere may be one of its members, so it is not reported.
    /// </summary>
    public bool Opaque { get; init; }

    /// <summary>The symbols this scope itself declares by a name, or null.</summary>
    public virtual List<Symbol>? FindHere(string name) => Table?.Find(name);

    /// <summary>The unit a name (dotted or not) names in this scope itself: a unit in a uses clause, or the unit itself.</summary>
    public virtual UnitSymbol? FindUnitHere(string name) =>
        Owner is UnitSymbol unit && Table == unit.Interface && string.Equals(unit.Name, name, StringComparison.OrdinalIgnoreCase) ? unit : null;

    /// <summary>
    /// The with statement's scope, of an object's members, that is the innermost scope that declares a name, as Lookup
    /// finds it; null where that scope is another (TO-DO-PAS "Native Pascal: with Statements").
    /// </summary>
    public MemberScope? WithOf(string name)
    {
        for (Scope? scope = this; scope is not null; scope = scope.Parent)
        {
            if (scope is MemberScope { With: not null } member && member.FindHere(name) is { Count: > 0 }) return member;
            if (scope.FindEachHere(name).Any(found => found.Count > 0)) return null;
        }
        return null;
    }

    /// <summary>
    /// The symbols the innermost scope that declares a name declares by it, or null where none does. Where they are all
    /// routines declared overload, Delphi's overloads go on outward, through each used unit, as far as the first scope
    /// whose symbols by the name are not, whose routines join none (System.Math's IfThen and System.StrUtils' together,
    /// TO-DO-PAS "Native Pascal: The Run-Time Library"; a used unit's SQ(SmallInt, SmallInt) that is not declared overload
    /// beside a later unit's overloads, which dcc64 37.0 leaves out, TO-DO-PAS "Native Pascal: Operators Ranked Beside
    /// Standard Conversions"): their routines join the nearer ones, those whose signature a nearer one has too, which
    /// it does not hide, as dcc64 37.0 finds them (TO-DO-PAS "Native Pascal: A Program's Overload Beside a Used Unit's of
    /// One Signature": a program's Max of two Integers beside System.Math's is E2251 for two Integers). A
    /// routine's own overloads (its nested routines') and a type's members' (a method's class's, its ancestors' and its
    /// helpers', a with statement's object's) join nothing outside them, as dcc64 37.0 finds them (TO-DO-PAS "Native
    /// Pascal: A Nested Routine's Overloads Apart From Outer Scopes'": Q('a') of a nested Q(Integer) beside the program's
    /// Q(string) is E2250, Foo('a') in a method of a class's Foo(Integer) beside a global Foo(string) too).
    /// </summary>
    public List<Symbol>? Lookup(string name)
    {
        List<Symbol>? overloads = null;
        for (Scope? scope = this; scope is not null; scope = scope.Parent)
            foreach (var found in scope.FindEachHere(name))
            {
                bool overloaded = found.TrueForAll(symbol => symbol is RoutineSymbol { IsOverload: true });
                if (overloads is null)
                {
                    if (!overloaded || scope is MemberScope || scope.Owner is RoutineSymbol) return found;
                    overloads = [.. found];
                    continue;
                }
                if (!overloaded) return overloads;
                foreach (var symbol in found)
                    if (symbol is RoutineSymbol && !overloads.Contains(symbol)) overloads.Add(symbol);
            }
        // A member that MemberScope.FindHere passes over, where no scope has the name otherwise, is undeclared (E2003), as dcc64
        // 37.0 takes it (TO-DO-PAS "Native Pascal: E2003 and E2362 for Private and Protected Members Used From Outside", its
        // probes: FPrivate of an ancestor of another unit named bare in a method, or in a with statement over it).
        return overloads;
    }

    /// <summary>
    /// The symbols of the innermost scope, or used unit, that declares a type of a name with a number of type parameters,
    /// past nearer types of the name with other numbers, as Delphi finds a generic type (System's TArray<T> past
    /// Generics.Collections' TArray, TO-DO-PAS "Native Pascal: The Run-Time Library"); null where none does.
    /// </summary>
    public List<Symbol>? LookupArity(string name, int arity)
    {
        for (Scope? scope = this; scope is not null; scope = scope.Parent)
            foreach (var found in scope.FindEachHere(name))
                if (found.Any(symbol => symbol is TypeSymbol type && type.Arity == arity)) return found;
        return null;
    }

    /// <summary>Each list of symbols this scope itself declares by a name: one, or a used unit's each.</summary>
    public virtual IEnumerable<List<Symbol>> FindEachHere(string name)
    {
        if (FindHere(name) is { } found) yield return found;
    }

    /// <summary>The unit a dotted name names, from the innermost scope out, or null.</summary>
    public UnitSymbol? LookupUnit(string name)
    {
        for (Scope? scope = this; scope is not null; scope = scope.Parent)
        {
            var found = scope.FindUnitHere(name);
            if (found is not null) return found;
        }
        return null;
    }

    /// <summary>Whether a scope between this one and the unit is a with statement's over an object of a type not known.</summary>
    public bool InOpaqueScope()
    {
        for (Scope? scope = this; scope is not null; scope = scope.Parent)
            if (scope.Opaque) return true;
        return false;
    }

    /// <summary>The routine whose body this scope is in (the innermost), or null.</summary>
    public RoutineSymbol? Routine
    {
        get
        {
            for (Scope? scope = this; scope is not null; scope = scope.Parent)
                if (scope.Owner is RoutineSymbol routine && scope.Table == routine.Locals) return routine;
            return null;
        }
    }
}

/// <summary>The units a uses clause names: their interfaces, the last named first, and the units' names themselves.</summary>
internal sealed class UsesScope : Scope
{
    readonly List<(string Alias, UnitSymbol Unit, bool Alone)> units = [];

    public UsesScope(Scope? parent) : base(null, parent) { }

    /// <summary>The units the clause names, in its order.</summary>
    public IEnumerable<UnitSymbol> Units => units.Select(entry => entry.Unit);

    /// <summary>
    /// A unit, by the name the clause gives it (<c>SysUtils</c> for System.SysUtils) as well as its own; by that name alone
    /// where it is a short name (<c>as TextA</c>) or has its module in front (<c>VendorA.Awesome.Text</c>), so that a unit of
    /// its name from another module is not found by it.
    /// </summary>
    public void Add(string alias, UnitSymbol unit, bool alone = false) => units.Add((alias, unit, alone));

    /// <summary>Whether a unit of the clause is known by the name.</summary>
    public bool Knows(string name) => FindUnitHere(name) is not null;

    public override List<Symbol>? FindHere(string name)
    {
        for (int i = units.Count - 1; i >= 0; i--)
        {
            var found = units[i].Unit.Interface.Find(name);
            if (found is not null) return found;
        }
        return null;
    }

    public override IEnumerable<List<Symbol>> FindEachHere(string name)
    {
        for (int i = units.Count - 1; i >= 0; i--)
            if (units[i].Unit.Interface.Find(name) is { } found) yield return found;
    }

    public override UnitSymbol? FindUnitHere(string name)
    {
        for (int i = units.Count - 1; i >= 0; i--)
            if (string.Equals(units[i].Alias, name, StringComparison.OrdinalIgnoreCase)
                || (!units[i].Alone && string.Equals(units[i].Unit.Name, name, StringComparison.OrdinalIgnoreCase))) return units[i].Unit;
        return null;
    }
}

/// <summary>
/// A class's, record's, interface's or helper's declaration as it looks names up (its fields', methods' and properties'
/// types, its constants, its nested types), as dcc64 37.0's probes showed (TO-DO-PAS "Native Pascal: A Unit's Type Before
/// an Inherited Nested Type of Its Name"): the unit's own declarations first, and the scopes around them before its uses
/// clauses (a generic's type parameters, a routine's locals); then the type's own members and its enclosing types', the
/// innermost first; then the units used. An ancestor's members are not seen there, only in a method's body (MemberScope):
/// `FStyle: TStyle` in Vcl.Buttons' TBitBtn is the unit's TButtonStyle, not the nested one of TCustomButton, and a field
/// of a type only an ancestor nests is E2003. Its parent is the scope around, so that what walks the chain (the unit, the
/// routine) finds it unchanged; a name it does not find, the chain does not find either.
/// </summary>
internal sealed class DeclarationScope : Scope
{
    readonly Scope outer;
    readonly List<SymbolTable> own = [];

    public DeclarationScope(TypeSymbol type, Scope outer) : base(null, outer, type)
    {
        this.outer = outer;
        for (Symbol? current = type; current is TypeSymbol t; current = t.Container)
            if (t.Members is { } members) own.Add(members);
    }

    public override List<Symbol>? FindHere(string name)
    {
        foreach (var found in FindEachHere(name)) return found;
        return null;
    }

    public override IEnumerable<List<Symbol>> FindEachHere(string name)
    {
        // The scopes around, up to the first uses clause, past an enclosing type's declaration scope, whose own members
        // come after the unit's here.
        Scope? scope = outer;
        for (; scope is not null and not UsesScope; scope = scope.Parent)
            if (scope is not DeclarationScope)
                foreach (var found in scope.FindEachHere(name)) yield return found;
        foreach (var table in own)
            if (table.Find(name) is { } found) yield return found;
        for (; scope is not null; scope = scope.Parent)
            foreach (var found in scope.FindEachHere(name)) yield return found;
    }
}

/// <summary>A class's, record's or interface's members as a method's body sees them: its own, then its ancestors'.</summary>
internal sealed class MemberScope : Scope
{
    public MemberScope(TypeSymbol type, Scope? parent) : base(type.Members, parent, type)
    {
        Type = type;
    }

    public TypeSymbol Type { get; }

    /// <summary>The with statement's object whose members these are; null for a method's class.</summary>
    public ExpressionSyntax? With { get; init; }

    /// <summary>Whether the with statement's object is a class named by its type or a class reference, whose constructors make objects.</summary>
    public bool WithClass { get; init; }

    /// <summary>
    /// The members of the helpers in scope by a name, where a helper of the type or of an ancestor gives them before the
    /// type's own and its nearer ancestors' (the binder's FindMember); null where none does, or for a helper's own scope.
    /// </summary>
    public Func<string, List<Symbol>?>? HelperMembers { get; init; }

    /// <summary>
    /// A helper's method sees its own members, its ancestors', then those of the type it extends (TO-DO-PAS "Native Pascal:
    /// Helpers"); another method, and a with statement, sees the members of a helper in scope of its type or an ancestor
    /// before the type's own of the name, as dcc64 37.0 finds them (HelperMembers; TO-DO-PAS "Native Pascal: A Class
    /// Helper's Methods Named Bare in a Descendant's Methods"). A member that the code here cannot reach (Members.Find) is not
    /// seen, as Delphi's: the name goes on to the ancestors and the scopes around, and is undeclared where none has it
    /// (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups": with ACanvas do … State finds
    /// the routine's parameter State, not TCanvas' private field of Vcl.Graphics; with Image do … Draw the image list's own
    /// Draw, not TBitmap's protected one; TO-DO-PAS "Native Pascal: E2003 and E2362 for Private and Protected Members Used
    /// From Outside": FPrivate of an ancestor of another unit named bare E2003).
    /// </summary>
    public override List<Symbol>? FindHere(string name)
    {
        if (HelperMembers?.Invoke(name) is { } helped) return helped;
        var unit = Unit;
        var inside = Inside;
        return Members.Find(Type, name, unit, inside)
            ?? (Type is { TypeKind: TypeKind.Helper, ElementType: { } extended } ? Members.Find(TypeRelations.Root(extended), name, unit, inside) : null);
    }

    /// <summary>The class whose method the scope is in, its members' visibility's judge: the innermost method's class's scope's type, this one's or one around it.</summary>
    TypeSymbol? Inside
    {
        get
        {
            for (Scope? scope = this; scope is not null; scope = scope.Parent)
                if (scope is MemberScope { With: null } member) return member.Type;
            return null;
        }
    }

    /// <summary>The unit the scope is in, whose code sees the members: the first unit around it.</summary>
    UnitSymbol? Unit
    {
        get
        {
            if (unitFound) return unit;
            for (Scope? scope = Parent; scope is not null && unit is null; scope = scope.Parent)
                if (scope.Owner is UnitSymbol owner) unit = owner;
            unitFound = true;
            return unit;
        }
    }
    UnitSymbol? unit;
    bool unitFound;
}

/// <summary>Member lookup: a type's own members, then its ancestors', then the helpers that extend it.</summary>
internal static class Members
{
    /// <summary>
    /// The members of a type (or its ancestors') by a name, or null; seen from a unit where one is given (in a method of
    /// <paramref name="inside"/>), the members that the code there cannot reach left out (MemberScope.FindHere).
    /// </summary>
    public static List<Symbol>? Find(TypeSymbol type, string name, UnitSymbol? from = null, TypeSymbol? inside = null)
    {
        List<Symbol>? overloads = null;
        int guard = 0;
        for (TypeSymbol? current = type; current is not null && guard < 256; current = current.BaseType, guard++)
        {
            var found = current.Members?.Find(name);
            if (found is not null && from is not null && current.Unit is { } owner
                && found.Exists(symbol => Unreachable(symbol, current, type, owner != from, from, inside)))
            {
                var owning = current;
                found = found.FindAll(symbol => !Unreachable(symbol, owning, type, owner != from, from, inside));
            }
            if (found is { Count: > 0 })
            {
                // Methods declared overload: their ancestors' of the name join them but for those whose signature they have,
                // as after a dot (Binder.FindMember), as far as a type whose members by the name are not (TToolBar's
                // Perform(…; var LParam: TTBButton) beside TControl's; TO-DO-PAS "Native Pascal: Addresses of Properties
                // and Ancestors' Overloads of Bare Names").
                bool overloaded = found.TrueForAll(symbol => symbol is RoutineSymbol { IsOverload: true });
                if (overloads is null)
                {
                    if (!overloaded) return found;
                    overloads = [.. found];
                }
                else
                {
                    foreach (var symbol in found)
                        if (symbol is RoutineSymbol routine && !overloads.Exists(nearer => nearer is RoutineSymbol near && TypeRelations.SameSignature(near, routine)))
                            overloads.Add(symbol);
                    if (!overloaded) return overloads;
                }
            }
            if (current.TypeKind is not (TypeKind.Class or TypeKind.Interface or TypeKind.Helper) && !current.IsObject) break;
        }
        return overloads;
    }

    /// <summary>
    /// Whether code of a unit, in a method of <paramref name="inside"/>, cannot reach a member by its bare name or in a with
    /// statement, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2003 and E2362 for Private and Protected Members Used
    /// From Outside", its probes): a private one of another unit's type, a strict private one, outside the type's methods; a
    /// protected one of another unit's type outside its descendants' methods but through a type of the unit (with THack(B)
    /// do FProtected), a strict protected one outside its descendants' methods, in its type's unit too (CheckVisibility's
    /// rules judge a member that is found).
    /// </summary>
    static bool Unreachable(Symbol symbol, TypeSymbol owner, TypeSymbol through, bool otherUnit, UnitSymbol from, TypeSymbol? inside) => symbol.Visibility switch
    {
        Visibility.Private => otherUnit && !Encloses(inside, owner, descendants: false),
        Visibility.StrictPrivate => !Encloses(inside, owner, descendants: false),
        Visibility.Protected => otherUnit && !Encloses(inside, owner, descendants: true) && !ThroughUnit(through, owner, from),
        Visibility.StrictProtected => !Encloses(inside, owner, descendants: true),
        _ => false,
    };

    /// <summary>
    /// Whether a method of <paramref name="inside"/> is one of <paramref name="owner"/>'s (or of a descendant's): one of the
    /// type's, or of a type nested in it, which sees its strict members as Delphi's do (TFormStyleHook's nested hooks).
    /// </summary>
    public static bool Encloses(TypeSymbol? inside, TypeSymbol owner, bool descendants)
    {
        for (var type = inside; type is not null; type = type.Container as TypeSymbol)
            if (type == owner || descendants && TypeRelations.DescendsFrom(type, owner)) return true;
        return false;
    }

    /// <summary>Whether a protected member is reached through a class of the unit between the type named and the member's (Delphi's protected hack).</summary>
    public static bool ThroughUnit(TypeSymbol? through, TypeSymbol owner, UnitSymbol? unit)
    {
        for (var type = through; type is not null && type != owner; type = type.BaseType)
            if (type.Unit == unit) return true;
        return false;
    }
}
