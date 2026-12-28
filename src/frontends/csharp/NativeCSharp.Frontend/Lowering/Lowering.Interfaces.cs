// The lowering's interfaces (Lowering.cs): their definitions and default implementations.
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
    /// An interface of the program: each method, and each accessor of each property, is an abstract virtual function
    /// owned by the interface, whose slot the implementing classes' methods fill. A generic interface is a template,
    /// like a generic class. Its base interfaces are its InterfaceDef's Bases, which must be native. Its nested types are
    /// types of their own. A method or property with a body has its slot and a function of its body (DefaultBody), which a
    /// class that does not implement it calls through an adapter of its own (DefaultAdapter). Indexers and other members
    /// are refused.
    /// </summary>
    public (InterfaceDef?, ImmutableArray<Function>) Interface(InterfaceDeclarationSyntax i)
    {
        var symbol = model.GetDeclaredSymbol(i)!;
        if (!IsFirstPart(symbol, i)) return (null, []);   // a partial interface is defined once, by its first part, with every part's members
        // A [ComImport] interface is a COM interface (Com.cs), which extends only COM interfaces and is extended only by them.
        var com = IsComInterface(symbol);
        var comId = com ? ComIdOf(symbol, i) : null;
        if (com && comId is null) return (null, []);
        foreach (var b in symbol.Interfaces)
            if (!IsNativeInterface(b) || IsComInterface(b) != com) return Fail<(InterfaceDef?, ImmutableArray<Function>)>(i, $"an interface extending '{b.ToDisplayString()}'", (null, []));
        var name = ClassName(symbol);
        var self = Type(symbol, i);
        var slots = ImmutableArray.CreateBuilder<Function>();
        var defaults = new List<Function>();
        // A default interface member (TO-DO "Native C#: Gaps in Everyday C#", item 4): its slot, and its body's function.
        void Default(IMethodSymbol method, SyntaxNode at, BlockSyntax? block, ArrowExpressionClauseSyntax? arrow)
        {
            Slot(method, at);
            var lowering = new Lowering(model, diagnostics, core);
            if (lowering.DefaultBody(method, at, block, arrow) is { } body)
            {
                defaults.Add(body);
                defaults.AddRange(lowering.LiftedFunctions);
            }
            if (lowering._failed) _failed = true;
        }
        void Slot(IMethodSymbol method, SyntaxNode at)
        {
            var parameters = ImmutableArray.CreateBuilder<Parameter>();
            parameters.Add(new Parameter(This, self));
            foreach (var p in method.Parameters) parameters.Add(new Parameter(ParameterName(p), Type(p.Type, at)) { ByRef = p.RefKind != RefKind.None });
            slots.Add(new Function(CSharpFrontend.NameOf(method), FunctionKind.Virtual, name, parameters.ToImmutable(),
                Type(method.ReturnType, at), [], H.Block.Of()) { Span = At(at), IsAbstract = true });
        }
        void GenericSlot(IMethodSymbol method, SyntaxNode at)
        {
            ImmutableArray<Parameter> parameters = [new Parameter(This, self), .. method.Parameters.Select(p => new Parameter(ParameterName(p), Type(p.Type, at)) { ByRef = p.RefKind != RefKind.None })];
            defaults.Add(new Function(CSharpFrontend.NameOf(method), FunctionKind.Virtual, name, parameters, Type(method.ReturnType, at), [], H.Block.Of())
                { Span = At(at), IsAbstract = true, TypeParameters = TypeParametersOf(method.TypeParameters, at) });
        }
        // A static member (TO-DO "Native C#: Generic Math"): a static abstract one, a static function of the interface without
        // a body, which a static constrained call reaches through the type argument's implementation; a static virtual one,
        // the interface's static function with its body, called where the type argument does not implement it; any other,
        // a static function, as a class's (StaticBody). None has a slot.
        void StaticMember(IMethodSymbol method, SyntaxNode at, BlockSyntax? block, ArrowExpressionClauseSyntax? arrow)
        {
            if (method.IsAbstract)
            {
                defaults.Add(new Function(CSharpFrontend.NameOf(method), FunctionKind.Static, name, Parameters(method, at), Type(method.ReturnType, at), [], H.Block.Of())
                    { Span = At(at), IsAbstract = true, TypeParameters = TypeParametersOf(method.TypeParameters, at) });
                return;
            }
            var lowering = new Lowering(model, diagnostics, core);
            if (lowering.StaticBody(method, at, block, arrow) is { } body)
            {
                defaults.Add(body);
                defaults.AddRange(lowering.LiftedFunctions);
            }
            if (lowering._failed) _failed = true;
        }
        foreach (var part in symbol.DeclaringSyntaxReferences)
            InTree(part.SyntaxTree, () =>
            {
                foreach (var member in ((InterfaceDeclarationSyntax)part.GetSyntax()).Members)
                {
                    // A COM interface's methods are its table's slots after IUnknown's (Com.cs); it has no other members natively.
                    if (com)
                    {
                        if (member is MethodDeclarationSyntax { Body: null, ExpressionBody: null } comMember && model.GetDeclaredSymbol(comMember) is { IsStatic: false, IsGenericMethod: false } comMethod)
                            slots.Add(ComSlot(comMethod, comMember, name, self));
                        else if (member is not (BaseTypeDeclarationSyntax or DelegateDeclarationSyntax))
                            Fail<object?>(member, "a COM interface's member that is not a method", null);
                        continue;
                    }
                    // A static member, an operator's or a property's accessors among them (TO-DO "Native C#: Generic Math"): StaticMember.
                    if (member is BaseMethodDeclarationSyntax staticMethod && model.GetDeclaredSymbol(staticMethod) is IMethodSymbol { IsStatic: true } staticSymbol)
                        StaticMember(staticSymbol, staticMethod, staticMethod.Body, staticMethod.ExpressionBody);
                    else if (member is PropertyDeclarationSyntax staticProperty && model.GetDeclaredSymbol(staticProperty) is { IsStatic: true } staticPropertySymbol)
                    {
                        if (staticProperty.ExpressionBody is { } staticArrow) StaticMember(staticPropertySymbol.GetMethod!, staticProperty, null, staticArrow);
                        else
                            foreach (var accessor in staticProperty.AccessorList!.Accessors)
                                StaticMember(model.GetDeclaredSymbol(accessor)!, accessor, accessor.Body, accessor.ExpressionBody);
                    }
                    else if (member is MethodDeclarationSyntax { Body: null, ExpressionBody: null } m
                        && model.GetDeclaredSymbol(m) is { IsStatic: false, IsGenericMethod: false } method)
                        Slot(method, m);
                    else if (member is MethodDeclarationSyntax { ExplicitInterfaceSpecifier: null } withBody
                        && model.GetDeclaredSymbol(withBody) is { IsStatic: false, IsGenericMethod: false, IsVirtual: true } defaultMethod)
                        Default(defaultMethod, withBody, withBody.Body, withBody.ExpressionBody);
                    // A generic method (TO-DO "Native C#: Generic Methods Through Interfaces", the user's answer (b)): an abstract
                    // virtual function of its type parameters that the interface owns, outside its methods: each instantiation
                    // of it the specialization pass makes is a method of the interface's table, after the interface's own.
                    else if (member is MethodDeclarationSyntax { Body: null, ExpressionBody: null } generic && model.GetDeclaredSymbol(generic) is { IsStatic: false, IsGenericMethod: true } genericMethod)
                        GenericSlot(genericMethod, generic);
                    // One with a body (TO-DO "Native C#: Default Bodies of Generic Interface Methods"): its slot, and its body's
                    // function of the interface's type parameters and its own, which a class that does not implement it calls
                    // at each call's type arguments through a generic adapter of its own (GenericDefaultAdapter).
                    else if (member is MethodDeclarationSyntax { ExplicitInterfaceSpecifier: null } genericDefault
                        && model.GetDeclaredSymbol(genericDefault) is { IsStatic: false, IsGenericMethod: true, IsVirtual: true } genericDefaultMethod)
                    {
                        GenericSlot(genericDefaultMethod, genericDefault);
                        var lowering = new Lowering(model, diagnostics, core);
                        if (lowering.DefaultBody(genericDefaultMethod, genericDefault, genericDefault.Body, genericDefault.ExpressionBody) is { } body)
                        {
                            defaults.Add(body);
                            defaults.AddRange(lowering.LiftedFunctions);
                        }
                        if (lowering._failed) _failed = true;
                    }
                    else if (member is MethodDeclarationSyntax genericOther && model.GetDeclaredSymbol(genericOther) is { IsStatic: false, IsGenericMethod: true })
                        Fail<object?>(member, "this generic interface method (sealed, or a default body for a base interface's)", null);
                    // A nested type is lowered as a type of its own (TO-DO "M6: Binder: Refusals V").
                    else if (member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
                        continue;
                    else if (member is PropertyDeclarationSyntax { AccessorList: { } list, ExpressionBody: null } property
                        && model.GetDeclaredSymbol(property) is { IsStatic: false }
                        && list.Accessors.All(a => a.Body is null && a.ExpressionBody is null))
                        foreach (var accessor in list.Accessors) Slot(model.GetDeclaredSymbol(accessor)!, accessor);
                    // A property with bodies: each accessor a default member; one with an arrow, its get accessor.
                    else if (member is PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: null } defaultProperty
                        && model.GetDeclaredSymbol(defaultProperty) is { IsStatic: false, IsVirtual: true } propertySymbol
                        && (defaultProperty.ExpressionBody is not null || defaultProperty.AccessorList!.Accessors.All(a => a.Body is not null || a.ExpressionBody is not null)))
                    {
                        if (defaultProperty.ExpressionBody is { } propertyArrow) Default(propertySymbol.GetMethod!, defaultProperty, null, propertyArrow);
                        else
                            foreach (var accessor in defaultProperty.AccessorList!.Accessors)
                                Default(model.GetDeclaredSymbol(accessor)!, accessor, accessor.Body, accessor.ExpressionBody);
                    }
                    // An event's add and remove accessors (TO-DO "Native C#: Events With Their Own Accessors"): its slots, or default members where they have bodies.
                    else if (member is EventFieldDeclarationSyntax interfaceEvent && !interfaceEvent.Modifiers.Any(SyntaxKind.StaticKeyword))
                    {
                        foreach (var variable in interfaceEvent.Declaration.Variables)
                            if (model.GetDeclaredSymbol(variable) is IEventSymbol { AddMethod: { } add, RemoveMethod: { } remove })
                            {
                                Slot(add, variable);
                                Slot(remove, variable);
                            }
                    }
                    else if (member is EventDeclarationSyntax { AccessorList: { } eventAccessors, ExplicitInterfaceSpecifier: null } defaultEvent
                        && model.GetDeclaredSymbol(defaultEvent) is { IsStatic: false, IsVirtual: true })
                    {
                        foreach (var accessor in eventAccessors.Accessors)
                            Default(model.GetDeclaredSymbol(accessor)!, accessor, accessor.Body, accessor.ExpressionBody);
                    }
                    else
                        Fail<object?>(member, "this interface member", null);
                }
                return true;
            });
        ImmutableArray<Function> functions = [.. slots, .. defaults];
        return _failed ? (null, [])
            : (new InterfaceDef(name, [.. slots.Select(f => f.Name)])
            {
                RuntimeName = RuntimeName(symbol),
                TypeParameters = TypeParametersOf(AllTypeParameters(symbol), i),
                // A COM interface's table has none of its C# bases' methods, as .NET lays it out (Com.cs).
                Bases = com ? [] : [.. symbol.Interfaces.Select(b => (InterfaceType)Type(b, i))],
                // A struct converted to it is a box, a counted object (TO-DO "M3: Structs in Interface References"), and a
                // counted class's object is one too (TO-DO "Async and Await", the user's answer (b) to question 1).
                Counted = !com && CountedInterfaces(model.Compilation).Contains(symbol.OriginalDefinition),
                ComId = comId,
                // One that is not COM's keeps its [Guid], which its descriptor carries for a language that finds interfaces by it (Com.cs).
                Guid = com ? null : InterfaceGuidOf(symbol),
            }, functions);
    }

    /// <summary>
    /// A default interface member's body (TO-DO "Native C#: Gaps in Everyday C#", item 4): a static function of the
    /// interface's type parameters that takes the object as the interface first, as its slot does, named apart from the
    /// slot (DefaultName). Its `this` is the interface: what it calls on it goes through the object's tables.
    /// </summary>
    public Function? DefaultBody(IMethodSymbol symbol, SyntaxNode at, BlockSyntax? block, ArrowExpressionClauseSyntax? arrow)
    {
        if (symbol.IsIterator || symbol.IsAsync) return Fail<Function?>(at, "an iterator or async default interface member", null);
        var parameters = Parameters(symbol, at);
        var closure = Closure(at, symbol);
        var body = block is not null ? Block(block)
            : arrow is not null ? H.Block.Of(symbol.ReturnsVoid ? ExpressionStatement(arrow.Expression) : Returning(arrow.Expression, arrow))
            : Fail(at, "a default interface member without a body", H.Block.Of());
        if (!closure.IsEmpty) body = new H.Block([.. closure, .. body.Statements]);
        // A generic method's body is of its own type parameters too (TO-DO "Native C#: Default Bodies of Generic Interface Methods").
        var f = new Function(DefaultName(symbol), FunctionKind.Static, null, parameters, Type(symbol.ReturnType, at), [.. _locals], body)
        {
            Span = At(at),
            TypeParameters = TypeParametersOf([.. AllTypeParameters(symbol.ContainingType), .. symbol.TypeParameters], at),
        };
        return _failed ? null : f;
    }

    /// <summary>
    /// An interface's static member with a body (TO-DO "Native C#: Generic Math"): a static virtual one, a static function the
    /// interface owns, of the interface's type parameters and its own, which a static constrained call calls where the type
    /// argument does not implement the member; any other, a static function of them all, as a class's static method is.
    /// </summary>
    public Function? StaticBody(IMethodSymbol symbol, SyntaxNode at, BlockSyntax? block, ArrowExpressionClauseSyntax? arrow)
    {
        if (symbol.IsIterator || symbol.IsAsync) return Fail<Function?>(at, "an iterator or async static interface member", null);
        if (block is null && arrow is null) return Fail<Function?>(at, "this interface member", null);
        var parameters = Parameters(symbol, at);
        var closure = Closure(at, symbol);
        var body = block is not null ? Block(block) : H.Block.Of(symbol.ReturnsVoid ? ExpressionStatement(arrow!.Expression) : Returning(arrow!.Expression, arrow));
        if (!closure.IsEmpty) body = new H.Block([.. closure, .. body.Statements]);
        var f = new Function(CSharpFrontend.NameOf(symbol), FunctionKind.Static, symbol.IsVirtual ? ClassName(symbol.ContainingType) : null, parameters, Type(symbol.ReturnType, at), [.. _locals], body)
        {
            Span = At(at),
            TypeParameters = TypeParametersOf(symbol.IsVirtual ? symbol.TypeParameters : StaticTypeParameters(symbol), at),
        };
        return _failed ? null : f;
    }

    /// <summary>The function of a default interface member's body: its slot's name, marked.</summary>
    static string DefaultName(IMethodSymbol method) => "$default:" + CSharpFrontend.NameOf(method);

    /// <summary>
    /// A class's implementation of an interface's member by the interface's default body (TO-DO "Native C#: Gaps in Everyday
    /// C#", item 4): a method of the class that calls the body's function with the object as the interface, which the class's
    /// table for the interface names. A default body of a derived interface for a base's member is refused.
    /// </summary>
    string DefaultAdapter(INamedTypeSymbol type, INamedTypeSymbol i, IMethodSymbol method, IMethodSymbol implementation, SyntaxNode at)
    {
        if (!SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, method.OriginalDefinition))
            return Fail(at, $"an implementation of '{method.ToDisplayString()}' by another interface's default member", "");
        var name = $"{ClassName(type)}.$default:{CSharpFrontend.NameOf(method)}";
        if (LiftedFunctions.Any(f => f.Name == name)) return name;
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        parameters.Add(new Parameter(This, Type(type, at)));
        foreach (var p in method.Parameters) parameters.Add(new Parameter(ParameterName(p), Type(p.Type, at)) { ByRef = p.RefKind != RefKind.None });
        var call = new Call(DefaultName(method), [new H.Convert(new ParamRef(This) { Span = At(at) }, Type(i, at)) { Span = At(at) },
            .. method.Parameters.Select(p => (Expr)new ParamRef(ParameterName(p)) { Span = At(at) })]) { Span = At(at), TypeArguments = TypeArgumentsOf(i, at) };
        Stmt body = method.ReturnsVoid ? new ExprStmt(call) { Span = At(at) } : new H.Return(call) { Span = At(at) };
        LiftedFunctions.Add(new Function(name, FunctionKind.Instance, ClassName(type), parameters.ToImmutable(), Type(method.ReturnType, at), [], H.Block.Of(body)) { Span = At(at) });
        return name;
    }

    /// <summary>
    /// A class's implementation of an interface's generic method by the interface's default body (TO-DO "Native C#: Default
    /// Bodies of Generic Interface Methods"): a generic method of the class, of the method's type parameters, that calls the
    /// body's function at the interface's type arguments and its own with the object as the interface; the specialization
    /// pass instantiates it at each call's type arguments, as it does the class's own generic methods. A default body of a
    /// derived interface for a base's member is refused, as DefaultAdapter refuses one.
    /// </summary>
    string GenericDefaultAdapter(INamedTypeSymbol type, INamedTypeSymbol i, IMethodSymbol method, IMethodSymbol implementation, SyntaxNode at)
    {
        if (!SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, method.OriginalDefinition))
            return Fail(at, $"an implementation of '{method.ToDisplayString()}' by another interface's default member", "");
        var name = $"{ClassName(type)}.$default:{CSharpFrontend.NameOf(method)}";
        if (LiftedFunctions.Any(f => f.Name == name)) return name;
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        parameters.Add(new Parameter(This, Type(type, at)));
        foreach (var p in method.Parameters) parameters.Add(new Parameter(ParameterName(p), Type(p.Type, at)) { ByRef = p.RefKind != RefKind.None });
        var call = new Call(DefaultName(method), [new H.Convert(new ParamRef(This) { Span = At(at) }, Type(i, at)) { Span = At(at) },
            .. method.Parameters.Select(p => (Expr)new ParamRef(ParameterName(p)) { Span = At(at) })])
            { Span = At(at), TypeArguments = [.. TypeArgumentsOf(i, at), .. method.TypeParameters.Select(t => Type(t, at))] };
        Stmt body = method.ReturnsVoid ? new ExprStmt(call) { Span = At(at) } : new H.Return(call) { Span = At(at) };
        LiftedFunctions.Add(new Function(name, FunctionKind.Instance, ClassName(type), parameters.ToImmutable(), Type(method.ReturnType, at), [], H.Block.Of(body))
            { Span = At(at), TypeParameters = TypeParametersOf(method.TypeParameters, at) });
        return name;
    }
}
