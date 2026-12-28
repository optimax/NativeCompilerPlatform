// A method reference (reference to) and an interface (TO-DO-PAS "Native Pascal: A Reference-to Value's Variant Holding the
// Reference Itself"). Delphi's method reference is an interface, which a variant holds as it is and a typecast TRef(I) reads
// back. npas's is the platform's counted delegate, no interface, so System's _IntfFromRef gives the IInterface of an object
// that holds the reference, one object for each delegate while interfaces refer to it, so that two variants of one
// reference hold one interface, as Delphi's do (Lowerer.Variants.cs' ToVariant, through System.Variants' _VarFromRef); and
// System's _RefFromIntf gives the reference such an interface holds, nil for nil and for an interface no reference gave,
// where Delphi's cast reads any interface as a reference. A reference no name reads given to an IInterface (I := PR^,
// I := GetRI, IInterface(PR^)) is that interface too (TO-DO-PAS "Native Pascal: IInterface From a Reference-to Value"), and
// one cast to another interface the same object with a table of its own, whose first method calls the reference (TO-DO-PAS
// "Native Pascal: An Interface Other Than IInterface From a Reference-to Value").
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// TRef(I) of an interface I and a method reference type TRef: the reference System's _RefFromIntf finds I holds, as
    /// its bits, read without counting it, as Delphi's cast reads it and ReferenceOrdinalTypecast reads TRef(P) (an
    /// assignment of it counts it as any); nil for nil and for an interface no reference gave. Null for any other typecast.
    /// </summary>
    Expr? ReferenceOfInterface(ExpressionSyntax argument, TypeSymbol target, SyntaxNode at)
    {
        // TRI(O) of an object whose class implements TRI: the object's interface of the type (ReferenceOfObject).
        if (ReferenceOfObject(argument, target) is { } ofObject) return ofObject;
        if (TypeRelations.Root(target) is not { TypeKind: TypeKind.Procedural, IsReference: true } || !IsInterfaceType(TypeOf(argument))) return null;
        var bits = new H.Call(SystemFunction("_RefFromIntf"), [LowerTo(argument, IInterfaceType)]) { Span = SpanOf(at) };
        return Reinterpret(bits, DataPointer, Lower(target, at));
    }

    /// <summary>
    /// A method reference no name reads as an IInterface, IUnknown (I := PR^, I := GetRI, Take(PR^), IInterface(PR^)), as
    /// dcc64 37.0 takes it: System's _IntfFromRef of its bits, the interface a variant of the reference holds too, nil for
    /// nil. Cast to another Native Pascal interface (IFoo(PR^)), which dcc64 reads as the reference's own interface whatever
    /// it is, so that the interface's first method after IInterface's (Delphi's slot 3) calls the reference (TO-DO-PAS
    /// "Native Pascal: An Interface Other Than IInterface From a Reference-to Value"): the same object, which System's
    /// _IntfFromRefOf makes of the interface's class of references (ReferenceInterfaceClass) where the reference has none
    /// yet, with that class's table of the interface, held by a temporary the statement releases. So two casts of one
    /// reference and its IInterface are one object, nil for nil, and QueryInterface and Supports answer as the object's
    /// class, which lists IInterface alone, as dcc64's reference does. Null for any other conversion.
    /// </summary>
    Expr? InterfaceOfReference(Expr value, TypeSymbol? from, HType to, SyntaxNode at)
    {
        if (from is null || TypeRelations.Root(from) is not { TypeKind: TypeKind.Procedural, IsReference: true } reference || to is not InterfaceType target) return null;
        var unknown = Lower(IInterfaceType, at);
        if (to == unknown) return new H.Call(SystemFunction("_IntfFromRef"), [ReferenceBits(value, Lower(from, at), at)]) { Span = SpanOf(at) };
        if (comNames.Contains(target.Name) || InterfaceSymbolNamed(target.Name) is not { } listed) return null;
        if (ReferenceInterfaceClass(reference, listed, at) is not { } holder) return Int(0);
        var held = new LocalRef(StatementTemporary("interface", unknown));
        var handle = Coerce(new ClassHandle(holder), new ClassHandleType(holder), HandleType(SystemTypeSymbol("_TRefHolder"), at), at);
        var objectType = Lower(ObjectType, at);
        return new Sequence([new Assign(held, new H.Call(SystemFunction("_IntfFromRefOf"), [ReferenceBits(value, Lower(from, at), at), handle])) { Span = SpanOf(at) }],
            new H.Convert(Reinterpret(new H.Convert(held, objectType), objectType, new ClassType(holder)), to) { Span = SpanOf(at) });
    }

    /// <summary>The interface an HNIR interface's name is of, as InterfaceOf named it; null for one it did not name.</summary>
    TypeSymbol? InterfaceSymbolNamed(string name)
    {
        foreach (var named in interfaceNames)
            if (named.Value == name) return named.Key;
        return null;
    }

    /// <summary>The classes of references by the interfaces they give a reference as (ReferenceInterfaceClass).</summary>
    readonly Dictionary<string, string> referenceInterfaceClasses = new(StringComparer.Ordinal);

    /// <summary>
    /// The class of references as an interface other than IInterface (InterfaceOfReference), defined once for each interface:
    /// derived from System's _TRefHolder, without fields of its own, so that any object that holds a reference has its layout;
    /// it lists a hidden interface without a GUID or methods whose base is the interface ($refintf.IFoo.$intf), so that it
    /// implements the interface, whose GUID its descriptor's table does not hold (as System's _IComIInterface; the object
    /// model draft's section 4.7). IInterface's methods are the holder's own; the interface's first method after them, in
    /// Delphi's order of its table, its ancestors' first, calls the reference the holder keeps (its Key), with its arguments;
    /// its others, which Delphi's table has nothing of, an abstract method's error. Null, refused, where the first method's
    /// parameters and result are not the reference's, which Delphi would call as they are. Its table has the slot of the
    /// holder's IInterface (ClassDef.Slots), so that the interface compares equal with the reference's IInterface, as dcc64
    /// 37.0's cast is the same pointer (TO-DO-PAS "Native Pascal: A COM Reference Compared With Its IInterface as dcc64's").
    /// </summary>
    string? ReferenceInterfaceClass(TypeSymbol reference, TypeSymbol listed, SyntaxNode at)
    {
        var interfaceName = InterfaceOf(listed, at);
        if (referenceInterfaceClasses.TryGetValue(interfaceName, out var made)) return made;
        var unknown = TypeRelations.Root(IInterfaceType);
        var chain = new List<TypeSymbol>();
        for (TypeSymbol? current = TypeRelations.Root(listed); current is not null && current != unknown && chain.Count < 64;
             current = current.BaseType is { } parent ? TypeRelations.Root(parent) : null)
            chain.Insert(0, current);
        var methods = new List<RoutineSymbol>();
        foreach (var declaring in chain)
            foreach (var symbol in declaring.Members?.Symbols ?? [])
                if (symbol is RoutineSymbol { Arity: 0 } method) methods.Add(method);
        if (methods.Count > 0 && reference.Signature is { } signature && !TypeRelations.SameSignature(methods[0], signature))
        {
            Refuse(at, $"{listed.Name}'s {methods[0].Name} called as a reference of other parameters or result");
            return null;
        }
        var name = "$refintf." + interfaceName;
        var hidden = name + ".$intf";
        var holder = TypeRelations.Root(SystemTypeSymbol("_TRefHolder"));
        var holderName = ClassOf(holder, at);
        interfaceDefs.Add(new InterfaceDef(hidden, [])
        {
            Bases = [new InterfaceType(interfaceName)],
            Counted = true,
            Retain = InterfaceMethodName(unknown, "_AddRef"),
            Release = InterfaceMethodName(unknown, "_Release"),
        });
        var implementations = ImmutableArray.CreateBuilder<Implementation>();
        implementations.AddRange(ImplementationsOf(holder, at).Implementations.Where(implementation => implementation.Via is null));
        var referenceType = Lower(reference, at);
        for (int i = 0; i < methods.Count; i++)
        {
            var method = functionNames[methods[i]];
            var signatureOf = interfaceMethods[method];
            var parameters = signatureOf.Parameters.RemoveAt(0).Insert(0, new Parameter("Self", new ClassType(name)));
            H.Block body;
            if (i == 0)
            {
                var key = holder.Members?.Find("Key")?.OfType<FieldSymbol>().FirstOrDefault();
                if (key is null) return null;
                Expr bits = ClassFieldOf(new H.Convert(new ParamRef("Self"), new ClassType(holderName)), holder, key, at);
                var call = new Invoke(new Deref(new H.Convert(new AddressOf(bits), new PointerType(referenceType))),
                    [.. parameters.Skip(1).Select(parameter => (Expr)new ParamRef(parameter.Name))]) { Span = SpanOf(at) };
                body = signatureOf.Return == HType.Void ? H.Block.Of(new ExprStmt(call)) : H.Block.Of(new Return(call));
            }
            else
            {
                var stop = new ExprStmt(new H.Call(AbstractErrorFunction(), []));
                body = signatureOf.Return == HType.Void ? H.Block.Of(stop) : H.Block.Of(stop, new Return(new Default(signatureOf.Return)));
            }
            var function = name + "." + method;
            functions.Add(new Function(function, FunctionKind.Instance, name, parameters, signatureOf.Return, [], body) { Span = SpanOf(at) });
            implementations.Add(new Implementation(method, function));
        }
        var slot = InheritedSlot(holderName, InterfaceOf(unknown, at));
        classes.Add(new ClassDef(name, holderName, [], [hidden])
        {
            Span = SpanOf(at), Implementations = implementations.ToImmutable(),
            Slots = slot == 0 ? ImmutableArray<InterfaceSlot>.Empty : ImmutableArray.Create(new InterfaceSlot(hidden, slot)),
        });
        referenceInterfaceClasses[interfaceName] = name;
        return name;
    }

    /// <summary>
    /// A method reference's bits as a pointer, which System's _IntfFromRef and System.Variants' _VarFromRef take: read where
    /// it is; a call's result in the hidden local that keeps it until the routine ends (KeptResult), as Delphi keeps one given
    /// to a variant, an argument, a field or an element; any other value, a call's result a local variable takes as it is
    /// (I := GetRI(), DirectResult) among them, through a temporary the statement releases, as Delphi gives the call the
    /// interface variable's own place.
    /// </summary>
    Expr ReferenceBits(Expr value, HType type, SyntaxNode at)
    {
        if (IsHnirPlace(value)) return new Deref(new H.Convert(new AddressOf(value), new PointerType(DataPointer))) { Span = SpanOf(at) };
        if (AsKeptResult(value) is not null) return Reinterpret(value, type, DataPointer);
        var held = new LocalRef(StatementTemporary("reference", type));
        return new Sequence([new Assign(held, value) { Span = SpanOf(at) }], new Deref(new H.Convert(new AddressOf(held), new PointerType(DataPointer))));
    }

    /// <summary>
    /// An object of a class that implements a reference to type given to it (R := O, Result := TFoo.Create, Take(O), TRI(O)), as
    /// dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A Class Implementing a Reference-to Type Given to It"): Delphi's the object's
    /// interface of the type, which a call calls the class's Invoke through and which keeps the object alive. npas's reference is
    /// the platform's delegate: one of the Invoke of an object of the type's class of objects (ReferenceObjectClass), counted,
    /// which holds the object's interface of the type (InterfaceOf's, which the class implements as any interface), counting the
    /// object while the delegate lives; nil for a nil object. Borrowed, given to a const parameter, the object is held uncounted,
    /// as Delphi passes the interface without counting it. Null where the value is no such object or the type no reference to type.
    /// </summary>
    Expr? ReferenceOfObject(ExpressionSyntax expression, TypeSymbol? target, bool borrowed = false)
    {
        if (target is null || TypeRelations.Root(target) is not { TypeKind: TypeKind.Procedural, IsReference: true } reference
            || TypeOf(expression) is not { } from || TypeRelations.Root(from) is not { TypeKind: TypeKind.Class } objectClass
            || !TypeRelations.Implements(objectClass, reference))
            return null;
        var interfaceType = new InterfaceType(InterfaceOf(reference, expression));
        var delegateType = Lower(reference, expression);
        var objectType = Lower(objectClass, expression);
        var holder = ReferenceObjectClass(reference, borrowed, expression);
        HType heldType = borrowed ? Lower(ObjectType, expression) : interfaceType;
        // A generic procedural type's delegate, whose const parameters of its type parameter the platform passes in place where in
        // memory (Lowerer.Procedural.cs' DelegateOfSignature), where it passes one otherwise than the class's Invoke takes it: of
        // the holder's Invoke's own delegate, through an adapter (Win64Adapted).
        var invoke = interfaceMethods[functionNames[TypeRelations.ReferenceInvoke(reference)!]];
        var own = new DelegateType([.. invoke.Parameters.Skip(1).Select(parameter => parameter.Type)], invoke.Return)
        {
            ByRef = invoke.Parameters.Skip(1).Any(parameter => parameter.ByRef) ? [.. invoke.Parameters.Skip(1).Select(parameter => parameter.ByRef)] : [],
        };
        bool adapted = delegateType is DelegateType flagged && IsInPlaceDelegate(flagged) && !InPlaceAlike(own, flagged);
        return OnceOrRead(LowerExpression(expression), objectType, made => new Conditional(new Binary(BinaryOp.Eq, made, NullConstant),
            new H.Convert(NullConstant, delegateType),
            adapted ? Win64Adapted(new MakeDelegate(holder + ".Invoke", new New(holder, holder + ".$new", [new H.Convert(made, heldType)]), own), own, delegateType, SpanOf(expression))
                : new MakeDelegate(holder + ".Invoke", new New(holder, holder + ".$new", [new H.Convert(made, heldType)]), delegateType)) { Span = SpanOf(expression) });
    }

    /// <summary>The classes of objects given to reference to types, by name (ReferenceObjectClass).</summary>
    readonly HashSet<string> referenceObjectClasses = new(StringComparer.Ordinal);

    /// <summary>
    /// The class of objects given to a reference to type (ReferenceOfObject), defined once for each type, and once more for those
    /// given borrowed: a counted class, an anonymous method's frame's kind (Lowerer.Closures.cs' FrameRoot), of one field, the
    /// object's interface of the type (held), or the object as a TObject where borrowed, which the platform does not count; its
    /// constructor stores it, and its Invoke calls the interface's Invoke with its arguments, the object converted to the
    /// interface where borrowed.
    /// </summary>
    string ReferenceObjectClass(TypeSymbol reference, bool borrowed, SyntaxNode at)
    {
        var interfaceName = InterfaceOf(reference, at);
        var name = "$refobj." + interfaceName + (borrowed ? ".$borrowed" : "");
        if (!referenceObjectClasses.Add(name)) return name;
        if (!frameRootDefined)
        {
            frameRootDefined = true;
            classes.Add(new ClassDef(FrameRoot, null, [], []));
        }
        var interfaceType = new InterfaceType(interfaceName);
        HType heldType = borrowed ? Lower(ObjectType, at) : interfaceType;
        classes.Add(new ClassDef(name, FrameRoot, [new Field("held", heldType)], []) { Counted = true, Span = SpanOf(at) });
        functions.Add(new Function(name + ".$new", FunctionKind.Constructor, name, [new Parameter("Self", new ClassType(name)), new Parameter("Held", heldType)], HType.Void, [],
            H.Block.Of(new Assign(new FieldRef(new ParamRef("Self"), name, "held"), new ParamRef("Held")))) { Span = SpanOf(at) });
        var invoke = functionNames[TypeRelations.ReferenceInvoke(reference)!];
        var signature = interfaceMethods[invoke];
        var parameters = signature.Parameters.RemoveAt(0).Insert(0, new Parameter("Self", new ClassType(name)));
        Expr receiver = new FieldRef(new ParamRef("Self"), name, "held");
        if (borrowed) receiver = new H.Convert(receiver, interfaceType);
        var call = new VirtualCall(invoke, [receiver, .. parameters.Skip(1).Select(parameter => (Expr)new ParamRef(parameter.Name))]) { Span = SpanOf(at) };
        var body = signature.Return == HType.Void ? H.Block.Of(new ExprStmt(call)) : H.Block.Of(new Return(call));
        functions.Add(new Function(name + ".Invoke", FunctionKind.Instance, name, parameters, signature.Return, [], body) { Span = SpanOf(at) });
        return name;
    }
}
