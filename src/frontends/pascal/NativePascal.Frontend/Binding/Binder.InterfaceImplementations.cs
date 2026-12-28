// A class's implementations of the interfaces it lists (TO-DO-PAS "Native Pascal: E2291 for an Implementation of Another
// Calling Convention"), checked at the end of its unit as dcc64 37.0 checks them. Each method of each interface the class
// lists, and of the interface's ancestors, is found as the lowering finds it (Lowerer.Interfaces.cs' ImplementingMethod: a
// method resolution clause's method, or the method of the name, an instance method of the same parameters and result, from
// the class up its ancestors), and must be of the interface method's calling convention too, as dcc64 asks. A method not
// found is E2291 at the class, the listed interface's own methods before its ancestors', each in its order; a resolution
// clause whose method does not implement the interface's is E2003 naming that method, as dcc64 gives it. Interfaces the
// class or an ancestor delegates to a property (implements), generic interfaces and generic classes' instances are left to
// the lowering; a generic class's definition is checked.
// A C# interface's methods are checked alike, IInterface's not among them, since its view has none (TO-DO-PAS "Native Pascal:
// A Pascal Class Implementing a C# Interface"); one Pascal cannot use is NP0007 instead (Binder.Views.cs' CheckViewHeritage).
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Lowering;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

sealed partial class Binder
{
    /// <summary>The classes that list interfaces, their implementations checked at the end of their unit.</summary>
    readonly List<TypeSymbol> listingClasses = [];

