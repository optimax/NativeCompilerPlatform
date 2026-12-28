// Hint directives (TO-DO-PAS "Native Pascal: W1000 for a Deprecated Symbol"): a symbol declared deprecated (with or without
// a message), library, platform or experimental warns where a name names it, as dcc64 37.0 warns, its probes show: W1000,
// W1001, W1002 and W1003, in that order whatever the declaration's order; a unit's hints W1006, W1004, W1005 and W1007 at the
// uses clause that names it, the message not given, its symbols' uses nothing.
//
// A type's name in a declaration warns twice (a variable's, a field's, a parameter's, a result's, an alias's, an ancestor's,
// an array's element's type, an exception handler's class), a generic type's or one named with its unit's name in front
// once; in the statements once, one named with its unit's name in front never; a pointer's target or a class reference's
// class in a type section once where it is read and once more at the section's end, one named with its unit's name in
// front once, where it is read. A member named through its type's name warns twice (TBase.CM), through a value or its
// unit's name once. A routine's call warns of the overload chosen, a virtual or dynamic method's once more at the end of
// the block that calls it (each call's, in their order); inherited M of the method; a property's accessor where the property
// is declared, the property's uses nothing; an override of the method it overrides.
//
// A routine's body outside types leaves out the warnings of its own hints (and its outer routines'), a method's body those of
// its type's, a method's own not; a name within the symbol's own declaration warns nothing (a class's field of its class),
// dcc64 reading the hints after it. An alias's uses warn of the alias's hints, not of its type's; a type declared in a type,
// an enumeration's members, a property's uses and library after a routine's heading warn of nothing.
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

/// <summary>A declaration's hint directives.</summary>
[Flags]
internal enum HintKinds
{
    None = 0,
    Deprecated = 1,
    Library = 2,
    Platform = 4,
    Experimental = 8,
}

internal sealed partial class Binder
{
    /// <summary>The hints in the order dcc64 37.0 warns of them.</summary>
    static readonly HintKinds[] hintOrder = [HintKinds.Deprecated, HintKinds.Library, HintKinds.Platform, HintKinds.Experimental];

    /// <summary>
    /// The hints whose warnings the code being bound leaves out (QuietHints): a routine's body's outside types its own
    /// routine's and its outer routines', a method's body its type's.
    /// </summary>
    HintKinds quietHints;

    /// <summary>Where types' names are bound that warn of their hints otherwise than by TypeNameWarnings' rule.</summary>
    enum TypeNames
    {
        ByRule,
        /// <summary>A type section's pointers' targets and class references' classes, bound at its end (BindTypeSection).</summary>
        PendingTargets,
        /// <summary>An exception handler's class (BindHandler).</summary>
        Handler,
    }

    TypeNames typeNames;

    /// <summary>
    /// How many times a type's name warns of its hints, as dcc64 37.0 warns (Binder.Hints.cs): in a declaration twice, a
    /// generic type's or one named with its unit's name in front once; in the statements once, one named with its unit's
    /// name in front never; a pending target once more, one named with its unit's name in front not (WarnPointerTarget); an
    /// exception handler's class twice.
    /// </summary>
    int TypeNameWarnings(NameSyntax name, Scope scope, int arity) => typeNames switch
    {
        TypeNames.PendingTargets => name is QualifiedNameSyntax ? 0 : 1,
        TypeNames.Handler => 2,
        _ => InCode(scope) ? (name is QualifiedNameSyntax ? 0 : 1) : name is QualifiedNameSyntax || arity > 0 ? 1 : 2,
    };

    /// <summary>
    /// How many times a member's name after a dot warns of its hints, as dcc64 37.0 warns: through a type's name twice
    /// (TBase.CM), through a unit's once but a type's never in the statements (TypeNameWarnings), through a value once.
    /// </summary>
    static int MemberWarnings(ExpressionInfo left, Symbol member) =>
        left.Unit is not null ? (member is TypeSymbol ? 0 : 1) : left.IsType ? 2 : 1;

