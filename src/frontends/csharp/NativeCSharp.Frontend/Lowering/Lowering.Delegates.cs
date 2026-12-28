// The lowering's delegates of method groups (Lowering.cs): instance, interface, struct, extension and variant groups.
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
    /// A method group as a delegate (`Func<int, int> f = Square`): a delegate of a static method, or of an instance
    /// method bound to its receiver (a virtual one resolved now, base.M's not; a null one checked as the CLR checks it,
    /// ThisChecked), or of a local function that captures nothing, or of a struct's instance method bound to a box of its
    /// receiver (StructGroup), or of an interface's instance method bound to the object its receiver refers to
    /// (InterfaceGroup). .NET's methods are refused. A group of the program's method or of an interface's converted to a
    /// delegate type by variance whose values each keep their representation (GroupKeepsRepresentation: `Func<object> f =
    /// i.GetName` of a `string GetName()`) is such a delegate too, of the method itself, as the CLR binds it, so it is equal to
    /// another of the method on the object (TO-DO "Native C#: Method Groups by Variance and Delegates on a Null Receiver");
    /// another converted by variance is an adapter's (VariantGroup). An extension method's group is bound to its receiver (ExtensionGroup).
    /// </summary>
    Expr MethodGroup(ExpressionSyntax e, IMethodSymbol method, ITypeSymbol delegateType)
    {
        var type = Type(delegateType, e);
        // An extension method on its receiver, as the CLR binds it (TO-DO "Native C#: An Extension Method's Group as a Delegate").
        if (delegateType is INamedTypeSymbol { DelegateInvokeMethod: { } extendedInvoke } extendedDelegate && IsExtensionGroup(method, extendedInvoke))
            return ExtensionGroup(e, method, extendedDelegate, extendedInvoke);
        if (delegateType is INamedTypeSymbol { DelegateInvokeMethod: { } invoke } variant && !SameSignature(invoke, method)
            && !((InProgram(method) || method is { IsStatic: false, ContainingType.TypeKind: TypeKind.Interface }) && GroupKeepsRepresentation(invoke, method, e)))
            return VariantGroup(e, method, variant, invoke);
        if (method.MethodKind == MethodKind.LocalFunction)
        {
            var definition = method.OriginalDefinition;
            if (!Captures(definition).IsEmpty)
                return TakenClosure(definition, e) is { } closure
                    ? new MakeDelegate(CSharpFrontend.NameOf(definition), closure, type) { Span = At(e), TypeArguments = LocalTypeArguments(method, e) }
                    : Fail<Expr>(e, "a local function that captures variables, used as a delegate", new Const(null, HType.Null));
            return new MakeDelegate(CSharpFrontend.NameOf(definition), HasReceiver(definition) ? ThisRef(e) : null, type)
                { Span = At(e), TypeArguments = LocalTypeArguments(method, e) };
        }
        // An interface's instance method: bound to the object its receiver refers to, resolved to its class's implementation
        // when made, as the CLR binds it (TO-DO "Native C#: A Delegate of an Interface Method").
        if (method is { IsStatic: false, ContainingType.TypeKind: TypeKind.Interface }) return InterfaceGroup(e, method, type);
        // A static .NET method the core implements (char.ToLower): a delegate of the core's method (TO-DO "M6: Binder: the Rest").
        if (!InProgram(method) && method.IsStatic && NativeCore.Implementation(method, model.Compilation) is { IsExtern: false } implemented)
            return new MakeDelegate(CSharpFrontend.NameOf(implemented), null, type)
                { Span = At(e), TypeArguments = implemented.IsGenericMethod ? [.. implemented.TypeArguments.Select(a => TypeArgument(a, e))] : [] };
        // A struct's instance method: bound to a box of its receiver, as C# binds it (StructGroup).
        if (InProgram(method) && !method.IsStatic && method.ContainingType.TypeKind == TypeKind.Struct) return StructGroup(e, method, type);
        // A struct's static method, and base.M, the base's method itself (TO-DO "M6: Binder: Refusals V").
        if (!InProgram(method) || method.ContainingType.TypeKind != TypeKind.Class && !method.IsStatic)
            return Fail<Expr>(e, "a delegate of this method", new Const(null, HType.Null));
        ImmutableArray<HType> typeArguments = [.. TypeArgumentsOf(method.ContainingType, e), .. method.IsGenericMethod ? method.TypeArguments.Select(a => TypeArgument(a, e)) : []];
        var throughBase = e is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax };
        Expr? receiver = method.IsStatic ? null : throughBase ? ThisRef(e)
            : e is MemberAccessExpressionSyntax access ? ThisChecked(InstanceOf(access.Expression, method.ContainingType), method, e) : ThisRef(e);
        return new MakeDelegate(CSharpFrontend.NameOf(method), receiver, type) { Span = At(e), TypeArguments = typeArguments, Direct = throughBase };
    }

    /// <summary>
    /// The receiver of a delegate of a class's instance method that C# binds without the object's VMT (ldftn: a method neither
    /// virtual, abstract nor an override, one that implements an interface's method too), checked where the delegate is made: null
    /// throws the core's NativeCore.Delegates.NullThis(), ArgumentException ("Delegate to an instance method cannot have null
    /// 'this'."), as the CLR's constructor of the delegate does (TO-DO "Native C#: Method Groups by Variance and Delegates on a
    /// Null Receiver"). A virtual method's receiver is left to the platform's check of the delegate's target, which throws
    /// NullReferenceException, as the CLR's ldvirtftn does; `this` and base need no check, and neither does a compilation without the core.
    /// </summary>
    Expr ThisChecked(Expr receiver, IMethodSymbol method, ExpressionSyntax e)
    {
        if (method.IsStatic || method.IsVirtual || method.IsAbstract || method.IsOverride || e is not MemberAccessExpressionSyntax { Expression: var on }
            || on is ThisExpressionSyntax or BaseExpressionSyntax
            || model.Compilation.GetTypeByMetadataName("NativeCore.Delegates")?.GetMembers("NullThis").OfType<IMethodSymbol>().FirstOrDefault() is not { } nullThis)
            return receiver;
        var held = new LocalRef(Temporary(method.ContainingType, e)) { Span = At(e) };
        var thrown = new ThrowExpression(Thrown(new Call(CSharpFrontend.NameOf(nullThis), []) { Span = At(e) }, e), Type(method.ContainingType, e)) { Span = At(e) };
        return new Sequence([new Assign(held, receiver) { Span = At(e) }],
            new Conditional(new Binary(BinaryOp.Eq, held, new Const(null, HType.Null)) { Span = At(e) }, thrown, held) { Span = At(e) }) { Span = At(e) };
    }

    /// <summary>
    /// An interface's instance method as a delegate (`ITwo t; Func&lt;int&gt; f = t.One;`; TO-DO "Native C#: A Delegate of an Interface
    /// Method"): HNIR's MakeDelegate of the interface's slot on the receiver as the interface, which the platform resolves, when it
    /// makes the delegate, to the implementation of the class of the object the reference refers to, the delegate's target that
    /// object, as the CLR binds it (its Method the class's method, an explicit implementation or a default member's body): a base
    /// interface's method through a reference to an interface that extends it on the reference converted to the base; a type
    /// parameter's value, or a class's or a struct's, converted to the interface first, a struct's into a box, which the delegate's
    /// calls change as the CLR's do; `this` in an interface's default member. A null reference throws NullReferenceException where
    /// the delegate is made, as the CLR's ldvirtftn does. A COM interface's method, and a .NET interface's that is not native, are refused.
    /// </summary>
    Expr InterfaceGroup(ExpressionSyntax e, IMethodSymbol method, HType delegateType)
    {
        var owner = method.ContainingType;
        if (!(InProgram(method) || IsNativeInterface(owner) && NativeCore.HasSlot(method)) || IsComInterface(owner))
            return Fail<Expr>(e, $"a delegate of '{Generically(owner)}.{method.Name}'", new Const(null, HType.Null));
        var receiver = e is not MemberAccessExpressionSyntax access ? ThisRef(e)
            : model.GetTypeInfo(access.Expression).Type is { TypeKind: TypeKind.Interface } ? InstanceOf(access.Expression, owner)
            : new H.Convert(Expr(access.Expression), Type(owner, e)) { Span = At(e) };
        ImmutableArray<HType> typeArguments = [.. TypeArgumentsOf(owner, e), .. method.IsGenericMethod ? method.TypeArguments.Select(a => TypeArgument(a, e)) : []];
        return new MakeDelegate(CSharpFrontend.NameOf(method), receiver, delegateType) { Span = At(e), TypeArguments = typeArguments };
    }

    /// <summary>
    /// A struct's instance method as a delegate (`Where(array.Contains)` on an ImmutableArray&lt;T&gt;; TO-DO "Native C#: Gaps in
    /// Everyday C#", item 8): C# boxes the receiver, and the delegate calls the method on the box's value. Natively the
    /// delegate's target is a box of the receiver, and its function an adapter beside the member that takes the box and
    /// calls the method on a copy of its value: a method that changes its struct changes that copy, where .NET's would
    /// change the box, which keeps the change for the delegate's next call. Refused in a generic context, and for ref parameters.
    /// </summary>
    Expr StructGroup(ExpressionSyntax e, IMethodSymbol method, HType delegateType)
    {
        if (Open(method.ContainingType) || method.IsGenericMethod || method.Parameters.Any(p => Open(p.Type) || p.RefKind != RefKind.None)
            || !method.ReturnsVoid && Open(method.ReturnType) || method.ContainingType.IsRefLikeType)
            return Fail<Expr>(e, "a delegate of a struct's method here", new Const(null, HType.Null));
        var owner = model.GetEnclosingSymbol(e.SpanStart) is IMethodSymbol enclosing ? CSharpFrontend.NameOf(OutermostOf(enclosing)) : ClassName(model.GetEnclosingSymbol(e.SpanStart)!.ContainingType);
        var name = $"{owner}.group@{e.SpanStart}";
        var self = Type(method.ContainingType, e);
        if (!LiftedFunctions.Any(f => f.Name == name))
        {
            var parameters = new List<Parameter> { new Parameter("$target", HType.Object) };
            var arguments = new List<Expr>();
            for (int i = 0; i < method.Parameters.Length; i++)
            {
                parameters.Add(new Parameter($"$a{i}", Type(method.Parameters[i].Type, e)));
                arguments.Add(new ParamRef($"$a{i}") { Span = At(e) });
            }
            var copy = new LocalRef("$copy") { Span = At(e) };
            var called = CallOn(method, copy, false, [.. arguments], e);
            Stmt result = method.ReturnsVoid ? new ExprStmt(called) { Span = At(e) } : new H.Return(called) { Span = At(e) };
            LiftedFunctions.Add(new Function(name, FunctionKind.Static, null, [.. parameters], Type(method.ReturnType, e), [new Local("$copy", self)],
                H.Block.Of(new Assign(copy, new Unbox(new ParamRef("$target") { Span = At(e) }, self) { Span = At(e) }) { Span = At(e) }, result)) { Span = At(e) });
        }
        var receiver = e is MemberAccessExpressionSyntax access ? Expr(access.Expression) : ThisRef(e);
        return new MakeDelegate(name, ToObject(receiver, method.ContainingType, e), delegateType) { Span = At(e) };
    }

    /// <summary>Whether a delegate's Invoke and a method take and give the same types.</summary>
    bool SameSignature(IMethodSymbol invoke, IMethodSymbol method) =>
        invoke.Parameters.Length == method.Parameters.Length && invoke.Parameters.Zip(method.Parameters).All(p => Identical(p.First.Type, p.Second.Type))
        && (invoke.ReturnsVoid ? method.ReturnsVoid : !method.ReturnsVoid && Identical(invoke.ReturnType, method.ReturnType));

    /// <summary>
    /// Whether a method group converted to a delegate type by variance passes each value as it is, the same pointer, as the
    /// verifier takes MakeDelegate (its KeepsRepresentation): each argument the delegate gives by value as the method's parameter,
    /// and the method's result as the delegate's, of one type, or a class's, a string's, an array's or a delegate's reference as
    /// object, or a class's as a base's (C# allows no other between them), or an array of such references as an array of what each
    /// is so (C#'s array covariance: a string[] as an object[]; TO-DO "Native C#: An Array by Variance as the Same Reference in a
    /// Method Group"); by reference, of one type. An interface's reference, the object with its table, is only itself, and so is a
    /// type parameter's value, which may be a struct, and an array of either. The method's first <paramref name="skip"/>
    /// parameters are not the delegate's (an extension method's receiver, its target).
    /// </summary>
    bool GroupKeepsRepresentation(IMethodSymbol invoke, IMethodSymbol method, SyntaxNode at, int skip = 0)
    {
        static bool Kept(HType from, HType to) => from == to || from is ClassType or StringType or ArrayType or DelegateType && to is ObjectType || from is ClassType && to is ClassType
            || from is ArrayType { Element: ClassType or StringType or ArrayType or DelegateType or ObjectType } fromArray && to is ArrayType toArray && Kept(fromArray.Element, toArray.Element);
        if (invoke.Parameters.Length + skip != method.Parameters.Length || invoke.ReturnsVoid != method.ReturnsVoid) return false;
        for (int i = 0; i < invoke.Parameters.Length; i++)
        {
            var (given, taken) = (invoke.Parameters[i], method.Parameters[i + skip]);
            if ((given.RefKind == RefKind.None) != (taken.RefKind == RefKind.None)) return false;
            if (given.RefKind != RefKind.None ? !Identical(given.Type, taken.Type) : !Kept(Type(given.Type, at), Type(taken.Type, at))) return false;
        }
        return invoke.ReturnsVoid || Kept(Type(method.ReturnType, at), Type(invoke.ReturnType, at));
    }

    /// <summary>
    /// Whether a method group binds an extension method to its receiver: a static `this` method that takes the delegate's
    /// parameters after the receiver (Roslyn's conversion names it so, not reduced), or a C# 14 extension block's instance method.
    /// </summary>
    static bool IsExtensionGroup(IMethodSymbol method, IMethodSymbol invoke) =>
        method is { IsStatic: true, IsExtensionMethod: true } && method.Parameters.Length == invoke.Parameters.Length + 1 || ExtensionReceiver(method) is not null;

    /// <summary>
    /// An extension method's group as a delegate (`Func&lt;string&gt; f = p.Shout` of a `static string Shout(this P p)`, or of a C# 14
    /// extension block's instance method; TO-DO "Native C#: An Extension Method's Group as a Delegate"): as the CLR binds it, closed
    /// over the receiver, a MakeDelegate of the method's static function, which takes the receiver first as a delegate's function
    /// takes its target, so that it is equal to another delegate of the method on the same receiver; a null receiver makes the
    /// delegate, which passes null to the method (NullTarget), where the CLR throws nothing either. A string's, an array's or a
    /// delegate's receiver is retained by the delegate, a class object is not, and one in an object slot is as it is counted. Where
    /// the receiver is an interface's reference, the object with its table, or a parameter or the result changes its representation
    /// by variance, the delegate is an adapter's beside the member, as VariantGroup's, bound to the receiver (an interface's as
    /// object, converted to the interface at each call), and so not equal to another delegate of the method; that is refused in a
    /// generic context. Refused: a receiver of a type parameter not constrained to a class (it may be an interface), a .NET method
    /// the core does not implement, and a generic extension block's member, as its declaration is.
    /// </summary>
    Expr ExtensionGroup(ExpressionSyntax e, IMethodSymbol method, INamedTypeSymbol delegateType, IMethodSymbol invoke)
    {
        var group = e;
        while (group is ParenthesizedExpressionSyntax parenthesized) group = parenthesized.Expression;
        var block = ExtensionReceiver(method) is not null;
        var function = InProgram(method) ? method : NativeCore.Implementation(method, model.Compilation) is { IsExtern: false } implemented ? implemented : null;
        if (function is null || group is not MemberAccessExpressionSyntax { Expression: var on } || block && (method.ContainingType.IsGenericType || method.IsGenericMethod))
            return Fail<Expr>(e, "a delegate of this extension method", new Const(null, HType.Null));
        var (extended, skip) = block ? (ExtensionReceiver(method)!, 0) : (method.Parameters[0], 1);
        var receiverType = Type(extended.Type, e);
        var receiver = Receiving(on, extended.Type);
        // One reference, the target as it is: a class's, a string's, an array's, a delegate's or object's, or a type parameter's
        // constrained to a class.
        var oneReference = receiverType is ClassType or StringType or ArrayType or DelegateType or ObjectType
            || extended.Type is ITypeParameterSymbol { ConstraintTypes: var constraints } && constraints.Any(c => c.TypeKind == TypeKind.Class);
        if (oneReference && GroupKeepsRepresentation(invoke, method, e, skip))
            return new MakeDelegate(CSharpFrontend.NameOf(function), receiver, Type(delegateType, e))
                { Span = At(e), TypeArguments = function.IsGenericMethod ? [.. function.TypeArguments.Select(a => TypeArgument(a, e))] : [], NullTarget = true };
        var ofInterface = receiverType is InterfaceType;
        if (!(oneReference || ofInterface) || invoke.Parameters.Length + skip != method.Parameters.Length || Open(delegateType) || Open(extended.Type)
            || method.TypeArguments.Any(Open) || method.Parameters.Any(p => Open(p.Type)) || !method.ReturnsVoid && Open(method.ReturnType)
            || IsComInterface(extended.Type))
            return Fail<Expr>(e, "an extension method's group converted to a delegate here", new Const(null, HType.Null));
        if (Unadapted(invoke, method, e, skip) is { } unadapted)
            return Fail<Expr>(e, $"an array converted to '{Generically(unadapted)}' by a method group's variance", new Const(null, HType.Null));
        var owner = model.GetEnclosingSymbol(e.SpanStart) is IMethodSymbol enclosing ? CSharpFrontend.NameOf(OutermostOf(enclosing)) : ClassName(model.GetEnclosingSymbol(e.SpanStart)!.ContainingType);
        var name = $"{owner}.group@{e.SpanStart}";
        if (!LiftedFunctions.Any(f => f.Name == name))
        {
            var parameters = new List<Parameter> { new Parameter("$target", ofInterface ? HType.Object : receiverType) };
            Expr self = new ParamRef("$target") { Span = At(e) };
            var arguments = new List<Expr> { ofInterface ? new H.Convert(self, receiverType) { Span = At(e) } : self };
            for (int i = 0; i < invoke.Parameters.Length; i++)
            {
                var (given, taken) = (invoke.Parameters[i], method.Parameters[i + skip]);
                parameters.Add(new Parameter($"$a{i}", Type(given.Type, e)) { ByRef = given.RefKind != RefKind.None });
                Expr argument = new ParamRef($"$a{i}") { Span = At(e) };
                arguments.Add(given.RefKind != RefKind.None ? argument : Adapted(argument, given.Type, taken.Type, e)!);
            }
            var called = block ? new Call(CSharpFrontend.NameOf(method), [.. arguments]) { Span = At(e) } : CallOf(method, null, [.. arguments], e);
            var (body, locals) = AdapterBody(called, invoke.ReturnsVoid ? null : method.ReturnType, invoke.ReturnsVoid ? null : invoke.ReturnType, e);
            LiftedFunctions.Add(new Function(name, FunctionKind.Static, null, [.. parameters], Type(invoke.ReturnType, e), locals, H.Block.Of(body)) { Span = At(e) });
        }
        return new MakeDelegate(name, ofInterface ? new H.Convert(receiver, HType.Object) { Span = At(e) } : receiver, Type(delegateType, e)) { Span = At(e), NullTarget = true };
    }

    /// <summary>
    /// A method group converted to a delegate whose parameters or result differ from the method's by C#'s variance and change
    /// their representation natively, or of a .NET method (`Where(Defines)` of a Defines(ITypeSymbol?) as a
    /// Func&lt;INamedTypeSymbol, bool&gt;; TO-DO "Self-Hosting: The Gaps"): a delegate of an adapter function beside the member,
    /// which converts its arguments to the method's parameters and the method's result to the delegate's, bound to the receiver
    /// where the method has one, as VariantDelegate adapts a delegate; a class's method's receiver checked as the CLR checks it
    /// (ThisChecked). An interface's method (`Func&lt;IItem&gt; f = shelf.Top` of an `Item Top()`; TO-DO "Native C#: Method Groups by
    /// Variance and Delegates on a Null Receiver") is bound to the object its receiver refers to, as object, a struct's value or
    /// a type parameter's boxed as a conversion to the interface boxes it, since a delegate's target is one reference and an
    /// interface's is the object and its table; the adapter converts it to the interface for each call, and the delegate's making
    /// throws NullReferenceException for null, as the CLR's ldvirtftn does. Unlike the CLR's, the adapter's delegate is not equal
    /// to another of the method. The adapter converts each value as Adapted does, so a rectangular array as Expr converts one; one
    /// that would natively be another array, which the CLR shares (`Func&lt;IShape[]&gt;` of a `Square[] Squares()`, an `IShape[]` given
    /// for an `object[]` parameter; Unadapted), is refused (TO-DO "Native C#: An Array Whose Elements Change Their Representation
    /// Converted as the Same Array"). Refused in a generic context, through base, for a local function that takes `this` or captures,
    /// for a struct's instance method, and for a COM interface's method or a .NET interface's without a slot natively.
    /// </summary>
    Expr VariantGroup(ExpressionSyntax e, IMethodSymbol method, INamedTypeSymbol delegateType, IMethodSymbol invoke)
    {
        var local = method.MethodKind == MethodKind.LocalFunction;
        var ofInterface = !local && method is { IsStatic: false, ContainingType.TypeKind: TypeKind.Interface };
        if (invoke.Parameters.Length != method.Parameters.Length || Open(delegateType) || Open(method.ContainingType) || method.IsGenericMethod
            || method.Parameters.Any(p => Open(p.Type)) || !method.ReturnsVoid && Open(method.ReturnType)
            || e is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax }
            || local && (HasReceiver(method.OriginalDefinition) || !Captures(method.OriginalDefinition).IsEmpty)
            || !local && !method.IsStatic && method.ContainingType.TypeKind != TypeKind.Class && !ofInterface
            || ofInterface && (!(InProgram(method) || IsNativeInterface(method.ContainingType) && NativeCore.HasSlot(method)) || IsComInterface(method.ContainingType)))
            return Fail<Expr>(e, "a method group converted to a delegate by variance here", new Const(null, HType.Null));
        if (Unadapted(invoke, method, e) is { } unadapted)
            return Fail<Expr>(e, $"an array converted to '{Generically(unadapted)}' by a method group's variance", new Const(null, HType.Null));
        var receiverType = method.IsStatic || local ? null : ofInterface ? HType.Object : Type(method.ContainingType, e);
        Expr? receiver = receiverType is null ? null
            : ofInterface ? new H.Convert(e is not MemberAccessExpressionSyntax target ? ThisRef(e)
                : model.GetTypeInfo(target.Expression).Type is { TypeKind: TypeKind.Interface } ? Expr(target.Expression)
                : new H.Convert(Expr(target.Expression), Type(method.ContainingType, e)) { Span = At(e) }, HType.Object) { Span = At(e) }
            : e is MemberAccessExpressionSyntax access ? ThisChecked(InstanceOf(access.Expression, method.ContainingType), method, e) : ThisRef(e);
        var owner = model.GetEnclosingSymbol(e.SpanStart) is IMethodSymbol enclosing ? CSharpFrontend.NameOf(OutermostOf(enclosing)) : ClassName(model.GetEnclosingSymbol(e.SpanStart)!.ContainingType);
        var name = $"{owner}.group@{e.SpanStart}";
        if (!LiftedFunctions.Any(f => f.Name == name))
        {
            var parameters = new List<Parameter>();
            if (receiverType is not null) parameters.Add(new Parameter("$target", receiverType));
            var arguments = new List<Expr>();
            for (int i = 0; i < invoke.Parameters.Length; i++)
            {
                var (given, taken) = (invoke.Parameters[i], method.Parameters[i]);
                parameters.Add(new Parameter($"$a{i}", Type(given.Type, e)) { ByRef = given.RefKind != RefKind.None });
                Expr argument = new ParamRef($"$a{i}") { Span = At(e) };
                arguments.Add(given.RefKind != RefKind.None ? argument : Adapted(argument, given.Type, taken.Type, e)!);
            }
            Expr? on = receiverType is null ? null : new ParamRef("$target") { Span = At(e) };
            if (ofInterface) on = new H.Convert(on!, Type(method.ContainingType, e)) { Span = At(e) };
            var called = local ? LocalCall(method, [.. arguments], e) : CallOn(method, on, false, [.. arguments], e);
            var (body, locals) = AdapterBody(called, invoke.ReturnsVoid ? null : method.ReturnType, invoke.ReturnsVoid ? null : invoke.ReturnType, e);
            LiftedFunctions.Add(new Function(name, FunctionKind.Static, null, [.. parameters], Type(invoke.ReturnType, e), locals, H.Block.Of(body)) { Span = At(e) });
        }
        return new MakeDelegate(name, receiver, Type(delegateType, e)) { Span = At(e) };
    }

    /// <summary>
    /// A delegate converted by variance to a delegate type whose parameters or result are represented otherwise, a class's
    /// reference as an interface's (`Predicate&lt;ISymbolInternal&gt;` as `Predicate&lt;Symbol&gt;`; TO-DO "M6: Binder: the Platform's
    /// Stages"): null for null, else a delegate of an adapter, lifted beside the method (`variant@`), that takes the delegate
    /// as its target and invokes it with its arguments converted, its result converted back, each as Adapted converts it (a rectangular
    /// array as Expr converts one). Unlike .NET's, it is a new delegate. One whose values would natively be another array, which .NET
    /// shares (`Func&lt;Square[]&gt;` as `Func&lt;IShape[]&gt;`; Unadapted), is refused (TO-DO "Native C#: An Array Whose Elements Change Their
    /// Representation Converted as the Same Array").
    /// </summary>
    Expr VariantDelegate(Expr lowered, INamedTypeSymbol from, INamedTypeSymbol to, SyntaxNode at)
    {
        var (fromInvoke, toInvoke) = (from.DelegateInvokeMethod!, to.DelegateInvokeMethod!);
        if (Unadapted(toInvoke, fromInvoke, at) is { } unadapted)
            return Fail(at, $"an array converted to '{Generically(unadapted)}' by a delegate's variance", lowered);
        var owner = model.GetEnclosingSymbol(at.SpanStart) is IMethodSymbol method ? CSharpFrontend.NameOf(OutermostOf(method)) : ClassName(model.GetEnclosingSymbol(at.SpanStart)!.ContainingType);
        var name = $"{owner}.variant@{at.SpanStart}";
        if (!LiftedFunctions.Any(f => f.Name == name))
        {
            var parameters = new List<Parameter> { new("$source", Type(from, at)) };
            var arguments = new List<Expr>();
            for (int i = 0; i < toInvoke.Parameters.Length; i++)
            {
                var (given, taken) = (toInvoke.Parameters[i], fromInvoke.Parameters[i]);
                parameters.Add(new Parameter($"$a{i}", Type(given.Type, at)) { ByRef = given.RefKind != RefKind.None });
                Expr argument = new ParamRef($"$a{i}") { Span = At(at) };
                arguments.Add(given.RefKind != RefKind.None ? argument : Adapted(argument, given.Type, taken.Type, at)!);
            }
            Expr invoked = new Invoke(new ParamRef("$source") { Span = At(at) }, [.. arguments]) { Span = At(at) };
            var (body, locals) = AdapterBody(invoked, toInvoke.ReturnsVoid ? null : fromInvoke.ReturnType, toInvoke.ReturnsVoid ? null : toInvoke.ReturnType, at);
            LiftedFunctions.Add(new Function(name, FunctionKind.Static, null, [.. parameters], Type(toInvoke.ReturnType, at), locals, H.Block.Of(body)) { Span = At(at) });
        }
        var held = Temporary(from, at);
        return new Sequence([new Assign(new LocalRef(held), lowered) { Span = At(at) }],
            new Conditional(new Binary(BinaryOp.Eq, new LocalRef(held), new Const(null, HType.Null)) { Span = At(at) }, new Const(null, HType.Null),
                new MakeDelegate(name, new LocalRef(held), Type(to, at)) { Span = At(at) }) { Span = At(at) }) { Span = At(at) };
    }

    /// <summary>
    /// a == b of two delegates (TO-DO "Native C#: Delegates Equal by Method and Target"): HNIR's DelegatesEqual, whether they
    /// invoke the same methods on the same targets in the same order, as .NET's Delegate.op_Equality compares them. Of delegate
    /// types, C#'s built-in operator, which converts both to one type; of System.Delegate, natively an object, and of a type
    /// parameter constrained to it or to MulticastDelegate, their operator (Roslyn's built-in one of System.Delegate, or the
    /// type's own), each operand cast to a delegate type (any one: the cast tests only that it is a delegate). Null for any
    /// other comparison, two MulticastDelegate variables' among them, which C# binds to object's reference equality.
    /// </summary>
    Expr? DelegatesCompared(BinaryExpressionSyntax b)
    {
        if (model.GetTypeInfo(b.Left).ConvertedType is { TypeKind: TypeKind.Delegate } && model.GetTypeInfo(b.Right).ConvertedType is { TypeKind: TypeKind.Delegate })
            return new DelegatesEqual(Expr(b.Left), Expr(b.Right)) { Span = At(b) };
        if (model.GetSymbolInfo(b).Symbol is not IMethodSymbol { ContainingType.SpecialType: SpecialType.System_Delegate or SpecialType.System_MulticastDelegate })
            return null;
        var any = new DelegateType([], HType.Void);
        Expr AsDelegate(ExpressionSyntax operand) =>
            new H.Convert(new H.Convert(Expr(operand), HType.Object) { Span = At(operand) }, any) { Span = At(operand) };
        return new DelegatesEqual(AsDelegate(b.Left), AsDelegate(b.Right)) { Span = At(b) };
    }
}
