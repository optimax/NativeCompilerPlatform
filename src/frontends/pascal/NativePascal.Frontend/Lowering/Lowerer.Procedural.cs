// Procedural types (TO-DO-PAS "Native Pascal: Anonymous Methods and Method Pointers"). A procedural type, a method
// pointer (of object) and a reference to type are each HNIR's delegate of the routine's parameters and result, var and
// out ones by reference, and those Delphi passes as the caller's variable (Lowerer.ConstReferences.cs), an open array its
// elements' address and its High (DelegateOf); a routine that takes one of them otherwise than the type (another calling
// convention, which Delphi refuses as E2009, or [Ref] on one side only) is refused as its value. A routine's name, or @ and the
// name, where a procedural type is expected is a delegate of its function, the overload of the type's signature; a
// method's is bound to the object it is named on (Self for a bare name), a class method's to the class reference, a
// virtual one's through the object's class when the method pointer is made, as Delphi binds it; an external routine's is
// a delegate of its import, or of the function that passes the import its parameters as Delphi does. A method pointer does
// not keep its object alive, as Delphi's TMethod does not. A procedural value's call is HNIR's Invoke, a procedural value
// named alone as a statement its call without arguments; nil, Assigned, = nil and <> nil (of P or @P) test whether it
// holds a routine. Two procedural values, or one and a routine named, compare as Delphi compares them: the same routine,
// a method pointer's on the same object (HNIR's DelegatesEqual; TO-DO-PAS "Platform: Delegates Compared"), and a
// reference to a routine, an interface in Delphi, by identity, a function's result of one with nil or another too
// (ReferenceResultComparison). @R of a reference to a routine is its variable's address (Lowerer.Places.cs); @P of a plain
// procedural value the code it holds, Delphi's address of its routine (PlainCode), compared as a pointer beside a pointer,
// another's code or a routine's address (PlainCodeComparison). A record's or an interface's method as a procedural value
// is refused. A generic procedural type's const parameter of its type parameter is passed in place where in memory (TO-DO-PAS
// "Native Pascal: A Generic Procedural Type's const Parameter Flagged in Templates"; Lowerer.Templates.cs'
// InPlaceProceduralParameter), resolved by the platform's pass by its rule (RuleInPlace, Resolved); a routine of the frontend's
// own passing (Lowerer.ConstReferences.cs' PassedByReferenceAsDeclared) given to such a type is its delegate's function where
// the rule agrees (InPlaceAlike), else called through a $inplace. adapter (InPlaceAdaptable, Win64Thunk, Win64Adapted).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    bool usesDelegates;

    /// <summary>A procedural type's delegate: its signature's parameters as a routine's function takes them, and its result.</summary>
    HType DelegateOf(TypeSymbol procedural, SyntaxNode? at)
    {
        if (TypeRelations.Root(procedural).Signature is not { } signature)
        {
            Refuse(at, "a procedural type without its signature");
            return HType.I32;
        }
        return DelegateOfSignature(signature, at);
    }

    /// <summary>
    /// The delegate of a signature, a procedural type's or a routine's own: its parameters as a routine's function takes them,
    /// and its result; a parameter passed in place where in memory flagged so (Lowerer.Templates.cs' InPlaceParameter: a
    /// template's instance's, and a generic procedural type's const parameter of its type parameter in each of its instances,
    /// the generics draft's section 12.10, item 10), which the platform's pass resolves by the closed type (RuleInPlace). As
    /// declared, each such parameter is passed as a routine of the frontend's own passing takes it instead (Lowerer.ConstReferences.cs'
    /// PassedByReferenceAsDeclared), as a method whose code a TMethod gives takes it (Lowerer.MethodPointers.cs' AdaptedMethod).
    /// </summary>
    DelegateType DelegateOfSignature(RoutineSymbol signature, SyntaxNode? at, bool asDeclared = false)
    {
        usesDelegates = true;
        var parameters = ImmutableArray.CreateBuilder<HType>();
        var byRef = ImmutableArray.CreateBuilder<bool>();
        var inPlace = ImmutableArray.CreateBuilder<bool>();
        foreach (var parameter in signature.Parameters)
        {
            // An untyped var or out parameter: its argument's address (Lowerer.Interfaces.cs).
            if (parameter.Type is null)
            {
                parameters.Add(BytePointer);
                byRef.Add(false);
                inPlace.Add(false);
                continue;
            }
            parameters.Add(Lower(parameter.Type, at));
            if (IsOpenArray(parameter.Type))
            {
                // An open array: its elements' address and its High (Lowerer.OpenArrays.cs).
                byRef.Add(false);
                parameters.Add(HType.I32);
                byRef.Add(false);
                inPlace.Add(false);
                inPlace.Add(false);
                continue;
            }
            // Var and out ones by reference, and those Delphi passes as the caller's variable (Lowerer.ConstReferences.cs).
            byRef.Add(parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out
                || (asDeclared ? PassedByReferenceAsDeclared(parameter) : PassedByReference(parameter)));
            inPlace.Add(!asDeclared && InPlaceParameter(parameter));
            // An open string's greatest length after its variable (Lowerer.OpenStrings.cs).
            if (IsOpenString(parameter))
            {
                parameters.Add(HType.I32);
                byRef.Add(false);
                inPlace.Add(false);
            }
        }
        var returns = signature.ReturnType is { } returnType ? Lower(returnType, at) : HType.Void;
        if (inPlace.Contains(true)) usesInPlaceDelegates = true;
        return new DelegateType(parameters.ToImmutable(), returns)
        {
            ByRef = byRef.Contains(true) ? byRef.ToImmutable() : [],
            InPlaceWhereInMemory = inPlace.Contains(true) ? inPlace.ToImmutable() : [],
        };
    }

    /// <summary>Whether a delegate type with a parameter passed in place where in memory was made (DelegateOfSignature), so that the module declares the capability.</summary>
    bool usesInPlaceDelegates;

    /// <summary>
    /// Whether a parameter passed in place where in memory of a closed type is passed in place, by reference, after the
    /// platform's pass, else by value: the pass's rule (HNIR's InPlaceParameters.InPlace) on the type's layout, a struct's from
    /// this module's definition of it, an interface reference two words but a COM one's, and a struct with value hooks (a
    /// managed record's or a static array's of them, Lowerer.ManagedRecords.cs' ValueHooks) in place at every size but 0.
    /// </summary>
    bool RuleInPlace(HType closed) => InPlaceParameters.InPlace(closed, StructLayoutOf, IsComInterfaceName, StructHasValueHooks, pointerSize);

    /// <summary>A struct's layout for the pass's rule: its fields', a template's at its type arguments (Lowerer.RecordTemplates.cs' StructFields), as the pass lays it out.</summary>
    (long Size, long Align) StructLayoutOf(StructType s) =>
        structs.TryGetValue(s.Name, out var def) ? InPlaceParameters.FieldsLayout(StructFields(s), StructLayoutOf, IsComInterfaceName, def.Alignment, pointerSize) : (0, 1);

    /// <summary>
    /// Whether a struct has value hooks for the pass's rule (HNIR's InPlaceParameters.HasValueHooks), by this module's definition of
    /// it: the hooks it names, then its fields at its type arguments, a template's substituted (StructFields), as the pass's
    /// Specializer.HasValueHooks gives them, so that the frontend and the pass answer alike for a generic record's instance.
    /// </summary>
    bool StructHasValueHooks(StructType s) =>
        structs.TryGetValue(s.Name, out var definition) && InPlaceParameters.HasValueHooks(definition, StructFields(s), StructHasValueHooks);

    bool IsComInterfaceName(string name) => interfaceDefs.Any(definition => definition.Name == name && definition.ComId is not null);

    /// <summary>
    /// A delegate type as the platform's pass resolves it (RuleInPlace): each parameter passed in place where in memory by
    /// reference or by value, the flag cleared; the type itself where none is. Its types must be closed.
    /// </summary>
    DelegateType Resolved(DelegateType type)
    {
        if (type.InPlaceWhereInMemory.IsDefaultOrEmpty) return type;
        var byRef = Enumerable.Range(0, type.Parameters.Length).Select(i => type.IsByRef(i) || type.IsInPlace(i) && RuleInPlace(type.Parameters[i])).ToImmutableArray();
        return new DelegateType(type.Parameters, type.Return) { ByRef = byRef.Contains(true) ? byRef : [] };
    }

    /// <summary>
    /// An expression where a procedural type is expected that is a routine's or an anonymous method's value, as a delegate
    /// of the type: an anonymous method (Lowerer.Closures.cs), or a routine named (or @ and its name) with an overload of
    /// the type's signature. Null for any other expression, a call among them (a function whose result is the type's).
    /// </summary>
    Expr? ProceduralValue(ExpressionSyntax expression, TypeSymbol target)
    {
        var named = WithoutParentheses(expression);
        if (named is AnonymousMethodExpressionSyntax anonymous) return AnonymousMethod(anonymous, target);
        int refusalsBefore = refusals.Count;
        if (ProceduralValueInner(expression, named, target) is not { } made) return null;
        return refusals.Count > refusalsBefore ? made : ReferenceInterfaceWrapped(made, target, SpanOf(expression), nullable: false);
    }

    Expr? ProceduralValueInner(ExpressionSyntax expression, ExpressionSyntax named, TypeSymbol target)
    {
        if (named is AddressOfExpressionSyntax address)
        {
            // @(GetP) is the code of GetP's result (Lowerer.Places.cs' ResultCode), a Pointer, not the routine.
            if (address.Operand is ParenthesizedExpressionSyntax) return null;
            named = WithoutParentheses(address.Operand);
        }
        if (named is InvocationExpressionSyntax || SymbolOf(named) is not RoutineSymbol { Intrinsic: Intrinsic.None } routine) return null;
        // T.Create in an instance's body whose T is given a procedural type: T's default value (Lowerer.Classes.cs' ObjectCall),
        // not the constructor as a method pointer.
        if (routine.RoutineKind == RoutineKind.Constructor && named is MemberAccessExpressionSyntax { Expression: var qualifier }
            && compilation.GetSymbol(qualifier) is TypeSymbol { TypeKind: TypeKind.TypeParameter })
            return null;
        var root = TypeRelations.Root(target);
        if (root.Signature is not { } signature || OverloadOf(routine, signature, named) is not { } chosen) return null;
        var type = DelegateOf(root, expression);
        var span = SpanOf(expression);
        if (chosen.Arity > 0 && chosen.TypeArguments.Count == 0) return Refused(expression, "a generic routine as a procedural value");
        // A routine whose parameters or result name NativeInt where the type's name Int64 (NativeUInt and UInt64, a
        // TArray<NativeInt> and a TArray<Int64>), one type to dcc64 37.0 on Win64, which the binder takes (TO-DO-PAS "Native
        // Pascal: NativeInt as Int64 in Signatures"): its function's delegate (own) is not the type's, HNIR's nint not its i64.
        // Where they pass alike (DelegatesPassAlike, HNIR's DelegateType.PassesAlike), MakeDelegate makes the type's delegate
        // of the function as it is (TO-DO-PAS "Native Pascal: A Procedural Value Assigned to a Variable of NativeInt's Other
        // Type"); where an open array's elements differ, whose addresses HNIR keeps apart, the type's delegate calls a thunk
        // that converts them (Win64Thunk; TO-DO-PAS "Native Pascal: A Routine Given to a Procedural Type That Names NativeInt's
        // Other Type"); a generic instance of the other type argument refused, an instance of its own (TBox<NativeInt> for
        // TBox<Int64>; the Language Reference's section 16, item 32). A generic procedural type's delegate, whose const
        // parameters of its type parameter are passed in place where in memory (Lowerer.Templates.cs' InPlaceProceduralParameter):
        // the routine's own delegate (own) where the platform's rule passes one of them otherwise than the routine takes it,
        // whose delegate of the type calls it through an adapter (InPlaceAlike, InPlaceAdaptable). A template's instance whose
        // const parameter of a type parameter is passed in place where in memory given to a procedural type that is not generic
        // (inPlace; TO-DO-PAS "Native Pascal: Template Routines With a const T Parameter as Procedural Values, and Their Code in
        // Templates"): so too, the template's delegate where the rule passes it as the type does, else an adapter's.
        bool flagged = IsInPlaceDelegate(type);
        bool inPlace = chosen.Parameters.Any(InPlaceParameter);
        var own = TypeRelations.SameSignature(signature, chosen) && !flagged && !inPlace ? null : DelegateOfSignature(chosen, expression);
        if (own is not null && type is DelegateType alike && (flagged || inPlace ? InPlaceAlike(own, alike) : DelegatesPassAlike(own, alike))) own = null;
        if (own is not null && (flagged || inPlace) && !InPlaceAdaptable(own, (DelegateType)type))
            return Refused(expression, "a routine as a value of a generic procedural type whose parameters it takes otherwise than the platform passes them");
        if (own is not null && (type is not DelegateType typeDelegate || !flagged && !inPlace && !Win64Delegates(own, typeDelegate)))
            return Refused(expression, "a routine as a procedural value whose type names a generic instance of Int64 where the routine names one of NativeInt (or UInt64 and NativeUInt)");
        // A parameter the routine takes as the caller's variable and the type as a copy, or the other way (Lowerer.ConstReferences.cs),
        // as dcc64 37.0 passes them (PassedByReferenceAsDeclared); a template's routine's passed in place where in memory as the
        // platform's rule passes it, alike or through an adapter (above).
        for (int i = 0; i < chosen.Parameters.Count && i < signature.Parameters.Count; i++)
            if (PassedByReference(chosen.Parameters[i]) != PassedByReferenceAsDeclared(signature.Parameters[i]) && !InPlaceParameter(chosen.Parameters[i]))
                return Refused(expression, "a routine as a procedural value of another calling convention, or of a parameter declared [Ref] on one side only");
        if (chosen.IsExternal)
        {
            // An external routine: a delegate of its function, the import or the function that passes its parameters to the
            // import as Delphi passes them (Lowerer.Declarations.cs), whose parameters are the routine's but a procedural
            // one's, a routine's code (TO-DO-PAS "Native Pascal: External Routines' Addresses"); with such a parameter, a
            // delegate of a thunk that gives the function a procedural argument's code (CodeTakingDelegate).
            if (ExternalOf(chosen) is ("$hnir", _)) return Refused(expression, "a routine that is one of the compiler's operations as a procedural value");
            if (chosen.Parameters.Any(p => p.Type is { } parameterType && TypeRelations.Root(parameterType).TypeKind == TypeKind.Procedural))
            {
                if (type is not DelegateType delegateType || delegateType.Parameters.Length != chosen.Parameters.Count
                    || chosen.Parameters.Any(p => p.Type is { } parameterType && TypeRelations.Root(parameterType).TypeKind == TypeKind.Procedural && !IsRoutineCode(parameterType)))
                    return Refused(expression, "an external routine with a procedural parameter as a procedural value");
                if (IsPlainProcedural(root)) DelegatedRoutine(chosen, expression);
                return CodeTakingDelegate(chosen, own, delegateType, root, span, expression);
            }
            if (IsPlainProcedural(root)) DelegatedRoutine(chosen, expression);
            return StaticDelegate(chosen, own, type, root, span, expression);
        }
        // An old-style object type's method: the object's address and the method's thunk (Lowerer.Objects.cs), a delegate of
        // the type made of them whatever the method's own (HNIR's DelegateOf), the thunk taking the type's arguments as its own
        // where an open array's elements are NativeInt's other type, nint* and i64* being one 8-byte value on the platform's
        // one target, as MethodParts takes them (TO-DO-PAS "Native Pascal: An Old-Style object's Method Given to a Method
        // Pointer of NativeInt's Other Type").
        if (IsObjectMethod(chosen))
            return flagged && own is not null ? Refused(expression, "an old-style object's method as a value of a generic procedural type whose parameters it takes otherwise than the platform passes them")
                : ObjectMethodPointer(chosen, named, type, expression);
        if (InterfaceOwner(chosen) is not null) return Refused(expression, "an interface's method as a procedural value");
        // A record's method, a record or type helper's too: the record's address and the method's twin (Lowerer.Methods.cs'
        // RecordMethodPointer), a delegate of the type made of them whatever the method's own, as an object type's method's is.
        if (TakesSelf(chosen))
            return (flagged || inPlace) && own is not null
                ? Refused(expression, "a record's method as a value of a generic procedural type whose parameters it takes otherwise than the platform passes them")
                : RecordMethodPointer(chosen, named, type, expression);
        // A method's delegate of its own made one of a generic procedural type's through an adapter that calls it (Win64Adapted),
        // where the platform passes a parameter otherwise than the method takes it, not of its parts, whose code takes it so.
        Expr Bound(MakeDelegate made) => flagged || inPlace ? Win64Adapted(made, own, type, span) : MethodParts(made, own, type, span);
        if (TakesObject(chosen))
        {
            // A method pointer: the method bound to the object it is named on, through its class where it is virtual.
            if (InstancePlace(named, out var setup) is not { } instance) return Refused(expression, "a method without the object it is named on");
            // A template's instance: the template's with the instance's type arguments (Lowerer.Templates.cs), here and below.
            var made = Bound(new MakeDelegate(FunctionOf(chosen), instance, own ?? type) { Span = span, TypeArguments = TemplateArgumentsOf(chosen, expression) });
            return setup.IsEmpty ? made : new Sequence(setup, made);
        }
        if (TakesClass(chosen))
        {
            // A class method: bound to the class reference it is named on, its handle, which the delegate does not count, a virtual
            // one resolved through the handle's class side (Lowerer.ClassReferences.cs).
            if (ClassReferenceOf(named) is not { } reference) return Refused(expression, "a class method without the class it is named on");
            var self = new H.Convert(reference, HandleType(ClassOwner(chosen)!, expression));
            return Bound(new MakeDelegate(FunctionOf(chosen), self, own ?? type) { Span = span, TypeArguments = TemplateArgumentsOf(chosen, expression) });
        }
        // A nested routine that takes the frame around it: bound to the frame (Lowerer.Closures.cs).
        var frame = NestedFrame(chosen, expression);
        if (frame is not null) return Win64Adapted(new MakeDelegate(FunctionOf(chosen), frame, own ?? type) { Span = span }, own, type, span);
        // A generic record's static method whose template's thunks are made: a delegate of its template, its code recorded by
        // the thunks' registration (Lowerer.RoutineAddresses.cs' TemplateDelegate).
        if (TemplateDelegate(chosen, own, type, root, span, expression) is { } templated) return templated;
        if (IsPlainProcedural(root)) DelegatedRoutine(chosen, expression);
        return StaticDelegate(chosen, own, type, root, span, expression);
    }

    /// <summary>
    /// Whether a routine's own delegate and a procedural type's hold one value of dcc64 37.0's on Win64, which a thunk converts
    /// (Win64Thunk): their parameters, by reference alike, and their results each the same, or NativeInt's and Int64's,
    /// NativeUInt's and UInt64's, a TArray&lt;NativeInt&gt;'s and a TArray&lt;Int64&gt;'s, an open array's elements' addresses
    /// (Lowerer.Interfaces.cs' Win64Alike).
    /// </summary>
    bool Win64Delegates(DelegateType own, DelegateType type) =>
        own.Parameters.Length == type.Parameters.Length && Win64Alike(own.Return, type.Return)
        && Enumerable.Range(0, own.Parameters.Length).All(i => own.IsByRef(i) == type.IsByRef(i) && Win64Alike(own.Parameters[i], type.Parameters[i]));

    /// <summary>
    /// Whether a delegate of one type is one of another as it is, as HNIR's verifier takes a MakeDelegate of a function and a
    /// Convert between delegate types: their parameters, by reference alike, and their results each pass alike
    /// (DelegateType.PassesAlike for the target pointer size).
    /// </summary>
    bool DelegatesPassAlike(DelegateType from, DelegateType to) =>
        from.Parameters.Length == to.Parameters.Length && DelegateType.PassesAlike(from.Return, to.Return, pointerSize)
        && Enumerable.Range(0, from.Parameters.Length).All(i => from.IsByRef(i) == to.IsByRef(i) && DelegateType.PassesAlike(from.Parameters[i], to.Parameters[i], pointerSize));

    /// <summary>
    /// A procedural value given to a procedural type of NativeInt's other type, which the binder takes as its own (TypeRelations'
    /// SameDelegateSignature: PI := PN of a function(X: Int64): Int64 and a function(X: NativeInt): NativeInt, a method
    /// pointer's and a reference to type's too, either way, as a value, an argument, a result or a field; TO-DO-PAS "Native
    /// Pascal: A Procedural Value Assigned to a Variable of NativeInt's Other Type"): where their delegates pass alike, the same
    /// delegate (Coerce's Convert, DelegatesPassAlike). Where an open array's elements differ, whose addresses HNIR's
    /// delegates keep apart: a delegate of the type made of the value's parts, its code and target (MethodParts), the code
    /// taking the type's arguments as its own, so that @P, a method pointer's TMethod and the routine called are the value's,
    /// as dcc64 37.0 gives them; a reference to a routine's value, whose target may be a frame it keeps alive, through an
    /// adapter that keeps it (Win64Adapted), nil for nil. Null for any other value.
    /// </summary>
    Expr? ProceduralConversion(Expr value, TypeSymbol? from, HType to, SyntaxNode at)
    {
        if (from is null || TypeRelations.Root(from) is not { TypeKind: TypeKind.Procedural } source || to is not DelegateType target
            || Lower(from, at) is not DelegateType own || own == target)
            return null;
        var span = SpanOf(at);
        // A generic procedural type's value given to a procedural type of its signature, or the other way, one of them with a
        // parameter passed in place where in memory (DelegateOfSignature): the same delegate where the platform's rule passes it
        // as the other (InPlaceAlike), else a delegate of the type of an adapter that calls it (Win64Adapted), nil for nil.
        if (IsInPlaceDelegate(own) || IsInPlaceDelegate(target))
            return InPlaceAlike(own, target) || !InPlaceAdaptable(own, target) ? null
                : OnceOrRead(value, own, held => new Conditional(new Binary(BinaryOp.Eq, held, NullConstant) { Span = span }, NullConstant,
                    Win64Adapted(held, own, target, span)) { Span = span });
        if (DelegatesPassAlike(own, target) || !Win64Delegates(own, target)) return null;
        if (!source.IsReference) return MethodParts(value, own, target, span);
        return OnceOrRead(value, own, held => new Conditional(new Binary(BinaryOp.Eq, held, NullConstant) { Span = span }, NullConstant,
            Win64Adapted(held, own, target, span)) { Span = span });
    }

    /// <summary>
    /// A delegate of a routine's function of no target (a routine of a unit or a program, an external one, a nested one that
    /// takes no frame), of the type: the function's, or where its delegate is not the type's and does not pass as it (own: an
    /// open array's elements of NativeInt's other type) a thunk's that calls it (Win64Thunk), whose code System records with
    /// the routine's address for a plain procedural type, so that @P is the routine's address still, as dcc64 37.0 gives it
    /// (Win64DelegatedRoutine).
    /// </summary>
    Expr StaticDelegate(RoutineSymbol routine, DelegateType? own, HType type, TypeSymbol root, H.SourceSpan? span, SyntaxNode at)
    {
        var function = FunctionOf(routine);
        // A template's instance: the template's with the instance's type arguments, a thunk named by the instance (Lowerer.Templates.cs).
        var typeArguments = TemplateArgumentsOf(routine, at);
        if (own is null) return new MakeDelegate(function, null, type) { Span = span, TypeArguments = typeArguments };
        var made = (DelegateType)type;
        var thunk = Win64Thunk(ThunkPrefix(made, own) + InstanceName(routine) + "." + made, null, own, made,
            (_, arguments) => new H.Call(function, arguments) { TypeArguments = typeArguments });
        if (IsPlainProcedural(root)) Win64DelegatedRoutine(routine, thunk, made, at);
        return new MakeDelegate(thunk, null, type) { Span = span };
    }

    /// <summary>
    /// A delegate of an external routine with a parameter of a plain procedural type, which its function takes as a routine's
    /// code (Lowerer.Declarations.cs' ExternalCode), as a value of the type, called through it as dcc64 37.0 calls it (TO-DO-PAS
    /// "Native Pascal: An External Routine With a Procedural Parameter as a Procedural Value, as Delphi"): a thunk of the
    /// type's parameters (Win64Thunk, through the routine's own delegate where that is not the type's) that gives the function
    /// each procedural argument's code as @P gives it (PlainCode: a routine's address, the code a value made of native code
    /// holds, nil for nil) and the others as they are, the delegate's code recorded with the routine's address, so that @P is
    /// the routine's address (Win64DelegatedRoutine, RecordDelegateCode).
    /// </summary>
    Expr CodeTakingDelegate(RoutineSymbol routine, DelegateType? own, DelegateType type, TypeSymbol root, H.SourceSpan? span, SyntaxNode at)
    {
        var function = FunctionOf(routine);
        var thunk = Win64Thunk("$codes." + InstanceName(routine) + "." + type, null, own ?? type, type, (_, arguments) => new H.Call(function,
            [.. arguments.Select((argument, i) => IsRoutineCode(routine.Parameters[i].Type)
                ? new H.Convert(PlainCode(new ParamRef("p" + i), type.Parameters[i], at), CodePointer) : argument)]));
        if (IsPlainProcedural(root)) Win64DelegatedRoutine(routine, thunk, type, at);
        return new MakeDelegate(thunk, null, type) { Span = span };
    }

    /// <summary>
    /// A delegate of a class's method on its object, or of a class method on its class, made of its own delegate (own) where
    /// that is not the type's and does not pass as it (an open array's elements of NativeInt's other type), or a plain
    /// procedural value or a method pointer of such a type (ProceduralConversion): a delegate of the type made of the own
    /// one's parts, its code (a virtual method's as the object's class resolved it) and its object or class (HNIR's
    /// DelegateCode, DelegateTarget and DelegateOf), as a TMethod is made a method pointer (Lowerer.MethodPointers.cs), the code
    /// taking the type's arguments as its own since HNIR's nint* and i64* (nint and i64, nuint and u64, nint[] and i64[]) are
    /// one 8-byte value on the platform's one target, Windows x64; so that the method pointer's TMethod is the method's code
    /// and the object, and @M the method's address, as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: A Routine Given to a
    /// Procedural Type That Names NativeInt's Other Type"). An object or a class is not counted, so the delegate needs not keep
    /// it alive. The delegate itself where own is null.
    /// </summary>
    Expr MethodParts(Expr made, DelegateType? own, HType type, H.SourceSpan? span)
    {
        if (own is null) return made;
        usesDelegateParts = true;
        return Once(made, own, held => new DelegateOf(new DelegateCode(held) { Span = span }, new DelegateTarget(held) { Span = span }, type) { Span = span });
    }

    /// <summary>
    /// A delegate of a routine's own (own: a nested routine's on its frame, an anonymous method's, a reference to a routine's
    /// value) as one of the type, where it does not pass as it (an open array's elements of NativeInt's other type;
    /// Win64Thunk): a delegate of the type of a function that calls it, bound to it, which keeps its frame alive; the
    /// delegate itself where own is null.
    /// </summary>
    Expr Win64Adapted(Expr made, DelegateType? own, HType type, H.SourceSpan? span)
    {
        if (own is null) return made;
        var adapter = Win64Thunk(ThunkPrefix(type, own) + own + "." + type, new Parameter("inner", own), own, (DelegateType)type, (inner, arguments) => new Invoke(inner!, arguments));
        return new MakeDelegate(adapter, made, type) { Span = span };
    }

    /// <summary>
    /// The start of a thunk's name (Win64Thunk): $inplace. where it adapts a routine to a generic procedural type's parameter
    /// passed in place where in memory, or a value of one to another type (InPlaceAdaptable), else $win64.
    /// </summary>
    static string ThunkPrefix(HType type, HType? own = null) => IsInPlaceDelegate(type) || own is not null && IsInPlaceDelegate(own) ? "$inplace." : "$win64.";

    /// <summary>
    /// Whether a procedural signature has any value parameter of an interface type that is not passed by reference, which a
    /// compiler-generated reference-to Invoke wrapper holds for its call as dcc64 37.0 does (TO-DO-PAS "Native Pascal: An
    /// Interface Argument Through a Typecast to a Procedural Type and a reference to Variable Given a Plain Routine, Counted
    /// as dcc64's").
    /// </summary>
    bool HasValueInterfaceParameter(RoutineSymbol signature) =>
        signature.Parameters.Any(p => p.Modifier == ParameterModifier.Value && !PassedByReference(p) && IsInterfaceType(p.Type));

    /// <summary>Which delegate parameter slots of a signature are value interface parameters held by a reference-to wrapper.</summary>
    ImmutableArray<bool> ValueInterfaceSlots(RoutineSymbol signature)
    {
        var slots = ImmutableArray.CreateBuilder<bool>();
        foreach (var p in signature.Parameters)
        {
            if (p.Type is null) { slots.Add(false); continue; }
            if (IsOpenArray(p.Type)) { slots.Add(false); slots.Add(false); continue; }
            slots.Add(p.Modifier == ParameterModifier.Value && !PassedByReference(p) && IsInterfaceType(p.Type));
            if (IsOpenString(p)) slots.Add(false);
        }
        return slots.ToImmutable();
    }

    /// <summary>
    /// A delegate of a non-reference routine or procedural value wrapped for a reference to type whose signature has value
    /// interface parameters (ReferenceInterfaceWrapper), so the reference's Invoke holds each such argument as dcc64 37.0's
    /// compiler-generated method does; nil preserved when nullable. Returns made unchanged for any other type.
    /// </summary>
    Expr ReferenceInterfaceWrapped(Expr made, TypeSymbol target, H.SourceSpan? span, bool nullable)
    {
        var root = TypeRelations.Root(target);
        if (!root.IsReference || root.Signature is not { } signature || !HasValueInterfaceParameter(signature)
            || DelegateOf(root, null) is not DelegateType type)
            return made;
        var (wrapper, typeArguments) = ReferenceInterfaceWrapper(type, ValueInterfaceSlots(signature));
        if (!nullable) return new MakeDelegate(wrapper, made, type) { Span = span, TypeArguments = typeArguments };
        return OnceOrRead(made, type, held => new Conditional(
            new Binary(BinaryOp.Eq, held, NullConstant) { Span = span },
            new H.Convert(NullConstant, type),
            new MakeDelegate(wrapper, held, type) { Span = span, TypeArguments = typeArguments }) { Span = span });
    }

    /// <summary>
    /// $refwrap.&lt;type&gt;.&lt;mask&gt;(inner, parameters…), the static function bound to inner for a reference to type with
    /// value interface parameters: holds each flagged parameter via HeldParameter (as dcc64's Invoke method does) and invokes
    /// inner, returning its result. Supports generic templates whose delegate type names open type parameters.
    /// </summary>
    (string Name, ImmutableArray<HType> TypeArguments) ReferenceInterfaceWrapper(DelegateType type, ImmutableArray<bool> heldSlots)
    {
        var typeParameters = new List<TypeParameterType>();
        void Collect(HType t)
        {
            switch (t)
            {
                case TypeParameterType open when !typeParameters.Contains(open): typeParameters.Add(open); break;
                case PointerType pointer: Collect(pointer.Element); break;
                case ArrayType array: Collect(array.Element); break;
                case ClassType cls: foreach (var a in cls.TypeArguments) Collect(a); break;
                case StructType str: foreach (var a in str.TypeArguments) Collect(a); break;
                case InterfaceType iface: foreach (var a in iface.TypeArguments) Collect(a); break;
                case DelegateType del:
                    foreach (var p in del.Parameters) Collect(p);
                    Collect(del.Return);
                    break;
            }
        }
        foreach (var p in type.Parameters) Collect(p);
        Collect(type.Return);
        var mask = string.Concat(heldSlots.Select(h => h ? '1' : '0'));
        var name = "$refwrap." + type + "." + mask;
        ImmutableArray<HType> typeArguments = [.. typeParameters.Select(open => (HType)open)];
        if (!win64Thunks.Add(name)) return (name, typeArguments);
        var resolved = typeParameters.Count == 0 ? Resolved(type) : type;
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        parameters.Add(new Parameter("inner", type));
        var body = ImmutableArray.CreateBuilder<Stmt>();
        var arguments = ImmutableArray.CreateBuilder<Expr>();
        for (int i = 0; i < type.Parameters.Length; i++)
        {
            var pname = "p" + i;
            parameters.Add(new Parameter(pname, type.Parameters[i])
            {
                ByRef = resolved.IsByRef(i),
                InPlaceWhereInMemory = typeParameters.Count > 0 && type.IsInPlace(i),
            });
            if (i < heldSlots.Length && heldSlots[i]) body.Add(HeldParameter(pname, null));
            arguments.Add(new ParamRef(pname));
        }
        var call = new Invoke(new ParamRef("inner"), arguments.ToImmutable());
        if (type.Return == HType.Void) body.Add(new ExprStmt(call));
        else body.Add(new Return(call));
        functions.Add(new Function(name, FunctionKind.Static, null, parameters.ToImmutable(), type.Return, [], new H.Block(body.ToImmutable()))
        {
            TypeParameters = [.. typeParameters.Select(open => new TypeParameterDef(open.Name))],
        });
        return (name, typeArguments);
    }

    /// <summary>The functions Win64Thunk made, by their names.</summary>
    readonly HashSet<string> win64Thunks = [];

    /// <summary>
    /// The function a procedural type's delegate calls for a routine whose parameters or result name NativeInt where the
    /// type's name Int64 (NativeUInt and UInt64, a TArray&lt;NativeInt&gt; and a TArray&lt;Int64&gt;), one type to dcc64 37.0 on
    /// Win64 (TO-DO-PAS "Native Pascal: A Routine Given to a Procedural Type That Names NativeInt's Other Type"), where the
    /// platform's delegate of the routine's function does not pass as the type's (HNIR's MakeDelegate keeps an open array's
    /// elements' addresses apart, nint* and i64*; DelegatesPassAlike): a static function of the type's parameters, after the
    /// delegate it calls where it is bound to one (lead), each given to the routine's own as its value converted, a place as
    /// the other's (Win64Argument), the result converted back, as an interface's thunk converts them (Lowerer.Interfaces.cs'
    /// FinishInterfaces); made once for each name, which names the function, or the delegate, and the type's delegate, so
    /// that two units' alike are one.
    /// </summary>
    string Win64Thunk(string name, Parameter? lead, DelegateType own, DelegateType type, Func<Expr?, ImmutableArray<Expr>, Expr> call)
    {
        if (!win64Thunks.Add(name)) return name;
        var parameters = ImmutableArray.CreateBuilder<Parameter>();
        if (lead is not null) parameters.Add(lead);
        var arguments = ImmutableArray.CreateBuilder<Expr>();
        // A generic procedural type's parameter passed in place where in memory, as the platform's pass resolves it (Resolved),
        // so that the thunk, closed, is taken as the type's delegate's function (InPlaceAdaptable), and given to the routine's
        // own as it takes it, a place or a value.
        var resolved = Resolved(type);
        for (int i = 0; i < type.Parameters.Length; i++)
        {
            parameters.Add(new Parameter("p" + i, type.Parameters[i]) { ByRef = resolved.IsByRef(i) });
            arguments.Add(Win64Argument(new ParamRef("p" + i), type.Parameters[i], own.Parameters[i], resolved.IsByRef(i)));
        }
        var made = call(lead is null ? null : new ParamRef(lead.Name), arguments.ToImmutable());
        if (own.Return != type.Return) made = new H.Convert(made, type.Return);
        var body = type.Return == HType.Void ? H.Block.Of(new ExprStmt(made)) : H.Block.Of(new Return(made));
        functions.Add(new Function(name, FunctionKind.Static, null, parameters.ToImmutable(), type.Return, [], body));
        return name;
    }

    /// <summary>Whether a type is a delegate with a parameter passed in place where in memory, a generic procedural type's (DelegateOfSignature).</summary>
    static bool IsInPlaceDelegate(HType type) => type is DelegateType { InPlaceWhereInMemory.IsDefaultOrEmpty: false };

    /// <summary>
    /// Whether a routine's own delegate is one of a procedural type with a parameter passed in place where in memory as it is
    /// (the generics draft's section 12.10, item 10; the verifier's MakeDelegate): their parameters as many, each pair passed in
    /// place where in memory both, or one so and the other as the platform's rule passes it (RuleInPlace, of a closed type, the
    /// binding the frontend contract draft's line for parameters.in-place-where-in-memory allows where Pascal refuses writes to
    /// a const parameter), or neither and by reference alike, their types and results passing alike (DelegateType.PassesAlike).
    /// </summary>
    bool InPlaceAlike(DelegateType own, DelegateType type)
    {
        if (own.Parameters.Length != type.Parameters.Length || !DelegateType.PassesAlike(own.Return, type.Return)) return false;
        for (int i = 0; i < own.Parameters.Length; i++)
        {
            bool alike = own.IsInPlace(i) ? type.IsInPlace(i) || RuleInPlace(own.Parameters[i]) == type.IsByRef(i)
                : type.IsInPlace(i) ? RuleInPlace(type.Parameters[i]) == own.IsByRef(i)
                : own.IsByRef(i) == type.IsByRef(i);
            if (!alike || !DelegateType.PassesAlike(own.Parameters[i], type.Parameters[i])) return false;
        }
        return true;
    }

    /// <summary>
    /// Whether a routine's own delegate, or a procedural value's, is called through an adapter by a delegate of another type, of
    /// closed types, one of them with a parameter passed in place where in memory that the platform's rule passes otherwise
    /// than the other (Win64Thunk, of the type's parameters as Resolved passes them, Win64Adapted): as many parameters, each of
    /// the same type or one that passes as it by reference alike (Win64Alike), and their results so.
    /// </summary>
    bool InPlaceAdaptable(DelegateType own, DelegateType type)
    {
        if (own.Parameters.Length != type.Parameters.Length || !Win64Alike(own.Return, type.Return)) return false;
        var (ownResolved, resolved) = (Resolved(own), Resolved(type));
        for (int i = 0; i < own.Parameters.Length; i++)
            if (own.Parameters[i] != type.Parameters[i] && !(ownResolved.IsByRef(i) == resolved.IsByRef(i) && Win64Alike(own.Parameters[i], type.Parameters[i]))) return false;
        return true;
    }

    /// <summary>A thunk's argument (Win64Thunk): the type's value as the routine's own, converted, a place as the other's by its address converted.</summary>
    static Expr Win64Argument(Expr value, HType from, HType to, bool byRef) =>
        from == to ? value : byRef ? new Deref(new H.Convert(new H.AddressOf(value), new PointerType(to))) : new H.Convert(value, to);

    /// <summary>
    /// The overload of a routine's name that has a procedural type's signature, NativeInt as Int64 (TypeRelations.SameOverload;
    /// Lowerer.Names.cs' OverloadsAt); null where none has.
    /// </summary>
    RoutineSymbol? OverloadOf(RoutineSymbol routine, RoutineSymbol signature, ExpressionSyntax name)
    {
        if (TypeRelations.SameOverload(signature, routine)) return routine;
        foreach (var candidate in OverloadsAt(routine, name))
            if (candidate is RoutineSymbol overload && TypeRelations.SameOverload(signature, overload)) return overload;
        return null;
    }

    /// <summary>The routine whose type a procedural value's call goes through: the signature of the expression's procedural type; null for any other.</summary>
    RoutineSymbol? ProceduralSignature(ExpressionSyntax expression) =>
        SymbolOf(expression) is not (RoutineSymbol or TypeSymbol) && TypeOf(expression) is { } type
        && TypeRelations.Root(type) is { TypeKind: TypeKind.Procedural, Signature: { } signature } ? signature : null;

    /// <summary>
    /// A procedural value's call: HNIR's Invoke of its delegate, the arguments passed as a routine's call passes them, in its
    /// order (Lowerer.Order.cs), with their writes before and after it, as a routine's call has them (CallWrites): a code
    /// field given to a var or an out parameter through a temporary written back after the call (Lowerer.CodePointers.cs'
    /// CodeFieldArgument; TO-DO-PAS "Native Pascal: A Code Field Given to a Procedural Value's var Parameter").
    /// </summary>
    Expr InvokeValue(ExpressionSyntax value, RoutineSymbol signature, IReadOnlyList<ArgumentSyntax> arguments, SyntaxNode at) =>
        InOrder(CallOperands(signature.Parameters, arguments, at, value), () =>
        {
            var writes = new CallWrites();
            var call = new Invoke(LowerExpression(value), ArgumentsFor(signature.Parameters, arguments, at, writes: writes)) { Span = SpanOf(at) };
            return WithCallWrites(call, signature.ReturnType, writes, at);
        });

    /// <summary>
    /// A procedural value compared after @ (@P &lt;&gt; nil, @P = @Q, @P = @Show), as dcc64 37.0 compares it (the binder
    /// refuses P = nil and P = Q, where Delphi calls P; TO-DO-PAS "Native Pascal: Procedural Values Compared Without @ as
    /// dcc64 Refuses Them"), and a reference to a routine's result (GetR() = nil): with nil, whether it holds a routine;
    /// a plain procedural value's @P beside anything else, their code (PlainCodeComparison); another procedural value, or
    /// a routine named (made a value of the procedural value's type), whether they hold the same routine, a method
    /// pointer's on the same object, as Delphi compares them (HNIR's DelegatesEqual, TO-DO-PAS "Platform: Delegates
    /// Compared"). Null where neither operand is a procedural value.
    /// </summary>
    Expr? ProceduralComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        // @M = @N of method pointers and methods: their code (Lowerer.MethodPointers.cs).
        if (CodeComparison(kind, binary) is { } codes) return codes;
        // A field of a procedural type of native code: its code (Lowerer.CodePointers.cs).
        if (CodeFieldComparison(kind, binary) is { } fieldCodes) return fieldCodes;
        // @P of a plain procedural value beside a pointer, another's address or a routine's: their code (PlainCodeComparison).
        if (PlainCodeComparison(kind, binary) is { } plainCodes) return plainCodes;
        var leftValue = ProceduralOperand(binary.Left);
        var rightValue = ProceduralOperand(binary.Right);
        if (leftValue is null && rightValue is null) return ReferenceResultComparison(kind, binary);
        var span = SpanOf(binary);
        // A reference to a routine is an interface in Delphi, compared by identity: the same value, held twice; a
        // procedural type's and a method pointer's by their routine and object.
        bool identity = TypeOf(leftValue ?? rightValue!) is { } compared && TypeRelations.Root(compared).IsReference;
        Expr Compared(Expr left, Expr right)
        {
            if (identity) return new Binary(kind, left, right) { Span = span };
            Expr equal = new DelegatesEqual(left, right) { Span = span };
            return kind == BinaryOp.Eq ? equal : new Unary(UnaryOp.Not, equal) { Span = span };
        }
        if (leftValue is not null && rightValue is not null)
        {
            if (Lower(TypeOf(leftValue), leftValue) != Lower(TypeOf(rightValue), rightValue))
                return Refused(binary, "comparing procedural values of different signatures");
            return Compared(LowerExpression(leftValue), LowerExpression(rightValue));
        }
        var value = leftValue ?? rightValue!;
        var other = leftValue is null ? binary.Left : binary.Right;
        if (compilation.GetConstantValue(other) is NilValue)
            return new Binary(kind, LowerExpression(value), new Const(null, HType.Null)) { Span = span };
        // A reference to a routine beside an IInterface (I = PR^, GetRI() <> I): the objects of the interface and of the
        // reference's own (Lowerer.ReferenceInterfaces.cs, InterfaceOfReference), held by a temporary the statement releases,
        // as Delphi compares the reference's interface (TO-DO-PAS "Native Pascal: A Variant Compared With a Reference-to Value").
        if (identity && TypeOf(other) is { } otherType && TypeRelations.IsSystemIInterface(otherType))
        {
            var objectType = Lower(ObjectType, binary);
            var held = new LocalRef(StatementTemporary("interface", Lower(otherType, binary)));
            Expr reference = new Sequence([new Assign(held, LowerTo(value, otherType)) { Span = span }], new H.Convert(held, objectType));
            Expr unknown = new H.Convert(LowerExpression(other), objectType);
            return leftValue is null ? new Binary(kind, unknown, reference) { Span = span } : new Binary(kind, reference, unknown) { Span = span };
        }
        // A routine named (@Show, @Obj.Method): a value of the procedural value's type, then compared with it.
        if (TypeOf(value) is not { } type || ProceduralValue(other, type) is not { } routine)
            return Refused(binary, "comparing a procedural value with anything but nil, another procedural value or a routine");
        return leftValue is null ? Compared(routine, LowerExpression(value)) : Compared(LowerExpression(value), routine);
    }

    /// <summary>
    /// A function's result of a reference to type compared with nil or with another such result (GetR = nil, nil &lt;&gt; O.GetR,
    /// GetR = GetR, GetR() = nil), which the binder takes as the functions' calls, their results not called, as dcc64 37.0
    /// compiles them (Binder.Operators.cs' ProceduralResultOperand; TO-DO-PAS "Native Pascal: A Reference-to Function's
    /// Result Compared"): the functions called left to right and their references compared by identity, as Delphi compares
    /// the interfaces, with nil whether one holds a routine. Null where an operand is neither such a result nor nil.
    /// </summary>
    Expr? ReferenceResultComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        bool IsNil(ExpressionSyntax side) => compilation.GetConstantValue(side) is NilValue;
        bool IsResult(ExpressionSyntax side) => !IsNil(side) && IsReferenceType(TypeOf(side));
        if (!(IsResult(binary.Left) || IsResult(binary.Right)) || !(IsResult(binary.Left) || IsNil(binary.Left)) || !(IsResult(binary.Right) || IsNil(binary.Right)))
            return null;
        if (IsResult(binary.Left) && IsResult(binary.Right) && Lower(TypeOf(binary.Left), binary.Left) != Lower(TypeOf(binary.Right), binary.Right))
            return Refused(binary, "comparing procedural values of different signatures");
        Expr Side(ExpressionSyntax side) => IsNil(side) ? new Const(null, HType.Null) : LowerExpression(side);
        return new Binary(kind, Side(binary.Left), Side(binary.Right)) { Span = SpanOf(binary) };
    }

    /// <summary>
    /// @P = Ptr, @P = @Q and @P = @Show, @P of a plain procedural value (a variable, a parameter, a field, an element or a
    /// property, not a code field) beside a pointer, another procedural value's address, a routine's or a method pointer's:
    /// the code each holds compared as pointers, as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: A Procedural
    /// Variable's Address Against a Pointer"), so that a routine's value, the routine's address and a delegate of native
    /// code made of that address are one (PlainCode). Null where no operand is such an address, or the other is nil, which
    /// the delegate is tested against.
    /// </summary>
    Expr? PlainCodeComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        if (!IsPlainAddress(binary.Left) && !IsPlainAddress(binary.Right)) return null;
        if (compilation.GetConstantValue(binary.Left) is NilValue || compilation.GetConstantValue(binary.Right) is NilValue) return null;
        var pointer = SystemType("Pointer");
        return new Binary(kind, LowerTo(binary.Left, pointer), LowerTo(binary.Right, pointer)) { Span = SpanOf(binary) };
    }

    /// <summary>Whether an expression is @P of a plain procedural value (not of a routine, nor of a code field), without the parentheses.</summary>
    bool IsPlainAddress(ExpressionSyntax expression) =>
        WithoutParentheses(expression) is AddressOfExpressionSyntax { OperatorToken.Kind: SyntaxKind.AtToken, Operand: var operand }
        && operand is not ParenthesizedExpressionSyntax && IsPlainProcedural(TypeOf(operand)) && ProceduralSignature(operand) is not null
        && CodeFieldOf(operand) is null;

    /// <summary>The routines made plain procedural values here, a delegate of no target, each where it was made first (DelegatedRoutine).</summary>
    readonly Dictionary<RoutineSymbol, SyntaxNode> delegatedRoutines = [];

    /// <summary>The routines whose delegates' code System's _InitDelegateCode records with their addresses (RecordDelegateCode).</summary>
    readonly HashSet<RoutineSymbol> recordedDelegateCodes = [];

    /// <summary>Whether the program takes a plain procedural value's code (PlainCode).</summary>
    bool takesProceduralCode;

    /// <summary>Whether the program is built against units given as .nlib files, once asked (RecordsDelegateCodes).</summary>
    bool? withLibraries;

    /// <summary>
    /// Whether the routines made plain procedural values here are recorded with their thunks (RecordDelegateCode): once the
    /// code takes a plain procedural value's code (PlainCode), and from the start in a unit lowered for its .nlib or in a
    /// program built against units given as .nlib files, whose code, lowered apart, may take the code of a value made here
    /// or make a value whose code this takes.
    /// </summary>
    bool RecordsDelegateCodes => takesProceduralCode || unitMode || (withLibraries ??= compilation.Units.Any(unit => unit.Library is not null));

    /// <summary>A routine made a plain procedural value, a delegate of no target: its code recorded where the program takes such a value's code.</summary>
    void DelegatedRoutine(RoutineSymbol routine, SyntaxNode at)
    {
        delegatedRoutines.TryAdd(routine, at);
        RecordDelegateCode(routine, at);
    }

    /// <summary>
    /// Once the program takes a plain procedural value's code, a routine made a plain procedural value here, or whose
    /// address it takes (a value of it made in a unit given as a .nlib may hold it): its address, its thunk
    /// (Lowerer.RoutineAddresses.cs' ThunkOf), recorded in $init with the code of a delegate of the routine (System's
    /// _InitDelegateCode), which PlainCode gives back as the address. Where a unit is lowered for its .nlib, or the program
    /// is built against units given as .nlib files, each is recorded whether this code takes a code or not, since the other
    /// side may (RecordsDelegateCodes; TO-DO-PAS "Native Pascal: A Procedural Value of a .nlib Unit's Routine as Its
    /// Code"). Not a routine no plain procedural value holds (a method but a static one, a nested or generic routine, one of
    /// HNIR's operations), nor one whose parameters or result the system cannot pass, whose code stays the delegate's. The
    /// code of each delegate of a thunk made for the routine (Win64DelegatedRoutine) is recorded with the address too, an
    /// external routine of a procedural parameter's alone, whose function takes a routine's code where its delegate passes a
    /// procedural value, so that no delegate is made of it (CodeTakingDelegate). A generic record's static method whose
    /// template's thunks are made (Lowerer.RoutineAddresses.cs' TemplateThunksFit), its instance made a value through a thunk
    /// here: the thunks' registration named at the instance's arguments, whose initializer records the template's delegate
    /// code (TemplateDelegateCodes), and the thunk's delegate's code recorded with the template's address there.
    /// </summary>
    void RecordDelegateCode(RoutineSymbol routine, SyntaxNode at)
    {
        if (!RecordsDelegateCodes || recordedDelegateCodes.Contains(routine)) return;
        if (!delegatedRoutines.ContainsKey(routine) && !routineAddresses.ContainsKey(routine)) return;
        recordedDelegateCodes.Add(routine);
        if (routine.Container is RoutineSymbol || routine.TypeParameters.Count > 0 || TakesSelf(routine) || TakesObject(routine) || TakesClass(routine)
            || InterfaceOwner(routine) is not null || routine.IsExternal && ExternalOf(routine) is ("$hnir", _))
            return;
        if (TemplateDefinition(routine) is { } definition && TemplateThunksFit(definition))
        {
            if (TemplateThunks(definition, at) is not { } thunks) return;
            TemplateDelegateCodes();
            var arguments = TemplateArgumentsOf(routine, at);
            initContext ??= new FunctionContext(null);
            initStatements.Add(new Assign(new GlobalRef(thunks.Registration) { TypeArguments = arguments }, new Const(true, HType.Bool)));
            var templated = new FunctionAddress(thunks.Address) { TypeArguments = arguments };
            recordedAddresses[routine] = templated;
            foreach (var (win64, type) in win64Delegates.GetValueOrDefault(routine) ?? []) RecordWin64Code(templated, win64, type);
            return;
        }
        if (ThunkOf(routine, at) is not { } thunk) return;
        usesDelegateParts = true;
        initContext ??= new FunctionContext(null);
        if (!routine.IsExternal || !routine.Parameters.Any(p => p.Type is { } type && TypeRelations.Root(type).TypeKind == TypeKind.Procedural))
            initStatements.Add(new ExprStmt(SystemCall("_InitDelegateCode", new FunctionAddress(thunk),
                new DelegateCode(new MakeDelegate(FunctionOf(routine), null, DelegateOfSignature(routine, at)) { TypeArguments = TemplateArgumentsOf(routine, at) }))));
        recordedAddresses[routine] = new FunctionAddress(thunk);
        foreach (var (win64, type) in win64Delegates.GetValueOrDefault(routine) ?? []) RecordWin64Code(recordedAddresses[routine], win64, type);
    }

    /// <summary>The routines RecordDelegateCode recorded, with their addresses (their thunks', a template's at the routine's arguments).</summary>
    readonly Dictionary<RoutineSymbol, FunctionAddress> recordedAddresses = [];

    /// <summary>The thunks made for routines made plain procedural values of a type whose delegate is not theirs (Win64DelegatedRoutine), with the type's delegate.</summary>
    readonly Dictionary<RoutineSymbol, List<(string Thunk, DelegateType Type)>> win64Delegates = [];

    /// <summary>
    /// A routine made a plain procedural value of a type whose delegate is not its function's, through a thunk (StaticDelegate):
    /// the code of the thunk's delegate recorded with the routine's address, now where the routine's is recorded already, else
    /// when it is (RecordDelegateCode), so that @P is the routine's address, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal:
    /// A Routine Given to a Procedural Type That Names NativeInt's Other Type").
    /// </summary>
    void Win64DelegatedRoutine(RoutineSymbol routine, string thunk, DelegateType type, SyntaxNode at)
    {
        if (!win64Delegates.TryGetValue(routine, out var made)) win64Delegates[routine] = made = [];
        if (made.Contains((thunk, type))) return;
        made.Add((thunk, type));
        if (recordedAddresses.TryGetValue(routine, out var address)) RecordWin64Code(address, thunk, type);
        else RecordDelegateCode(routine, at);
    }

    /// <summary>The code of a delegate of a thunk (Win64Thunk) recorded in $init with the address of the routine it calls (System's _InitDelegateCode).</summary>
    void RecordWin64Code(FunctionAddress address, string thunk, DelegateType type)
    {
        initStatements.Add(new ExprStmt(SystemCall("_InitDelegateCode", address, new DelegateCode(new MakeDelegate(thunk, null, type)))));
    }

    /// <summary>
    /// The code a plain procedural value holds, as a Pointer, Delphi's address of its routine, as dcc64 37.0 gives @P
    /// (TO-DO-PAS "Native Pascal: A Procedural Variable's Address Against a Pointer"): System's _ProceduralCode of the
    /// delegate's code and target, the routine's address (its thunk, @Routine) recorded for the code, the address a delegate
    /// of native code was made of, nil for nil. The first such value's code taken records every routine made a plain
    /// procedural value before it, and each made after (RecordDelegateCode).
    /// </summary>
    Expr PlainCode(Expr value, HType delegateType, SyntaxNode at)
    {
        TakeProceduralCodes(at);
        return OnceOrRead(value, delegateType, made =>
            SystemCall("_ProceduralCode", new DelegateCode(made) { Span = SpanOf(at) }, new DelegateTarget(made) { Span = SpanOf(at) }));
    }

    /// <summary>
    /// The program takes a plain procedural value's code, or a code field's routine as a delegate (Lowerer.CodePointers.cs'
    /// CodeFieldValue): every routine made a plain procedural value or whose address is taken recorded from now on
    /// (RecordDelegateCode), those before now too.
    /// </summary>
    void TakeProceduralCodes(SyntaxNode at)
    {
        usesDelegateParts = true;
        if (takesProceduralCode) return;
        takesProceduralCode = true;
        foreach (var (routine, made) in delegatedRoutines.ToList()) RecordDelegateCode(routine, made);
        foreach (var routine in routineAddresses.Keys.ToList()) RecordDelegateCode(routine, at);
        // The static methods' template thunks made before now (Lowerer.RoutineAddresses.cs' TemplateThunks).
        TemplateDelegateCodes();
    }

    /// <summary>
    /// The procedural value an operand is, P or @P, without the @ and the parentheses; null for any other operand, one the
    /// binder calls among them ((F) = 5; Binder.Called), and @R of a reference to a routine, its variable's address, a
    /// pointer, as dcc64 37.0 takes it (Lowerer.Places.cs' AddressOf; TO-DO-PAS "Native Pascal: @ of a Reference-to
    /// Variable as Its Address").
    /// </summary>
    ExpressionSyntax? ProceduralOperand(ExpressionSyntax operand)
    {
        if (compilation.GetImplicitCall(operand) is not null) return null;
        var inner = WithoutParentheses(operand);
        if (inner is AddressOfExpressionSyntax address)
        {
            // @@P is its variable's address (Lowerer.Places.cs); @(FP) the code of FP's call's result (Lowerer.MethodPointers.cs'
            // ResultCode).
            if (address.OperatorToken.Kind == SyntaxKind.AtAtToken || address.Operand is ParenthesizedExpressionSyntax) return null;
            inner = WithoutParentheses(address.Operand);
            if (IsReferenceType(TypeOf(inner))) return null;
        }
        return ProceduralSignature(inner) is not null ? inner : null;
    }

    /// <summary>Whether a type is a reference to a routine's (reference to procedure, reference to function).</summary>
    static bool IsReferenceType(TypeSymbol? type) => type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Procedural, IsReference: true };

    /// <summary>An expression without the parentheses around it.</summary>
    static ExpressionSyntax WithoutParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
        return expression;
    }
}
