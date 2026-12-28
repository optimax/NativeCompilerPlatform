// The lowering's calls (Lowering.cs): receivers, invocations, calls of the helper library, constrained and static calls.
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
    /// Object.Free(o), o.Free() and Object.FreeAndNil(ref v) from the helper library (NC-002): HNIR Free. FreeAndNil
    /// clears the variable, then frees the object it held (Delphi's order).
    /// </summary>
    Stmt Helper(InvocationExpressionSyntax inv, IMethodSymbol m)
    {
        var arguments = inv.ArgumentList.Arguments;
        var operand = arguments.Count == 1 ? arguments[0].Expression : (inv.Expression as MemberAccessExpressionSyntax)?.Expression;
        // x! only silences the compiler; through it, Roslyn reports x converted to Free's object.
        while (operand is PostfixUnaryExpressionSyntax suppressed && suppressed.IsKind(SyntaxKind.SuppressNullableWarningExpression)) operand = suppressed.Operand;
        if (operand is null) return Fail<Stmt>(inv, "this form of Free", H.Block.Of());
        // Free(null) frees nothing, as a null reference at run time does (TO-DO "Native C#: What the Manuals Found").
        if (m.Name == "Free" && model.GetConstantValue(operand) is { HasValue: true, Value: null }) return H.Block.Of();
        var type = model.GetTypeInfo(operand).Type;
        // Through object or a type parameter (TO-DO "Native C#: Object.Free of a Pascal Object Held as object or a Type Parameter"; "Across"
        // slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.5): HNIR's Free of the object, which the platform tests
        // where it runs, freeing a class object by its root's Free role where the root names one and by HNIR's own Free otherwise, and
        // leaving a string, an array, a box or a delegate to its count. A type parameter's value goes through object, which the
        // specialization pass makes the type argument's own: a class's or an interface's reference, freed as that type's, or a box.
        if (type is { SpecialType: SpecialType.System_Object } or ITypeParameterSymbol)
        {
            if (m.Name == "Free") return new H.Free(ThroughObject(Unconverted(operand), type, operand)) { Span = At(inv) };
            if (!SingleEvaluation(operand)) return Fail<Stmt>(operand, "FreeAndNil of a field of a computed object", H.Block.Of());
            var slot = $"$held{_temporaries++}";
            _locals.Add(new Local(slot, Type(type, operand)));
            return new H.Block([
                new Assign(new LocalRef(slot), Unconverted(operand)) { Span = At(inv) },
                new Assign(Target(operand), new Default(Type(type, operand))) { Span = At(inv) },
                new H.Free(ThroughObject(new LocalRef(slot), type, operand)) { Span = At(inv) }]);
        }
        // Through an interface, the object it refers to; an array that a counted interface refers to is left to its count.
        if (!IsNativeClass(type) && !IsNativeInterface(type)) return Fail<Stmt>(operand, $"{m.Name} of something other than a native class object", H.Block.Of());
        // An interface of another language's unit, whose object its count frees, as Delphi's rule has it ("Across" slice 5,
        // Documents/architecture/pascal-csharp-across-draft.md, section 7.6).
        if (type is { TypeKind: TypeKind.Interface } && CSharpFrontend.InDeclaredView(type))
        {
            _failed = true;
            diagnostics.Add(new FrontendDiagnostic("NCP1010", Severity.Error, $"'{type.ToDisplayString()}' is an interface of another language's unit, whose object is freed by its count, not by {m.Name}", At(operand)));
            return H.Block.Of();
        }
        // A counted class's object (a task) is freed by its count (TO-DO "Async and Await", the user's answer (b) to question 1): Free lets the operand go, and
        // FreeAndNil clears the variable, which releases it.
        if (IsCountedClass(type))
            return m.Name == "Free" ? new ExprStmt(Unconverted(operand)) { Span = At(inv) }
                : SingleEvaluation(operand) ? new Assign(Target(operand), new Const(null, HType.Null)) { Span = At(inv) }
                : Fail<Stmt>(operand, "FreeAndNil of a field of a computed object", H.Block.Of());
        if (m.Name == "Free") return new H.Free(Unconverted(operand)) { Span = At(inv) };
        if (!SingleEvaluation(operand)) return Fail<Stmt>(operand, "FreeAndNil of a field of a computed object", H.Block.Of());
        var held = $"$held{_temporaries++}";
        _locals.Add(new Local(held, Type(type, operand)));
        return new H.Block([
            new Assign(new LocalRef(held), Unconverted(operand)) { Span = At(inv) },
            new Assign(Target(operand), new Const(null, HType.Null)) { Span = At(inv) },
            new H.Free(new LocalRef(held)) { Span = At(inv) }]);
    }

    /// <summary>The HNIR type of the receiver of the ?. being lowered.</summary>
    HType TypeOfReceiver() => _receivers.Peek() is LocalRef l && _locals.FirstOrDefault(x => x.Name == l.Name) is { } local ? local.Type : HType.Void;

    /// <summary>The receiver after ?. for a call, converted to the root class for object's methods.</summary>
    Expr Receiver(IMethodSymbol target) =>
        NativeCore.IsObjectMethod(target) && TypeOfReceiver() is ObjectType or InterfaceType ? new H.Convert(_receivers.Peek(), new ClassType(NativeCore.ObjectName)) : _receivers.Peek();

    /// <summary>
    /// The receiver of ?. as an extension method's first parameter takes it (Receiving): as it is, or by an implicit reference conversion
    /// as Adapted makes it, an array that would natively be another refused.
    /// </summary>
    Expr BoundReceiving(SyntaxNode call, ITypeSymbol parameter)
    {
        var receiver = _receivers.Peek();
        var access = call.Ancestors().OfType<ConditionalAccessExpressionSyntax>().First(a => a.WhenNotNull.Span.Contains(call.Span));
        if (model.GetTypeInfo(access.Expression).Type is not { } accessed) return receiver;
        // A T?'s access is on its value (ConditionalAccess).
        var type = NullableOf(accessed) ?? accessed;
        var conversion = model.Compilation.ClassifyConversion(type, parameter);
        return conversion.IsIdentity ? receiver
            : conversion is { IsImplicit: true, IsReference: true }
                ? Adapted(receiver, type, parameter, call) ?? Fail(call, $"an array converted to '{Generically(parameter)}' as an extension method's receiver", receiver)
            : Fail(call, "this extension method's receiver", receiver);
    }

    /// <summary>
    /// `.b` after ?.: a field, a field-like event's delegate (EventField), a property, or a string's or an array's Length, of the
    /// receiver; on a value of a type parameter, through its constraint (BoundObject, BoundCall).
    /// </summary>
    Expr Bound(MemberBindingExpressionSyntax binding, ISymbol? symbol) => symbol switch
    {
        IFieldSymbol { IsStatic: false } f when IsProgramType(f.ContainingType) => new FieldRef(BoundObject(f.ContainingType, binding), ClassName(f.ContainingType), FieldName(f)) { Span = At(binding) },
        IEventSymbol { IsStatic: false } ev when IsFieldLike(ev) && IsProgramType(ev.ContainingType) => new FieldRef(BoundObject(ev.ContainingType, binding), ClassName(ev.ContainingType), ev.Name) { Span = At(binding) },
        IPropertySymbol { Name: "Length" } p when IsString(p.ContainingType) => new StringLength(_receivers.Peek()) { Span = At(binding) },
        IPropertySymbol { Name: "Length" } p when p.ContainingType.SpecialType == SpecialType.System_Array => new ArrayLength(_receivers.Peek()) { Span = At(binding) },
        IPropertySymbol { IsIndexer: false, IsStatic: false } p when Getter(p) is { } getter => BoundCall(getter, [], binding),
        _ => Fail<Expr>(binding, "this member after ?.", new Const(0, HType.I32)),
    };

    /// <summary>The type parameter whose value is the receiver of the ?. that `at` is the access of (a T?'s value's too), or null.</summary>
    ITypeParameterSymbol? BoundParameter(SyntaxNode at)
    {
        var access = at.Ancestors().OfType<ConditionalAccessExpressionSyntax>().First(c => c.WhenNotNull.Span.Contains(at.Span));
        var type = model.GetTypeInfo(access.Expression).Type;
        return (NullableOf(type) ?? type) as ITypeParameterSymbol;
    }

    /// <summary>
    /// The receiver after ?. as an object of the class that declares a field or an event read on it: a type parameter's value converted
    /// to the class of its constraint, as without ?. (InstanceOf).
    /// </summary>
    Expr BoundObject(ITypeSymbol owner, SyntaxNode at) =>
        BoundParameter(at) is not null ? new H.Convert(_receivers.Peek(), Type(owner, at)) { Span = At(at) } : _receivers.Peek();

    /// <summary>
    /// A call of a method or accessor after ?. on the receiver it holds (CallOn). On a value of a type parameter (a T?'s value too) it
    /// goes through the constraint, as without ?. (CallOf): a member of an interface or object's method is the constrained call, which
    /// the specialization pass resolves for the type argument; a class's member is called on the value converted to the class (TO-DO
    /// "M6: Binder: the Platform's Stages"; TO-DO "Native C#: A Property Read After ?. on a Type Parameter's Value": a property's or
    /// an indexer's getter was called on the value as it is, which the verifier refused, NCP0006). Enum's and ValueType's overrides of
    /// object's methods, which Roslyn binds on a value of a type parameter constrained to System.Enum or to struct, are object's, as in
    /// CallOf (TO-DO "Native C#: ValueType's Methods on a Type Parameter Constrained to struct").
    /// </summary>
    Expr BoundCall(IMethodSymbol target, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        if (BoundParameter(at) is { } parameter)
        {
            if (target.ContainingType.SpecialType is SpecialType.System_Enum or SpecialType.System_ValueType && NativeCore.ObjectMethodOf(target) is { } objectMethod)
                target = objectMethod;
            if (target.ContainingType.TypeKind == TypeKind.Interface || NativeCore.IsObjectMethod(target))
            {
                core.UnionWith(NativeCore.ValueMethodNames(target));
                return new ConstrainedCall(Type(parameter, at), CSharpFrontend.NameOf(target), [_receivers.Peek(), .. arguments])
                {
                    Span = At(at),
                    TypeArguments = [.. TypeArgumentsOf(target.ContainingType, at), .. target.IsGenericMethod ? target.TypeArguments.Select(a => TypeArgument(a, at)) : []],
                };
            }
            if (target.ContainingType.TypeKind == TypeKind.Class) return CallOn(target, BoundObject(target.ContainingType, at), false, arguments, at);
        }
        return CallOn(target, Receiver(target), false, arguments, at);
    }

    /// <summary>
    /// The instance a member of a class or an interface is used on. A reference to an interface that extends the
    /// member's is converted to it. A value of a type parameter is converted to the class, which its constraint
    /// reaches; calls through an interface constraint wait for constrained calls (TO-DO "M9: Constraints and
    /// Constrained Calls").
    /// </summary>
    Expr InstanceOf(ExpressionSyntax instance, ITypeSymbol owner)
    {
        // A rectangular array's member of System.Array: on its object (TO-DO "Native C#: Rectangular Arrays as Objects").
        if (model.GetTypeInfo(instance).Type is IArrayTypeSymbol { Rank: > 1 } rectangular && owner is not IArrayTypeSymbol)
            return RectangularObject(Expr(instance), rectangular, instance);
        // A base interface's method through a reference to an interface that extends it: through the base's table.
        if (model.GetTypeInfo(instance).Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } derived && owner.TypeKind == TypeKind.Interface
            && !SymbolEqualityComparer.Default.Equals(derived, owner))
            return new H.Convert(Expr(instance), Type(owner, instance)) { Span = At(instance) };
        if (model.GetTypeInfo(instance).Type is not ITypeParameterSymbol) return Expr(instance);
        if (owner.TypeKind != TypeKind.Class) return Fail<Expr>(instance, "a call through a type parameter's interface constraint", new Const(null, HType.Null));
        return new H.Convert(Expr(instance), Type(owner, instance)) { Span = At(instance) };
    }

    /// <summary>Reading a property calls its get accessor, through the VMT or an interface table when it is virtual.</summary>
    Expr PropertyGet(ExpressionSyntax? instance, IPropertySymbol property, SyntaxNode at)
    {
        if (IsAnonymous(property.ContainingType) && instance is not null) return AnonymousMember(Expr(instance), property, at);
        if (property.IsIndexer || Getter(property) is not { } getter) return Fail<Expr>(at, "this property read", new Const(0, HType.I32));
        return CallOf(getter, instance, [], at);
    }

    /// <summary>
    /// A call of the program's own method: static, or on a receiver (this when none is written). A virtual method is
    /// called through the receiver's VMT, except as base.M(), which calls that implementation directly (C#).
    /// </summary>
    Expr Invocation(InvocationExpressionSyntax inv)
    {
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol live && IsLiveObjects(live)) return new LiveObjects { Span = At(inv) };
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol classRefMethod && IsClassRef(classRefMethod.ContainingType)) return ClassRefCall(inv, classRefMethod);
        // T?.GetValueOrDefault(), and with a default of its own.
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "GetValueOrDefault" } orDefault && NullableOf(orDefault.ContainingType) is not null
            && inv.Expression is MemberAccessExpressionSyntax nullableAccess)
        {
            if (inv.ArgumentList.Arguments.Count == 0) return new ValueOf(Expr(nullableAccess.Expression), false) { Span = At(inv) };
            var held = Temporary(model.GetTypeInfo(nullableAccess.Expression).Type, nullableAccess.Expression);
            return new Sequence([new Assign(new LocalRef(held), Expr(nullableAccess.Expression)) { Span = At(inv) }],
                new Conditional(new HasValue(new LocalRef(held)), new ValueOf(new LocalRef(held), false), Expr(inv.ArgumentList.Arguments[0].Expression))) { Span = At(inv) };
        }
        // d(x): an invocation of a delegate (d.Invoke(x) goes through CallOn, its receiver the delegate). x.Invoke(a), Invoke a
        // field, a property or an event of a delegate type, invokes the delegate x.Invoke reads: told apart from the delegate's
        // own Invoke by its symbol, not its name (TO-DO "Native C#: A Call of a Member Named Invoke That Holds a Delegate").
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { MethodKind: MethodKind.DelegateInvoke } invoke
            && (inv.Expression is not MemberAccessExpressionSyntax invoked || model.GetSymbolInfo(invoked).Symbol is not IMethodSymbol))
            return new Invoke(Expr(inv.Expression), Arguments(inv.ArgumentList, invoke)) { Span = At(inv) };
        // Marshal.GetDelegateForFunctionPointer<TDelegate>(address): a delegate that calls the native code at the address, its
        // arguments and result passed as an export's, a bool as a byte (TO-DO "Platform: Delegates of Native Code"); zero throws
        // ArgumentNullException, as .NET's (NativeCore.NativeDelegates).
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "GetDelegateForFunctionPointer", TypeArguments: [var nativeDelegate] } forPointer
            && forPointer.ContainingType.ToDisplayString() == "System.Runtime.InteropServices.Marshal" && inv.ArgumentList.Arguments is [{ Expression: var nativeAddress }])
        {
            var checkedAddress = CoreCall("NativeCore.NativeDelegates", "Checked", inv, [], Expr(nativeAddress));
            return new H.Convert(new H.Convert(checkedAddress, new PointerType(HType.Void)) { Span = At(inv) }, Type(nativeDelegate, inv)) { Span = At(inv) };
        }
        // A call through a function pointer: managed delegate*<...> calls a preserve_none tail handler directly without a delegate
        // allocation; unmanaged delegate* unmanaged<...> goes through a native delegate thunk.
        if (model.GetTypeInfo(inv.Expression).Type is IFunctionPointerTypeSymbol { Signature: var pointerSignature })
        {
            var direct = pointerSignature.CallingConvention == System.Reflection.Metadata.SignatureCallingConvention.Default;
            var callConv = pointerSignature.CallingConvention switch
            {
                System.Reflection.Metadata.SignatureCallingConvention.Default => CallConvention.Default,
                System.Reflection.Metadata.SignatureCallingConvention.CDecl => CallConvention.Cdecl,
                System.Reflection.Metadata.SignatureCallingConvention.StdCall => CallConvention.StdCall,
                System.Reflection.Metadata.SignatureCallingConvention.ThisCall => CallConvention.ThisCall,
                System.Reflection.Metadata.SignatureCallingConvention.FastCall => CallConvention.FastCall,
                _ => pointerSignature.UnmanagedCallingConventionTypes
                    .Select(t => LibraryImports.CallConvFromTypeName(t.Name))
                    .FirstOrDefault(c => c is not null) ?? CallConvention.StdCall,
            };
            var called = new DelegateType([.. pointerSignature.Parameters.Select(p => Type(p.Type, inv))], Type(pointerSignature.ReturnType, inv))
            {
                ByRef = pointerSignature.Parameters.Any(p => p.RefKind != RefKind.None) ? [.. pointerSignature.Parameters.Select(p => p.RefKind != RefKind.None)] : [],
                CallingConvention = callConv,
            };
            return new Invoke(new H.Convert(Expr(inv.Expression), called) { Span = At(inv) }, Arguments(inv.ArgumentList, pointerSignature))
            {
                Span = At(inv),
                Direct = direct,
                PreserveNone = direct,
            };
        }
        // StringBuilder's Append and AppendLine of $"...": each part appended as .NET's handler appends it.
        if (BuilderInterpolation(inv) is { } builderInterpolation) return builderInterpolation;
        // A span's TryWrite of $"...": its parts written into the span as .NET's handler writes them.
        if (SpanInterpolation(inv) is { } spanInterpolation) return spanInterpolation;
        // string.Create(provider, $"..."), and with a buffer: the interpolated string, as $"..." is a string, its holes written
        // with the provider (TO-DO "Native C#: Cultures"), after the provider and the buffer, which changes nothing, the
        // result being a new string (TO-DO "M6: Binder: String Members").
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "Create", ContainingType.SpecialType: SpecialType.System_String, Parameters: [.., { RefKind: RefKind.Ref } handler] }
            && handler.Type.ToDisplayString() == "System.Runtime.CompilerServices.DefaultInterpolatedStringHandler"
            && inv.ArgumentList.Arguments is { Count: > 0 } createArguments && createArguments[^1].Expression is InterpolatedStringExpressionSyntax text)
        {
            var evaluated = new List<Stmt>();
            Expr? provider = null;
            foreach (var argument in createArguments.Take(createArguments.Count - 1))
            {
                if (model.GetConstantValue(argument.Expression) is { HasValue: true }) continue;
                var temporary = new LocalRef(Temporary(model.GetTypeInfo(argument.Expression).ConvertedType, argument.Expression)) { Span = At(argument) };
                evaluated.Add(new Assign(temporary, Expr(argument.Expression)) { Span = At(argument) });
                if (argument == createArguments[0]) provider = temporary;
            }
            var created = InterpolatedWith(text, provider);
            return evaluated.Count == 0 ? created : new Sequence([.. evaluated], created) { Span = At(inv) };
        }
        // FormattableString.Invariant($"..."): the interpolated string, its holes written with the invariant culture; and
        // CurrentCulture($"..."), with the current culture, as $"..." itself (TO-DO "Native C#: Cultures").
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "Invariant" or "CurrentCulture", IsStatic: true } formatted
            && formatted.ContainingType.ToDisplayString() == "System.FormattableString"
            && inv.ArgumentList.Arguments is [{ Expression: InterpolatedStringExpressionSyntax formattable }])
            return formatted.Name == "Invariant" ? InterpolatedWith(formattable, CoreCall("NativeCore.StaticCultureInfoMembers", "get_InvariantCulture", inv, [])) : Interpolated(formattable);
        // Vector64, Vector128 and Vector256's static and extension methods: HNIR's vector operations (TO-DO "M8: SIMD").
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol vectorMethod && IsVectorClass(vectorMethod.ContainingType) && !vectorMethod.ContainingType.IsGenericType)
        {
            var (method, vectorArguments) = VectorArguments(vectorMethod, inv);
            return VectorCall(method, vectorArguments, inv) ?? Fail<Expr>(inv, $"'{Generically(method.ContainingType)}.{method.Name}'", new Const(0, HType.I32));
        }
        // e.HasFlag(f) of an enum: (e & f) == f, e evaluated before f, each once. .NET's boxes f and throws when it is of
        // another enum, which is refused here.
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "HasFlag", ContainingType.SpecialType: SpecialType.System_Enum }
            && inv.Expression is MemberAccessExpressionSyntax flagged && model.GetTypeInfo(flagged.Expression).Type is { TypeKind: TypeKind.Enum } flags
            && inv.ArgumentList.Arguments is [{ Expression: var flag }])
        {
            if (!SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(flag).Type, flags)) return Fail<Expr>(inv, "HasFlag of another type's value", new Const(false, HType.Bool));
            string value = Temporary(flags, flagged.Expression), mask = Temporary(flags, flag);
            // The flag as its own enum, not converted to System.Enum as the call takes it.
            var flagValue = model.GetConstantValue(flag) is { HasValue: true, Value: { } constantFlag }
                ? new Const(ConstantOf(constantFlag, Type(flags, flag)), Type(flags, flag)) { Span = At(flag) } : Unconverted(flag);
            return new Sequence([new Assign(new LocalRef(value), Expr(flagged.Expression)) { Span = At(flagged.Expression) }, new Assign(new LocalRef(mask), flagValue) { Span = At(flag) }],
                new Binary(BinaryOp.Eq, new Binary(BinaryOp.And, new LocalRef(value), new LocalRef(mask)) { Span = At(inv) }, new LocalRef(mask)) { Span = At(inv) }) { Span = At(inv) };
        }
        // Enum's HasFlag, CompareTo and ToString(format) on a value of a type parameter constrained to System.Enum, and CompareTo,
        // ToString(format), Equals and GetHashCode on an enum's (TO-DO "Native C#: The Enum Constraint", "Native C#: Enum's
        // Members by Type and Format"): the core's EnumValues', generic in the enum, the value as it is; HasFlag's flag of the
        // receiver's type unconverted, .NET's throws for another type's, which is refused here. On an Enum, a box, CompareTo
        // and ToString(format) are the core's that take the box (its IComparable and IFormattable).
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { ContainingType.SpecialType: SpecialType.System_Enum, IsStatic: false, Name: "HasFlag" or "CompareTo" or "ToString" or "Equals" or "GetHashCode" or "GetTypeCode" } enumMethod
            && inv.Expression is MemberAccessExpressionSyntax enumAccess && model.GetTypeInfo(enumAccess.Expression).Type is { } enumReceiver
            && (enumReceiver is ITypeParameterSymbol { ConstraintTypes: var enumConstraints } && enumConstraints.Any(c => c.SpecialType == SpecialType.System_Enum) && enumMethod.Name is "HasFlag" or "CompareTo" or "ToString"
                || enumReceiver.TypeKind == TypeKind.Enum && enumMethod.Name is "CompareTo" or "ToString" or "Equals" or "GetHashCode" or "GetTypeCode"
                || enumReceiver.SpecialType == SpecialType.System_Enum && enumMethod.Name is "CompareTo" or "ToString")
            && model.Compilation.GetTypeByMetadataName("NativeCore.EnumValues")?.GetMembers(enumMethod.Name).OfType<IMethodSymbol>()
                .FirstOrDefault(h => h.Parameters.Length == enumMethod.Parameters.Length + 1 && h.IsGenericMethod == (enumReceiver.SpecialType != SpecialType.System_Enum)) is { } enumHelper
            && inv.ArgumentList.Arguments.Count == enumMethod.Parameters.Length)
        {
            if (!enumHelper.IsGenericMethod)
                return new Call(CSharpFrontend.NameOf(enumHelper), [Expr(enumAccess.Expression), Expr(inv.ArgumentList.Arguments[0].Expression)]) { Span = At(inv) };
            // The value, then the argument, if any (GetHashCode has none).
            var enumArguments = ImmutableArray.CreateBuilder<Expr>();
            enumArguments.Add(Expr(enumAccess.Expression));
            if (enumMethod.Name == "HasFlag")
            {
                var enumFlag = inv.ArgumentList.Arguments[0].Expression;
                if (!SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(enumFlag).Type, enumReceiver)) return Fail<Expr>(inv, "HasFlag of another type's value", new Const(false, HType.Bool));
                enumArguments.Add(Unconverted(enumFlag));
            }
            else foreach (var enumArgument in inv.ArgumentList.Arguments) enumArguments.Add(Expr(enumArgument.Expression));
            return new Call(CSharpFrontend.NameOf(enumHelper), enumArguments.ToImmutable()) { Span = At(inv), TypeArguments = [TypeArgument(enumReceiver, inv)] };
        }
        if (model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "GetValues", ContainingType.SpecialType: SpecialType.System_Enum, TypeArguments: [INamedTypeSymbol { TypeKind: TypeKind.Enum } valued] })
            return EnumValues(valued, inv);
        if (model.GetSymbolInfo(inv).Symbol is not IMethodSymbol target || IsHelper(target))
            return Fail<Expr>(inv, "a call of this method, or Free inside an expression", new Const(0, HType.I32));
        // x.M(a) with an extension method: the static method it is, x its first argument, converted as C# converts it.
        if (target.ReducedFrom is not null && target.GetConstructedReducedFrom() is { } extension && inv.Expression is MemberAccessExpressionSyntax extended)
            return CallOf(extension, null, [Receiving(extended.Expression, extension.Parameters[0].Type), .. Arguments(inv.ArgumentList, target)], inv);
        // .NET's TryFormat into chars (a type's own, or ISpanFormattable's) that the core does not implement, which C# binds
        // where a program's span converts to .NET's: the core's NativeCoreFormattableExtensions.TryFormat<T>, which C# bound
        // such a call to before (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments").
        if (FormattableFallback(target, inv) is { } fallback && inv.Expression is MemberAccessExpressionSyntax formatCall)
            return CallOf(fallback, null, [Receiving(formatCall.Expression, fallback.Parameters[0].Type), .. Arguments(inv.ArgumentList, target)], inv);
        return CallOf(target, (inv.Expression as MemberAccessExpressionSyntax)?.Expression, Arguments(inv.ArgumentList, target), inv);
    }

    /// <summary>
    /// The core's TryFormat into the core's chars for x.TryFormat(chars, out n, format, provider) where C# binds .NET's
    /// own (an ISpanFormattable's, through a type parameter or the interface, or a type's) and the core has no member of
    /// the type for it (NativeCore.Implementation): NativeCoreFormattableExtensions.TryFormat&lt;T&gt; of the receiver's type,
    /// which writes the text of IFormattable.ToString (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments").
    /// </summary>
    IMethodSymbol? FormattableFallback(IMethodSymbol target, InvocationExpressionSyntax inv)
    {
        if (target is not { Name: "TryFormat", IsStatic: false, Parameters: [{ Type: INamedTypeSymbol { Name: "Span", TypeArguments: [{ SpecialType: SpecialType.System_Char }] } destination }, { RefKind: RefKind.Out }, _, _] }
            || target.Locations.Any(l => l.IsInSource) || destination.OriginalDefinition.Locations.Any(l => l.IsInSource)
            || NativeCore.Implementation(target, model.Compilation) is not null
            || inv.Expression is not MemberAccessExpressionSyntax { Expression: var receiver } || model.GetTypeInfo(receiver).Type is not { } type)
            return null;
        return model.Compilation.GetTypeByMetadataName("NativeCoreFormattableExtensions")?.GetMembers("TryFormat").OfType<IMethodSymbol>().FirstOrDefault() is { } core
            ? core.Construct(type) : null;
    }

    /// <summary>An extension method's receiver as its first parameter takes it: as it is, a span conversion, or an implicit reference conversion.</summary>
    Expr Receiving(ExpressionSyntax receiver, ITypeSymbol parameter)
    {
        // Roslyn may give the receiver its conversion to the parameter itself (a span's, in C# 14): Expr makes it.
        if (SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(receiver).ConvertedType, parameter)
            && !SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(receiver).Type, parameter))
            return Expr(receiver);
        var value = Expr(receiver);
        if (model.GetTypeInfo(receiver).Type is not { } type) return value;
        var conversion = model.Compilation.ClassifyConversion(type, parameter);
        if (conversion.IsIdentity) return value;
        if (conversion.IsSpan && parameter is INamedTypeSymbol span) return SpanConversion(value, type, span, receiver);
        // By reference as Adapted converts it, an array that would natively be another refused (TO-DO "Native C#: An Array Whose
        // Elements Change Their Representation Converted as the Same Array").
        if (conversion is not { IsImplicit: true, IsReference: true }) return Fail(receiver, "this extension method's receiver", value);
        return Adapted(value, type, parameter, receiver) ?? Fail(receiver, $"an array converted to '{Generically(parameter)}' as an extension method's receiver", value);
    }

    /// <summary>
    /// A call of a method or accessor of the program, or of a native interface (IDisposable.Dispose from the core), with
    /// its receiver first: <paramref name="instance"/>, or this when none is written. C# evaluates the receiver, then
    /// the arguments; the call then fails on a null receiver.
    /// </summary>
    Expr CallOf(IMethodSymbol target, ExpressionSyntax? instance, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        if (target.MethodKind == MethodKind.LocalFunction) return LocalCall(target, arguments, at);
        // An anonymous object's Equals, GetHashCode and ToString: object's, on a box of it, whose VMT has its own (TO-DO "M6: Binder: Query Expressions").
        if (instance is not null && model.GetTypeInfo(instance).Type is { } anonymousType && IsAnonymous(anonymousType)
            && (NativeCore.IsObjectMethod(target) ? target : NativeCore.ObjectMethodOf(target)) is { } anonymousMethod)
            return CallOn(anonymousMethod, new H.Convert(ToObject(Expr(instance), anonymousType, at), new ClassType(NativeCore.ObjectName)) { Span = At(at) }, false, arguments, at);
        // A view's distinct type (the across draft's section 6.14): its ToString the text of its conversion, as its holes write it
        // (TextOf); its Equals and GetHashCode object's, on its box, whose VMT compares and hashes its bits, as .NET's a struct's.
        if (instance is not null && model.GetTypeInfo(instance).Type is { } distinctType && Distinct(distinctType) is not null
            && (NativeCore.IsObjectMethod(target) ? target : NativeCore.ObjectMethodOf(target)) is { Name: "ToString" or "Equals" or "GetHashCode" } distinctMethod)
        {
            if (distinctMethod.Name == "ToString") return TextOf(Expr(instance), distinctType, at);
            core.UnionWith(NativeCore.ValueMethodNames(distinctMethod));
            return CallOn(distinctMethod, new H.Convert(ToObject(Expr(instance), distinctType, at), new ClassType(NativeCore.ObjectName)) { Span = At(at) }, false, arguments, at);
        }
        // An instance extension member: its static function, the receiver first (TO-DO "M6: Binder: Refusals V").
        if (ExtensionReceiver(target) is { } extended && instance is not null)
            return new Call(CSharpFrontend.NameOf(target), [Receiving(instance, extended.Type), .. arguments]) { Span = At(at) };
        // A base's member flattened into a native interface (MoveNext and Dispose on an IEnumerator<T>): its slot.
        if (instance is not null && model.GetTypeInfo(instance).Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } receiverInterface
            && IsNativeInterface(receiverInterface) && arguments.IsEmpty && !SymbolEqualityComparer.Default.Equals(target.ContainingType.OriginalDefinition, receiverInterface.OriginalDefinition)
            && InterfaceMethods(receiverInterface).Contains(target, SymbolEqualityComparer.Default))
            return SlotCall(receiverInterface, target, Unconverted(instance), at);
        // object's methods take a native class object: an object or interface reference is converted to the root class;
        // a string, an array or a value would need a box (TO-DO "Boxing").
        // Enum's overrides of object's methods (ToString, Equals, GetHashCode) on a value of a type parameter constrained to
        // System.Enum, or on an Enum, a box, are object's (TO-DO "Native C#: The Enum Constraint").
        if (instance is not null && model.GetTypeInfo(instance).Type is ITypeParameterSymbol or { SpecialType: SpecialType.System_Enum } && target.ContainingType.SpecialType == SpecialType.System_Enum
            && NativeCore.ObjectMethodOf(target) is { } enumObjectMethod)
            target = enumObjectMethod;
        // ValueType's overrides of them, which Roslyn binds on a value of a type parameter constrained to struct, are object's too: the
        // constrained call below (TO-DO "Native C#: ValueType's Methods on a Type Parameter Constrained to struct").
        if (instance is not null && model.GetTypeInfo(instance).Type is ITypeParameterSymbol && target.ContainingType.SpecialType == SpecialType.System_ValueType
            && NativeCore.ObjectMethodOf(target) is { } valueTypeObjectMethod)
            target = valueTypeObjectMethod;
        // A call through a type parameter's interface constraint, or of object's methods on a value of a type parameter:
        // a constrained call, which the specialization pass resolves for the type argument.
        if (instance is not null && model.GetTypeInfo(instance).Type is ITypeParameterSymbol constrained && !target.IsStatic
            && (target.ContainingType.TypeKind == TypeKind.Interface || NativeCore.IsObjectMethod(target)))
        {
            // On a primitive type or string, object's method is the core's value method for it.
            core.UnionWith(NativeCore.ValueMethodNames(target));
            return new ConstrainedCall(Type(constrained, instance), CSharpFrontend.NameOf(target), [Expr(instance), .. arguments])
                { Span = At(at), TypeArguments = [.. TypeArgumentsOf(target.ContainingType, at), .. target.IsGenericMethod ? target.TypeArguments.Select(a => TypeArgument(a, at)) : []] };
        }
        // GetType(): a value's type is known where it is written; an object's is its descriptor's (TO-DO "M9: Type Identity").
        // Without an instance, it is this's: a struct's own type, or the object's.
        if (target is { Name: "GetType", Parameters.IsEmpty: true, ContainingType.SpecialType: SpecialType.System_Object })
        {
            var instanceType = instance is null ? model.GetEnclosingSymbol(at.SpanStart)?.ContainingType : model.GetTypeInfo(instance).Type;
            if (instanceType is { IsValueType: true } && NullableOf(instanceType) is null && instanceType is not ITypeParameterSymbol)
            {
                var named = CoreCall("NativeCore.RuntimeType", "Of", at, [], new TypeName(TypeArgument(instanceType, at)) { Span = At(at) });
                return instance is null ? named : new Sequence([new ExprStmt(Expr(instance)) { Span = At(instance) }], named) { Span = At(at) };
            }
            if (instanceType is null || NullableOf(instanceType) is not null) return Fail<Expr>(at, "GetType of a nullable value", new Const(null, HType.Null));
            var value = instance is null ? ThisRef(at) : Expr(instance);
            // A rectangular array's is its object's (TO-DO "Native C#: Rectangular Arrays as Objects").
            var asObject = instanceType is IArrayTypeSymbol { Rank: > 1 } rectangularInstance ? RectangularObject(value, rectangularInstance, at)
                : instanceType.SpecialType == SpecialType.System_Object ? value : new H.Convert(value, HType.Object) { Span = At(at) };
            return CoreCall("NativeCore.RuntimeType", "OfObject", at, [], asObject);
        }
        // An enum's ToString: its value method, the member's name.
        if (instance is not null && model.GetTypeInfo(instance).Type is { TypeKind: TypeKind.Enum } enumType
            && (NativeCore.IsObjectMethod(target) ? target : NativeCore.ObjectMethodOf(target)) is { Name: "ToString" })
            return new Call(EnumToString(enumType), [Expr(instance)]) { Span = At(at) };
        // object's method on a primitive type or a string, or the type's override of it (Roslyn binds 5.GetHashCode() to
        // int's): the core's value method, C#'s value semantics. An enum is not one of these types.
        if (instance is not null && (NativeCore.IsObjectMethod(target) ? target : NativeCore.ObjectMethodOf(target)) is { } objectMethod
            && NativeCore.ValueTypeOf(model.GetTypeInfo(instance).Type) is { } valueType && NativeCore.ValueMethodName(valueType, objectMethod) is { } valueMethod)
        {
            core.Add(valueMethod);
            return new Call(valueMethod, [Expr(instance), .. arguments]) { Span = At(at) };
        }
        if (NativeCore.IsObjectMethod(target) && instance is not BaseExpressionSyntax)
        {
            var type = instance is null ? model.GetEnclosingSymbol(at.SpanStart)?.ContainingType : model.GetTypeInfo(instance).Type;
            // An Enum is a box too (TO-DO "Native C#: The Enum Constraint").
            if (instance is not null && (type?.SpecialType is SpecialType.System_Object or SpecialType.System_Enum || type?.TypeKind == TypeKind.Interface))
            {
                // The object may be a string or a box, whose descriptor's VMT calls the value methods: the module gets them.
                core.UnionWith(NativeCore.ValueMethodNames(target));
                return CallOn(target, new H.Convert(Expr(instance), new ClassType(NativeCore.ObjectName)) { Span = At(instance) }, false, arguments, at);
            }
            // A struct's own override, called on its place; C# would call ValueType's default, which needs reflection.
            if (IsProgramStruct(type))
                return type!.GetMembers(target.Name).OfType<IMethodSymbol>().FirstOrDefault(o => SymbolEqualityComparer.Default.Equals(NativeCore.ObjectMethodOf(o), target)) is { } own
                    ? CallOf(own, instance, arguments, at)
                    : Fail<Expr>(at, "object's methods on a struct that does not override them", new Const(0, HType.I32));
            // An array's: through object, whose methods its descriptor's VMT has; a rectangular array's, its object's (TO-DO "Native C#:
            // Rectangular Arrays as Objects").
            if (instance is not null && type is IArrayTypeSymbol arrayType)
            {
                var arrayObject = arrayType.Rank > 1 ? RectangularObject(Expr(instance), arrayType, instance) : new H.Convert(Expr(instance), HType.Object) { Span = At(instance) };
                return CallOn(target, new H.Convert(arrayObject, new ClassType(NativeCore.ObjectName)) { Span = At(instance) }, false, arguments, at);
            }
            if (instance is not null && !IsNativeClass(type)) return Fail<Expr>(at, "object's methods on a string, an array or a value", new Const(0, HType.I32));
        }
        // A struct's method works on a place; a struct value that is not one (a call's result, a read-only field, an
        // in parameter) gets a copy, as C# makes.
        if (!target.IsStatic && IsNativeStruct(target.ContainingType) && instance is not null && !IsPlaceSyntax(instance))
        {
            var copy = Temporary(target.ContainingType, instance);
            return new Sequence([new Assign(new LocalRef(copy), Expr(instance)) { Span = At(at) }],
                CallOn(target, new LocalRef(copy), false, arguments, at)) { Span = At(at) };
        }
        return CallOn(target, target.IsStatic ? null : instance is null ? ThisRef(at) : InstanceOf(instance, target.ContainingType), instance is BaseExpressionSyntax, arguments, at);
    }

    /// <summary>
    /// The static types of a call's arguments, by parameter, and of its receiver (-1), before an implicit conversion:
    /// what the core's implementation of a .NET member taking `System.Array` takes its element type from.
    /// </summary>
    Func<int, ITypeSymbol?> ArgumentTypes(SyntaxNode at)
    {
        var operation = model.GetOperation(at);
        var instance = operation switch { IInvocationOperation i => i.Instance, IPropertyReferenceOperation p => p.Instance, _ => null };
        var arguments = operation is IInvocationOperation invocation ? invocation.Arguments : [];
        // typeof(X) is X, which a core implementation generic in it takes in .NET's Type's place (NativeCore.Constructed): an
        // enum's, or a type parameter's constrained to System.Enum (TO-DO "Native C#: Enum's Members by Type and Format"), or
        // any type's where the implementation's type parameter is unconstrained (Convert.ChangeType; TO-DO "Native C#: The
        // Surface Report's Rest"); not void's or a pointer's, which are no type arguments.
        static ITypeSymbol? Before(IOperation? value) => value is IConversionOperation { IsImplicit: true } c ? c.Operand.Type
            : value is ITypeOfOperation { TypeOperand: var operand } && operand.SpecialType != SpecialType.System_Void && operand is not (IPointerTypeSymbol or IFunctionPointerTypeSymbol) ? operand
            : value?.Type;
        return i => i < 0 ? Before(instance) : Before(arguments.FirstOrDefault(a => a.Parameter?.Ordinal == i)?.Value);
    }

    /// <summary>Whether an expression denotes a place a struct's method may change: a variable, a writable field of one, an array element.</summary>
    bool IsPlaceSyntax(ExpressionSyntax e) => e switch
    {
        ThisExpressionSyntax => true,
        ParenthesizedExpressionSyntax p => IsPlaceSyntax(p.Expression),
        ElementAccessExpressionSyntax when IsArrayElement(e, out _, out _) => true,
        _ => model.GetSymbolInfo(e).Symbol switch
        {
            ILocalSymbol => true,
            IParameterSymbol p => p.RefKind != RefKind.In,
            IFieldSymbol { IsReadOnly: true } => false,
            IFieldSymbol f => f.IsStatic || !IsProgramStruct(f.ContainingType) || e is not MemberAccessExpressionSyntax m || IsPlaceSyntax(m.Expression),
            _ => false,
        },
    };

    /// <summary>A type as a refusal names it: a constructed generic type by its definition, so the gap report counts its uses together.</summary>
    static string Generically(ITypeSymbol type) => (type is INamedTypeSymbol named ? named.OriginalDefinition : type).ToDisplayString();

    /// <summary>
    /// The globals of constant bytes the tree being lowered makes (ConstantData), each once, in the order first made, while a tree is
    /// lowered (CSharpFrontend.LowerTree, which adds them to its LoweredTrees); null elsewhere, where ConstantData is refused.
    /// </summary>
    [ThreadStatic] internal static List<Global>? t_data;

    /// <summary>
    /// NativeCore.Intrinsics.ConstantData of a constant string (Documents/architecture/core-math-library-v1-draft.md, section 5.5): a
    /// read-only global of type u16[n], its bytes the string's n units little-endian, named by its content (Global.DataName) and listed
    /// once (t_data), the call's value its address as a byte*; the string itself is never made. NC0001 for an argument that is not a
    /// constant string of at least one unit.
    /// </summary>
    Expr ConstantData(Expr units, SyntaxNode at)
    {
        if (units is not Const { Value: string text } || text.Length == 0 || t_data is not { } listed)
            return Fail<Expr>(at, "Intrinsics.ConstantData of what is not a constant string of at least one unit, or outside a tree's lowering,", new Const(null, HType.Null));
        var bytes = new byte[2 * text.Length];
        for (var i = 0; i < text.Length; i++)
        {
            bytes[2 * i] = (byte)text[i];
            bytes[2 * i + 1] = (byte)(text[i] >> 8);
        }
        var data = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsImmutableArray(bytes);
        var name = Global.DataName(HType.U16, data);
        var known = false;
        foreach (var g in listed) known |= g.Name == name;
        if (!known) listed.Add(new Global(name, new FixedBufferType(HType.U16, text.Length)) { Span = At(at), Data = data, ReadOnly = true });
        return new H.Convert(new AddressOf(new GlobalRef(name) { Span = At(at) }) { Span = At(at) }, new PointerType(HType.U8)) { Span = At(at) };
    }

    /// <summary>
    /// Unsafe's members over references, and MemoryMarshal's GetReference and a span's GetPinnableReference (TO-DO "M6:
    /// Binder: .NET Members III"), as places and addresses: a reference is the place it refers to, its address that of
    /// the place, which stays put, since nothing moves objects. AsRef of a reference is the place itself; of a pointer,
    /// the T there (null for NullRef). As and AddByteOffset reinterpret the place's address; ReadUnaligned reads a T
    /// there. A span's first element is null when it is empty, as fixed gives it. Null for any other method.
    /// </summary>
    Expr? Reference(IMethodSymbol target, Expr? receiver, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        Expr Cast(Expr e, HType t) => new H.Convert(e, t) { Span = At(at) };
        Expr Address(Expr place) => new AddressOf(place) { Span = At(at) };
        Expr Pointed(Expr pointer, ITypeSymbol t) => new Deref(Cast(pointer, new PointerType(TypeArgument(t, at)))) { Span = At(at) };
        if (target is { Name: "GetPinnableReference", Parameters: [], ContainingType: { Name: "Span" or "ReadOnlySpan", TypeArguments: [var spanned] } spanType }
            && receiver is not null && NativeCore.IsCore(target))
            return Pointed(CoreCall("NativeCore.Pointers", spanType.Name == "Span" ? "SpanReference" : "Reference", at, [TypeArgument(spanned, at)], receiver), spanned);
        var holder = target.ContainingType.ToDisplayString();
        if (holder is not ("System.Runtime.CompilerServices.Unsafe" or "System.Runtime.InteropServices.MemoryMarshal")) return null;
        bool ByReference(int i) => target.Parameters.Length > i && target.Parameters[i].RefKind != RefKind.None;
        if (holder == "System.Runtime.InteropServices.MemoryMarshal")
            return target is { Name: "GetReference", TypeArguments: [var element], Parameters: [{ Type: var span }] }
                ? Pointed(CoreCall("NativeCore.Pointers", span.Name == "Span" ? "SpanReference" : "Reference", at, [TypeArgument(element, at)], arguments[0]), element)
                : null;
        return (target.Name, target.TypeArguments) switch
        {
            ("AsRef", [_]) when ByReference(0) => arguments[0],
            ("AsRef", [var t]) => Pointed(arguments[0], t),
            ("NullRef", [var t]) => Pointed(new Const(null, HType.Null) { Span = At(at) }, t),
            ("IsNullRef", [_]) => new Binary(BinaryOp.Eq, Cast(Address(arguments[0]), new PointerType(HType.Void)), new Const(null, HType.Null) { Span = At(at) }) { Span = At(at) },
            ("AreSame", [_]) => new Binary(BinaryOp.Eq, Address(arguments[0]), Address(arguments[1])) { Span = At(at) },
            ("AsPointer", [_]) => Cast(Address(arguments[0]), new PointerType(HType.Void)),
            ("As", [_, var to]) when ByReference(0) => Pointed(Address(arguments[0]), to),
            ("AddByteOffset", [var t]) when ByReference(0) => Pointed(new Binary(BinaryOp.Add, Cast(Address(arguments[0]), new PointerType(HType.U8)), arguments[1]) { Span = At(at) }, t),
            ("Add", [_]) when ByReference(0) => new Deref(new Binary(BinaryOp.Add, Address(arguments[0]), arguments[1]) { Span = At(at) }) { Span = At(at) },
            ("ReadUnaligned" or "Read", [var t]) when ByReference(0) => Pointed(Address(arguments[0]), t),
            _ => null,
        };
    }

    /// <summary>
    /// A static abstract or virtual member of an interface, which C# calls only through a type parameter (C# 11's `T.Zero`,
    /// `a + b` of a T, `T.Parse(s, null)`; TO-DO "Native C#: Generic Math"): a static constrained call on the type the
    /// operation names (Roslyn's ConstrainedToType), which the specialization pass resolves for the type argument. A .NET
    /// interface's member that the core does not define (one whose signature has a type it lacks) is refused.
    /// </summary>
    Expr StaticConstrained(IMethodSymbol target, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var constrained = model.GetOperation(at) switch
        {
            IInvocationOperation i => i.ConstrainedToType,
            IBinaryOperation b => b.ConstrainedToType,
            IUnaryOperation u => u.ConstrainedToType,
            IPropertyReferenceOperation p => p.ConstrainedToType,
            ICompoundAssignmentOperation c => c.ConstrainedToType,
            IIncrementOrDecrementOperation d => d.ConstrainedToType,
            IConversionOperation c => c.ConstrainedToType,
            _ => null,
        };
        if (constrained is null)
            return Fail<Expr>(at, $"this use of the static member '{Generically(target.ContainingType)}.{target.Name}'", new Const(0, HType.I32));
        if (!InProgram(target) && !(IsNativeInterface(target.ContainingType) && NativeCore.DefinesStatic(target.OriginalDefinition)))
            return Fail<Expr>(at, $"'{Generically(target.ContainingType)}.{target.Name}', a static member the native core does not define yet,", new Const(0, HType.I32));
        return new ConstrainedCall(Type(constrained, at), CSharpFrontend.NameOf(target), arguments)
        {
            Span = At(at),
            Static = true,
            TypeArguments = [.. TypeArgumentsOf(target.ContainingType, at), .. target.IsGenericMethod ? target.TypeArguments.Select(a => TypeArgument(a, at)) : []],
        };
    }

    /// <summary>A call on a receiver already lowered; <paramref name="direct"/> calls a virtual method without dispatch (base.M()).</summary>
    Expr CallOn(IMethodSymbol target, Expr? receiver, bool direct, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        if (target.MethodKind == MethodKind.DelegateInvoke && receiver is not null) return new Invoke(receiver, arguments) { Span = At(at) };
        if (target is { IsStatic: true, ContainingType.TypeKind: TypeKind.Interface } && (target.IsAbstract || target.IsVirtual)) return StaticConstrained(target, arguments, at);
        // A struct's method takes its receiver by reference: a value that is no place (a T?'s value, a pattern's) is held
        // in a temporary first (TO-DO "M6: Binder: the Platform's Stages").
        if (receiver is ValueOf or Unbox or Conditional or Default && !target.IsStatic && IsProgramStruct(target.ContainingType))
        {
            var held = new LocalRef(Temporary(target.ContainingType, at)) { Span = At(at) };
            return new Sequence([new Assign(held, receiver) { Span = At(at) }], CallOn(target, held, direct, arguments, at)) { Span = At(at) };
        }
        if (ExtensionReceiver(target) is not null && receiver is not null) return new Call(CSharpFrontend.NameOf(target), [receiver, .. arguments]) { Span = At(at) };
        if (Reference(target, receiver, arguments, at) is { } reference) return reference;
        // The core's pointer intrinsics of a type argument: its size, an element read through a pointer or the place of it
        // that a reference to it is (RefElement, TO-DO "M6: Binder: Span Element References"), an element's address.
        if (target is { IsExtern: true, TypeArguments: [var pointed] } && NativeCore.IsCore(target) && target.Name is "SizeOf" or "ReadElement" or "RefElement" or "PointerOf")
            return target.Name switch
            {
                "SizeOf" => new SizeOf(TypeArgument(pointed, at)) { Span = At(at) },
                "ReadElement" or "RefElement" => PointerElement(new H.Convert(arguments[0], new PointerType(TypeArgument(pointed, at))) { Span = At(at) }, arguments[1], at),
                _ => new H.Convert(new AddressOf(new ArrayElement(arguments[0], arguments[1]) { Span = At(at) }) { Span = At(at) }, new PointerType(HType.Void)) { Span = At(at) },
            };
        // PointerOfChar(text, index): a string's char's address, to read through (TO-DO "M6: Binder: Read-Only Span References").
        if (target is { IsExtern: true, Name: "PointerOfChar" } && NativeCore.IsCore(target) && arguments.Length == 2)
            return new H.Convert(new AddressOf(new StringChar(arguments[0], arguments[1]) { Span = At(at) }) { Span = At(at) }, new PointerType(HType.Void)) { Span = At(at) };
        // ConstantData("…"): a read-only table of the literal's units, never made a string (Documents/architecture/core-math-library-v1-draft.md, section 5.5).
        if (target is { IsExtern: true, Name: "ConstantData" } && NativeCore.IsCore(target) && arguments.Length == 1)
            return ConstantData(arguments[0], at);
        // ContainsReferences<T>(): of the type argument, which the specialization pass closes.
        if (target is { IsExtern: true, Name: "ContainsReferences", TypeArguments: [var examined] } && NativeCore.IsCore(target))
            return new ContainsReferences(TypeArgument(examined, at)) { Span = At(at) };
        // Created<T>(): new T() of a class-constrained type parameter (TO-DO "M6: Binder: the Platform's Stages").
        if (target is { IsExtern: true, Name: "Created", TypeArguments: [var made] } && NativeCore.IsCore(target))
            return new NewOf(TypeArgument(made, at)) { Span = At(at) };
        if (target.IsExtern && NativeCore.IsCore(target) && NativeCore.SystemLibraryOf(target.ContainingType) is not null)
            return new Call(CSharpFrontend.NameOf(target), arguments) { Span = At(at) };
        if (target.IsExtern && NativeCore.IsCore(target))
            return NativeCore.Intrinsic(target, arguments) is { } operation ? operation with { Span = At(at) }
                : Fail<Expr>(at, $"'{target.ToDisplayString()}', {NativeCore.RefusalOfExtern(target)}", new Const(0, HType.I32));
        // A method of .NET's ValueTuple or span, which is the core's natively (IsProgramStruct): the core's (TO-DO "Native C#: DivRem in Generic Math").
        if (!InProgram(target) && CoreTwinMethod(target) is { } twinMethod) return CallOn(twinMethod, receiver, direct, arguments, at);
        // A .NET member that the core implements as source (NativeCore.Implementation): a call of that static method,
        // with the receiver first for an instance member.
        if (!InProgram(target) && NativeCore.Implementation(target, model.Compilation, ArgumentTypes(at)) is { } implementation)
            // An extern implementation is one the core declares and does not implement yet (TO-DO "Native C#: Version's Parsing").
            return implementation.IsExtern ? Fail<Expr>(at, $"'{target.ToDisplayString()}', which the native core does not implement yet,", new Const(0, HType.I32)) : new Call(CSharpFrontend.NameOf(implementation), target.IsStatic ? arguments : [receiver!, .. arguments])
                { Span = At(at), TypeArguments = implementation.IsGenericMethod ? [.. implementation.TypeArguments.Select(a => TypeArgument(a, at))] : [] };
        // A .NET class's override of one of object's methods, where the core stands in for the class: object's method,
        // which the stand-in's VMT fills.
        if (!InProgram(target) && NativeCore.StandInName(target.ContainingType) is not null && NativeCore.ObjectMethodOf(target) is { } overridden)
            return CallOn(overridden, receiver, direct, arguments, at);
        // Delegate's Equals and GetHashCode (MulticastDelegate's overrides): object's, on the delegate as an object, whose slots in
        // the delegates' descriptor compare and hash by method and target, as .NET's (TO-DO "Native C#: Delegates Equal by Method and Target").
        if (!InProgram(target) && receiver is not null && target.ContainingType.SpecialType is SpecialType.System_Delegate or SpecialType.System_MulticastDelegate
            && target.Name is "Equals" or "GetHashCode" && NativeCore.ObjectMethodOf(target) is { } delegateMethod)
            return CallOn(delegateMethod, new H.Convert(receiver, new ClassType(NativeCore.ObjectName)) { Span = At(at) }, false, arguments, at);
        // ValueType's Equals and GetHashCode on a struct that does not override them: object's, on a box of the value, whose
        // VMT has the struct's .NET comparison (ValueTypeEquality); Nullable<T>'s Equals, its value's boxed, or null (TO-DO "M6: Binder: Objects II").
        if (!InProgram(target) && receiver is not null && target.ContainingType.SpecialType == SpecialType.System_ValueType
            && target.Name is "Equals" or "GetHashCode" && NativeCore.ObjectMethodOf(target) is { } valueTypeMethod)
            return CallOn(valueTypeMethod, new H.Convert(new Box(receiver) { Span = At(at) }, new ClassType(NativeCore.ObjectName)) { Span = At(at) }, false, arguments, at);
        if (!InProgram(target) && receiver is not null && target.ContainingType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            && target is { Name: "Equals", Parameters.Length: 1 })
            return CoreCall("NativeCore.Equality", "Same", at, [HType.Object], ToObject(receiver, target.ContainingType, at), arguments[0]);
        // Nullable<T>'s GetHashCode and ToString: its value's, boxed, or 0 and "" without one, as .NET's (TO-DO "Native C#: Random, Guid,
        // BitConverter, Nullable and Lazy: the Rest").
        if (!InProgram(target) && receiver is not null && target.ContainingType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            && target is { Name: "GetHashCode" or "ToString", Parameters.Length: 0 })
            return CoreCall("NativeCore.Equality", target.Name == "GetHashCode" ? "Hash" : "Text", at, [HType.Object], ToObject(receiver, target.ContainingType, at));
        // object.MemberwiseClone: the copy its class's chain makes through its virtual (MemberwiseCopy; TO-DO "M6: Binder: MemberwiseClone").
        if (target is { Name: "MemberwiseClone", ContainingType.SpecialType: SpecialType.System_Object } && receiver is not null
            && model.GetEnclosingSymbol(at.SpanStart)?.ContainingType is { } caller && CloneRootOf(caller) is { } cloneRoot)
        {
            INamedTypeSymbol rootType = caller;
            while (!SymbolEqualityComparer.Default.Equals(rootType.OriginalDefinition, cloneRoot)) rootType = rootType.BaseType!;
            return new VirtualCall(CopyName(cloneRoot), [new H.Convert(receiver, Type(rootType, at)) { Span = At(at) }]) { Span = At(at), TypeArguments = TypeArgumentsOf(rootType, at) };
        }
        // NativeRegions' methods and NativeDiagnostics.CommittedBytes() from the platform's helper library: HNIR RegionCall and
        // the memory the process has committed (TO-DO "Self-Hosting: Who Frees Roslyn's Objects (M10)").
        if (RegionOperation(target) is { } region) return new RegionCall(region, arguments) { Span = At(at) };
        if (target.ContainingAssembly?.Name == CSharpFrontend.PlatformHelpers && target is { Name: "CommittedBytes", ContainingType.Name: "NativeDiagnostics" })
            return new SystemValue(SystemValueKind.Committed) { Span = At(at) };
        // Object.AcquireException from the helper library: the runtime's Acquire.
        if (target.ContainingAssembly?.Name == "NativeCSharp.Helpers" && target.Name == "AcquireException")
            return IsException(target.TypeArguments[0]) ? CoreCall(Lifetime, "Acquire", at, [Type(target.TypeArguments[0], at)], arguments[0])
                : Fail<Expr>(at, "AcquireException of an object that is not an exception", new Const(null, HType.Null));
        if (!(InProgram(target) || NativeCore.IsObjectMethod(target) || NativeCore.DefinesStruct(target.ContainingType)
            || target.ContainingType.TypeKind == TypeKind.Interface && IsNativeInterface(target.ContainingType) && NativeCore.HasSlot(target)))
        {
            // Enum's members of a Type take the enum's typeof (TO-DO "Native C#: Enum's Members by Type and Format"): natively there are no run-time types.
            if (target is { IsStatic: true, ContainingType.SpecialType: SpecialType.System_Enum } && target.Parameters.Any(p => NativeCore.IsSystemType(p.Type)))
                return Fail<Expr>(at, $"'Enum.{target.Name}' of a Type that is not an enum's typeof(E): natively there are no run-time types, so the enum must be known at compile time;", new Const(0, HType.I32));
            return Fail<Expr>(at, $"a call of '{Generically(target.ContainingType)}.{target.Name}', a method outside the program,", new Const(0, HType.I32));
        }
        // A generic method of an interface: a virtual call of the one class's method that implements it for every type of
        // the program that implements the interface (Roslyn's IOperation.Accept, its Operation's), the receiver cast to that
        // class, through the class's table (TO-DO "Self-Hosting: The Gaps"); otherwise, below, a virtual call of the interface's
        // slot for the call's type arguments, which the specialization pass makes (TO-DO "Native C#: Generic Methods Through Interfaces").
        if (target is { IsGenericMethod: true, IsStatic: false, ContainingType.TypeKind: TypeKind.Interface } && receiver is not null
            && InterfaceRoot(target.OriginalDefinition) is { } rootMethod)
        {
            var rootCall = rootMethod.Construct([.. target.TypeArguments]);
            return new VirtualCall(CSharpFrontend.NameOf(rootCall), [new H.Convert(receiver, Type(rootMethod.ContainingType, at)) { Span = At(at) }, .. arguments])
                { Span = At(at), TypeArguments = [.. rootCall.TypeArguments.Select(a => TypeArgument(a, at))] };
        }
        // A generic method's call names its type arguments, Roslyn's inferred or written ones.
        ImmutableArray<HType> typeArguments = [.. TypeArgumentsOf(target.ContainingType, at), .. target.IsGenericMethod ? target.TypeArguments.Select(a => TypeArgument(a, at)) : []];
        if (target.IsStatic) return new Call(CSharpFrontend.NameOf(target), arguments) { Span = At(at), TypeArguments = typeArguments };
        ImmutableArray<Expr> all = [receiver!, .. arguments];
        // A COM method without [PreserveSig]: its HRESULT checked, its result taken from where it stores it (Com.cs).
        if (IsComInterface(target.ContainingType) && !PreservesSignature(target)) return ComChecked(target, all, at);
        return (target.IsVirtual || target.IsAbstract || target.IsOverride) && !direct && target.ContainingType.TypeKind != TypeKind.Struct
            ? new VirtualCall(CSharpFrontend.NameOf(target), all) { Span = At(at), TypeArguments = typeArguments }
            : new Call(CSharpFrontend.NameOf(target), all) { Span = At(at), TypeArguments = typeArguments };
    }
}
