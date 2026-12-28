// The Pascal views of C#'s namespaces bound (TO-DO-PAS "Native Pascal: The Pascal View of a C# Library"; CSharpViews.cs), a
// qualified name going on into C#'s namespace where a Pascal unit has no member of the name (TO-DO-PAS "Native Pascal: C#'s
// Namespaces as Units"; UnitMembers), and
// NP0007 at each use in the program's own sources of what Pascal cannot use of them (Documents/architecture/pascal-csharp-
// across-draft.md, section 8.9): a declaration the view marks so where the binder references it (PascalCompilation.Reference)
// or a call chooses it (ResolveCall, ResolveAmong), and the uses of usable declarations that wait for later work, checked
// where the binder meets them: an object of a C# abstract class made, a C# class's constructor through a class reference or
// on an existing object, a readonly field written, a C# struct as a field of a Pascal record or object type or as a static
// array's element, and raise and on of a C# class.
using NativeCompiler.Modules;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Binding;

internal sealed partial class Binder
{
    /// <summary>
    /// A group of views' interfaces (CSharpViews.Generate): each unit uses System, and finds the group's other units and those
    /// bound before through <paramref name="views"/>; their declarations are bound in the group's order across the units, each
    /// in its own unit's scope, so that namespaces may name each other in a cycle, as no Pascal units may. Bound as a unit
    /// given as a .nlib: its interface alone, no E2065, no implementation, whatever the binder was doing when a source
    /// reached the namespace.
    /// </summary>
    public void BindViews(IReadOnlyList<UnitSymbol> group, IReadOnlyList<(UnitSymbol Unit, TypeDeclarationSyntax Declaration)> order, Scope views)
    {
        var (outerHeld, outerQuiet, outerReading, outerHeading, outerRoutine) = (held, quiet, reading, inHeading, routineBeingBound);
        (held, quiet, reading, inHeading, routineBeingBound) = (null, 0, null, 0, null);
        try
        {
            var scopes = new Dictionary<UnitSymbol, Scope>();
            foreach (var unit in group)
            {
                unit.BindingInterface = true;
                var uses = new UsesScope(views);
                uses.Add("System", compilation.System);
                unit.InterfaceUses.Add(compilation.System);
                unit.InterfaceUsesScope = uses;
                scopes[unit] = new Scope(unit.Interface, uses, unit);
            }
            var pending = new List<(TypeSymbol Type, TypeSyntax Syntax, Scope Scope)>();
            var forwards = new List<(TypeSymbol Type, SyntaxToken Name)>();
            foreach (var (unit, declaration) in order)
                ReadingUnit(unit, () => BindTypeDeclaration(declaration, scopes[unit], unit.Interface, unit, Section.Interface, pending, forwards));
            foreach (var (type, syntax, pendingScope) in pending)
                type.ElementType = syntax is ClassOfTypeSyntax classOf ? ClassOf(classOf, pendingScope) : ResolveType(((PointerTypeSyntax)syntax).Type, pendingScope);
            foreach (var (type, name) in forwards)
                if (type.IsForward) Report(name, (s, t) => BindingErrors.TypeNotCompletelyDefined(s, t, type.Name));
            foreach (var unit in group)
            {
                unit.BindingInterface = false;
                unit.InterfaceBound = unit.ImplementationBound = true;
                unit.PendingBodies.Clear();
            }
        }
        finally
        {
            (held, quiet, reading, inHeading, routineBeingBound) = (outerHeld, outerQuiet, outerReading, outerHeading, outerRoutine);
        }
    }