    /// <summary>A class whose heritage lists interfaces, noted for CheckInterfaceImplementations.</summary>
    void NoteListingClass(TypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Class && type.Interfaces.Count > 0 && !listingClasses.Contains(type)) listingClasses.Add(type);
    }

    /// <summary>
    /// E2291 and E2003 for the classes of a unit left to its end whose methods do not implement the interfaces they list (a
    /// class of no name of its own, E2058's), the resolution clauses' errors of all of them first.
    /// </summary>
    void CheckInterfaceImplementations(UnitSymbol unit)
    {
        var classes = listingClasses.Where(type => type.Unit == unit).ToList();
        listingClasses.RemoveAll(type => type.Unit == unit);
        foreach (var type in classes) CheckResolutionClauses(type);
        foreach (var type in classes) CheckImplementations(type);
    }

    /// <summary>How deep the type section being bound is in others (a class's nested type section), 1 for the outermost.</summary>
    int typeSectionDepth;

    /// <summary>
    /// E2291 and E2003 (CheckImplementations) at the end of an outermost type section (BindTypeSection), for the classes
    /// noted since it began (<paramref name="from"/>, an index of listingClasses), its nested classes too, in the order of
    /// their first declarations (a class declared forward at its forward declaration), as dcc64 37.0 reports them: after
    /// the section's E2086 and before the errors of the declarations after it, of a routine's local type section too
    /// (TO-DO-PAS "Native Pascal: E2291 After the Type Section, as dcc64"). A resolution clause's own errors come as the class
    /// is read (CheckResolutionClauses, from BindTypeDeclaration).
    /// </summary>
    void CheckSectionImplementations(int from)
    {
        from = Math.Min(from, listingClasses.Count);
        var classes = listingClasses.GetRange(from, listingClasses.Count - from);
        listingClasses.RemoveRange(from, classes.Count);
        foreach (var type in classes.OrderBy(type => type.Declaration?.Span.Start ?? int.MaxValue)) CheckImplementations(type);
    }

    /// <summary>
    /// E2003 for a class's method resolution clause that names an interface the class does not list itself (one only an
    /// ancestor lists, a listed interface's ancestor, one not declared), naming the interface, or a method that the listed
    /// interface and its ancestors do not declare, naming the method, as dcc64 37.0 reports them at the clause (TO-DO-PAS
    /// "Native Pascal: E2003 for a Resolution Clause of an Interface the Class Does Not List"). Such a clause counts for
    /// nothing (Lowerer.Interfaces.cs' ResolutionOf). A clause whose word, procedure or function, is not the kind of the
    /// interface's methods of its name is E2211 at the clause, naming the method and the interface the clause names, as
    /// dcc64 37.0 reports it as the class is read, a generic class's too (procedure IInterface.QueryInterface = Q, function
    /// IX.N = R of a procedure N, procedure IX._AddRef = M 'IX'; TO-DO-PAS "Native Pascal: E2291 of a Generic Class and
    /// E2211 for a Clause Naming IInterface.QueryInterface, as dcc64", its probes); the method the clause names is then
    /// checked as any (CheckImplementations). A clause naming an interface with type arguments or a unit is left to the
    /// lowering.
    /// </summary>
    void CheckResolutionClauses(TypeSymbol type)
    {
        if (type.GenericDefinition is not null) return;
        var definitions = type.PartDefinitions.Count > 0 ? type.PartDefinitions
            : (type.Definition ?? type.Declaration) is TypeDeclarationSyntax single ? [single] : (IReadOnlyList<TypeDeclarationSyntax>)[];
        foreach (var def in definitions)
        {
            if (def.Type is not ClassTypeSyntax classType) continue;
            foreach (var member in classType.Members)
            {
                if (member is not MethodResolutionSyntax { InterfaceMethod: QualifiedNameSyntax { Left: IdentifierNameSyntax named } qualified } clause) continue;
                var interfaceName = named.Identifier.ValueText;
                var methodName = NameOf(qualified.Right);
                if (Lowerer.ListedNamed(type, interfaceName) is not { } listed)
                    Report(named, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, interfaceName));
                else if (!DeclaresMethod(listed, methodName))
                    Report(qualified.Right, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, methodName));
                else if (KindDiffers(listed, methodName, clause.Keyword.Kind == SyntaxKind.FunctionKeyword))
                    Report(clause, (s, t) => BindingErrors.DiffersFromInterface(s, t, methodName, listed.Name));
            }
        }
    }

    /// <summary>Whether an interface or one of its ancestors declares a method of the name, a reference to type its Invoke.</summary>
    bool DeclaresMethod(TypeSymbol listed, string name)
    {
        for (TypeSymbol? declaring = listed; declaring is not null; declaring = InterfaceParent(declaring))
            foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                if (symbol is RoutineSymbol && symbol.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>
    /// Whether the methods of the name that an interface or its ancestors declare are each a function where
    /// <paramref name="function"/> is false, or a procedure where it is true: a resolution clause's word not their kind
    /// (CheckResolutionClauses).
    /// </summary>
    bool KindDiffers(TypeSymbol listed, string name, bool function)
    {
        bool differs = false;
        for (TypeSymbol? declaring = listed; declaring is not null; declaring = InterfaceParent(declaring))
            foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                if (symbol is RoutineSymbol method && method.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    if (method.ReturnType is not null == function) return false;
                    differs = true;
                }
        return differs;
    }

    /// <summary>
    /// An interface's parent, IInterface for a reference to type, whose Delphi interface derives from it (TO-DO-PAS "Native Pascal:
    /// A Class Implementing a Reference-to Type Given to It"); null for IInterface.
    /// </summary>
    TypeSymbol? InterfaceParent(TypeSymbol declaring) =>
        declaring.TypeKind == TypeKind.Procedural ? SystemType("IInterface") is { TypeKind: TypeKind.Interface } unknown ? TypeRelations.Root(unknown) : null
        : declaring.BaseType is { } parent ? TypeRelations.Root(parent) : null;

    /// <summary>
    /// A class's E2291 and its resolution clauses' E2003 for methods not found, at its first declaration, a class declared
    /// forward at its forward declaration, as dcc64 37.0 reports them; a generic class's of its definition, not of its
    /// instances (TG&lt;T&gt; = class(TInterfacedObject, IX) without IX's N: E2291 IX.N; TO-DO-PAS "Native Pascal: E2291 of a
    /// Generic Class and E2211 for a Clause Naming IInterface.QueryInterface, as dcc64", its probes).
    /// </summary>
    void CheckImplementations(TypeSymbol type)
    {
        if (type.GenericDefinition is not null || type.Unit?.View is not null || (type.Declaration ?? type.Definition) is not { } at) return;
        var delegated = DelegatedInterfaces(type);
        var done = new HashSet<RoutineSymbol>();
        foreach (var listed in type.Interfaces.Select(TypeRelations.Root))
        {
            if (listed.TypeKind != TypeKind.Interface && TypeRelations.ReferenceInvoke(listed) is null || delegated.Contains(listed.Name)) continue;
            for (TypeSymbol? declaring = listed; declaring is not null; declaring = InterfaceParent(declaring))
            {
                if (declaring.Arity > 0 || declaring.GenericDefinition is not null && declaring.Unit?.View is null) break;
                foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                {
                    if (symbol is not RoutineSymbol { Arity: 0 } method || !done.Add(method)) continue;
                    // A C# interface's method that Pascal cannot use: NP0007 at the class's heritage (CheckViewHeritage), not E2291.
                    if (compilation.HasViews && compilation.NotUsableIn(at.Source, method) is not null) continue;
                    if (Lowerer.ImplementingMethod(type, listed, declaring, method) is { } implementing && ConventionOf(implementing) == ConventionOf(method))
                        continue;
                    // A clause's method that does not implement one of IInterface's: the method of its own name where that
                    // implements it (a TInterfacedObject's QueryInterface), else E2211 naming the clause's method, as dcc64
                    // 37.0 reports it (procedure IInterface.QueryInterface = Q of a procedure Q in a class of TObject).
                    if (Lowerer.ResolvedName(type, listed, declaring, method) is { } resolvedOfUnknown && TypeRelations.IsSystemIInterface(declaring))
                    {
                        if (!ImplementsByName(type, method))
                            Report(at, (s, t) => BindingErrors.DiffersFromInterface(s, t, resolvedOfUnknown, declaring.Name));
                    }
                    else if (Lowerer.ResolvedName(type, listed, declaring, method) is { } resolved)
                        Report(at, (s, t) => BindingErrors.UndeclaredIdentifier(s, t, resolved));
                    else
                        Report(at, (s, t) => BindingErrors.MissingInterfaceMethod(s, t, declaring.Name + "." + method.Name));
                }
            }
        }
    }

    /// <summary>Whether a method of an interface's method's own name and overload, from the class up its ancestors, implements it, whatever a resolution clause names.</summary>
    static bool ImplementsByName(TypeSymbol type, RoutineSymbol method)
    {
        for (var current = type; current is not null; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
            foreach (var symbol in current.Members?.Find(method.Name) ?? [])
                if (symbol is RoutineSymbol { IsClassMethod: false, IsStatic: false } candidate && TypeRelations.SameOverload(candidate, method)
                    && ConventionOf(candidate) == ConventionOf(method))
                    return true;
        return false;
    }

    /// <summary>A routine's calling convention as its directives give it, register where none does.</summary>
    static string ConventionOf(RoutineSymbol routine) => DeclaredConvention(routine) ?? "register";

    /// <summary>
    /// A routine's or a procedural type's calling convention as the directives of its heading give it (winapi is stdcall),
    /// a method pointer type's before of object too (procedure(X: Integer) cdecl of object), the last of them where there
    /// are several, as dcc64 37.0 takes it (procedure Go; cdecl; stdcall is stdcall, so is cdecl stdcall of object; TO-DO-PAS
    /// "Native Pascal: A Calling Convention Before of object in a Procedural Type, as dcc64", its probes), register where none
    /// does; null where it has no heading to read (a routine bound from a .nlib).
    /// </summary>
    static string? DeclaredConvention(RoutineSymbol routine)
    {
        IEnumerable<RoutineDirectiveSyntax> directives;
        switch (routine.Declaration)
        {
            case RoutineDeclarationSyntax declaration: directives = declaration.Directives; break;
            case ProceduralTypeSyntax procedural: directives = procedural.Conventions.Concat(procedural.Directives); break;
            default: return null;
        }
        var declared = "register";
        foreach (var directive in directives)
            switch (directive.Keyword.Text.ToLowerInvariant())
            {
                case "stdcall" or "winapi":
                    declared = "stdcall";
                    break;
                case var convention when convention is "cdecl" or "safecall" or "pascal" or "register":
                    declared = convention;
                    break;
            }
        return declared;
    }

    /// <summary>The names of the interfaces the class or an ancestor delegates to a property (implements IFoo).</summary>
    static HashSet<string> DelegatedInterfaces(TypeSymbol type)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var current = type; current is not null; current = current.BaseType is { } ancestor ? TypeRelations.Root(ancestor) : null)
            foreach (var symbol in current.Members?.Symbols ?? [])
                if (symbol is PropertySymbol { Declaration: PropertyDeclarationSyntax declaration })
                    foreach (var specifier in declaration.Specifiers)
                        if (specifier.Keyword.Text.Equals("implements", StringComparison.OrdinalIgnoreCase))
                            foreach (var value in specifier.Values)
                                if (value is NameSyntax named) names.Add(NameOf(named).Split('.')[^1]);
        return names;
    }
}