    /// <summary>An action whose types' names warn of their hints as they do where they are bound (typeNames).</summary>
    void BindingTypeNames(TypeNames where, Action action)
    {
        var outer = typeNames;
        typeNames = where;
        try
        {
            action();
        }
        finally
        {
            typeNames = outer;
        }
    }

    /// <summary>
    /// The virtual and dynamic methods the block being bound calls whose hints it warns of (WarnHints), each call's, which it
    /// warns of once more at its end, as dcc64 37.0 does (BlockCallingVirtuals); null outside a routine's or a program's block.
    /// </summary>
    List<RoutineSymbol>? virtualCalls;

    /// <summary>A routine's or a program's block bound, the hints of the virtual methods it calls warned of once more at its end (virtualCalls).</summary>
    void BlockCallingVirtuals(SyntaxNode block, Action bind)
    {
        var outer = virtualCalls;
        var calls = virtualCalls = [];
        try
        {
            bind();
        }
        finally
        {
            virtualCalls = outer;
        }
        if (block.LastToken() is { } end)
            foreach (var routine in calls) WarnHints(null, routine, end);
    }

    /// <summary>
    /// Each name a type declaration gives an existing type (type TOld = Integer deprecated), by the list of symbols its
    /// table keeps for the name, which a lookup by the name gives: its uses warn of the alias's hints, not the type's; null
    /// for one declared in a type, whose hints warn nowhere (WarnHints).
    /// </summary>
    readonly Dictionary<List<Symbol>, TypeDeclarationSyntax?> aliases = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// A declaration's hints, and its deprecated's message; a dispinterface's platform, which dcc64 37.0 gives each, with
    /// its GUID or without it (TO-DO-PAS "Native Pascal: E2229 for a Dispinterface Without Its GUID", its probes).
    /// </summary>
    static (HintKinds Kinds, string? Message) HintsOf(SyntaxNode? declaration)
    {
        var kinds = HintKinds.None;
        string? message = null;
        switch (declaration)
        {
            case RoutineDeclarationSyntax routine:
                // library after a routine's heading is no hint to dcc64 37.0, which refuses it (E2029).
                foreach (var directive in routine.Directives)
                    if (HintKindOf(directive.Keyword) is var kind and not (HintKinds.None or HintKinds.Library)) Add(kind, directive.Argument);
                break;
            case TypeDeclarationSyntax type:
                if (type.Type is InterfaceTypeSyntax { Keyword.Kind: SyntaxKind.DispInterfaceKeyword }) kinds |= HintKinds.Platform;
                foreach (var hint in type.Hints) Add(HintKindOf(hint.Keyword), hint.Message);
                break;
            case VarDeclarationSyntax variable:
                foreach (var hint in variable.Hints) Add(HintKindOf(hint.Keyword), hint.Message);
                break;
            case ConstDeclarationSyntax constant:
                foreach (var hint in constant.Hints) Add(HintKindOf(hint.Keyword), hint.Message);
                break;
            case UnitSyntax unit:
                foreach (var hint in unit.Hints) Add(HintKindOf(hint.Keyword), hint.Message);
                break;
        }
        return (kinds, message);

        void Add(HintKinds kind, ExpressionSyntax? text)
        {
            kinds |= kind;
            if (kind == HintKinds.Deprecated && text is LiteralExpressionSyntax { Token: { Kind: SyntaxKind.StringLiteralToken } token })
                message ??= token.Value as string ?? token.ValueText;
        }
    }

    static HintKinds HintKindOf(SyntaxToken keyword) =>
        keyword.Kind == SyntaxKind.LibraryKeyword ? HintKinds.Library
        : keyword.Is(SyntaxKind.DeprecatedKeyword) ? HintKinds.Deprecated
        : keyword.Is(SyntaxKind.PlatformKeyword) ? HintKinds.Platform
        : keyword.Is(SyntaxKind.ExperimentalKeyword) ? HintKinds.Experimental
        : HintKinds.None;