    /// <summary>
    /// A unit's members by a name after its unit-qualified name; where a Pascal unit has none, those of the C# namespace of its
    /// name, so that a qualified name goes on into C#'s namespace (System.Console, since Pascal's System has no Console; TO-DO-PAS
    /// "Native Pascal: C#'s Namespaces as Units", the across draft's section 8.3). Null where neither has the name. In the unit's
    /// own implementation (<paramref name="scope"/> under it), its implementation's declarations made so far too, joined with
    /// its interface's overloads as a bare name finds them, as dcc64 37.0 finds them (TO-DO-PAS "Compile VCL: The Run-Time
    /// Library's Names the VCL Uses That npas's Units Lack", its probes: Vcl.Graphics.GetHashCode in a method of Vcl.Graphics, of
    /// a routine its implementation declares; U.TImpl and U.P of an implementation's type and overload).
    /// </summary>
    List<Symbol>? UnitMembers(UnitSymbol unit, string name, Scope? scope = null)
    {
        if (scope is not null && unit.Implementation.Find(name) is not null)
            for (Scope? current = scope; current is not null; current = current.Parent)
                if (current.Owner == unit && current.Table == unit.Implementation)
                    return new Scope(unit.Implementation, new Scope(unit.Interface, null, unit), unit).Lookup(name);
        return unit.Interface.Find(name) ?? (unit.View is null ? compilation.NamespaceUnit(unit.Name, pascalFirst: false)?.Interface.Find(name) : null);
    }

    /// <summary>The nodes NP0007 has been reported at, each once, though the binder references a name more than once.</summary>
    readonly HashSet<SyntaxNode> notUsableAt = [];

    /// <summary>NP0007 at a use of what Pascal cannot use of a C# library's view.</summary>
    internal void ReportNotUsable(SyntaxNode at, NotUsable notUsable)
    {
        if (quiet != 0 || !notUsableAt.Add(at)) return;
        Report(at, (s, t) => BindingErrors.NotUsable(s, t, notUsable));
    }

    /// <summary>NP0007 for a routine a call chooses, at the call's name, where Pascal cannot use it.</summary>
    void CheckUsable(RoutineSymbol routine, SyntaxNode? nameNode, SyntaxToken name)
    {
        if (!compilation.HasViews || compilation.NotUsableIn(nameNode?.Source ?? name.Source, routine) is not { } notUsable) return;
        if (nameNode is not null) ReportNotUsable(nameNode, notUsable);
        else if (quiet == 0) Report(name, (s, t) => BindingErrors.NotUsable(s, t, notUsable));
    }

    /// <summary>Whether every routine a call may choose is one Pascal cannot use: the call is NP0007, its arguments not checked against them.</summary>
    bool NoneUsable(IReadOnlyList<RoutineSymbol> candidates, SyntaxToken name)
    {
        if (!compilation.HasViews || candidates.Count == 0) return false;
        foreach (var candidate in candidates)
            if (compilation.NotUsableIn(name.Source, candidate) is null) return false;
        return true;
    }

    /// <summary>The routine Pascal cannot use that a call no routine takes may mean: of the call's number of arguments, else null.</summary>
    RoutineSymbol? NotUsableTaking(IReadOnlyList<RoutineSymbol> routines, int arguments, SyntaxToken name)
    {
        if (!compilation.HasViews) return null;
        foreach (var routine in routines)
            if (arguments <= routine.Parameters.Count && arguments >= RequiredParameters(routine) && compilation.NotUsableIn(name.Source, routine) is not null) return routine;
        return null;
    }

    /// <summary>A routine's name without parentheses, which calls its overload without required parameters: NP0007 where Pascal cannot use that one.</summary>
    void CheckParameterless(IReadOnlyList<RoutineSymbol> candidates, SimpleNameSyntax name)
    {
        if (!compilation.HasViews) return;
        foreach (var candidate in candidates)
            if (RequiredParameters(candidate) == 0)
            {
                CheckUsable(candidate, name, name.FirstToken()!);
                return;
            }
    }

    /// <summary>An object of a C# abstract class made through its type (Shape.Create): NP0007, as C#'s new of one is CS0144, since dcc64 37.0 builds it silently.</summary>
    void CheckAbstractConstruction(SyntaxNode at, TypeSymbol made)
    {
        if (!compilation.HasViews || compilation.ViewMarkIn(at.Source, made) is not { Type: { Kind: NlibTypeKind.Class } declared } mark) return;
        if (declared.Modifiers.HasFlag(NlibModifiers.Abstract) && !declared.Modifiers.HasFlag(NlibModifiers.Static))
            ReportNotUsable(at, new NotUsable(mark.Display, "an abstract class, whose objects C# does not make either", false));
    }

