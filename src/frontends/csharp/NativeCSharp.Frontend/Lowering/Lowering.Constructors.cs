// The lowering's constructors (Lowering.cs): constructor calls and arguments, primary constructors, prologues, and static
// and instance initializers.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    /// <summary>
    /// The constructor of a generated view's class by which C# sees a virtual constructor's slot: the one whose function is the
    /// function nearest the class in the slot, of the class or the nearest ancestor that declares it; null where the view has none.
    /// </summary>
    static IMethodSymbol? ViewedConstructor(INamedTypeSymbol ancestor, CSharpFrontend.VirtualConstructor slot)
    {
        if (CSharpFrontend.t_declaredNames is not { } names) return null;
        for (var b = ancestor; b is not null && CSharpFrontend.InDeclaredView(b); b = b.BaseType?.OriginalDefinition)
            foreach (var k in b.InstanceConstructors)
                if (names.TryGetValue(k.OriginalDefinition, out var function) && function == slot.Function) return k;
        return null;
    }

    /// <summary>
    /// The constructor a virtual constructor's override calls on the object (the object model's part 3): one of the class's public
    /// instance constructors, the parameterless one C# gives a class that declares none among them, whose parameters are the virtual
    /// constructor's in C#'s view by C#'s signature identity, as an override's are the overridden method's: as many, each of the
    /// same type, nullable annotations aside, and passed the same way (ref for Pascal's var, out for out, in for constref, by value
    /// for a value or const parameter); names, defaults and params take no part, since the virtual constructor's call passes every
    /// argument. None for an abstract class, which C# never makes, or for a virtual constructor C# cannot use (NCP1010's).
    /// </summary>
    static IMethodSymbol? MatchingConstructor(INamedTypeSymbol type, IMethodSymbol? viewed)
    {
        if (type.IsAbstract || viewed is null || CSharpFrontend.UnusableInView(viewed)) return null;
        static RefKind Passing(RefKind kind) => kind == RefKind.RefReadOnlyParameter ? RefKind.In : kind;
        return type.InstanceConstructors.FirstOrDefault(k => k.DeclaredAccessibility == Accessibility.Public && k.Parameters.Length == viewed.Parameters.Length
            && k.Parameters.Zip(viewed.Parameters).All(p => Passing(p.First.RefKind) == Passing(p.Second.RefKind) && SymbolEqualityComparer.Default.Equals(p.First.Type, p.Second.Type)));
    }

    /// <summary>
    /// The arguments an override passes its constructor: each of its parameters, converted to the constructor's type where its own
    /// differs and it is passed by value; null where one passed by reference differs, which the constructor then cannot take.
    /// </summary>
    ImmutableArray<Expr>? ConstructorArguments(IMethodSymbol constructor, ImmutableArray<Parameter>.Builder parameters, SyntaxNode at)
    {
        var taken = Parameters(constructor, at);
        if (taken.Length != parameters.Count) return null;
        var arguments = ImmutableArray.CreateBuilder<Expr>();
        for (int i = 1; i < taken.Length; i++)
        {
            Expr given = new ParamRef(parameters[i].Name) { Span = At(at) };
            if (taken[i].Type == parameters[i].Type) arguments.Add(given);
            else if (taken[i].ByRef || parameters[i].ByRef) return null;
            else arguments.Add(new H.Convert(given, taken[i].Type) { Span = At(at) });
        }
        return arguments.ToImmutable();
    }

    /// <summary>A new System.NotSupportedException of a message, by the core's constructor of a message.</summary>
    Expr NotSupported(string message, SyntaxNode at)
    {
        var exception = model.Compilation.GetTypeByMetadataName("System.NotSupportedException")!;
        var constructor = exception.InstanceConstructors.First(k => k.Parameters is [{ Type.SpecialType: SpecialType.System_String }]);
        return new New(ClassName(exception), CSharpFrontend.NameOf(constructor), [new Const(message, HType.String) { Span = At(at) }]) { Span = At(at) };
    }

    /// <summary>The constructor C# supplies to a class that declares none: field initializers and base().</summary>
    public Function? ImplicitConstructor(ClassDeclarationSyntax c)
    {
        var type = model.GetDeclaredSymbol(c)!;
        var symbol = type.InstanceConstructors.Single();
        return ConstructorFunction(symbol, Parameters(symbol, c), [.. Prologue(type, null, c)], c);
    }

    /// <summary>
    /// A class's or struct's primary constructor (`struct S(int x)`; TO-DO "M5: The Parser Module"): its parameters, the
    /// field and auto-property initializers, which may read them, and a class's base constructor, with the arguments
    /// its base type has in the base list. A parameter read anywhere else lives in a field C# makes for it, which is
    /// refused (Variable).
    /// </summary>
    static ExpressionSyntax Unparenthesized(ExpressionSyntax e)
    {
        while (e is ParenthesizedExpressionSyntax p) e = p.Expression;
        return e;
    }

    /// <summary>The field a class's primary constructor's parameter is captured in, where its members use it (C#'s hidden field).</summary>
    static string PrimaryField(IParameterSymbol parameter) => parameter.Name + "$primary";

    /// <summary>
    /// A class's primary constructor's parameters that its members use outside the initializers and the base's arguments.
    /// Only an identifier of a parameter's name can be one, and each part's tree is bound by one semantic model, the
    /// lowering's own for its tree (TO-DO "Self-Hosting: Stage 2"): a model made for each identifier bound its member afresh
    /// for each, which for the compiler's own Lowering, whose `model` its members use thousands of times, allocated
    /// gigabytes, natively never freed.
    /// </summary>
    List<IParameterSymbol> CapturedPrimaryParameters(INamedTypeSymbol type)
    {
        var captured = new List<IParameterSymbol>();
        if (type.TypeKind != TypeKind.Class || type.IsRecord || type.InstanceConstructors.FirstOrDefault(IsPrimaryConstructor) is not { } primary) return captured;
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var parameter in primary.Parameters) names.Add(parameter.Name);
        var models = new Dictionary<SyntaxTree, SemanticModel> { [model.SyntaxTree] = model };
        foreach (var part in type.DeclaringSyntaxReferences)
        {
            if (!models.TryGetValue(part.SyntaxTree, out var partModel)) models[part.SyntaxTree] = partModel = model.Compilation.GetSemanticModel(part.SyntaxTree);
            foreach (var id in part.GetSyntax().DescendantNodes().OfType<IdentifierNameSyntax>())
                if (names.Contains(id.Identifier.ValueText) && partModel.GetSymbolInfo(id).Symbol is IParameterSymbol p
                    && SymbolEqualityComparer.Default.Equals(p.ContainingSymbol, primary) && !captured.Contains(p, SymbolEqualityComparer.Default)
                    && !InInitializerOrBase(id))
                    captured.Add(p);
        }
        return captured;
    }

    public Function? PrimaryConstructor(TypeDeclarationSyntax t)
    {
        var type = model.GetDeclaredSymbol(t)!;
        if (type.InstanceConstructors.FirstOrDefault(IsPrimaryConstructor) is not { } symbol) return null;
        if (!IsProgramType(type)) return Fail<Function?>(t, "a constructor of this type", null);
        var baseCall = t.BaseList?.Types.OfType<PrimaryConstructorBaseTypeSyntax>().FirstOrDefault();
        // The parameters its members use, stored in their fields first (TO-DO "M6: Binder: Refusals IV").
        var capturedParameters = CapturedPrimaryParameters(type)
            .Select(p => (Stmt)new Assign(new FieldRef(new ParamRef(This) { Span = At(t) }, ClassName(type), PrimaryField(p)) { Span = At(t) }, new ParamRef(ParameterName(p)) { Span = At(t) }) { Span = At(t) }).ToList();
        // A record's positional properties hold its parameters, stored before the other initializers run, as their
        // declarations, the parameters, come first.
        List<Stmt> body = [];
        if (type.IsRecord)
            foreach (var p in symbol.Parameters)
                if (type.GetMembers(p.Name).OfType<IPropertySymbol>().FirstOrDefault(Positional) is { } property && Backing(property) is { } field)
                    body.Add(new Assign(FieldOf(field, null, t), new ParamRef(ParameterName(p)) { Span = At(t) }) { Span = At(t) });
        body.InsertRange(0, capturedParameters);
        body.AddRange(Prologue(type, baseCall, t));
        return ConstructorFunction(symbol, Parameters(symbol, t), body, t);
    }

    /// <summary>A record struct's declaration (`record struct R`, `readonly record struct R`); a record class's is not one.</summary>
    public static bool IsRecordStruct(SyntaxNode? node) => node is RecordDeclarationSyntax record && record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);

    /// <summary>Whether a constructor is its type's primary constructor, which the type's own parameter list declares.</summary>
    static bool IsPrimaryConstructor(IMethodSymbol m) =>
        m.MethodKind == MethodKind.Constructor && m.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is TypeDeclarationSyntax;

    /// <summary>Whether a node is in a field or property initializer or in the base list, where a primary constructor's parameters are the constructor's.</summary>
    static bool InInitializerOrBase(SyntaxNode at) => at.Ancestors().Any(a => a is PrimaryConstructorBaseTypeSyntax
        || a is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax } or PropertyDeclarationSyntax });

    Function? ConstructorFunction(IMethodSymbol symbol, ImmutableArray<Parameter> parameters, List<Stmt> body, SyntaxNode at)
    {
        var f = new Function(CSharpFrontend.NameOf(symbol), FunctionKind.Constructor, ClassName(symbol.ContainingType),
            parameters, HType.Void, [.. _locals], new H.Block([.. body])) { Span = At(at) };
        return _failed ? null : f;
    }

    /// <summary>
    /// What every constructor does first, in C#'s order: the field and auto-property initializers in declaration order,
    /// then the base constructor; or, for one that chains with this(...), the other constructor. The initializer is a
    /// constructor's `: base(...)` or `: this(...)`, or a primary constructor's base type with its arguments.
    /// </summary>
    IEnumerable<Stmt> Prologue(INamedTypeSymbol type, SyntaxNode? initializer, SyntaxNode at)
    {
        var argumentList = initializer switch
        {
            ConstructorInitializerSyntax constructorInitializer => constructorInitializer.ArgumentList,
            PrimaryConstructorBaseTypeSyntax primaryBase => primaryBase.ArgumentList,
            _ => null,
        };
        // this(...): the other constructor runs the initializers and the base constructor, so this one only calls it.
        if (initializer is not null && initializer.IsKind(SyntaxKind.ThisConstructorInitializer))
        {
            if (model.GetSymbolInfo(initializer).Symbol is not IMethodSymbol other || other.IsExtern && NativeCore.IsCore(other))
            {
                yield return Fail<Stmt>(initializer, "this constructor call", H.Block.Of());
                yield break;
            }
            // this() in a struct that declares no constructor without parameters: the struct zeroed, as C# does.
            if (other.IsImplicitlyDeclared && type.TypeKind == TypeKind.Struct)
            {
                yield return new Assign(new ParamRef(This) { Span = At(initializer) }, new Default(Type(type, initializer)) { Span = At(initializer) }) { Span = At(initializer) };
                yield break;
            }
            yield return new ExprStmt(new Call(CSharpFrontend.NameOf(other), [new ParamRef(This), .. Arguments(argumentList, other)])
                { TypeArguments = TypeArgumentsOf(other.ContainingType, initializer) }) { Span = At(initializer) };
            yield break;
        }
        // The initializers of every part of a partial type, in Roslyn's order: the parts as their files are in the
        // compilation, each by position, and each part's in declaration order.
        foreach (var part in type.DeclaringSyntaxReferences)
            foreach (var statement in InTree(part.SyntaxTree, () => Initializers(type, (TypeDeclarationSyntax)part.GetSyntax())))
                yield return statement;
        if (type.TypeKind == TypeKind.Struct) yield break;   // a struct has no base constructor to run
        if (type.BaseType is not { SpecialType: not SpecialType.System_Object } baseType) yield break;   // object's constructor does nothing
        // A .NET base the core stands in for (Attribute, EventSource): its stand-in's constructor without parameters.
        if (initializer is null && NativeCore.StandInName(baseType) is { } standInBase && model.Compilation.GetTypeByMetadataName(standInBase) is { } coreBase
            && coreBase.InstanceConstructors.FirstOrDefault(k => k.Parameters.IsEmpty) is { } standInConstructor)
        {
            yield return new ExprStmt(new Call(CSharpFrontend.NameOf(standInConstructor), [new ParamRef(This)])) { Span = At(at) };
            yield break;
        }
        // Without base(...), C#'s choice: the base's constructor without parameters, else the one whose parameters all
        // have defaults (TO-DO "M6: Expressions II").
        var target = initializer is not null
            ? (initializer is PrimaryConstructorBaseTypeSyntax primaryBaseCall ? model.GetSymbolInfo(primaryBaseCall).Symbol : model.GetSymbolInfo(initializer).Symbol) as IMethodSymbol
            : baseType.InstanceConstructors.FirstOrDefault(k => k.Parameters.IsEmpty)
                ?? baseType.InstanceConstructors.SingleOrDefault(k => k.Parameters.All(p => p.HasExplicitDefaultValue));
        if (target is null || (NativeCore.Defines(baseType) && !NativeCore.Defines(target)) || target.IsExtern && NativeCore.IsCore(target))
        {
            yield return Fail<Stmt>(initializer ?? at, "this base constructor call", H.Block.Of());
            yield break;
        }
        var arguments = initializer is not null ? Arguments(argumentList, target) : [.. target.Parameters.Select(p => ParameterDefault(p, at))];
        yield return new ExprStmt(new Call(CSharpFrontend.NameOf(target), [new ParamRef(This), .. arguments]) { TypeArguments = TypeArgumentsOf(target.ContainingType, at) })
            { Span = At(initializer ?? at) };
    }

    /// <summary>
    /// A class's or struct's static initialization, as a function the program runs at its start, before Main, in
    /// source order (TO-DO "M7: Static Initialization": Delphi's unit initialization, not C#'s first use): the static
    /// field and auto-property initializers that are not constants, in Roslyn's order of the parts and declaration
    /// order in each, then the static constructor's body. Null when there is nothing to run. Named after the static
    /// constructor (`C..cctor()`), whether the class declares one or not. A generic type's has its type parameters,
    /// and the specialization pass runs one for each instantiation, before the others.
    /// </summary>
    public Function? StaticInitializer(INamedTypeSymbol type, SyntaxNode at)
    {
        var body = new List<Stmt>();
        foreach (var part in type.DeclaringSyntaxReferences)
            body.AddRange(InTree(part.SyntaxTree, () => StaticInitializers((TypeDeclarationSyntax)part.GetSyntax())));
        var constructor = type.StaticConstructors.FirstOrDefault(k => !k.IsImplicitlyDeclared);
        if (constructor?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is ConstructorDeclarationSyntax declaration)
            body.Add(InTree(declaration.SyntaxTree, () => declaration.Body is { } b ? Block(b)
                : declaration.ExpressionBody is { } e ? H.Block.Of(ExpressionStatement(e.Expression)) : H.Block.Of()));
        if (body.Count == 0) return null;
        var name = constructor is not null ? CSharpFrontend.NameOf(constructor) : $"{ClassName(type)}..cctor()";
        // A generic type's, with its type parameters, initializes each instantiation (its definition's Initializer).
        var f = new Function(name, FunctionKind.Static, null, [], HType.Void, [.. _locals], new H.Block([.. body]))
            { Span = At(at), TypeParameters = TypeParametersOf(AllTypeParameters(type), at) };
        return _failed ? null : f;
    }

    /// <summary>A type part's static field and auto-property initializers that are not constants, as assignments, in declaration order.</summary>
    List<Stmt> StaticInitializers(TypeDeclarationSyntax declaration)
    {
        var statements = new List<Stmt>();
        void Assign(IFieldSymbol field, ExpressionSyntax value, SyntaxNode at)
        {
            // A constant that lowers to a constant is the global's initial value; a boxed one, say, is not; nor is a thread-local's.
            if (!IsThreadStatic(field) && model.GetConstantValue(value).HasValue && Expr(value) is Const) return;
            statements.Add(new Assign(new GlobalRef(GlobalName(field)) { Span = At(at), TypeArguments = TypeArgumentsOf(field.ContainingType, at) }, Expr(value)) { Span = At(at) });
        }
        foreach (var member in declaration.Members)
        {
            if (!member.Modifiers.Any(SyntaxKind.StaticKeyword) || member.Modifiers.Any(SyntaxKind.ConstKeyword)) continue;
            if (member is FieldDeclarationSyntax field)
            {
                foreach (var v in field.Declaration.Variables)
                    if (v.Initializer is { } value && model.GetDeclaredSymbol(v) is IFieldSymbol symbol) Assign(symbol, value.Value, v);
            }
            else if (member is PropertyDeclarationSyntax { Initializer: { } value } property && Backing(model.GetDeclaredSymbol(property)!) is { } backing)
                Assign(backing, value.Value, property);
            else if (member is EventFieldDeclarationSyntax eventField)
                foreach (var v in eventField.Declaration.Variables)
                    if (v.Initializer is { } handler && model.GetDeclaredSymbol(v) is IEventSymbol ev)
                        statements.Add(new Assign(EventField(ev, null, v), Expr(handler.Value)) { Span = At(v) });
        }
        return statements;
    }

    /// <summary>A type part's instance field and auto-property initializers, in declaration order.</summary>
    List<Stmt> Initializers(INamedTypeSymbol type, TypeDeclarationSyntax declaration)
    {
        var statements = new List<Stmt>();
        foreach (var member in declaration.Members)
        {
            if (member.Modifiers.Any(SyntaxKind.StaticKeyword) || member.Modifiers.Any(SyntaxKind.ConstKeyword)) continue;
            if (member is FieldDeclarationSyntax field)
            {
                foreach (var v in field.Declaration.Variables)
                    if (v.Initializer is { } value)
                        statements.Add(new Assign(new FieldRef(new ParamRef(This), ClassName(type), v.Identifier.ValueText), Expr(value.Value)) { Span = At(v) });
            }
            else if (member is PropertyDeclarationSyntax { Initializer: { } value } property
                && Backing(model.GetDeclaredSymbol(property)!) is { } backing)
                statements.Add(new Assign(FieldOf(backing, null, property), Expr(value.Value)) { Span = At(property) });
            else if (member is EventFieldDeclarationSyntax eventField)
                foreach (var v in eventField.Declaration.Variables)
                    if (v.Initializer is { } handler)
                        statements.Add(new Assign(new FieldRef(new ParamRef(This), ClassName(type), v.Identifier.ValueText), Expr(handler.Value)) { Span = At(v) });
        }
        return statements;
    }

    /// <summary>Lowers with the semantic model of a syntax tree: a part of a partial type in another file than the one being lowered.</summary>
    T InTree<T>(SyntaxTree tree, Func<T> lower)
    {
        if (tree == model.SyntaxTree) return lower();
        var outer = model;
        model = model.Compilation.GetSemanticModel(tree);
        try { return lower(); }
        finally { model = outer; }
    }

    /// <summary>Whether a declaration is its type's first part, which stands for all the parts of a partial type.</summary>
    static bool IsFirstPart(INamedTypeSymbol type, SyntaxNode declaration) =>
        type.DeclaringSyntaxReferences[0] is var first && first.SyntaxTree == declaration.SyntaxTree && first.Span == declaration.Span;
}
