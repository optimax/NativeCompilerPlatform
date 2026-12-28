// Method pointers as Delphi's TMethod (TO-DO-PAS "Native Pascal: Method Pointers as TMethod and Published Methods by Name",
// "Platform: A Delegate's Code"), as dcc64 37.0 treats them. A method pointer is an HNIR delegate; its two parts are HNIR's
// DelegateCode and DelegateTarget, and a delegate made of them is DelegateOf (the capability delegates.parts). TMethod(E)
// is a TMethod of E's code and object (a class method's: its class reference, Delphi's class); a TMethod typecast to a
// method pointer's type, TNotifyEvent(M), a delegate that calls M.Code on M.Data, nil where M.Code is nil, as Delphi's
// Assigned tests the code; where M.Code is the address of a routine that the platform's convention would not pass its
// parameters as its address takes them, the delegate calls the function recorded for it, and its code read back is the
// routine's address again (System's _MethodCode and _RoutineCode; Lowerer.RoutineAddresses.cs' MethodTwin; TO-DO-PAS
// "Native Pascal: A TMethod's Code Given a Routine's Address Through a Pointer"). @E of a method pointer is its code, so that @E = @F compares the code alone, as dcc64 does (two
// objects' handlers of one method are equal); @TFoo.Method is the method's code (HNIR's FunctionCode), a virtual method's
// own, which a published method's MethodAddress gives too (ClassMethods, filled in $init with the class's information).
// TypInfo's GetMethodProp and SetMethodProp read and write a published event as a TMethod (PropertyAccess, Lowerer.Rtti.cs).
// A method pointer type of a generic procedural type whose const parameter the platform's rule passes otherwise than a method
// takes it holds its methods through the type's adapter, whose TMethod is the method's code and object and which a TMethod is
// made through (AdaptedMethod; TO-DO-PAS "Native Pascal: A Method Pointer of a Generic Procedural Type Built From a TMethod
// Called as Its Method Takes Its Parameters").
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>Whether the module's HNIR has a delegate's parts (the capability delegates.parts).</summary>
    bool usesDelegateParts;

    static readonly HType CodePointer = new PointerType(HType.Void);

    /// <summary>Whether a type is a method pointer's (procedure of object), not a plain procedural type's or a reference to a routine.</summary>
    static bool IsMethodPointerType(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Procedural, IsMethodPointer: true, IsReference: false };

    /// <summary>System's TMethod and its fields.</summary>
    TypeSymbol MethodRecord => SystemTypeSymbol("TMethod");
    FieldSymbol MethodField(string name) => (MethodRecord.Members?.Find(name) ?? []).OfType<FieldSymbol>().First();

    /// <summary>
    /// A method pointer as a TMethod and back, Coerce's of HNIR's types alone; null for other conversions. A typecast, which
    /// knows the method pointer's type, is MethodPointerTypecast's.
    /// </summary>
    Expr? MethodPointerConversion(Expr value, HType from, HType to, SyntaxNode at)
    {
        if (from is DelegateType && to is StructType && to == Lower(MethodRecord, at)) return MethodOfDelegate(value, from, null, at);
        if (from is StructType && to is DelegateType && from == Lower(MethodRecord, at)) return DelegateOfMethod(value, to, null, at);
        return null;
    }

    /// <summary>
    /// TMethod(E) of a method pointer and TNotifyEvent(M) of a TMethod, a typecast's (Lowerer.Names.cs' Invocation), by the
    /// method pointer's type (AdaptedMethod); null for any other typecast.
    /// </summary>
    Expr? MethodPointerTypecast(ExpressionSyntax argument, TypeSymbol type, SyntaxNode at)
    {
        if (TypeOf(argument) is not { } from) return null;
        bool IsMethodRecord(TypeSymbol record) => TypeRelations.Root(record) == TypeRelations.Root(MethodRecord);
        if (IsMethodPointerType(from) && IsMethodRecord(type)) return MethodOfDelegate(LowerExpression(argument), Lower(from, at), from, at);
        if (IsMethodRecord(from) && IsMethodPointerType(type)) return DelegateOfMethod(LowerExpression(argument), Lower(type, at), type, at);
        return null;
    }

    /// <summary>
    /// Of a method pointer type of a generic procedural type (TOrderMethod&lt;TPair&gt;) whose const parameter of its type
    /// parameter the platform's rule passes otherwise than a method of the frontend's own passing takes it (a record of 8
    /// bytes, a value where the method takes the caller's variable; Lowerer.Procedural.cs' InPlaceAlike; TO-DO-PAS "Native
    /// Pascal: A Method Pointer of a Generic Procedural Type Built From a TMethod Called as Its Method Takes Its Parameters"):
    /// the delegate of the type's signature as such a method takes it (DelegateOfSignature as declared). Every method pointer
    /// of the type is an adapter of the type bound to a delegate of that kind (Lowerer.Procedural.cs' Win64Adapted: a method on
    /// its object, a value of another type), whose code and object are its TMethod's, as dcc64 37.0 gives them (MethodDelegate),
    /// and a TMethod is made one so (DelegateOfMethod). Null for any other type, one of a template's type parameters too,
    /// whose method pointers hold the methods' own delegates, the template's arguments being those the rule passes as a method
    /// takes them (Lowerer.Templates.cs' codedParameters, RuleAgrees; TO-DO-PAS "Native Pascal: Template Routines With a const T
    /// Parameter as Procedural Values, and Their Code in Templates").
    /// </summary>
    DelegateType? AdaptedMethod(TypeSymbol? procedural, HType delegateType, SyntaxNode at)
    {
        if (!IsMethodPointerType(procedural) || template is not null && MadeOfTypeParameter(procedural!, 0) || delegateType is not DelegateType type
            || !IsInPlaceDelegate(type) || TypeRelations.Root(procedural!).Signature is not { } signature)
            return null;
        var own = DelegateOfSignature(signature, at, asDeclared: true);
        return InPlaceAlike(own, type) || !InPlaceAdaptable(own, type) ? null : own;
    }

    /// <summary>
    /// The delegate whose code and object a method pointer's TMethod and @ give: of an adapted type (AdaptedMethod) the
    /// delegate its adapter is bound to, the adapter's target (HNIR's DelegateTarget, null for nil) read as that delegate; else
    /// the method pointer itself.
    /// </summary>
    Expr MethodDelegate(Expr made, HType delegateType, TypeSymbol? procedural, SyntaxNode at) =>
        AdaptedMethod(procedural, delegateType, at) is { } own ? Reinterpret(new DelegateTarget(made) { Span = SpanOf(at) }, CodePointer, own) : made;

    /// <summary>
    /// A delegate's code as a TMethod's code or a Pointer: the routine's address (its thunk) where the code is the function a
    /// method pointer calls for it (System's _RoutineCode; Lowerer.RoutineAddresses.cs' MethodTwin), else the code itself.
    /// </summary>
    Expr RoutineCodeOf(Expr made, SyntaxNode at) => SystemCall("_RoutineCode", new DelegateCode(made) { Span = SpanOf(at) });

    /// <summary>
    /// A delegate's code and target as a TMethod, in a temporary: of a method pointer of an adapted type (procedural, where
    /// known; AdaptedMethod) the code and object of the delegate its adapter calls (MethodDelegate), as dcc64 37.0 gives them.
    /// </summary>
    Expr MethodOfDelegate(Expr value, HType delegateType, TypeSymbol? procedural, SyntaxNode at)
    {
        usesDelegateParts = true;
        var record = MethodRecord;
        var method = new LocalRef(Temporary("method", Lower(record, at)));
        var own = AdaptedMethod(procedural, delegateType, at);
        return OnceOrRead(value, delegateType, made => Once(MethodDelegate(made, delegateType, procedural, at), own ?? delegateType, held => new Sequence([
            new Assign(FieldOf(method, record, MethodField("Code"), at), RoutineCodeOf(held, at)),
            new Assign(FieldOf(method, record, MethodField("Data"), at), new DelegateTarget(held) { Span = SpanOf(at) })], method)));
    }

    /// <summary>
    /// A TMethod as a delegate of the type that calls its code on its object, nil where its code is nil: for a routine's
    /// address the function of the method pointer's convention that calls the routine where there is one (System's
    /// _MethodCode; Lowerer.RoutineAddresses.cs' MethodTwin), else the code itself. Of an adapted type (procedural, where known;
    /// AdaptedMethod), whose parameter the platform's rule passes otherwise than the method takes it: a delegate of the method's
    /// own passing made of them, called through the type's adapter (Lowerer.Procedural.cs' Win64Adapted), as a method named
    /// on its object is, nil where the code is nil.
    /// </summary>
    Expr DelegateOfMethod(Expr value, HType delegateType, TypeSymbol? procedural, SyntaxNode at)
    {
        usesDelegateParts = true;
        var record = MethodRecord;
        var own = AdaptedMethod(procedural, delegateType, at);
        var span = SpanOf(at);
        return OnceOrRead(value, Lower(record, at), method =>
        {
            Expr code = FieldOf(method, record, MethodField("Code"), at);
            var made = new DelegateOf(SystemCall("_MethodCode", code), FieldOf(method, record, MethodField("Data"), at), own ?? delegateType) { Span = span };
            if (own is null) return made;
            return new Conditional(new Binary(BinaryOp.Eq, code, NullConstant) { Span = span }, new H.Convert(NullConstant, delegateType),
                Win64Adapted(made, own, delegateType, span)) { Span = span };
        });
    }

    /// <summary>
    /// TMethod(E).Code := P, TMethod(E).Data := O and TMethod(E) := M of a method pointer variable, field or element E, as
    /// dcc64 37.0 writes that half of E or all of it (TO-DO-PAS "Native Pascal: A Field of a Method Pointer's TMethod
    /// Typecast Assigned"): E's place taken once, E read as a TMethod in a temporary (MethodOfDelegate), the half written,
    /// and E made again of the TMethod (DelegateOfMethod), nil where its code is nil; false for any other assignment.
    /// </summary>
    bool WriteMethodHalf(AssignmentStatementSyntax assignment, ImmutableArray<Stmt>.Builder into)
    {
        var target = WithoutParentheses(assignment.Target);
        var access = target as MemberAccessExpressionSyntax;
        if (WithoutParentheses(access?.Expression ?? target) is not InvocationExpressionSyntax { Arguments.Arguments: [var only] } cast
            || SymbolOf(cast.Expression) is not TypeSymbol castType || TypeRelations.Root(castType) != TypeRelations.Root(MethodRecord)
            || WithoutParentheses(only.Expression) is not { } held || !IsMethodPointerType(TypeOf(held)) || !IsPlace(held))
            return false;
        var record = MethodRecord;
        var procedural = TypeOf(held)!;
        var delegateType = Lower(procedural, held);
        var address = new LocalRef(Temporary("event", new PointerType(delegateType)));
        into.Add(new Assign(address, new AddressOf(Place(held))) { Span = SpanOf(assignment) });
        var heldPlace = new Deref(address);
        var method = new LocalRef(Temporary("method", Lower(record, assignment)));
        if (access is null)
            into.Add(new Assign(method, LowerTo(assignment.Value, record)) { Span = SpanOf(assignment) });
        else
        {
            if (SymbolOf(access.Name) is not FieldSymbol field) return false;
            into.Add(new Assign(method, MethodOfDelegate(heldPlace, delegateType, procedural, assignment)) { Span = SpanOf(assignment) });
            into.Add(new Assign(FieldOf(method, record, field, assignment), LowerTo(assignment.Value, field.Type!)) { Span = SpanOf(assignment) });
        }
        into.Add(new Assign(heldPlace, DelegateOfMethod(method, delegateType, procedural, assignment)) { Span = SpanOf(assignment) });
        return true;
    }

    /// <summary>
    /// @E of a method pointer: its code, of the type the binder gives the address, an adapted type's its method's
    /// (MethodDelegate); of a plain procedural value the code it holds, Delphi's address of its routine (Lowerer.Procedural.cs'
    /// PlainCode); refused for a reference to a routine, whose @ is its variable's address (Lowerer.Places.cs).
    /// </summary>
    Expr ProceduralAddress(ExpressionSyntax operand, SyntaxNode at, TypeSymbol? addressType)
    {
        // @R.Hook of a field of a procedural type of native code: the code it holds (Lowerer.CodePointers.cs).
        if (CodeOf(operand) is { } code) return AsAddressType(code, addressType, at);
        if (IsPlainProcedural(TypeOf(operand)))
            return AsAddressType(PlainCode(LowerExpression(operand), Lower(TypeOf(operand), operand), at), addressType, at);
        if (!IsMethodPointerType(TypeOf(operand))) return Refused(at, "the address of a procedural value that is not a method pointer");
        usesDelegateParts = true;
        var held = MethodDelegate(LowerExpression(operand), Lower(TypeOf(operand), operand), TypeOf(operand), at);
        return AsAddressType(RoutineCodeOf(held, at), addressType, at);
    }

    /// <summary>
    /// @(GetP), @(GetP()) and Addr((GetN)) of a function's result of a plain procedural type or a method pointer in
    /// parentheses, which the binder takes (Binder.ProceduralResultInParentheses): the function called and the code its
    /// result holds, as @P of a variable gives it (Lowerer.Procedural.cs' PlainCode, a method pointer's its code), as
    /// dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: @ of a Parenthesized Function of a Procedural Result"); null for any
    /// other operand.
    /// </summary>
    Expr? ResultCode(ExpressionSyntax operand, SyntaxNode at, TypeSymbol? addressType)
    {
        if (operand is not ParenthesizedExpressionSyntax || TypeOf(operand) is not { } type) return null;
        var inner = WithoutParentheses(operand);
        // @(FP) of a procedural value whose call gives the code: the call the binder marked (Binder.ResultCalledInParentheses).
        var called = compilation.GetImplicitCall(operand) is not null;
        if (!called && inner is not InvocationExpressionSyntax && SymbolOf(inner) is not RoutineSymbol) return null;
        var value = called ? operand : inner;
        if (IsPlainProcedural(type)) return AsAddressType(PlainCode(LowerExpression(value), Lower(type, operand), at), addressType, at);
        if (!IsMethodPointerType(type)) return null;
        usesDelegateParts = true;
        return AsAddressType(RoutineCodeOf(MethodDelegate(LowerExpression(value), Lower(type, operand), type, at), at), addressType, at);
    }

    /// <summary>
    /// @TFoo.Method: the method's code (FunctionCode), a class's instance or class method's; null where it is no class's
    /// method (Lowerer.RoutineAddresses.cs refuses it). A method named through a value (@O.Method, @Method in a method) is
    /// the binder's E2036 (Binder.MethodNamedThroughValue), as dcc64 37.0's; the refusal of a virtual one here only guards.
    /// </summary>
    Expr? MethodAddress(RoutineSymbol routine, ExpressionSyntax operand, SyntaxNode at, TypeSymbol? addressType)
    {
        if (ClassOwner(routine) is null || !(TakesObject(routine) || TakesClass(routine)) || routine.TypeParameters.Count > 0) return null;
        var named = WithoutParentheses(operand);
        bool onType = named is MemberAccessExpressionSyntax access && SymbolOf(access.Expression) is TypeSymbol;
        if (!onType && IsVirtualMethod(routine)) return Refused(at, "the address of a virtual method named on an object");
        usesDelegateParts = true;
        // A template's instance: the template's code with the instance's type arguments (Lowerer.Templates.cs).
        return AsAddressType(new FunctionCode(FunctionOf(routine)) { Span = SpanOf(at), TypeArguments = TemplateArgumentsOf(routine, at) }, addressType, at);
    }

    /// <summary>A code address, a void*, as the address type the binder gives (Pointer, or a typed pointer under {$T+}).</summary>
    Expr AsAddressType(Expr code, TypeSymbol? addressType, SyntaxNode at) =>
        addressType is not null && Lower(addressType, at) is PointerType type && type != CodePointer ? new H.Convert(code, type) : code;

    /// <summary>
    /// @M = @N, @M &lt;&gt; @N where an operand is a method pointer's address or a class's method's: their code compared, as
    /// dcc64 compares them. @M = P, P = @M and @M &lt;&gt; P of a method pointer's address and a pointer that is neither nil
    /// nor a procedural value (a Pointer, a TMethod's code, @Routine, @TFoo.Method): the method pointer's code compared with
    /// it, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: A Method Pointer's Address Compared With a Pointer"), a
    /// method pointer made of a TMethod whose code is a routine's address giving the address again (ProceduralAddress'
    /// _RoutineCode). Null where an operand is not one of those (ProceduralComparison compares them otherwise).
    /// </summary>
    Expr? CodeComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        bool IsMethodPointerAddress(ExpressionSyntax side) =>
            WithoutParentheses(side) is AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken } address
            && IsMethodPointerType(TypeOf(WithoutParentheses(address.Operand)))
            && SymbolOf(WithoutParentheses(address.Operand)) is not RoutineSymbol;
        bool IsMethodCode(AddressOfExpressionSyntax address) =>
            IsMethodPointerAddress(address)
            || SymbolOf(WithoutParentheses(address.Operand)) is RoutineSymbol routine && ClassOwner(routine) is not null && (TakesObject(routine) || TakesClass(routine));
        // Each a void*, the address of code (AddressOf without the binder's address type).
        Expr Code(ExpressionSyntax side) => AddressOf(((AddressOfExpressionSyntax)WithoutParentheses(side)).Operand, side, null);
        if (WithoutParentheses(binary.Left) is AddressOfExpressionSyntax left && WithoutParentheses(binary.Right) is AddressOfExpressionSyntax right
            && IsMethodCode(left) && IsMethodCode(right) && (IsMethodPointerAddress(left) || IsMethodPointerAddress(right)))
            return new Binary(kind, Code(left), Code(right)) { Span = SpanOf(binary) };
        // A pointer beside the method pointer's address: its value as a void*, nil and procedural values left to ProceduralComparison.
        bool IsPointer(ExpressionSyntax side) =>
            !IsMethodPointerAddress(side) && compilation.GetConstantValue(side) is not NilValue && ProceduralOperand(side) is null
            && TypeOf(side) is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Pointer;
        if (IsMethodPointerAddress(binary.Left) && IsPointer(binary.Right))
            return new Binary(kind, Code(binary.Left), LowerTo(binary.Right, SystemType("Pointer"))) { Span = SpanOf(binary) };
        if (IsPointer(binary.Left) && IsMethodPointerAddress(binary.Right))
            return new Binary(kind, LowerTo(binary.Left, SystemType("Pointer")), Code(binary.Right)) { Span = SpanOf(binary) };
        return null;
    }

    /// <summary>
    /// A class's published methods of its own, in their order, which its information lists for MethodAddress and MethodName:
    /// its methods declared published (by {$M+}'s default section too), but not constructors, destructors, class
    /// constructors and destructors, generic methods, or a record's or an interface's.
    /// </summary>
    List<RoutineSymbol> PublishedMethods(TypeSymbol root) =>
        [.. (root.Members?.Symbols ?? []).OfType<RoutineSymbol>()
            .Where(method => method.Visibility == Visibility.Published && method.TypeParameters.Count == 0 && !IsClassSpecial(method)
                && method.RoutineKind is RoutineKind.Procedure or RoutineKind.Function && (TakesObject(method) || TakesClass(method)))];

    /// <summary>A class's published methods in its information, in its information's initializer after its class data (ClassTypeData).</summary>
    void ClassMethods(TypeSymbol root, Expr info, SyntaxNode? at, List<Stmt> statements)
    {
        var methods = PublishedMethods(root);
        if (methods.Count == 0) return;
        usesDelegateParts = true;
        statements.Add(new ExprStmt(SystemCall("_InitClassMethods", info, Int(methods.Count))));
        for (int i = 0; i < methods.Count; i++)
        {
            var methodAt = methods[i].Declaration ?? at;
            statements.Add(new ExprStmt(SystemCall("_InitMethodInfo", info, Int(i), new Const(methods[i].Name, HType.String),
                new FunctionCode(FunctionOf(methods[i])) { Span = SpanOf(methodAt), TypeArguments = TemplateArgumentsOf(methods[i], methodAt) })));
        }
    }

    /// <summary>
    /// A class's published fields of its own, in their order, which its information lists for FieldAddress and for the
    /// classes of its fields (System's _FieldClassOf, TReader's): its fields declared published (by {$M+}'s default section
    /// too) of a class type, as Delphi's table of fields has them (not one of an interface type, which dcc64 takes but
    /// leaves out), not a class var.
    /// </summary>
    static List<FieldSymbol> PublishedFields(TypeSymbol root) =>
        [.. (root.Members?.Symbols ?? []).OfType<FieldSymbol>()
            .Where(field => field.Visibility == Visibility.Published && !field.IsClassVar && field.Type is { } type
                && TypeRelations.Root(type).TypeKind == TypeKind.Class)];

    /// <summary>
    /// A class's published fields in its information, in its information's initializer after its published methods (TO-DO-PAS
    /// "Native Pascal: TObject.FieldAddress and the Classes of Published Fields"): each its name, its class, and a function that
    /// gives its address in an object (a _TPropAccess that writes it to its buffer).
    /// </summary>
    void ClassFields(TypeSymbol root, Expr info, string identity, SyntaxNode? at, List<Stmt> statements,
        ImmutableArray<TypeParameterDef> typeParameters = default, ImmutableArray<HType> typeArguments = default)
    {
        var fields = PublishedFields(root);
        if (fields.Count == 0) return;
        var classType = Lower(SystemTypeSymbol("TClass"), at);
        statements.Add(new ExprStmt(SystemCall("_InitClassFields", info, Int(fields.Count))));
        for (int i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            var fieldAt = field.Declaration ?? at!;
            // A field's class not under TObject (a C# class, a Pascal class derived from one) through void* (Lowerer.CSharp.cs' AsTClass).
            var fieldRoot = TypeRelations.Root(field.Type!);
            // A generic class's instance that its template takes: the template's handle at its type arguments (Lowerer.ClassTemplates.cs).
            var fieldClassType = ClassTypeOf(fieldRoot, fieldAt);
            var fieldClass = AsTClass(new ClassHandle(fieldClassType.Name) { TypeArguments = fieldClassType.TypeArguments }, fieldRoot, classType);
            var function = RttiFunction("field", "_TPropAccess", (parameters, types, _) =>
            {
                var buffer = new Deref(new H.Convert(parameters[1], new PointerType(BytePointer)));
                var place = FieldOf(InstanceOf(root, parameters[0], types[0], fieldAt), root, field, fieldAt);
                return [new Assign(buffer, new H.Convert(new AddressOf(place), BytePointer))];
            }, "$typinfo.field." + field.Name + "$" + identity, typeParameters);
            statements.Add(new ExprStmt(SystemCall("_InitFieldInfo", info, Int(i), new Const(field.Name, HType.String), fieldClass,
                RttiDelegate(function, "_TPropAccess", typeArguments))));
        }
    }
}