    /// <summary>
    /// A constructor through a class reference of a C# class (R.Create, with R do Create, R's class a C# class's; <paramref
    /// name="reference"/> the class the reference refers to), or a C# class's on an existing object (Obj.Create, with Obj do
    /// Create): NP0007, not yet (the across draft's section 8.6). A constructor of a class with a C# ancestor on an existing object
    /// too, since HNIR runs it only on a new object or from a constructor on its receiver (the draft's section 8.9); on Self,
    /// CheckConstruction decides. Through a class reference of a Pascal class, a C# class's constructor that its lookup finds (a
    /// class derived from C# that declares none) is not refused: NewThrough runs it on an object of the class the reference holds,
    /// the platform asking no C# class's constructor table at or above the constructor's class (the draft's section 8.6, "The class
    /// side"; TO-DO-PAS "Native Pascal: The Class Side of a Class Derived From C#").
    /// </summary>
    void CheckViewConstructor(SyntaxNode at, RoutineSymbol constructor, TypeSymbol? reference)
    {
        if (!compilation.HasViews || constructor.Container is not TypeSymbol { TypeKind: TypeKind.Class } owner) return;
        if (reference is not null)
        {
            if (compilation.ViewMarkIn(at.Source, TypeRelations.Root(reference)) is { } referenced)
                ReportNotUsable(at, new NotUsable(referenced.Display, "a constructor called through a class reference of a C# class", true));
            return;
        }
        if (compilation.ViewMarkIn(at.Source, owner) is not { } mark)
        {
            if (TypeRelations.IsHnirConstructor(constructor)) ReportNotUsable(at, new NotUsable(ConstructorDisplay(constructor, at), OnExistingObject, true));
            return;
        }
        ReportNotUsable(at, new NotUsable(mark.Display, "a C# constructor called on an existing object", true));
    }

    /// <summary>Why a constructor of a class with a C# ancestor called on an existing object is not usable yet (NP0007).</summary>
    const string OnExistingObject = "a constructor of a class with a C# ancestor called on an existing object";

    /// <summary>
    /// The rule of a constructor of a class with a C# ancestor, which NP0007 states (the across draft's sections 8.6 and 8.9), so
    /// that the C# part of every object is constructed once, as C# constructs it.
    /// </summary>
    const string OneParentCall = "a constructor of a class with a C# ancestor calls its parent's constructor once, at its body's top level";

    /// <summary>A constructor as NP0007 names it: a C# one as its declarations name it, a Pascal one by its qualified name.</summary>
    string ConstructorDisplay(RoutineSymbol constructor, SyntaxNode at) => compilation.ViewMarkIn(at.Source, constructor)?.Display ?? constructor.QualifiedName;

    /// <summary>
    /// The calls of HNIR constructors on Self in a routine's body (the across draft's sections 8.6, "Its constructors are HNIR's",
    /// and 8.9; TO-DO-PAS "Native Pascal: Constructors of a Class Derived From C# as HNIR Constructors"): an inherited call of a
    /// constructor (inherited Create(…), a bare inherited that finds one) or a constructor named bare or through Self (Create(0),
    /// Self.Create(0)), of a C# class or of a class with a C# ancestor (TypeRelations.IsHnirConstructor). In a constructor of a class
    /// with a C# ancestor, one such call is a statement of the body's top level, made once, statements before it allowed as Delphi
    /// allows them; NP0007 at a call elsewhere (in a condition, a loop, a try, an anonymous method) and at a second one. A body that
    /// makes none runs its parent's constructor of no parameters at its start (RoutineSymbol.ImplicitParentConstructor), NP0007 at
    /// the constructor's name where the parent has none Pascal may call, as C# refuses a constructor without base(…) there
    /// (CS7036). In any other routine, such a call is one on an existing object, NP0007.
    /// </summary>
    void CheckConstruction(RoutineBodySyntax body, RoutineSymbol routine)
    {
        if (!compilation.HasViews || routine.IsClassMethod) return;
        bool constructs = routine.RoutineKind == RoutineKind.Constructor && routine.Container is TypeSymbol owner && TypeRelations.HasCSharpAncestor(owner);
        if (!constructs && !(routine.Container is TypeSymbol { TypeKind: TypeKind.Class } || routine.Container is RoutineSymbol)) return;
        int made = 0;
        bool calls = false;
        foreach (var node in body.Block.DescendantNodes<ExpressionSyntax>())
        {
            if (ConstructorOnSelf(node) is not { } called) continue;
            // In another routine, one named bare or through Self is dcc64's E2382 already (ConstructorOnSelfError); by inherited, NP0007.
            if (!constructs)
            {
                if (node is InheritedExpressionSyntax) ReportNotUsable(node, new NotUsable(ConstructorDisplay(called, node), OnExistingObject, true));
                continue;
            }
            calls = true;
            var statement = (node.Parent is InvocationExpressionSyntax invocation && invocation.Expression == node ? invocation : node).Parent;
            bool topLevel = statement is ExpressionStatementSyntax call && body.Block is CompoundStatementSyntax block && block.Statements.Contains(call);
            if (!topLevel || ++made > 1) ReportNotUsable(node, new NotUsable(ConstructorDisplay(called, node), OneParentCall, false));
        }
        if (!constructs || calls) return;
        var owned = (TypeSymbol)routine.Container!;
        routine.ImplicitParentConstructor = TypeRelations.ParameterlessParentConstructor(owned);
        if (routine.ImplicitParentConstructor is null && body.Parent is RoutineDeclarationSyntax { Heading.Name: var name })
        {
            var parent = TypeRelations.Root(owned.BaseType!);
            var parentName = compilation.ViewMarkIn(name.Source, parent)?.Display ?? parent.QualifiedName;
            ReportNotUsable(name, new NotUsable(routine.QualifiedName, $"{OneParentCall}, and '{parentName}' has no constructor of no parameters for it to call where it calls none", false));
        }
    }

