// The lowering's virtual constructors and class references (Lowering.cs; implementation.md's "C#'s virtual constructors
// and class references").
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
    /// A class's functions of its virtual constructors (Documents/architecture/object-model-v1-draft.md, sections 4.5 and 4.6): those
    /// of its ancestors of another language's unit (the object model's part 3, CSharpFrontend.t_declaredVirtualConstructors) and those
    /// a [VirtualConstructor] constructor of the class or of a C# base introduces (part 4; Documents/csharp-virtual-constructors.md,
    /// section 5), SlotsOf's. Every C# class with such a slot, one derived from a C# class included, has a function `C.$constructs.<slot>`
    /// for each, a Constructs function of the object and the virtual constructor's parameters, so that a class reference (Pascal's
    /// `TShapeClass(Obj.ClassType).Create(5)`, C#'s ClassRef&lt;T&gt;.Create, HNIR's NewThrough) never runs an ancestor's constructor on
    /// its object. It overrides the function nearest the class in the slot, the C# base's where the base has the slot, or introduces the
    /// slot where the class's own constructor does. It calls the class's constructor of the virtual constructor's parameters
    /// (MatchingConstructor), so that its field initializers and its body run, or, where the class has none or is abstract, or C# cannot
    /// use the virtual constructor, throws NotSupportedException naming the class, the virtual constructor and why.
    /// </summary>
    public List<Function> VirtualConstructors(ClassDeclarationSyntax c)
    {
        var overrides = new List<Function>();
        var type = model.GetDeclaredSymbol(c)!;
        foreach (var k in type.InstanceConstructors.Concat(type.StaticConstructors))
            if (IsVirtualConstructor(k) && (k.IsStatic || k.DeclaredAccessibility != Accessibility.Public))
                return Fail(c, $"[VirtualConstructor] on '{k.ToDisplayString()}', a constructor that is not public or is static,", overrides);
        var slots = SlotsOf(type);
        if (slots.Count == 0) return overrides;
        var className = ClassName(type);
        var baseSlots = type.BaseType is { } b && !CSharpFrontend.InDeclaredView(b.OriginalDefinition) ? SlotsOf(b) : [];
        foreach (var slot in slots)
        {
            var parameters = ImmutableArray.CreateBuilder<Parameter>();
            parameters.Add(new Parameter(This, Type(type, c)));
            if (slot.Declared is { } declared)
                for (int i = 0; i < declared.Parameters.Length; i++) parameters.Add(declared.Parameters[i] with { Name = "$a" + i });
            else
            {
                var introduced = Parameters(slot.Viewed!, c);
                for (int i = 1; i < introduced.Length; i++) parameters.Add(introduced[i] with { Name = "$a" + (i - 1) });
            }
            var viewed = slot.Viewed;
            // The virtual constructor as C# declares it, or, where C# cannot use it, by its Pascal parameters' names.
            var usable = viewed is not null && !CSharpFrontend.UnusableInView(viewed);
            var display = $"{slot.Owner}.{slot.Name}(" + (usable
                ? string.Join(", ", viewed!.Parameters.Select(p => p.RefKind switch { RefKind.Ref => "ref ", RefKind.Out => "out ", RefKind.In or RefKind.RefReadOnlyParameter => "in ", _ => "" }
                    + p.Type.WithNullableAnnotation(global::Microsoft.CodeAnalysis.NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat)))
                : string.Join(", ", slot.Declared!.Parameters.Select(p => p.Name))) + ")";
            Stmt body;
            if (MatchingConstructor(type, viewed) is { } constructor && ConstructorArguments(constructor, parameters, c) is { } arguments)
                body = new ExprStmt(new Call(CSharpFrontend.NameOf(constructor), [new ParamRef(This) { Span = At(c) }, .. arguments]) { Span = At(c), TypeArguments = TypeArgumentsOf(type, c) }) { Span = At(c) };
            else
            {
                var why = type.IsAbstract ? "it is abstract" : !usable ? "C# cannot use the virtual constructor" : "it has no public constructor of its parameters";
                body = new H.Throw(Thrown(NotSupported($"'{type.ToDisplayString()}' cannot be made by the virtual constructor '{display}': {why}", c), c)) { Span = At(c) };
            }
            overrides.Add(new Function(className + ".$constructs." + slot.Key, FunctionKind.Virtual, className, parameters.ToImmutable(), HType.Void, [.. _locals], H.Block.Of(body))
            {
                Span = At(c),
                Constructs = true,
                Overrides = baseSlots.Any(s => s.Key == slot.Key) ? ClassName(type.BaseType!.OriginalDefinition) + ".$constructs." + slot.Key : slot.Declared?.Function,
            });
        }
        return _failed ? [] : overrides;
    }

    /// <summary>
    /// The constructors by which a class reference makes the objects of a C# class with an ancestor of another language's unit
    /// (ClassDef.OwnConstructors; Documents/architecture/object-model-v1-draft.md, section 4.5; TO-DO "Platform: A Constructor That Is Not
    /// Virtual, Called Through a Handle of a C# Class"), where it names a constructor that is not virtual (Pascal's `K.Create` of a `TClass`
    /// that holds the class, TObject.Create): its public instance constructors, the parameterless one C# gives a class that declares none
    /// and a primary one among them, so that the one of the constructor's parameters runs, its field initializers and its body too, or the
    /// platform refuses where none has them; none for an abstract class, and none of those whose parameters another of them has in HNIR's
    /// types (an int's and an enum's), which would be a guess. Null for any other class: its objects are made by its constructors only.
    /// </summary>
    OwnConstructors? OwnConstructorsOf(INamedTypeSymbol type, SyntaxNode at)
    {
        var viewed = false;
        for (var b = type.BaseType?.OriginalDefinition; b is not null && b.SpecialType != SpecialType.System_Object && !viewed; b = b.BaseType?.OriginalDefinition)
            viewed = CSharpFrontend.InDeclaredView(b);
        if (!viewed) return null;
        if (type.IsAbstract) return new OwnConstructors([]);
        var constructors = type.InstanceConstructors.Where(k => k.DeclaredAccessibility == Accessibility.Public)
            .Select(k => (Name: CSharpFrontend.NameOf(k), Signature: OwnConstructors.Signature(Parameters(k, at)))).ToList();
        return new OwnConstructors([.. constructors.Where(k => constructors.Count(other => other.Signature == k.Signature) == 1).Select(k => k.Name)]);
    }

    /// <summary>
    /// A virtual constructor's slot as a class sees it (SlotsOf): its key, which names the C# classes' functions in it (`C.$constructs.<key>`):
    /// a slot of another language's unit's its introducing function, a C# one's its introducing constructor's function; the constructor by
    /// which C# sees it, that [VirtualConstructor] constructor or the view's (ViewedConstructor; null where the view has none); the slot of
    /// another language's unit as its declarations give it, or null for a C# one; and its name and the class that declares it, as messages
    /// name the virtual constructor.
    /// </summary>
    internal sealed record Slot(string Key, IMethodSymbol? Viewed, CSharpFrontend.VirtualConstructor? Declared, string Name, string Owner);

    /// <summary>Whether a constructor carries [VirtualConstructor], the helper library's (Documents/csharp-virtual-constructors.md, section 5).</summary>
    static bool IsVirtualConstructor(IMethodSymbol constructor) =>
        constructor.GetAttributes().Any(a => a.AttributeClass is { Name: "VirtualConstructorAttribute", ContainingAssembly.Name: "NativeCSharp.Helpers" });

    /// <summary>
    /// The virtual constructors' slots a class has (the object model's parts 3 and 4): those of its nearest ancestor of another language's
    /// unit, or its own where it is such a class, first (CSharpFrontend.t_declaredVirtualConstructors); then, from the top down, each
    /// [VirtualConstructor] constructor of the class and of its C# bases whose parameters no slot before it has, by C#'s signature identity
    /// (SameConstructorSignature), introduces one; one whose parameters a slot before it has overrides that slot, as a constructor without the attribute
    /// does (Documents/csharp-virtual-constructors.md, section 5).
    /// </summary>
    List<Slot> SlotsOf(INamedTypeSymbol type)
    {
        var chain = new List<INamedTypeSymbol>();
        INamedTypeSymbol? viewed = null;
        for (var b = type.OriginalDefinition; b is not null && b.SpecialType != SpecialType.System_Object; b = b.BaseType?.OriginalDefinition)
        {
            if (CSharpFrontend.InDeclaredView(b)) { viewed = b; break; }
            chain.Add(b);
        }
        var slots = new List<Slot>();
        if (viewed is not null && CSharpFrontend.t_declaredVirtualConstructors is { } all && all.TryGetValue(ClassName(viewed), out var declared))
            foreach (var slot in declared) slots.Add(new Slot(slot.Slot, ViewedConstructor(viewed, slot), slot, slot.Name, slot.Owner));
        for (int i = chain.Count - 1; i >= 0; i--)
            foreach (var k in chain[i].InstanceConstructors)
                if (k.DeclaredAccessibility == Accessibility.Public && IsVirtualConstructor(k) && !slots.Any(s => s.Viewed is { } other && SameConstructorSignature(other, k)))
                    slots.Add(new Slot(CSharpFrontend.NameOf(k), k, null, chain[i].Name, chain[i].ToDisplayString()));
        return slots;
    }

    /// <summary>Whether two constructors' parameters are alike by C#'s signature identity, as MatchingConstructor matches them.</summary>
    static bool SameConstructorSignature(IMethodSymbol one, IMethodSymbol other)
    {
        static RefKind Passing(RefKind kind) => kind == RefKind.RefReadOnlyParameter ? RefKind.In : kind;
        return one.Parameters.Length == other.Parameters.Length
            && one.Parameters.Zip(other.Parameters).All(p => Passing(p.First.RefKind) == Passing(p.Second.RefKind) && SymbolEqualityComparer.Default.Equals(p.First.Type, p.Second.Type));
    }

    /// <summary>
    /// ClassRef&lt;T&gt;.Create of arguments of types (the object model's part 4; Documents/csharp-virtual-constructors.md, section 5): HNIR's
    /// NewThrough of the handle with the function nearest T in the slot of T's virtual constructor (SlotsOf) whose parameters, each passed by
    /// value, are of those types: C#'s `T.$constructs.<slot>` for a C# class, the view's function for a class of another language's unit.
    /// Refused where none matches, or more than one.
    /// </summary>
    Expr Created(INamedTypeSymbol t, Expr handle, ImmutableArray<ITypeSymbol> types, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var matching = SlotsOf(t).Where(s => s.Viewed is { } k && !CSharpFrontend.UnusableInView(k) && k.Parameters.Length == types.Length
            && k.Parameters.Zip(types).All(p => p.First.RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(p.First.Type, p.Second))).ToList();
        var given = string.Join(", ", types.Select(a => a.ToDisplayString()));
        if (matching.Count != 1)
            return Fail<Expr>(at, matching.Count == 0 ? $"ClassRef<{t.ToDisplayString()}>.Create({given}), which matches no virtual constructor of '{t.ToDisplayString()}',"
                : $"ClassRef<{t.ToDisplayString()}>.Create({given}), which matches more than one virtual constructor of '{t.ToDisplayString()}',", new Const(0, HType.I32));
        var slot = matching[0];
        // The arguments converted to the slot's parameters' types where they differ (an enum's, which a view's function takes as its integer).
        var taken = slot.Declared is { } declared ? [.. declared.Parameters.Select(p => p.Type)] : Parameters(slot.Viewed!, at).Skip(1).Select(p => p.Type).ToImmutableArray();
        var passed = arguments.Select((a, i) => i < taken.Length && TypeOfArgument(types[i], at) is var own && own != taken[i] ? new H.Convert(a, taken[i]) { Span = At(at) } : a).ToImmutableArray();
        var function = CSharpFrontend.InDeclaredView(t.OriginalDefinition) ? slot.Declared!.Function : ClassName(t) + ".$constructs." + slot.Key;
        return new NewThrough(handle, function, passed) { Span = At(at) };
    }

    /// <summary>An argument's HNIR type, as Type maps its C# type.</summary>
    HType TypeOfArgument(ITypeSymbol type, SyntaxNode at) => Type(type, at);

    /// <summary>Whether a type is the helper library's ClassRef or ClassRef&lt;T&gt; (Documents/csharp-virtual-constructors.md, section 5).</summary>
    internal static bool IsClassRef(ITypeSymbol? type) =>
        type is INamedTypeSymbol { Name: "ClassRef", Arity: 0 or 1, ContainingAssembly.Name: "NativeCSharp.Helpers", ContainingNamespace.Name: "System" };

    /// <summary>
    /// ClassRef&lt;T&gt;'s HNIR type: the class handle class(T) (the object model draft, section 4.2), the handle a Pascal `class of T`
    /// is; refused where T is not a class the module can make: an interface, a type parameter, a .NET class the core does not define.
    /// </summary>
    HType ClassRefType(INamedTypeSymbol classRef, SyntaxNode at) =>
        classRef.TypeArguments is [INamedTypeSymbol { TypeKind: TypeKind.Class } referenced] && IsNativeClass(referenced)
            ? new ClassHandleType(ClassName(referenced)) { TypeArguments = TypeArgumentsOf(referenced, at) }
            : Fail(at, $"the class reference '{classRef.ToDisplayString()}' of a type that is not a native class", HType.Void);

    /// <summary>
    /// A call of a ClassRef member (Documents/csharp-virtual-constructors.md, section 5): ClassRef.Of&lt;T&gt;() and ClassRef&lt;T&gt;.Of&lt;U&gt;()
    /// the handle of the class, ClassRef&lt;T&gt;.Of(reference) the reference as it is, Create its NewThrough (Created); the others, which
    /// natively would need a box of the handle (Equals, GetHashCode, ToString), are refused.
    /// </summary>
    Expr ClassRefCall(InvocationExpressionSyntax inv, IMethodSymbol method)
    {
        var handleOf = method.ContainingType.Arity == 1 ? ClassRefType(method.ContainingType, inv) : null;
        switch (method.Name)
        {
            case "Of" when method.TypeArguments is [INamedTypeSymbol made] && method.Parameters.IsEmpty:
            {
                Expr handle = new ClassHandle(ClassName(made)) { Span = At(inv), TypeArguments = TypeArgumentsOf(made, inv) };
                if (!IsNativeClass(made)) return Fail<Expr>(inv, $"a class reference of '{made.ToDisplayString()}', which is not a native class,", new Const(0, HType.I32));
                return handleOf is ClassHandleType ? new H.Convert(handle, handleOf) { Span = At(inv) } : handle;
            }
            case "Of" when method.Parameters.Length == 1 && handleOf is ClassHandleType:
                return new H.Convert(Expr(inv.ArgumentList.Arguments[0].Expression), handleOf) { Span = At(inv) };
            case "Create" when method.ContainingType is { TypeArguments: [INamedTypeSymbol referenced] } && inv.Expression is MemberAccessExpressionSyntax { Expression: var receiver }:
                return Created(referenced, Expr(receiver), method.TypeArguments, Arguments(inv.ArgumentList, method), inv);
            default:
                return Fail<Expr>(inv, $"'{method.ToDisplayString()}' of a class reference, which natively is a class's handle, not an object,", new Const(0, HType.I32));
        }
    }
}
