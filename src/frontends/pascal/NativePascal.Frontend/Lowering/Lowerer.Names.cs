// Names, calls, typecasts and places (TO-DO-PAS "Native Pascal: The First Programs").
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The expression being lowered as the procedural value its implicit call invokes (LowerExpression), not as the call.</summary>
    ExpressionSyntax? implicitValue;

    /// <summary>
    /// An expression, of the HNIR type of the type the binder gave it, its calls first where an expression around it does
    /// not decide its order (Lowerer.Order.cs); a call evaluated first, its value.
    /// </summary>
    Expr LowerExpression(ExpressionSyntax expression)
    {
        if (expression != implicitValue && EvaluatedValue(expression) is { } evaluated) return evaluated;
        return InOrderOf(expression, () => LowerExpressionItself(expression)) ?? LowerExpressionItself(expression);
    }

    Expr LowerExpressionItself(ExpressionSyntax expression)
    {
        // A function's name that begins an assignment's target: its Result, the object, pointer or dynamic array whose part
        // is written (MakeObj.Field := 1 in MakeObj; Lowerer.Places.cs).
        if (ResultBeginningTarget(expression) is { } result) return result;
        // A function's procedural value its context calls without parentheses (TO-DO-PAS "Native Pascal: Parameterless
        // Procedural Variables in Expressions"; Binder.Called): the value, invoked without arguments, its result as a call's;
        // in an instance's body its type's substitution's (a TFunc<T> given to a T, Binder.OpenTargetCalls), and in a
        // template a value of the type parameter that a call makes, as F()'s (Lowerer.Templates.cs' TemplateMade).
        if (expression != implicitValue && compilation.GetImplicitCall(expression) is { } procedural
            && TypeRelations.Root(Substitute(procedural)!).Signature is { } signature)
        {
            var implicitValued = expression != current.DirectResult ? ValuedParameter(signature.ReturnType) : null;
            // Its result kept until the routine ends where its release may run code (Lowerer.DiscardedResults.cs).
            var keptCall = implicitValued is null ? KeptResult(expression, signature.ReturnType, called: true) : null;
            var implicitKept = implicitValued is not null ? TemplateKept(implicitValued, signature.ReturnType!) : null;
            var outer = implicitValue;
            implicitValue = expression;
            var procedurals = LowerExpression(expression);
            implicitValue = outer;
            Expr invoked = new Invoke(procedurals, ArgumentsFor(signature.Parameters, [], expression)) { Span = SpanOf(expression) };
            if (implicitValued is not null) return TemplateMade(invoked, implicitValued, signature.ReturnType!, expression, implicitKept, begins: false);
            return IsManaged(signature.ReturnType) ? Made(invoked, signature.ReturnType!, expression)
                : keptCall is not null ? KeepResult(keptCall, invoked, expression) : invoked;
        }
        var type = TypeOf(expression);
        // Default(T) of a managed record: a new one, initialized, which the statement finalizes (Lowerer.ManagedRecords.cs).
        if (IsManaged(type) && expression is InvocationExpressionSyntax { Expression: var named } && SymbolOf(named) is RoutineSymbol { Intrinsic: Intrinsic.Default })
            return NewManagedRecord(type!, expression, out var made) is { } place ? new Sequence(made, place) : Int(0);
        // A template's value of a type parameter of values that a call or Default makes, not an assignment's or Exit's: in a
        // temporary, by its argument's kind (Lowerer.Templates.cs' TemplateMade), a call's made before its arguments make theirs;
        // a typecast by a generic record's class operator (T(Self)) a call's too (Lowerer.RecordTemplates.cs' OwnOperatorCast).
        var valued = expression != implicitValue && expression != current.DirectResult ? ValuedParameter(type) : null;
        if (valued is not null && IsDefaultCall(expression as InvocationExpressionSyntax))
            return TemplateMade(new H.Default(valued) { Span = SpanOf(expression) }, valued, type!, expression, null, begins: true);
        bool templateCall = valued is not null && (IsCallResult(expression) || expression is InvocationExpressionSyntax typecast && OwnOperatorCast(typecast));
        var templateKept = templateCall ? TemplateKept(valued!, type!) : null;
        if (compilation.GetConstantValue(expression) is SetValue set && ShapeOf(type) is { } shape) return SetConstant(set, shape, expression);
        // A byte string's or a short string's constant (AnsiString('abc')[2], KA[I] of KA = AnsiString('xyz')): its bytes in its
        // code page, an AnsiChar's byte as it is (ToBytes, ToShort; TO-DO-PAS "Native Pascal: An Indexed Byte String Constant").
        if (IsNarrowString(type) && compilation.GetConstantValue(expression) is string or char)
            return TextOf(type) == Text.Bytes ? ToBytes(expression, TypeRelations.CodePageOf(type!)) : ToShort(expression, type!);
        if (compilation.GetConstantValue(expression) is { } value) return ConstantOf(value, type, Lower(type, expression), expression);
        // A call's result whose release may run code: a hidden local keeps it until the routine ends, made before the call's
        // arguments make theirs (Lowerer.DiscardedResults.cs).
        var kept = expression != implicitValue ? KeptResult(expression, type) : null;
        Expr lowered = expression switch
        {
            ParenthesizedExpressionSyntax parenthesized => LowerExpression(parenthesized.Expression),
            // A generic routine's instance named with its type arguments and called without parentheses (Lowerer.Generics.cs).
            // A dynamic array type's Create without a call: an empty array.
            MemberAccessExpressionSyntax access when compilation.IsArrayCreation(access) => ArrayOf([], TypeOf(access), access),
            IdentifierNameSyntax or MemberAccessExpressionSyntax or GenericNameSyntax => Name(expression),
            InheritedExpressionSyntax { Name: null } inherited => InheritedCall(inherited),
            InheritedExpressionSyntax => Name(expression),
            InvocationExpressionSyntax invocation => Invocation(invocation),
            BinaryExpressionSyntax binary => LowerBinary(binary),
            UnaryExpressionSyntax unary => LowerUnary(unary),
            DereferenceExpressionSyntax dereference => new Deref(LowerExpression(dereference.Expression)),
            AddressOfExpressionSyntax address => AddressOf(address),
            IndexExpressionSyntax index => Index(index),
            ConditionalExpressionSyntax conditional => new Conditional(Condition(conditional.Condition),
                LowerTo(conditional.WhenTrue, type), LowerTo(conditional.WhenFalse, type)),
            _ => Refused(expression, "this expression"),
        };
        lowered = lowered with { Span = lowered.Span ?? SpanOf(expression) };
        // A Boolean read where a pointer may have put another byte: True for any but 0 (Lowerer.BooleanBytes.cs); not a
        // procedural value its context calls, whose type is its result's.
        if (expression != implicitValue) lowered = BooleanRead(expression, type, lowered);
        // A managed record a call makes: kept in a temporary the statement finalizes (Lowerer.ManagedRecords.cs), but an inline
        // variable a record constructor works on, which is its own (ConstructorOfType).
        if (expression != implicitValue && MakesManaged(expression, type) && !(current.ConstructedIn is var (constructed, _) && constructed == expression))
            return Made(lowered, type!, expression);
        if (templateCall) return TemplateMade(lowered, valued!, type!, expression, templateKept, begins: false);
        return kept is null ? lowered : KeepResult(kept, lowered, expression);
    }

    /// <summary>A name: a variable, a parameter, a typed constant, or the call of a routine without arguments.</summary>
    Expr Name(ExpressionSyntax name)
    {
        switch (SymbolOf(name))
        {
            // A [Weak] or [Unsafe] reference: its object as the interface (Lowerer.WeakReferences.cs).
            case VariableSymbol variable when IsUncounted(variable, out _):
                return ReadUncounted(Variable(variable, name), variable.Type, name);
            case VariableSymbol variable:
                return Variable(variable, name);
            case ParameterSymbol parameter:
                return ParameterRef(parameter, name);
            // An inline constant whose value is no constant expression: its local (Lowerer.InlineConstants.cs).
            case ConstantSymbol inlineConstant when InlineConstantLocal(inlineConstant) is { } local:
                return Variable(local, name);
            case ConstantSymbol { IsTyped: true } constant:
                return TypedConstantRef(constant, name);
            // A true constant each instance of a generic body gives, named through an instance (InstanceConstant).
            case ConstantSymbol { IsByInstance: true } byInstance when InstanceConstant(name, byInstance) is { } instanceValue:
                return instanceValue;
            // A resource string, its text; an interface type's name as a true constant, its GUID (Lowerer.ResourceStrings.cs); a
            // true constant each instance of a generic body gives, in the body, its substitution's or its template's.
            case ConstantSymbol { Value: null, ValueSyntax: { } valueSyntax, Type: { } constantType } valued:
                return valued.IsByInstance ? ByInstanceValue(valueSyntax, constantType) : LowerTo(valueSyntax, constantType);
            case RoutineSymbol routine when routine.Intrinsic != Intrinsic.None:
                return LowerIntrinsic(routine.Intrinsic, name, []);
            case RoutineSymbol routine:
                return Call(Parameterless(routine, name), [], name);
            case FieldSymbol field when IsUncounted(field, out _):
                return ReadUncounted(FieldAccess(name, field), field.Type, name);
            // A field of a procedural type of native code: the delegate that calls its code (Lowerer.CodePointers.cs).
            case FieldSymbol field when IsCodeField(field):
                return CodeFieldValue(FieldAccess(name, field), field, name);
            case FieldSymbol field:
                return FieldAccess(name, field);
            case PropertySymbol property:
                return PropertyRead(name, property, [], null);
            case TypeSymbol type when IsClassType(type):
                // A class type as a value: its class reference (Lowerer.ClassReferences.cs).
                return ClassReference(type, name);
            // V.Method or V.Name of a variant: a call late-bound through IDispatch, which needs COM (Lowerer.Variants.cs).
            case null when name is MemberAccessExpressionSyntax { Expression: var instance } && IsVariant(TypeOf(instance)):
                return Refused(name, "a call late-bound through a variant");
            default:
                return Refused(name, "this name");
        }
    }

    /// <summary>
    /// The overload of a routine's name that takes no arguments: the binder names the group by the first found, the nearest
    /// (OverloadsAt).
    /// </summary>
    RoutineSymbol Parameterless(RoutineSymbol routine, ExpressionSyntax name)
    {
        if (Required(routine) == 0) return routine;
        foreach (var candidate in OverloadsAt(routine, name))
            if (candidate is RoutineSymbol overload && Required(overload) == 0) return overload;
        return routine;
    }

    /// <summary>
    /// The overloads of a routine's name: those the binder found for it, an ancestor's, a used unit's and a helper's too
    /// (PascalCompilation.GetOverloads; TO-DO-PAS "Native Pascal: An Overloaded Routine Named Without Parentheses Where Its
    /// First Overload Takes Parameters"), else those where it is declared.
    /// </summary>
    IEnumerable<Symbol> OverloadsAt(RoutineSymbol routine, ExpressionSyntax name)
    {
        var node = name switch
        {
            MemberAccessExpressionSyntax member => member.Name,
            InheritedExpressionSyntax { Name: { } inheritedName } => inheritedName,
            _ => (SyntaxNode)name,
        };
        if (compilation.GetOverloads(node) is not { } found) return OverloadsOf(routine);
        var overloads = new List<Symbol>();
        foreach (var overload in found) overloads.Add(overload);
        return overloads;
    }

    /// <summary>The symbols of a routine's name where it is declared: its overloads.</summary>
    static IEnumerable<Symbol> OverloadsOf(RoutineSymbol routine) => routine.Container switch
    {
        UnitSymbol unit => unit.Interface.Find(routine.Name) is { } found ? found : unit.Implementation.Find(routine.Name) ?? [],
        RoutineSymbol outer => outer.Locals?.Find(routine.Name) ?? [],
        TypeSymbol type => type.Members?.Find(routine.Name) ?? [],
        _ => [],
    };

    static int Required(RoutineSymbol routine)
    {
        int count = 0;
        foreach (var parameter in routine.Parameters)
            if (parameter.DefaultValue is null) count++;
        return count;
    }

    Expr Invocation(InvocationExpressionSyntax invocation)
    {
        var arguments = invocation.Arguments.Arguments;
        // A dynamic array type's Create (TIntegers.Create(1, 2, 3)): an array of its arguments.
        if (compilation.IsArrayCreation(invocation)) return ArrayOf([.. arguments.Select(argument => argument.Expression)], TypeOf(invocation), invocation);
        switch (SymbolOf(invocation.Expression))
        {
            case TypeSymbol type when arguments.Count == 1 && OperatorAt(invocation) is { } routineConversion:
                // TFn(F) of a routine's name and a record's class operator from a procedural type: the routine given to it, as
                // the binder chose it (Binder.Bodies.cs, RoutineNameTypecast).
                return ConvertedBy(routineConversion, CallOperator(routineConversion, [arguments[0].Expression], invocation), type, invocation);
            case TypeSymbol type when arguments.Count == 1 && TypeOf(arguments[0].Expression) is { } from
                && ConversionOperator(arguments[0].Expression, from, type, typecast: true) is { } conversion:
                // A record's class operator Explicit or Implicit, its result converted to the type (Word(F) by an operator to
                // Cardinal), as dcc64 chooses and converts it (Lowerer.Methods.cs); to the type the binder gives the cast (a
                // ShortString for TS5(R) of a string; Binder.BindTypecast).
                return ConvertedBy(conversion, CallOperator(conversion, [arguments[0].Expression], invocation), TypeOf(invocation) ?? type, invocation);
            case TypeSymbol type when arguments.Count == 1 && IsUntypedHeld(arguments[0].Expression):
                // T(X) of an untyped parameter read: a T where X's address points, as Place writes one (Lowerer.Places.cs;
                // TMessage(Message).Msg of the VCL's DefaultHandler, TO-DO-PAS "Native Pascal: Message Methods and TObject.Dispatch").
                return new Deref(new H.Convert(UntypedArgument(arguments[0].Expression), new PointerType(Lower(type, invocation)))) { Span = SpanOf(invocation) };
            case TypeSymbol when UntypedTarget(invocation) is { } untypedTarget:
                // Integer(Ptr^), TRec(Ptr^), TProc0(Ptr^) of an untyped pointer: the variable where it points (Lowerer.Places.cs).
                return untypedTarget;
            case TypeSymbol type when arguments.Count == 1:
                // A string constant as a PChar or a PAnsiChar (PAnsiChar('Text')): its characters, or its bytes in the default
                // code page, as Delphi's constant is (Lowerer.AnsiStrings.cs, LiteralChars; TO-DO-PAS "Native Pascal:
                // System.Contnrs and System.AnsiStrings"); a string variable's characters, as Delphi's cast reads them. A
                // constant character as a PChar or a PAnsiChar is its literal too (PChar('A')), as another pointer's its
                // ordinal widened (PByte('A') is 65), as dcc64 37.0 casts them (TO-DO-PAS "Native Pascal: E2089 for Integers
                // Cast to Strings and Procedural Values").
                if (compilation.GetConstantValue(arguments[0].Expression) is (string or char) and var text
                    && Lower(type, invocation) is PointerType { Element: var element } literal && (element == HType.Char || element == HType.U8)
                    && (text is string || TextOf(type) is Text.PChar or Text.PAnsiChar))
                    return ConstantValue(text, literal, invocation);
                // PChar(C) of a character that is no constant: a pointer to the characters of a string made of the character,
                // which the routine keeps until it ends, as Delphi's (Lowerer.Strings.cs, CharPointer); another ordinal is
                // widened (PChar(E), PByte(C)).
                if (TextOf(type) is Text.PChar or Text.PAnsiChar && TextOf(TypeOf(arguments[0].Expression)) is Text.WideChar or Text.AnsiChar)
                    return CharPointer(arguments[0].Expression, type, invocation);
                // TAdd(GetProcAddress(…)): a pointer to native code as a plain procedural type (Lowerer.NativeDelegates.cs).
                if (IsPlainProcedural(type) && TypeOf(arguments[0].Expression) is { } pointerType && TypeRelations.Root(pointerType).TypeKind == TypeKind.Pointer)
                    return NativeDelegate(LowerExpression(arguments[0].Expression), type, invocation);
                // Pointer(R.Hook) of a field of a procedural type of native code: its code (Lowerer.CodePointers.cs).
                if (CodeOf(arguments[0].Expression) is { } code && Lower(type, invocation) is var codeTo && (codeTo is PointerType || codeTo.IsInteger))
                    return Coerce(code, CodePointer, codeTo, invocation);
                // Pointer(TFoo) of a class type: its class reference's bits, Delphi's class, as a method pointer's object of a
                // class method is (TO-DO-PAS "Native Pascal: Method Pointers as TMethod and Published Methods by Name").
                if (TypeOf(arguments[0].Expression) is null && SymbolOf(arguments[0].Expression) is TypeSymbol named
                    && TypeRelations.Root(named) is { TypeKind: TypeKind.Class } namedClass)
                    return Coerce(ClassReference(namedClass, invocation), HandleType(namedClass, invocation), Lower(type, invocation), invocation);
                // NativeInt(S), TArr(N), TRef(N), TProc(N): a long string's, a dynamic array's or a procedural value's bits and
                // an ordinal's (Lowerer.ReferenceBits.cs); TRef(I), the method reference an interface holds
                // (Lowerer.ReferenceInterfaces.cs); PChar(Buffer) and AnsiString(Buffer) of a zero-based array of
                // characters (Lowerer.CharArrays.cs); WordBool(Flag) and LongBool(B), their True all ones (Lowerer.WideBooleans.cs);
                // WordRec(W) and Word(R), a record's and an ordinal's bits (Lowerer.RecordTypecasts.cs); Variant(C) and
                // OleVariant(X), dcc64's kinds (Lowerer.Variants.cs); UTF8String(A), the AnsiString itself (Lowerer.AnsiStrings.cs);
                // Boolean(I) of a wider ordinal, its low byte (Lowerer.BooleanBytes.cs); TS7(I64) and Int64(S7), a short string's
                // and another type's bits (Lowerer.RecordTypecasts.cs' ShortStringBits); TMethod(E) and TNotifyEvent(M), by the
                // method pointer's type (Lowerer.MethodPointers.cs).
                return MethodPointerTypecast(arguments[0].Expression, type, invocation)
                    ?? ReferenceOrdinalTypecast(arguments[0].Expression, type, invocation) ?? ReferenceOfInterface(arguments[0].Expression, type, invocation)
                    ?? CharArrayConversion(arguments[0].Expression, type) ?? ByteStringTypecast(arguments[0].Expression, type)
                    ?? ShortStringBits(arguments[0].Expression, type, invocation)
                    ?? NarrowConversion(arguments[0].Expression, type)
                    ?? WideBooleanConversion(arguments[0].Expression, type, typecast: true)
                    ?? LowByteBoolean(arguments[0].Expression, type, invocation)
                    ?? RecordOrdinalTypecast(arguments[0].Expression, type, invocation)
                    ?? VariantTypecast(arguments[0].Expression, type, invocation)
                    ?? Coerce(LowerExpression(arguments[0].Expression), TypeOf(arguments[0].Expression), Lower(type, invocation), invocation);
            case RoutineSymbol routine when routine.Intrinsic != Intrinsic.None:
                // A System routine dcc64 calls (Copy, Pos…): its arguments in dcc64's order, as a call's are (Lowerer.Order.cs).
                return arguments.Count > 1 && IntrinsicCall(routine.Intrinsic, arguments)
                    ? InOrder(IntrinsicOperands(routine.Intrinsic, arguments), () => LowerIntrinsic(routine.Intrinsic, invocation, arguments))
                    : LowerIntrinsic(routine.Intrinsic, invocation, arguments);
            case RoutineSymbol routine:
                return Call(routine, arguments, invocation);
            case null when invocation.Expression is StringTypeSyntax && UntypedTarget(invocation) is { } untypedString:
                // string(Ptr^) of an untyped pointer: the string variable where it points (Lowerer.Places.cs).
                return untypedString;
            case null when IsUntypedTypecast(invocation) && UntypedCastType(invocation) is { } heldString:
                // string(X) of an untyped parameter read: the string where X's address points, as T(X) above, in its routine and
                // in a routine nested in it, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: string(X) of an Untyped Parameter,
                // as dcc64").
                return new Deref(new H.Convert(UntypedArgument(arguments[0].Expression), new PointerType(Lower(heldString, invocation)))) { Span = SpanOf(invocation) };
            case null when invocation.Expression is StringTypeSyntax && arguments.Count == 1 && TypeOf(arguments[0].Expression) is { } recordFrom
                && TypeOf(invocation) is { } stringType && ConversionOperator(recordFrom, stringType, typecast: true) is { } toString:
                // string(R) of a record with a class operator Explicit or Implicit to a string (Lowerer.Methods.cs), its result
                // converted to the string (an AnsiString's as UTF-16 text; ConvertedBy).
                return ConvertedBy(toString, CallOperator(toString, [arguments[0].Expression], invocation), stringType, invocation);
            case null when invocation.Expression is StringTypeSyntax && arguments.Count == 1:
                // string(X), whose type is a keyword's, not a symbol's; string(N) of an 8-byte ordinal (Lowerer.ReferenceBits.cs);
                // string(Buffer) of an array of characters (Lowerer.CharArrays.cs).
                return (TypeOf(invocation) is { } castTo ? ReferenceOrdinalTypecast(arguments[0].Expression, castTo, invocation) : null)
                    ?? (TypeOf(invocation) is { } charsTo ? CharArrayConversion(arguments[0].Expression, charsTo) : null)
                    ?? NarrowConversion(arguments[0].Expression, TypeOf(invocation))
                    ?? Coerce(LowerExpression(arguments[0].Expression), TypeOf(arguments[0].Expression), Lower(TypeOf(invocation), invocation), invocation);
            case null when invocation.Expression is FileTypeSyntax && arguments.Count == 1:
                // file(F) of a file, read (a const parameter's argument): the file, whose type is a keyword's, laid out as every
                // file is (Lowerer.Variants.cs, SameTypecast; TO-DO-PAS "Native Pascal: The file Keyword in an Expression").
                return Coerce(LowerExpression(arguments[0].Expression), TypeOf(arguments[0].Expression), Lower(TypeOf(invocation), invocation), invocation);
            case null when invocation.Expression is MemberAccessExpressionSyntax { Expression: var instance } && IsVariant(TypeOf(instance)):
                return Refused(invocation, "a call late-bound through a variant");
            default:
                // A procedural value's call (Lowerer.Procedural.cs).
                if (ProceduralSignature(invocation.Expression) is { } signature) return InvokeValue(invocation.Expression, signature, arguments, invocation);
                return Refused(invocation, "calls of this kind");
        }
    }

    /// <summary>
    /// A routine's call: each argument converted to its parameter's type, or its place for var and out; defaults for the
    /// rest; the arguments' calls first, the object it is called on and what they read after them (Lowerer.Order.cs).
    /// </summary>
    Expr Call(RoutineSymbol routine, IReadOnlyList<ArgumentSyntax> arguments, SyntaxNode at)
    {
        // System.SysUtils' FreeAndNil, which works on its argument's place (Lowerer.ClassReferences.cs).
        if (routine.IsExternal && routine.Unit?.Name.StartsWith("System", StringComparison.OrdinalIgnoreCase) == true
            && ExternalOf(routine) is ("$hnir", "free-and-nil") && arguments.Count == 1)
            return FreeAndNil(arguments[0].Expression, at);
        return InOrder(CallOperands(routine.Parameters, arguments, at), () =>
        {
            if (InterfaceOwner(routine) is { } interfaceOwner) InterfaceOf(interfaceOwner, at);
            // An argument that a COM reference is stored for, converted after the call (Lowerer.Com.cs' CallWrites).
            var writes = new CallWrites();
            var lowered = ArgumentsFor(routine.Parameters, arguments, at, routine.IsExternal, writes);
            // System's Flush, ChDir, MkDir and RmDir followed by _IOCheck under {$I+} (Lowerer.Files.cs' IsIOChecked).
            if (IsIOChecked(routine) && at.FirstToken()?.Settings.IsOn('I') != false)
                writes.After.Add(new ExprStmt(SystemCall("_IOCheck")) { Span = SpanOf(at) });
            return WithCallWrites(CallWith(routine, lowered, at), routine.ReturnType, writes, at);
        });
    }

    /// <summary>
    /// The arguments of a call as the parameters take them: each converted to its parameter's type, or its place for var and
    /// out; defaults for the rest. A COM method's out IUnknown or WideString, and an IUnknown given to an untyped out parameter
    /// where a COM reference is stored, go through a temporary that the call converts after it (writes; refused without).
    /// </summary>
    ImmutableArray<Expr> ArgumentsFor(IReadOnlyList<ParameterSymbol> parameters, IReadOnlyList<ArgumentSyntax> arguments, SyntaxNode at, bool external = false,
        CallWrites? writes = null)
    {
        var lowered = ImmutableArray.CreateBuilder<Expr>();
        for (int i = 0; i < parameters.Count; i++)
        {
            var parameter = parameters[i];
            if (i < arguments.Count && IsOpenArray(parameter.Type))
            {
                var (elements, high) = OpenArgument(arguments[i].Expression, parameter.Type!, parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out,
                    parameter.Modifier == ParameterModifier.Value);
                // An out open array's elements cleared before the call, as Delphi's caller clears them (Lowerer.OutParameters.cs).
                if (parameter.Modifier == ParameterModifier.Out) (elements, high) = ClearedOpenArgument(elements, high, parameter.Type!, arguments[i].Expression);
                lowered.Add(elements);
                lowered.Add(high);
            }
            // An open string: its variable's place and greatest length (Lowerer.OpenStrings.cs).
            else if (i < arguments.Count && IsOpenString(parameter))
            {
                var (place, high) = OpenStringArgument(arguments[i].Expression, parameter);
                lowered.Add(place);
                lowered.Add(high);
            }
            // An external routine's parameter of a plain procedural type: a routine's code (Lowerer.Declarations.cs, ExternalCode).
            else if (external && parameter.Modifier is not (ParameterModifier.Var or ParameterModifier.Out) && IsRoutineCode(parameter.Type))
                lowered.Add(i < arguments.Count ? ExternalCode(arguments[i].Expression, parameter.Type!) : new H.Convert(NullConstant, new PointerType(HType.Void)));
            else if (i < arguments.Count)
                lowered.Add(parameter.Type is null ? UntypedInterfaceArgument(parameter, arguments, i, external, writes)
                    // A COM method's out IUnknown and out WideString, through temporaries (Lowerer.Com.cs).
                    : comOutUnknowns.Contains(parameter) ? (writes is null ? Refused(arguments[i].Expression, "a COM method's out IUnknown here")
                        : OutThroughCom(arguments[i].Expression, writes, untyped: false))
                    : comOutStrings.Contains(parameter) ? (writes is null ? Refused(arguments[i].Expression, "a COM method's out WideString here")
                        : OutBstr(arguments[i].Expression, writes))
                    // A COM method's var or out record, or a const one by its address: its address; a record by value as Windows
                    // x64 passes it (Lowerer.Com.cs).
                    : comAddressed.Contains(parameter) ? ComAddressArgument(arguments[i].Expression, parameter)
                    : comRecords.TryGetValue(parameter, out var passed) ? ComRecordArgument(arguments[i].Expression, parameter.Type, passed)
                    // A COM method's IUnknown, its pointer given uncounted, a global's, a field's or a var parameter's read where it is,
                    // as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: An IUnknown Argument of an External Routine Counted as dcc64's").
                    : comUnknowns.Contains(parameter) ? ComUnknownArgument(BorrowedRead(LowerAssigned(arguments[i].Expression, parameter.Type), arguments[i].Expression))
                    // A COM method's dynamic array by value or const: its first element's address, nil for an empty one (Lowerer.Com.cs).
                    : comDynamicArrays.Contains(parameter) ? ComDynamicArrayArgument(arguments[i].Expression, parameter.Type)
                    // A field of a procedural type of native code holds code, not its type's delegate: through a temporary
                    // (Lowerer.CodePointers.cs' CodeFieldArgument; refused without writes).
                    : parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out && CodeFieldOf(arguments[i].Expression) is { } codeField
                    ? (writes is null ? Refused(arguments[i].Expression, "a field of a procedural type of native code passed by reference here")
                        : CodeFieldArgument(arguments[i].Expression, codeField, writes))
                    // An out argument cleared before the call where Delphi's caller clears it (Lowerer.OutParameters.cs).
                    : parameter.Modifier == ParameterModifier.Out ? OutArgument(parameter, arguments[i].Expression)
                    : parameter.Modifier == ParameterModifier.Var ? VarArgument(parameter, arguments[i].Expression)
                    // The caller's variable, or a temporary, where Delphi passes the parameter by reference (Lowerer.ConstReferences.cs),
                    // or the function of a call dcc64 37.0 expands takes it so (Lowerer.InlineCalls.cs' ExpandedArgument).
                    : PassedByReference(parameter) || ExpandedArgument(parameter, arguments[i].Expression) ? ReferenceArgument(parameter, arguments[i].Expression)
                    // An object given to a const parameter of a reference to type its class implements, held uncounted, as Delphi
                    // passes its interface (Lowerer.ReferenceInterfaces.cs).
                    : parameter.Modifier == ParameterModifier.Const && ReferenceOfObject(arguments[i].Expression, parameter.Type, borrowed: true) is { } borrowedReference
                    ? borrowedReference
                    // An external routine's const IUnknown or COM interface given a global's, a field's, an element's or a var
                    // parameter's interface: read where it is, as a value one is, since Windows' routine replaces none of them and
                    // dcc64 37.0 gives it uncounted (TO-DO-PAS "Native Pascal: An IUnknown Argument of an External Routine Counted as
                    // dcc64's"); a COM method's const COM interface so too, as dcc64 gives it (TO-DO-PAS "Native Pascal: A COM
                    // Interface Cast of an IInterface Given to an External Routine"; Lowerer.Com.cs' comConstInterfaces).
                    : (external || comConstInterfaces.Contains(parameter)) && parameter.Modifier == ParameterModifier.Const && IsInterfaceType(parameter.Type)
                        && IsInterfaceType(TypeOf(arguments[i].Expression))
                    ? BorrowedRead(LowerAssigned(arguments[i].Expression, parameter.Type), arguments[i].Expression)
                    // A value interface parameter given a global's or a field's interface borrowed (Lowerer.InterfaceParameters.cs);
                    // a variant place copied for an expanded inline routine that reads its parameter in place (Lowerer.InlineCalls.cs).
                    : BorrowedArgument(parameter, arguments[i].Expression, ExpandedCopy(parameter, arguments[i].Expression,
                        KeptVariant(LowerAssigned(arguments[i].Expression, parameter.Type), parameter.Type, arguments[i].Expression))));
            else if (parameter.DefaultValue is { } fallback && compilation.GetConstantValue(fallback) is { } value)
            {
                if (comDynamicArrays.Contains(parameter))
                {
                    lowered.Add(new H.Convert(NullConstant, VoidPointer));
                    continue;
                }
                var type = Lower(parameter.Type, at);
                // A byte string's or a short string's default ('x', #200, a constant of another code page) converted to the
                // parameter's type as an argument given it is, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: A Default
                // AnsiString Parameter's Constant Lowered").
                var constant = IsNarrowString(parameter.Type) && value is string or char ? LowerTo(fallback, parameter.Type!)
                    : ConstantOf(value, parameter.Type, type, at);
                lowered.Add(PassedByReference(parameter) || ExpandedInvocation(at) && ExpansionByReference(parameter) ? ReferenceTo(constant, type) : constant);
            }
            // A default each instance of a generic gives (Binder.BindDefault: X: Integer = SizeOf(T)), with the type arguments of
            // the routine called (InstanceDefault).
            else if (parameter.DefaultValue is { } instanceDefault && parameter.Type is { } defaultType && compilation.GetType(instanceDefault) is not null)
            {
                var type = Lower(defaultType, at);
                var given = InstanceDefault(parameter, instanceDefault, defaultType);
                lowered.Add(PassedByReference(parameter) || ExpandedInvocation(at) && ExpansionByReference(parameter) ? ReferenceTo(given, type) : given);
            }
            else lowered.Add(Refused(at, "a default parameter whose value is not a constant"));
        }
        return lowered.ToImmutable();
    }

    /// <summary>
    /// A parameter's default that each instance of a generic gives (Binder.BindDefault: X: Integer = SizeOf(T), SizeOf(T) * 2, RS
    /// of RS = SizeOf(T)), given to a call: its expression lowered with the type arguments of the routine called, its types' and
    /// its own (24 for TBox&lt;TRec&gt;.Run of a record of three Int64s, 8 for a class, 1 for G&lt;Byte&gt;, inferred too), each
    /// instance's real size, by the user's answer (b) to TO-DO-PAS "Native Pascal: A Parameter's Default of SizeOf(T) in a
    /// Generic Type, as dcc64?"; a routine of no instance (a template's own method called in its body), the body's own.
    /// </summary>
    Expr InstanceDefault(ParameterSymbol parameter, ExpressionSyntax value, TypeSymbol type)
    {
        var map = new Dictionary<TypeSymbol, TypeSymbol>(ReferenceEqualityComparer.Instance);
        var routine = parameter.Container as RoutineSymbol;
        if (routine?.Original is RoutineSymbol original)
            for (int i = 0; i < routine.TypeArguments.Count && i < original.TypeParameters.Count; i++) map[original.TypeParameters[i]] = Substitute(routine.TypeArguments[i])!;
        for (Symbol? container = routine?.Container; container is TypeSymbol owner; container = owner.Container)
            if (owner.GenericDefinition is { } definition)
                for (int i = 0; i < owner.TypeArguments.Count && i < definition.TypeParameters.Count; i++) map[definition.TypeParameters[i]] = Substitute(owner.TypeArguments[i])!;
        if (map.Count == 0 || routine is null) return ByInstanceValue(value, type);
        var outer = specialization;
        specialization = new Specialization(map, outer?.Unit ?? InstancesUnitOf(routine));
        try
        {
            return ByInstanceValue(value, type);
        }
        finally
        {
            specialization = outer;
        }
    }
}