    /// <summary>
    /// The HNIR constructor an expression calls on Self (CheckConstruction): an inherited name or a bare inherited that is one, a
    /// constructor's bare name, or one named through Self; null for any other expression, a constructor named through its class
    /// (TFoo.Create, which makes an object) among them.
    /// </summary>
    RoutineSymbol? ConstructorOnSelf(ExpressionSyntax node)
    {
        var symbol = node switch
        {
            InheritedExpressionSyntax { Name: { } name } => compilation.GetSymbol(name),
            InheritedExpressionSyntax bare => compilation.GetSymbol(bare),
            IdentifierNameSyntax when node.Parent is not (MemberAccessExpressionSyntax or InheritedExpressionSyntax) => compilation.GetSymbol(node),
            MemberAccessExpressionSyntax access when compilation.GetSymbol(access.Expression) is VariableSymbol { VariableKind: VariableKind.Self } => compilation.GetSymbol(access.Name),
            _ => null,
        };
        return symbol is RoutineSymbol routine && TypeRelations.IsHnirConstructor(routine) && compilation.GetWith(node) is null ? routine : null;
    }

    /// <summary>
    /// The rule of a destructor of a class whose root is C#'s System.Object (the across draft's sections 8.6, "Destruction", and 8.9;
    /// TO-DO-PAS "Native Pascal: The Destructor of a Class Derived From C#"), which NP0007 states: HNIR runs one destructor a class,
    /// of no parameters, as it frees the object, its bases' after it.
    /// </summary>
    const string OneDestructor = "a class with a C# ancestor has one destructor, Destroy; override; without parameters, which runs as its object is freed";

    /// <summary>Why an inherited call of a destructor elsewhere than at a destructor's end is not usable (NP0007).</summary>
    const string InheritedAtEnd = "a destructor of a class with a C# ancestor calls its parent's only at its end, as its last statement or the last of a finally that ends its body";

    /// <summary>
    /// A destructor declared in a class with a C# ancestor whose root is System.Object (TypeRelations.IsHnirDestructor): its HNIR
    /// destructor, so NP0007 at its name unless it is destructor Destroy; override; of no parameters, the override of System.Object's
    /// view's (the across draft's section 8.9). A class destructor is not one, and a view's own (System.Object's Destroy) is not checked.
    /// </summary>
    void CheckViewDestructor(RoutineDeclarationSyntax declaration, RoutineSymbol routine)
    {
        if (!compilation.HasViews || !TypeRelations.IsHnirDestructor(routine) || routine.Container is TypeSymbol { Unit.View: not null }) return;
        if (string.Equals(routine.Name, "Destroy", StringComparison.OrdinalIgnoreCase) && routine.Parameters.Count == 0 && routine.IsOverride) return;
        ReportNotUsable(declaration.Heading.Name, new NotUsable(routine.QualifiedName, OneDestructor, false));
    }