    /// <summary>
    /// The warnings of the hints of the symbol a name names, at the name, times over (a type's name in a declaration twice);
    /// <paramref name="found"/>, the symbols the name's table keeps for it, tells a type's alias (aliases); a virtual or
    /// dynamic method's <paramref name="call"/> warned of once more at the block's end (virtualCalls). None where the code
    /// being bound leaves them out (quietHints), nor where the name is in the symbol's own declaration; nor for a type
    /// declared in a type, whose hints dcc64 37.0 warns of nowhere.
    /// </summary>
    void WarnHints(List<Symbol>? found, Symbol? symbol, SyntaxToken at, int times = 1, bool call = false)
    {
        SyntaxNode? declaration;
        string name;
        switch (symbol)
        {
            case TypeSymbol when found is not null && aliases.TryGetValue(found, out var alias):
                if (alias is null) return;
                declaration = alias;
                name = alias.Identifier.ValueText;
                break;
            case TypeSymbol { Container: TypeSymbol }:
                return;
            case TypeSymbol type:
                declaration = type.Definition ?? type.Declaration;
                name = type.Arity > 0 ? type.Name + "`" + type.Arity : type.Name;
                break;
            case RoutineSymbol or VariableSymbol or FieldSymbol or ConstantSymbol:
                declaration = symbol.Declaration;
                name = symbol.Name;
                break;
            default:
                return;
        }
        var (kinds, message) = HintsOf(declaration);
        kinds &= ~quietHints;
        if (kinds == HintKinds.None || declaration!.Source == at.Source && declaration.Span.Contains(at.Position)) return;
        for (int i = 0; i < times; i++)
            foreach (var kind in hintOrder)
                if ((kinds & kind) != 0) Report(at, (s, t) => BindingErrors.SymbolHint(s, t, kind, name, message, unit: false));
        if (call && symbol is RoutineSymbol routine && (routine.IsVirtual || routine.IsOverride)) virtualCalls?.Add(routine);
    }

    /// <summary>The warnings of the hints of a unit a uses clause names, at its name there.</summary>
    void WarnUnitHints(UnitSymbol used, SyntaxNode at)
    {
        var (kinds, _) = HintsOf(used.Syntax);
        foreach (var kind in hintOrder)
            if ((kinds & kind) != 0) Report(at, (s, t) => BindingErrors.SymbolHint(s, t, kind, used.Name, null, unit: true));
    }

    /// <summary>
    /// A type section's pointer's target or class reference's class named where dcc64 37.0 reads it, its hints warned of once
    /// there, of the type the name finds then: a name alone's once more at the section's end (TypeNameWarnings), one named
    /// with its unit's name in front only here.
    /// </summary>
    void WarnPointerTarget(TypeSyntax target, Scope scope)
    {
        List<Symbol>? found = null;
        SyntaxToken? at = null;
        if (target is IdentifierNameSyntax name)
        {
            found = scope.Lookup(name.Identifier.ValueText);
            at = name.Identifier;
        }
        else if (target is QualifiedNameSyntax { Left: not GenericNameSyntax, Right: IdentifierNameSyntax right } qualified
            && scope.Lookup(qualified.FirstToken()!.ValueText) is null && scope.LookupUnit(NameOf(qualified.Left)) is { } unit)
        {
            found = UnitMembers(unit, right.Identifier.ValueText, scope);
            at = right.Identifier;
        }
        if (at is { } token && found?.FirstOrDefault(symbol => symbol is TypeSymbol) is TypeSymbol type) WarnHints(found, type, token);
    }

    /// <summary>A body bound with the warnings of some hints left out, beside those left out already (quietHints).</summary>
    void QuietHints(HintKinds kinds, Action bind)
    {
        var outer = quietHints;
        quietHints |= kinds;
        try
        {
            bind();
        }
        finally
        {
            quietHints = outer;
        }
    }

    /// <summary>The hints of a type and of the types it is declared in, whose methods' bodies leave their warnings out.</summary>
    static HintKinds TypeHints(TypeSymbol type)
    {
        var kinds = HintKinds.None;
        for (Symbol? current = type; current is TypeSymbol outer; current = outer.Container) kinds |= HintsOf(outer.Definition ?? outer.Declaration).Kinds;
        return kinds;
    }
}
