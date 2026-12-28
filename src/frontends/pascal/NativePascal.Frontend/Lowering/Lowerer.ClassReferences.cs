// Class references, class methods and virtual constructors (TO-DO-PAS "Native Pascal: Classes"; Documents/architecture/
// object-model-v1-draft.md, sections 4.2 to 4.5 and 6). A class reference (TClass, class of T, the type TFoo used as a value)
// is HNIR's class handle, class(C), the class's descriptor, as Delphi's is its VMT: ClassHandle(C) for a class named, ClassOf
// of an object (ClassType), converted unchecked to a handle of a related class, to and from a pointer and an ordinal, compared
// by identity. A class method takes Self, the handle: on a type its class's, on an object the object's class's; a virtual one
// is a class-side virtual function of its class, called through the handle (VirtualCall), by inherited directly. A static
// class method has no Self. A constructor called on a class reference makes an object of the class the handle holds
// (NewThrough), the constructor run through the new object's VMT where it is virtual (Function.Constructs), TObject's
// construction roles around it (Lowerer.Exceptions.cs). A class constructor runs in its unit's initializer, a class destructor
// in its unit's finalizer, in reverse order (Lowerer.ClassConstructors.cs).
// TObject's ClassName, ClassParent, InstanceSize, ClassInfo and ClassType are HNIR's reads of the descriptor (class-name,
// class-parent, instance-size, class-info, class-of): each class's runtime name is Delphi's (ClassDef.RuntimeName), its
// type information its TypeInfo global (ClassDef.TypeInfo), its instance size the bytes the platform allocates for its
// objects, its hidden COM fields included (word -16; the object ABI's, Documents/architecture/object-abi-v1-draft.md,
// section 4), which npas does not compute (Lowerer.ClassLayouts.cs).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>TObject's HNIR class, the root of every class's; null until a class is named.</summary>
    string? rootClass;

    /// <summary>Whether a routine is a class's class method that takes Self, the class reference: not a static one, a class constructor or destructor.</summary>
    static bool TakesClass(RoutineSymbol routine) =>
        ClassOwner(routine) is not null && routine.IsClassMethod && !routine.IsStatic && routine.RoutineKind is not (RoutineKind.Constructor or RoutineKind.Destructor);

    static bool IsClassReferenceType(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.ClassReference;

    /// <summary>The class a name names where it is used as a value (C := TFoo): its class reference's; null for any other expression.</summary>
    TypeSymbol? ClassTypeName(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax or ParenthesizedExpressionSyntax
        && SymbolOf(expression) is TypeSymbol type && IsClassType(type) ? type : null;

    /// <summary>
    /// The class a class reference type's name names after is or as (A is TAK, A as TBK of TBK = class of TB), which dcc64 37.0
    /// takes as its class's (Binder.Operators.cs, ReferencedClass); null for any other expression.
    /// </summary>
    TypeSymbol? ReferencedClassName(ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax or ParenthesizedExpressionSyntax
        && SymbolOf(expression) is TypeSymbol type && TypeRelations.Root(type) is { TypeKind: TypeKind.ClassReference, ElementType: { } referenced }
        && IsClassType(referenced) ? referenced : null;

    /// <summary>A class type's reference, its handle: a use of the class, which runs its class constructor (Lowerer.ClassConstructors.cs).</summary>
    Expr ClassReference(TypeSymbol type, SyntaxNode? at)
    {
        UseType(type);
        // A generic class's instance that its template takes: the template's handle at its type arguments (Lowerer.ClassTemplates.cs).
        var referenced = ClassTypeOf(type, at);
        return new ClassHandle(referenced.Name) { Span = SpanOf(at), TypeArguments = referenced.TypeArguments };
    }

    /// <summary>The type of a class's handles, class(C), a template's class's at its type arguments (Lowerer.ClassTemplates.cs).</summary>
    ClassHandleType HandleType(TypeSymbol type, SyntaxNode? at)
    {
        var referenced = ClassTypeOf(type, at);
        return new ClassHandleType(referenced.Name) { TypeArguments = referenced.TypeArguments };
    }

    /// <summary>An object's class reference (ClassType): its descriptor; a nil object fails as a null reference.</summary>
    static Expr ClassOfObject(Expr instance) => new ClassOf(instance);

    /// <summary>
    /// A class reference held as a pointer (RTTI's instance of a class method, its Data), as the handle of a class: through void*,
    /// as HNIR converts a handle; a value of another type by its bits.
    /// </summary>
    Expr HandleOfPointer(Expr value, HType from, ClassHandleType handle)
    {
        if (from is not PointerType) return Reinterpret(value, from, handle);
        return new H.Convert(from == VoidPointer ? value : new H.Convert(value, VoidPointer), handle);
    }

    /// <summary>
    /// A class reference as another type (Coerce): as a reference of a related class as it is, of another class and as a pointer
    /// through void*, as an ordinal or a Boolean through a pointer, as an object by its bits, as Delphi's typecasts of a class
    /// reference take its VMT's address; a pointer, nil, an ordinal or an object as a class reference likewise.
    /// </summary>
    Expr HandleConversion(Expr value, HType from, HType to, SyntaxNode at)
    {
        switch (from, to)
        {
            case (ClassHandleType a, ClassHandleType b):
                return DerivesFromClass(a.Class, b.Class) || DerivesFromClass(b.Class, a.Class) ? new H.Convert(value, to) : new H.Convert(new H.Convert(value, VoidPointer), to);
            case (NullType, ClassHandleType):
                return new H.Convert(value, to);
            case (ClassHandleType, PointerType):
                return to == VoidPointer ? new H.Convert(value, to) : new H.Convert(new H.Convert(value, VoidPointer), to);
            case (PointerType, ClassHandleType):
                return new H.Convert(from == VoidPointer ? value : new H.Convert(value, VoidPointer), to);
            case (ClassHandleType, _) when to.IsInteger || to == HType.Bool:
                return Coerce(new H.Convert(value, VoidPointer), VoidPointer, to, at);
            case (_, ClassHandleType) when from.IsInteger || from == HType.Bool:
                return new H.Convert(Coerce(value, from, VoidPointer, at), to);
            case (ClassHandleType, ClassType) or (ClassType, ClassHandleType):
                return Reinterpret(value, from, to);
            default:
                return Refused(at, $"a conversion from {from} to {to}");
        }
    }

    /// <summary>
    /// = or &lt;&gt; of class references (Lowerer.Operators.cs' Comparison): two handles, or a handle and nil, by identity, as HNIR
    /// compares handles of any classes; beside anything else, both as pointers.
    /// </summary>
    Expr HandleComparison(BinaryOp identity, BinaryExpressionSyntax binary)
    {
        HType TypeOfSide(ExpressionSyntax side) => ClassTypeName(side) is { } named ? HandleType(named, side) : Lower(TypeOf(side), side);
        var (leftType, rightType) = (TypeOfSide(binary.Left), TypeOfSide(binary.Right));
        var (left, right) = (LowerExpression(binary.Left), LowerExpression(binary.Right));
        if (leftType is ClassHandleType or NullType && rightType is ClassHandleType or NullType) return new Binary(identity, left, right) { Span = SpanOf(binary) };
        return new Binary(identity, Coerce(left, leftType, VoidPointer, binary.Left), Coerce(right, rightType, VoidPointer, binary.Right)) { Span = SpanOf(binary) };
    }

    /// <summary>Whether an HNIR class of the lowering's is another or derives from it.</summary>
    bool DerivesFromClass(string derived, string ancestor)
    {
        for (string? current = derived; current is not null; current = classDefinitions.TryGetValue(current, out var definition) ? definition.Base : null)
            if (current == ancestor) return true;
        return false;
    }

    /// <summary>
    /// The class reference a class method or a constructor is called on: TFoo's for TFoo.M, C for C.M, an object's class's
    /// for Obj.M, a template's value's of a type parameter too; for a bare name Self in a class method, Self's class in a method.
    /// Null where there is none.
    /// </summary>
    Expr? ClassReferenceOf(SyntaxNode target)
    {
        if (target is MemberAccessExpressionSyntax member)
        {
            if (SymbolOf(member.Expression) is TypeSymbol type) return IsClassType(type) ? ClassReference(type, member) : null;
            var instanceType = TypeOf(member.Expression);
            if (IsClassReferenceType(instanceType)) return LowerExpression(member.Expression);
            // A template's value of a type parameter of the class constraint: its object's class, as its constraint's (Lowerer.Templates.cs).
            if (ConstraintClass(instanceType) is { } constraint) return ClassOfObject(ConstrainedObject(member.Expression, constraint));
            // C#'s System.Object's value, HNIR's object slot, as the root's class (Lowerer.CSharp.cs).
            if (IsClassType(instanceType) && TypeRelations.Root(instanceType!).IsValuesRoot)
                return ClassOfObject(new H.Convert(LowerExpression(member.Expression), new ClassType(ValuesRootClass)) { Span = SpanOf(member) });
            if (IsClassType(instanceType)) return ClassOfObject(LowerExpression(member.Expression));
            return null;
        }
        // A with statement's object's (Lowerer.With.cs).
        if (WithObjectOf(target) is { } with)
            return with.Kind switch
            {
                WithKind.Object => WithInstance(with, target) is { } instance ? ClassOfObject(instance) : null,
                WithKind.ClassReference or WithKind.Type => WithInstance(with, target),
                _ => null,
            };
        if (SelfRef(target) is { } self) return current.SelfIsClass ? self : ClassOfObject(self);
        // A static class method, class constructor or class destructor (and nested/anonymous routines inside one) has no Self:
        // a bare class method is called on the declaring class's reference (or a class helper's extended class's).
        if (MethodType() is { } method)
        {
            var owner = TypeRelations.Root(method) is { TypeKind: TypeKind.Helper, ElementType: { } extended } ? extended : method;
            if (IsClassType(owner)) return ClassReference(owner, target);
        }
        return null;
    }

    /// <summary>
    /// The class reference an enclosing class's class method named bare in a nested type's method is called on (CM of TOuter in a
    /// method of TOuter.TInner, the binder's TypeScope): the enclosing class's, which declares or inherits it, as dcc64 37.0
    /// calls it (TO-DO-PAS "Compile VCL: The VCL's Errors in npas's Binding", its probes); null for any other call.
    /// </summary>
    Expr? EnclosingClassReference(RoutineSymbol routine, SyntaxNode target)
    {
        if (target is not (IdentifierNameSyntax or GenericNameSyntax) || WithObjectOf(target) is not null) return null;
        if (ClassOwner(routine) is not { } owner || MethodType() is not { } method || TypeRelations.DescendsFrom(TypeRelations.Root(method), owner))
            return null;
        for (Symbol? container = method.Container; container is TypeSymbol enclosing; container = enclosing.Container)
            if (IsClassType(enclosing) && TypeRelations.DescendsFrom(TypeRelations.Root(enclosing), owner)) return ClassReference(enclosing, target);
        return null;
    }

    /// <summary>A class method's call on a class reference; through the handle's class side for a virtual one, unless by inherited.</summary>
    Expr ClassMethodCall(RoutineSymbol routine, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var target = at is InvocationExpressionSyntax invocation ? invocation.Expression : at;
        if ((EnclosingClassReference(routine, target) ?? ClassReferenceOf(target)) is not { } reference)
            return Refused(at, "a class method without the class it is called on");
        var self = new H.Convert(reference, HandleType(ClassOwner(routine)!, at));
        // A class service of System.Object's view on a C# class's reference (Lowerer.CSharp.cs).
        if (ObjectServiceOf(routine) is { } service) return ObjectClassServiceCall(service, self, arguments, at);
        // An inline class method's expanded copy where dcc64 37.0 expands the call (Lowerer.InlineCalls.cs' CalledFunction).
        var function = CalledFunction(routine, at);
        // A template's instance: the template's call with the instance's type arguments (Lowerer.Templates.cs).
        return IsVirtualMethod(routine) && target is not InheritedExpressionSyntax
            ? new VirtualCall(function, arguments.Insert(0, self)) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(routine, at) }
            : new H.Call(function, arguments.Insert(0, self)) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(routine, at) };
    }

    /// <summary>
    /// A constructor called on a class reference (C.Create, or Create in a class method): HNIR's NewThrough, an object of the class
    /// the handle holds made by its allocator, the constructor run on it (through its VMT where virtual), TObject's construction
    /// roles around it; a nil reference fails as a null reference before anything is made.
    /// </summary>
    Expr NewObjectOf(Expr reference, RoutineSymbol constructor, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        Expr made = new NewThrough(reference, ConstructorFunction(constructor), arguments) { Span = SpanOf(at) };
        return at is ExpressionSyntax expression && TypeOf(expression) is { } madeType && IsClassType(madeType)
            ? new H.Convert(made, Lower(madeType, at)) : made;
    }

    /// <summary>FreeAndNil(X): X set to nil, then the object it held freed (TObject.Free), as Delphi 10.4's does.</summary>
    Expr FreeAndNil(ExpressionSyntax argument, SyntaxNode at)
    {
        if (!IsPlace(argument) || !IsClassType(TypeOf(argument))) return Refused(at, "FreeAndNil of anything but a variable holding an object");
        var objectType = ObjectMethod("Free").Container as TypeSymbol ?? throw new InvalidOperationException("TObject");
        var kept = new LocalRef(Temporary("object", Lower(objectType, at)));
        var place = Place(argument);
        return new Sequence(
        [
            new Assign(kept, new H.Convert(place, Lower(objectType, at))),
            new Assign(Place(argument), new H.Convert(NullConstant, Lower(TypeOf(argument), argument))),
            new ExprStmt(new H.Call(FunctionOf(ObjectMethod("Free")), [kept])),
        ], Int(0));
    }
}