    /// <summary>
    /// An override, in a class with a C# ancestor, of a C# virtual method Pascal cannot use, a generic method's (TO-DO-PAS "Native
    /// Pascal: NP0007's Cases for Classes Derived From C#"; the across draft's sections 8.9 and 8.11, item 21): NP0007 at its name,
    /// until the draft's slice 7. The method is the nearest ancestor's of the name and of its parameters, or, for a generic method,
    /// which CheckOverride leaves unchecked, one of the name Pascal cannot use. An override whose heading names a type Pascal cannot
    /// use, the view's stand-in __Unusable as the view writes the method's parameters, has its one NP0007 there, as each name of
    /// such a type has (TO-DO-PAS "Native Pascal: One NP0007 for an Override Written With a View's Unusable Parameter Type").
    /// </summary>
    void CheckViewOverride(RoutineDeclarationSyntax declaration, RoutineSymbol routine, TypeSymbol type)
    {
        if (!compilation.HasViews || !routine.IsOverride || !TypeRelations.HasCSharpAncestor(type) || NamesNotUsable(declaration, routine)) return;
        for (var ancestor = type.BaseType; ancestor is not null; ancestor = TypeRelations.Root(ancestor).BaseType)
        {
            var named = (TypeRelations.Root(ancestor).Members?.Find(routine.Name) ?? []).OfType<RoutineSymbol>().ToList();
            if (named.Count == 0) continue;
            var overridden = named.FirstOrDefault(candidate => TypeRelations.SameOverload(candidate, routine))
                ?? (routine.Arity > 0 ? named.FirstOrDefault(candidate => candidate.Arity == routine.Arity || compilation.NotUsableIn(declaration.Source, candidate) is not null) : null);
            if (overridden is not null)
            {
                if (compilation.NotUsableIn(declaration.Source, overridden) is { } notUsable) ReportNotUsable(declaration.Heading.Name, notUsable);
                else if (overridden.Arity > 0)
                    ReportNotUsable(declaration.Heading.Name, new NotUsable(compilation.ViewMarkIn(declaration.Source, overridden)?.Display ?? overridden.QualifiedName,
                        "an override of a C# generic virtual method", true));
            }
            return;
        }
    }

    /// <summary>Whether a routine's parameters or result are of a view's type Pascal cannot use, which has NP0007 where its heading names it.</summary>
    bool NamesNotUsable(RoutineDeclarationSyntax declaration, RoutineSymbol routine) =>
        routine.Parameters.Exists(parameter => parameter.Type is { } slot && compilation.NotUsableIn(declaration.Source, slot) is not null)
        || routine.ReturnType is { } result && compilation.NotUsableIn(declaration.Source, result) is not null;

    /// <summary>
    /// The inherited calls of a destructor HNIR runs (TypeRelations.IsHnirDestructor: System.Object's view's Destroy, a Pascal class's
    /// derived from C#) in a routine's body (the across draft's sections 8.6, "Destruction", and 8.9): in such a destructor, as its
    /// last statement, or as the last statement of a finally that ends its body, where it lowers to nothing, since HNIR runs the
    /// bases' destructors after the class's own; NP0007 anywhere else, in another routine too.
    /// </summary>
    void CheckDestruction(RoutineBodySyntax body, RoutineSymbol routine)
    {
        if (!compilation.HasViews) return;
        foreach (var node in body.Block.DescendantNodes<InheritedExpressionSyntax>())
        {
            if ((node.Name is { } name ? compilation.GetSymbol(name) : compilation.GetSymbol(node)) is not RoutineSymbol called
                || !TypeRelations.IsHnirDestructor(called)) continue;
            if (TypeRelations.IsHnirDestructor(routine) && AtDestructorEnd(body, node)) continue;
            ReportNotUsable(node, new NotUsable(compilation.ViewMarkIn(node.Source, called)?.Display ?? called.QualifiedName, InheritedAtEnd, false));
        }
    }

