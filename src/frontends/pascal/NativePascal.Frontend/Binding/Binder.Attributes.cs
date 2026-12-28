// Custom attributes (TO-DO-PAS "Native Pascal: Attributes and Run-Time Type Information"). An attribute names a class
// that descends from System's TCustomAttribute: [Name] names NameAttribute where there is one, else Name, as Delphi
// finds them, unit-qualified or not. Its arguments are constants (E2026), a type or TypeInfo's, and choose among the
// class's constructors as a call's do (Binder.Calls.cs): the attribute's name is a reference to its class, the attribute
// itself to the constructor. A name that is no attribute class's is W1074, as Delphi's, and the attribute is ignored.
// A declaration's attributes are bound where the binder reaches the declaration, before the declaration itself, a type's
// members' each in its turn among the members, in the scope the declaration's names are looked up in, as dcc64 37.0
// binds them (TO-DO-PAS "Native Pascal: Attributes' Errors in Source Order"): their errors come in the source's order
// among the others, a class's constant names a member's argument, and an attribute class or an argument's name declared
// after the attribute is not known there (W1074, E2003). Native Pascal keeps no attributes at run time
// (Documents\pascal\Native-Pascal-Dialect.md, section 2): the compiler reads [Weak], [Unsafe] and [Ref] itself, and the
// others are checked and kept only in the semantic model.
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

sealed partial class Binder
{
    /// <summary>
    /// A declaration's own attributes (its lists, and those of its parameters, its type parameters, its result and its
    /// enumeration's values), bound when the binder reaches it: not its members' (BindMembers binds each, BindField,
    /// BindMethodDeclaration, BindProperty and the others asking this in their turn), nor those of a routine's body.
    /// </summary>
    void BindOwnAttributes(SyntaxNode declaration, Scope scope)
    {
        var attributes = new List<AttributeSyntax>();
        CollectOwnAttributes(declaration, attributes);
        foreach (var attribute in attributes) BindAttribute(attribute, scope);
    }

    /// <summary>The attributes in a node's children, in order, but in a member declaration's or a routine's body.</summary>
    static void CollectOwnAttributes(SyntaxNode node, List<AttributeSyntax> into)
    {
        for (int i = 0; i < node.SlotCount; i++)
        {
            if (node.GetSlot(i) is not SyntaxNode child || child is DeclarationSyntax || child is RoutineBodySyntax) continue;
            if (child is AttributeSyntax attribute) into.Add(attribute);
            else CollectOwnAttributes(child, into);
        }
    }

    /// <summary>An attribute: its class (W1074 where it names none), its arguments, its constructor.</summary>
    void BindAttribute(AttributeSyntax attribute, Scope scope)
    {
        var arguments = new List<Argument>();
        foreach (var argument in attribute.Arguments?.Arguments ?? (IEnumerable<ArgumentSyntax>)[])
        {
            var info = BindWantedConstant(argument.Expression, scope);
            arguments.Add(new Argument(argument.Expression, info, null));
            bool typeInfo = argument.Expression is InvocationExpressionSyntax call && compilation.GetSymbol(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.TypeInfo };
            if (!info.IsError && !info.IsConstant && !info.IsType && !typeInfo) Report(argument.Expression, BindingErrors.ConstantExpressionExpected);
        }
        var type = AttributeClass(attribute.Name, scope);
        if (type is null)
        {
            Report(attribute.Name, BindingErrors.UnknownCustomAttribute);
            return;
        }
        compilation.Reference(attribute.Name, type);
        var constructors = (FindMember(type, "Create") ?? []).OfType<RoutineSymbol>().Where(r => r.RoutineKind == RoutineKind.Constructor).ToList();
        if (constructors.Count == 0) return;
        var name = attribute.Name is QualifiedNameSyntax qualified ? IdentifierOf(qualified.Right) : attribute.Name.FirstToken()!;
        if (ResolveCall(constructors, arguments, name, null) is { } chosen) compilation.Reference(attribute, chosen);
    }

    /// <summary>The class an attribute's name names: NameAttribute's, else Name's, where it descends from TCustomAttribute; null for none.</summary>
    TypeSymbol? AttributeClass(NameSyntax name, Scope scope)
    {
        if (compilation.System.Interface.Find("TCustomAttribute")?.OfType<TypeSymbol>().FirstOrDefault() is not { } root) return null;
        foreach (var suffix in (string[])["Attribute", ""])
        {
            List<Symbol>? found;
            switch (name)
            {
                case IdentifierNameSyntax identifier:
                    found = scope.Lookup(identifier.Identifier.ValueText + suffix);
                    break;
                case QualifiedNameSyntax qualified:
                    var right = IdentifierOf(qualified.Right).ValueText + suffix;
                    var first = qualified.FirstToken()!.ValueText;
                    if (scope.Lookup(first) is null && scope.LookupUnit(NameOf(qualified.Left)) is { } unit) found = unit.Interface.Find(right);
                    else if (LookupName(qualified.Left, scope) is [TypeSymbol owner, ..]) found = FindMember(owner, right);
                    else return null;
                    break;
                default:
                    return null;
            }
            foreach (var symbol in found ?? [])
                if (symbol is TypeSymbol { TypeKind: TypeKind.Class } type && TypeRelations.DescendsFrom(type, root)) return type;
        }
        return null;
    }
}