    /// <summary>Whether an inherited call is a statement at a body's end: its last, or the last of a finally that is its last.</summary>
    static bool AtDestructorEnd(RoutineBodySyntax body, InheritedExpressionSyntax node)
    {
        var statement = (node.Parent is InvocationExpressionSyntax invocation && invocation.Expression == node ? invocation : (ExpressionSyntax)node).Parent;
        if (statement is not ExpressionStatementSyntax || body.Block is not CompoundStatementSyntax block) return false;
        var last = LastStatement(block.Statements);
        return statement == last || last is TryStatementSyntax { Except: null, Finally: { } final } && statement == LastStatement(final.Statements);
    }

    /// <summary>A statement list's last statement that is not empty; null where there is none.</summary>
    static StatementSyntax? LastStatement(SeparatedSyntaxList<StatementSyntax> statements)
    {
        StatementSyntax? last = null;
        foreach (var statement in statements)
            if (statement is not EmptyStatementSyntax) last = statement;
        return last;
    }

    /// <summary>A write of a C# readonly field: NP0007, not yet; null for another field.</summary>
    NotUsable? ReadOnlyViewField(SyntaxNode at, Symbol? symbol) =>
        compilation.HasViews && symbol is FieldSymbol field && compilation.ViewMarkIn(at.Source, field) is { ReadOnly: true } mark
            ? new NotUsable(mark.Display, "a write of a readonly field", true) : null;

    /// <summary>
    /// A C# struct as a field of a Pascal record or object type, or as a static array's element, which npas lays out: NP0007, until the
    /// declarations give its size and alignment. A class's field of one is not refused: the platform lays a class out (TO-DO-PAS
    /// "Native Pascal: A C# Struct as a Field of a Pascal Class").
    /// </summary>
    void CheckViewStructPart(SyntaxNode at, TypeSymbol type, string what)
    {
        if (compilation.HasViews && TypeRelations.Root(type) is { TypeKind: TypeKind.Record } record && compilation.ViewMarkIn(at.Source, record) is { } mark)
            ReportNotUsable(at, new NotUsable(mark.Display, $"a C# struct as {what}, until the declarations give a struct's size and alignment", true));
    }

    /// <summary>
    /// A C# interface a Pascal class lists is implemented by Pascal's rules (TO-DO-PAS "Native Pascal: A Pascal Class Implementing a
    /// C# Interface"; the across draft's sections 8.6 and 8.11, item 7): a method of it or of its bases that Pascal cannot use is
    /// NP0007 at the interface's name in the heritage, the first such, since the class cannot implement it (CheckImplementations
    /// gives no E2291 for it). A C# class as a Pascal class's ancestor is not refused (TO-DO-PAS "Native Pascal: A Pascal Class
    /// Derived From a C# Class"; the draft's section 8.11, item 13): the class is HNIR's class under the C# one, as the lowering
    /// writes it (Lowerer.DefineClass); a sealed C# class, one its declarations mark Sealed, is E2353 (BindHeritage).
    /// </summary>
    void CheckViewHeritage(SyntaxNode at, TypeSymbol type, TypeSymbol parent)
    {
        if (!compilation.HasViews || type.TypeKind != TypeKind.Class || TypeRelations.Root(parent) is not { TypeKind: TypeKind.Interface } root
            || compilation.ViewMarkIn(at.Source, root) is null) return;
        for (TypeSymbol? declaring = root; declaring is not null; declaring = InterfaceParent(declaring))
            foreach (var symbol in TypeRelations.InterfaceMembers(declaring))
                if (symbol is RoutineSymbol method)
                {
                    if (compilation.NotUsableIn(at.Source, method) is { } notUsable)
                    {
                        ReportNotUsable(at, notUsable);
                        return;
                    }
                    if (method.Arity > 0)
                    {
                        ReportNotUsable(at, new NotUsable(compilation.ViewMarkIn(at.Source, method)?.Display ?? method.QualifiedName,
                            "a generic method of a C# interface, which a Pascal class cannot implement", true));
                        return;
                    }
                }
    }

    /// <summary>
    /// Checks type arguments given to a C# generic type or method against C#'s rules and declared constraints (Across Slice 7):
    /// refuses pointer types, class references, procedural types and file types as type arguments of C# generics, and checks
    /// C#'s class, struct, unmanaged, new(), base class and interface constraints, reporting NP0007 at the argument syntax where given.
    /// </summary>
    bool CheckViewConstraints(Symbol definition, IReadOnlyList<TypeSymbol> arguments, IReadOnlyList<SyntaxNode>? at)
    {
        if (!compilation.HasViews || definition.Unit?.View is not { } view) return true;
        if (at is { Count: > 0 } && compilation.ViewMarkIn(at[0].Source, definition) is null) return true;
        if (view.MarkOf(definition) is not { NotUsable: null } mark) return true;
        var declared = definition is TypeSymbol ? (mark.Type?.TypeParameters ?? []) : (mark.Member?.TypeParameters ?? []);
        bool met = true;
        for (int i = 0; i < arguments.Count; i++)
        {
            var original = arguments[i];
            var arg = TypeRelations.Root(original);
            var where = at is not null && i < at.Count ? at[i] : null;
            if (arg.TypeKind is TypeKind.Error or TypeKind.TypeParameter) continue;
            if (where is not null && compilation.NotUsableIn(where.Source, arg) is not null) continue;
            var argName = TypeRelations.DisplayName(original);
            switch (arg.TypeKind)
            {
                case TypeKind.Pointer:
                    ReportConstraint(where, mark.Display, $"a pointer type ('{argName}') as a type argument of a C# generic, which C# does not allow", false);
                    met = false;
                    continue;
                case TypeKind.ClassReference:
                    ReportConstraint(where, mark.Display, $"a class reference ('{argName}') as a type argument of a C# generic", false);
                    met = false;
                    continue;
                case TypeKind.Procedural:
                    ReportConstraint(where, mark.Display, $"a procedural type ('{argName}') as a type argument of a C# generic", true);
                    met = false;
                    continue;
                case TypeKind.File:
                    ReportConstraint(where, mark.Display, $"a file type ('{argName}') as a type argument of a C# generic", false);
                    met = false;
                    continue;
            }
            if (i >= declared.Length) continue;
            var parameter = declared[i];
            foreach (var constraint in parameter.Constraints)
            {
                bool satisfied = constraint switch
                {
                    "class" => IsCSharpReferenceType(arg),
                    "struct" => IsCSharpValueType(arg),
                    "unmanaged" => IsCSharpUnmanagedType(arg, 0),
                    "notnull" => true,
                    "new()" => SatisfiesCSharpNew(arg),
                    _ => SatisfiesCSharpTypeConstraint(arg, constraint, declared, arguments),
                };
                if (!satisfied)
                {
                    ReportConstraint(where, mark.Display, $"type argument '{argName}' does not satisfy the C# '{constraint}' constraint on '{parameter.Name}'", false);
                    met = false;
                }
            }
        }
        return met;
    }

    void ReportConstraint(SyntaxNode? where, string declaration, string why, bool yet)
    {
        if (where is not null) ReportNotUsable(where, new NotUsable(declaration, why, yet));
    }

    static bool IsCSharpReferenceType(TypeSymbol type) =>
        type.TypeKind is TypeKind.Class or TypeKind.Interface or TypeKind.DynamicArray
        || type is { TypeKind: TypeKind.String, MaxLength: null };

    static bool IsCSharpValueType(TypeSymbol type) =>
        type.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration or TypeKind.Subrange
            or TypeKind.Record or TypeKind.Set or TypeKind.Array or TypeKind.Variant
        || type is { TypeKind: TypeKind.String, MaxLength: not null };

    static bool IsCSharpUnmanagedType(TypeSymbol type, int depth)
    {
        if (depth > 16) return false;
        return type.TypeKind switch
        {
            TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration or TypeKind.Subrange or TypeKind.Set => true,
            TypeKind.String => type.MaxLength is not null,
            TypeKind.Array => type.ElementType is { } elem && IsCSharpUnmanagedType(TypeRelations.Root(elem), depth + 1),
            TypeKind.Record => type.Fields.All(f => f.Type is { } ft && IsCSharpUnmanagedType(TypeRelations.Root(ft), depth + 1)),
            _ => false,
        };
    }

    static bool SatisfiesCSharpNew(TypeSymbol type)
    {
        if (IsCSharpValueType(type)) return true;
        if (type.TypeKind != TypeKind.Class) return false;
        if (type.Unit?.View is { } view && view.DeclarationOf(type) is { } decl)
            return !decl.Modifiers.HasFlag(NlibModifiers.Abstract)
                && decl.Members.Any(m => m.Kind == NlibMemberKind.Constructor && !m.Modifiers.HasFlag(NlibModifiers.Static)
                    && !m.Modifiers.HasFlag(NlibModifiers.Protected) && m.Parameters.IsEmpty);
        if (((type.Definition ?? type.Declaration) is TypeDeclarationSyntax declaration ? declaration.Type : type.Definition ?? type.Declaration) is ClassTypeSyntax syntax
            && syntax.Modifiers.Any(modifier => modifier.Is(SyntaxKind.AbstractKeyword)))
            return false;
        for (TypeSymbol? current = type; current is not null; current = current.BaseType is { } parent ? TypeRelations.Root(parent) : null)
        {
            if (current.Unit?.View is { } baseView && baseView.DeclarationOf(current) is { } baseDecl)
                return baseDecl.Members.Any(m => m.Kind == NlibMemberKind.Constructor && !m.Modifiers.HasFlag(NlibModifiers.Static)
                    && !m.Modifiers.HasFlag(NlibModifiers.Protected) && m.Parameters.IsEmpty);
            if (current.Members?.Find("Create")?.OfType<RoutineSymbol>().Any(r =>
                r is { RoutineKind: RoutineKind.Constructor, IsClassMethod: false, Parameters.Count: 0, Visibility: Visibility.Public or Visibility.Published }) == true)
                return true;
        }
        return false;
    }

    static bool SatisfiesCSharpTypeConstraint(TypeSymbol arg, string constraint, System.Collections.Immutable.ImmutableArray<NlibTypeParameter> parameters,
        IReadOnlyList<TypeSymbol> arguments)
    {
        for (int k = 0; k < parameters.Length && k < arguments.Count; k++)
            if (parameters[k].Name == constraint)
            {
                var target = TypeRelations.Root(arguments[k]);
                return ReferenceEquals(arg, target) || TypeRelations.DescendsFrom(arg, target) || TypeRelations.Implements(arg, target);
            }
        if (SatisfiesDotNetInterface(arg, constraint)) return true;
        int guard = 0;
        for (TypeSymbol? current = arg; current is not null && guard < 256; current = current.BaseType is { } next ? TypeRelations.Root(next) : null, guard++)
        {
            if (current.Unit?.View?.HnirName(current) == constraint || TypeRelations.UnifiedExceptionMatches(current, constraint)) return true;
            foreach (var implemented in current.Interfaces)
                if (InterfaceMatchesHnir(TypeRelations.Root(implemented), constraint)) return true;
        }
        return false;
    }

    static bool InterfaceMatchesHnir(TypeSymbol iface, string constraint)
    {
        int guard = 0;
        for (TypeSymbol? current = iface; current is not null && guard < 256; current = current.BaseType is { } next ? TypeRelations.Root(next) : null, guard++)
            if (current.Unit?.View?.HnirName(current) == constraint) return true;
        return false;
    }

    static bool SatisfiesDotNetInterface(TypeSymbol arg, string constraint)
    {
        var genericBase = constraint.IndexOf('<') is > 0 and var lt ? constraint[..lt] : constraint;
        if (arg.TypeKind is TypeKind.Integer or TypeKind.Real or TypeKind.Boolean or TypeKind.Char)
            return genericBase is "System.IComparable" or "System.IEquatable" or "System.IFormattable" or "System.ISpanFormattable" or "System.IUtf8SpanFormattable";
        if (arg.TypeKind == TypeKind.Enumeration)
            return genericBase is "System.IComparable" or "System.IFormattable" or "System.ISpanFormattable";
        if (arg is { TypeKind: TypeKind.String, MaxLength: null })
            return genericBase is "System.IComparable" or "System.IEquatable" or "System.ICloneable" or "System.Collections.IEnumerable" or "System.Collections.Generic.IEnumerable";
        if (arg.TypeKind == TypeKind.DynamicArray)
            return genericBase is "System.ICloneable" or "System.Collections.IEnumerable" or "System.Collections.ICollection" or "System.Collections.IList"
                or "System.Collections.Generic.IEnumerable" or "System.Collections.Generic.ICollection" or "System.Collections.Generic.IList"
                or "System.Collections.Generic.IReadOnlyCollection" or "System.Collections.Generic.IReadOnlyList";
        return false;
    }
}
