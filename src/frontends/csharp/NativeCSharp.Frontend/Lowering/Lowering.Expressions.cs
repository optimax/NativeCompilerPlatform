// The lowering's expressions (Lowering.cs): expressions, user-defined conversions, and expressions as Roslyn binds them.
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
    // ----- Expressions -----

    /// <summary>An expression with the implicit conversion Roslyn applies to it (int to long in <c>long x = i</c>) made explicit.</summary>
    Expr Expr(ExpressionSyntax e)
    {
        var info = model.GetTypeInfo(e);
        // A method group or a lambda converted to a delegate type: a delegate of the method, or of the lambda lifted.
        if ((info.ConvertedType ?? info.Type) is INamedTypeSymbol { TypeKind: TypeKind.Delegate } delegateType)
        {
            if (e is AnonymousFunctionExpressionSyntax lambda) return Lambda(lambda, delegateType);
            if (model.GetConversion(e) is { IsMethodGroup: true, MethodSymbol: { } grouped }) return MethodGroup(e, grouped, delegateType);
        }
        // $"..." as a FormattableString or an IFormattable: made as C# makes it (Formattable).
        if (e is InterpolatedStringExpressionSyntax formattableText && info.ConvertedType?.ToDisplayString() is "System.FormattableString" or "System.IFormattable")
            return Formattable(formattableText, info.ConvertedType, e);
        // An implicit user-defined conversion (C#'s implicit operator) is a call of it, constants too; null, which has no
        // type, as the operator's parameter (a span compared with null, TO-DO "M6: Binder: Spans").
        if (model.GetConversion(e) is { IsUserDefined: true, MethodSymbol: { } implicitOperator }
            && (info.Type ?? (IsNullLiteral(e) ? implicitOperator.Parameters[0].Type : null)) is { } userFrom)
        {
            // A constant operand keeps its own type: the 150 in `Money m = 150` is an int.
            Expr operand = model.GetConstantValue(e) is { HasValue: true, Value: var held }
                ? held is null ? new Const(null, HType.Null) { Span = At(e) }
                    : new Const(held is string ? held : ConstantOf(held, Type(userFrom, e)), Type(userFrom, e)) { Span = At(e) }
                : Unconverted(e);
            return UserConversion(implicitOperator, operand, userFrom, info.ConvertedType, e);
        }
        // C#'s span conversions (an array, a Span<T> or a string to a span): the core's operators, as C# calls .NET's.
        if (info.Type is { } spanFrom && info.ConvertedType is INamedTypeSymbol spanTo && model.GetConversion(e).IsSpan)
            return ConstantSpan(e, spanFrom, spanTo)
                ?? SpanConversion(model.GetConstantValue(e) is { HasValue: true, Value: string literal } ? new Const(literal, HType.String) { Span = At(e) } : Unconverted(e),
                    spanFrom, spanTo, e);
        var constant = model.GetConstantValue(e);
        // A constant that is, or converts to, a decimal: the core's struct of its words.
        if (constant.HasValue && IsDecimal(info.ConvertedType ?? info.Type) && DecimalOf(constant.Value) is { } decimalConstant)
            return DecimalConstant(decimalConstant, e);
        if (constant.HasValue && constant.Value is int or long or bool or double or char or string or sbyte or byte or short or ushort or uint or ulong or float)
        {
            // A constant put in an object slot: boxed, or for a string, the literal itself; an enum's as an Enum too (TO-DO "Native C#: The Enum Constraint").
            if ((info.ConvertedType ?? info.Type)?.SpecialType is SpecialType.System_Object or SpecialType.System_Enum && info.Type is { SpecialType: not (SpecialType.System_Object or SpecialType.System_Enum) } own)
                return ToObject(new Const(constant.Value is string ? constant.Value : ConstantOf(constant.Value!, Type(own, e)), Type(own, e)) { Span = At(e) }, own, e);
            // A constant converted to an interface its type implements (`IComparable<int> c = 5`): a box of it, as a value's
            // conversion makes it (TO-DO "Native C#: Gaps in Everyday C#", item 10).
            // An enum's constant goes in a box of its enum (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
            if (info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Interface } constantEnumInterface && info.Type is { TypeKind: TypeKind.Enum } constantEnum)
                return IsNativeInterface(constantEnumInterface) && NativeCore.EnumImplements(constantEnumInterface)
                    ? new H.Convert(ToObject(new Const(ConstantOf(constant.Value!, Type(constantEnum, e)), Type(constantEnum, e)) { Span = At(e) }, constantEnum, e), Type(constantEnumInterface, e)) { Span = At(e) }
                    : Fail(e, $"an enum converted to '{constantEnumInterface.ToDisplayString()}'", new Const(null, HType.Null));
            if (info.ConvertedType is { TypeKind: TypeKind.Interface } constantInterface && info.Type is { IsValueType: true } valued)
                return new H.Convert(new Const(ConstantOf(constant.Value!, Type(valued, e)), Type(valued, e)) { Span = At(e) }, Type(constantInterface, e)) { Span = At(e) };
            // A constant converted to T? is a nullable holding the constant as a T; a decimal's the core's struct of its words,
            // as a constant converted to decimal is (TO-DO "Native C#: An Integer Constant Converted to decimal?").
            if (NullableOf(info.ConvertedType) is { } nullableValue)
                return new MakeNullable(IsDecimal(nullableValue) && DecimalOf(constant.Value) is { } nullableDecimal ? DecimalConstant(nullableDecimal, e)
                    : new Const(ConstantOf(constant.Value!, Type(nullableValue, e)), Type(nullableValue, e)) { Span = At(e) }) { Span = At(e) };
            // A constant takes its converted type directly: the 0 in `long x = 0` is a long 0.
            var type = Type(info.ConvertedType ?? info.Type, e);
            // A literal string as an interface strings implement natively: the string with the strings' table for it (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
            if (constant.Value is string literalText && type is InterfaceType && info.ConvertedType is INamedTypeSymbol literalInterface && IsNativeInterface(literalInterface)
                && NativeCore.StringImplements(literalInterface, model.Compilation))
                return new H.Convert(new Const(literalText, HType.String) { Span = At(e) }, type) { Span = At(e) };
            if (constant.Value is string && type != HType.String) return Fail(e, "a string converted to another type", new Const(null, HType.Null));
            return new Const(constant.Value is string ? constant.Value : ConstantOf(constant.Value!, type), type) { Span = At(e) };
        }
        var lowered = Unconverted(e);
        // A tuple literal is built as the tuple type it is converted to; a tuple converted to one that differs only in
        // its element names is the same ValueTuple.
        if (e is TupleExpressionSyntax && info.ConvertedType is INamedTypeSymbol { IsTupleType: true }
            || info.Type is INamedTypeSymbol { IsTupleType: true } && info.ConvertedType is INamedTypeSymbol { IsTupleType: true } && model.GetConversion(e).IsIdentity)
            return lowered;
        // A tuple literal converted to a T? of a tuple: built as that tuple (Tuple), wrapped.
        if (e is TupleExpressionSyntax && NullableOf(info.ConvertedType) is INamedTypeSymbol { IsTupleType: true } wrappedTuple)
            return ToNullable(lowered, wrappedTuple, info.ConvertedType!, e);
        // null converted to T?: a nullable without a value.
        if (info.Type is null && lowered is Const { Value: null } && NullableOf(info.ConvertedType) is not null)
            return new Default(Type(info.ConvertedType, e)) { Span = At(e) };
        // A value converted to T?, or a T? to a wider U? (int? to long?).
        if (info.Type is { } source2 && NullableOf(info.ConvertedType) is not null && !SymbolEqualityComparer.Default.Equals(source2, info.ConvertedType))
            return ToNullable(lowered, source2, info.ConvertedType!, e);
        // null, which has no type, converted to an interface: a null interface reference, a value of its own.
        if (info.Type is null && lowered is Const { Value: null } && info.ConvertedType is { TypeKind: TypeKind.Interface } nullTarget)
            return new H.Convert(lowered, Type(nullTarget, e)) { Span = At(e) };
        // A value of a type parameter converted to object, an interface or its base class: the specialization pass
        // makes it a box or a reference conversion.
        if (info.Type is ITypeParameterSymbol && info.ConvertedType is { } parameterTarget && !SymbolEqualityComparer.Default.Equals(info.Type, parameterTarget)
            && model.GetConversion(e).IsImplicit)
            return new H.Convert(lowered, Type(parameterTarget, e)) { Span = At(e) };
        // A rectangular array as object, System.Array, the non-generic IEnumerable, ICollection or IList, or a rectangular array of a base of
        // its element type: its object (RectangularAs; TO-DO "Native C#: Rectangular Arrays as Objects").
        if (info.Type is IArrayTypeSymbol { Rank: > 1 } rectangularSource && info.ConvertedType is { } rectangularTarget
            && !SymbolEqualityComparer.Default.Equals(rectangularSource, rectangularTarget) && !model.GetConversion(e).IsIdentity)
            return RectangularAs(lowered, rectangularSource, rectangularTarget, e) ?? Fail(e, $"a rectangular array converted to '{rectangularTarget.ToDisplayString()}'", lowered);
        // A string, an array or a boxed value in an object slot is counted there dynamically (Plan §4.2). Other
        // conversions of them (to interfaces, array covariance) are refused.
        // An enum's value as an Enum is its box too (TO-DO "Native C#: The Enum Constraint").
        if (info.Type is { } source && info.ConvertedType is { SpecialType: SpecialType.System_Object or SpecialType.System_Enum } && source.SpecialType is not (SpecialType.System_Object or SpecialType.System_Enum)
            && (IsString(source) || source is IArrayTypeSymbol || model.GetConversion(e).IsBoxing || IsAnonymous(source)))
            return ToObject(lowered, source, e);
        // A string as an interface strings implement natively (IEnumerable<char>, IComparable<string>, IEquatable<string>,
        // IComparable): the string itself, with the strings' table for it, and a null string a null reference (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
        if (IsString(info.Type) && info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Interface } stringInterface && IsNativeInterface(stringInterface)
            && NativeCore.StringImplements(stringInterface, model.Compilation))
            return new H.Convert(lowered, Type(stringInterface, e)) { Span = At(e) };
        if (IsString(info.Type) && info.ConvertedType is { } other && !IsString(other))
            return Fail(e, "a string converted to another type", lowered);
        // A delegate as an interface (.NET's Delegate implements ICloneable and ISerializable): natively a delegate has no interfaces
        // (TO-DO "Native C#: Arrays' Last Gaps").
        if (info.Type is { TypeKind: TypeKind.Delegate } && info.ConvertedType is { TypeKind: TypeKind.Interface } delegateInterface)
            return Fail(e, $"a delegate converted to '{delegateInterface.ToDisplayString()}'", lowered);
        // An array as an interface arrays implement natively, as ArrayAsInterface makes it.
        if (info.Type is IArrayTypeSymbol { Rank: 1 } enumerated && info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Interface } arrayInterface
            && ArrayAsInterface(lowered, enumerated, arrayInterface, e) is { } asInterface)
            return asInterface;
        // null as a rectangular array: Array2D's or ArrayND's default, which has no items.
        if (info.ConvertedType is IArrayTypeSymbol { Rank: > 1 } nullRectangular && model.GetConstantValue(e) is { HasValue: true, Value: null })
            return new Default(Type(nullRectangular, e)) { Span = At(e) };
        // An array as System.Array: the array, an object.
        if (info.Type is IArrayTypeSymbol && info.ConvertedType?.SpecialType == SpecialType.System_Array)
            return new H.Convert(lowered, HType.Object) { Span = At(e) };
        // An array of references as an array of a base of its element type: the same array (C#'s covariance), whose
        // stores the platform checks.
        if (info.Type is IArrayTypeSymbol { Rank: 1 } covariant && info.ConvertedType is IArrayTypeSymbol { Rank: 1 } covariantTarget
            && Covariant(covariant.ElementType, covariantTarget.ElementType))
            return new H.Convert(lowered, Type(covariantTarget, e)) { Span = At(e) };
        // An identity conversion (an array of tuples to one with their elements' names; TO-DO "M6: Binder: the Rest") changes nothing.
        if (info.Type is IArrayTypeSymbol && info.ConvertedType is not null && model.GetConversion(e).IsIdentity) return lowered;
        if (info.Type is IArrayTypeSymbol && info.ConvertedType is { } converted && !SymbolEqualityComparer.Default.Equals(info.Type, converted))
            return Fail(e, $"an array converted to '{Generically(converted)}'", lowered);
        // A class, struct or interface to an interface by C#'s variance (List<Cat> as IEnumerable<Animal>, IComparer<object>
        // as IComparer<string>): natively the reference keeps the table of the construction its type implements, whose
        // methods differ only in reference types (TO-DO "M6: Interface Variance"), unless a type argument changes its
        // representation, a class's to an interface's (VarianceKeepsRepresentation): then the core's adapter, which
        // converts the elements as they pass (VariantConversion), or for an interface it has none for (a program's own), a
        // class's object or an interface's through object, whose table for it the platform adapts (TO-DO "Native C#:
        // Variance in Type Tests"); a struct's, refused.
        if (info.Type is INamedTypeSymbol { TypeKind: TypeKind.Interface or TypeKind.Class or TypeKind.Struct } variantFrom
            && info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Interface, IsGenericType: true } variantTo
            && !Identical(variantFrom, variantTo) && !variantFrom.AllInterfaces.Any(i => Identical(i, variantTo))
            && VarianceKeepsRepresentation(variantFrom, variantTo) == false)
            return VariantConversion(lowered, variantFrom, variantTo, e)
                ?? (IsNativeInterface(variantTo) && (variantFrom.TypeKind == TypeKind.Interface ? IsNativeInterface(variantFrom) : variantFrom.TypeKind == TypeKind.Class && IsNativeClass(variantFrom))
                    ? new H.Convert(new H.Convert(lowered, HType.Object) { Span = At(e) }, Type(variantTo, e)) { Span = At(e) } : null)
                ?? Fail(e, $"a conversion of '{variantFrom.ToDisplayString()}' to '{variantTo.ToDisplayString()}' by variance, whose type arguments are represented differently natively,", lowered);
        if (info.Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } fromInterface && info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Interface } toInterface
            && !SymbolEqualityComparer.Default.Equals(fromInterface, toInterface) && !fromInterface.AllInterfaces.Contains(toInterface, SymbolEqualityComparer.Default))
            return new H.Convert(lowered, Type(toInterface, e)) { Span = At(e) };
        // An enum's value as an interface its boxes implement natively (IComparable, IFormattable, ISpanFormattable): its box,
        // as object, then as the interface, whose table the box's enum gives (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
        if (info.Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } boxedEnum && info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Interface } enumInterface
            && model.GetConversion(e).IsBoxing)
            return IsNativeInterface(enumInterface) && NativeCore.EnumImplements(enumInterface)
                ? new H.Convert(ToObject(lowered, boxedEnum, e), Type(enumInterface, e)) { Span = At(e) }
                : Fail(e, $"an enum converted to '{enumInterface.ToDisplayString()}'", lowered);
        // A struct converted to an interface it implements: a box of it, in a counted interface reference.
        if (info.Type is { TypeKind: TypeKind.Struct } boxedStruct && info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Interface } boxedInterface
            && model.GetConversion(e).IsBoxing && NullableOf(boxedStruct) is null)
            return IsNativeInterface(boxedInterface) ? new H.Convert(lowered, Type(boxedInterface, e)) { Span = At(e) }
                : Fail(e, $"a struct converted to '{boxedInterface.ToDisplayString()}'", lowered);
        // A delegate converted to another delegate type by variance: the same delegate where its parameters and its result keep
        // their representation, else, between closed types, a delegate of an adapter that converts them (VariantDelegate).
        if (info.Type is INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } fromInvoke } fromDelegate
            && info.ConvertedType is INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } toInvoke } toDelegate
            && !Identical(fromDelegate, toDelegate) && model.GetConversion(e) is { IsImplicit: true, IsReference: true }
            && !(fromInvoke.Parameters.Zip(toInvoke.Parameters).All(p => KeepsRepresentation(p.Second.Type, p.First.Type)) && KeepsRepresentation(fromInvoke.ReturnType, toInvoke.ReturnType))
            && !Open(fromDelegate) && !Open(toDelegate))
            return VariantDelegate(lowered, fromDelegate, toDelegate, e);
        // A pointer converted to void* or another pointer, and null to a pointer.
        if (info.ConvertedType is IPointerTypeSymbol pointerTo && !SymbolEqualityComparer.Default.Equals(info.Type, pointerTo))
            return new H.Convert(lowered, Type(pointerTo, e)) { Span = At(e) };
        if (info.Type is { } numericFrom && info.ConvertedType is { } numericTo && !SymbolEqualityComparer.Default.Equals(numericFrom, numericTo)
            && model.GetConversion(e) is { IsImplicit: true, IsNumeric: true } && DecimalConversion(lowered, numericFrom, numericTo, e) is { } toDecimal)
            return toDecimal;
        // A tuple to a tuple whose elements its own convert to by reference or numerically (`(Block, List<int>)` to `(Stmt,
        // List<int>)`; TO-DO "Self-Hosting: Constructs the Compiler Uses"): the value held, then a tuple of its elements converted.
        if (info.Type is INamedTypeSymbol { IsTupleType: true, TupleElements: var fromElements } fromTuple
            && info.ConvertedType is INamedTypeSymbol { IsTupleType: true, TupleElements: var toElements } toTuple
            && fromElements.Length == toElements.Length && model.GetConversion(e) is { IsImplicit: true, IsTupleConversion: true } && IsProgramStruct(toTuple)
            && fromElements.Zip(toElements).All(p => model.Compilation.ClassifyConversion(p.First.Type, p.Second.Type) is { IsIdentity: true } or { IsImplicit: true, IsReference: true }
                or { IsImplicit: true, IsNumeric: true }))
        {
            var fromHeld = new LocalRef(Temporary(fromTuple, e)) { Span = At(e) };
            var result = new LocalRef(Temporary(toTuple, e)) { Span = At(e) };
            var stores = new List<Stmt> { new Assign(fromHeld, lowered) { Span = At(e) }, new Assign(result, new Default(Type(toTuple, e))) { Span = At(e) } };
            for (int i = 0; i < fromElements.Length; i++)
            {
                Expr element = new FieldRef(fromHeld, ClassName(fromTuple), $"Item{i + 1}") { Span = At(e) };
                // As Adapted converts it, an array that would natively be another refused (TO-DO "Native C#: An Array Whose Elements
                // Change Their Representation Converted as the Same Array").
                if (!SymbolEqualityComparer.Default.Equals(fromElements[i].Type, toElements[i].Type))
                    element = Adapted(element, fromElements[i].Type, toElements[i].Type, e)
                        ?? Fail(e, $"an array converted to '{Generically(toElements[i].Type)}' in a tuple", element);
                stores.Add(new Assign(new FieldRef(result, ClassName(toTuple), $"Item{i + 1}") { Span = At(e) }, element) { Span = At(e) });
            }
            return new Sequence([.. stores], result) { Span = At(e) };
        }
        if (info.Type is { } from && info.ConvertedType is { } to && !SymbolEqualityComparer.Default.Equals(from, to))
            // An identity conversion (tuples' element names, as `(int, string)` to `(int a, string b)`) changes nothing natively (TO-DO "M6: Binder: Objects II").
            return model.GetConversion(e).IsIdentity ? lowered
                : model.GetConversion(e) is { IsImplicit: true, IsNumeric: true } or { IsImplicit: true, IsReference: true }
                ? new H.Convert(lowered, Type(to, e)) { Span = At(e) }
                : Fail(e, "this implicit conversion", lowered);
        return lowered;
    }

    static bool IsNullLiteral(ExpressionSyntax e) => e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.NullLiteralExpression);

    /// <summary>Whether two types are one for C#, by an identity conversion: differing only in tuple element names or nullability.</summary>
    bool Identical(ITypeSymbol a, ITypeSymbol b) => SymbolEqualityComparer.Default.Equals(a, b) || model.Compilation.ClassifyConversion(a, b).IsIdentity;

    /// <summary>
    /// Whether a reference converted to an interface by its variance keeps its representation natively (TO-DO "M6:
    /// Interface Variance"): a construction of the interface's definition that the source is or implements differs from
    /// it only in type arguments that are both an object's reference alone (classes, strings, arrays, object) or both
    /// constructions of one variant interface that keep theirs; a class reference is the object, an interface's the
    /// object and its table. Null where a type parameter leaves it open: the backend decides once the types are closed.
    /// </summary>
    bool? VarianceKeepsRepresentation(INamedTypeSymbol from, INamedTypeSymbol to)
    {
        static bool Plain(ITypeSymbol t) => t.TypeKind is TypeKind.Class or TypeKind.Array && !t.IsStatic;
        var definition = to.OriginalDefinition;
        var constructions = (SymbolEqualityComparer.Default.Equals(from.OriginalDefinition, definition) ? [from] : from.AllInterfaces.AsEnumerable())
            .Where(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, definition)).ToList();
        if (constructions.Count == 0) return true;
        bool? result = false;
        foreach (var own in constructions)
        {
            bool? keeps = true;
            for (int k = 0; k < to.TypeArguments.Length && keeps != false; k++)
            {
                var (a, b) = (own.TypeArguments[k], to.TypeArguments[k]);
                if (Identical(a, b) || Plain(a) && Plain(b)) continue;
                // A type parameter's reference as an interface's: a class's becomes an interface's once specialized, which the
                // adapter converts, as it does an interface's (TO-DO "M6: Binder: the Platform's Stages").
                if (a is ITypeParameterSymbol && b is INamedTypeSymbol { TypeKind: TypeKind.Interface }) keeps = false;
                else if (a is ITypeParameterSymbol || b is ITypeParameterSymbol) keeps = null;
                else if (a is INamedTypeSymbol { TypeKind: TypeKind.Interface } ai && b is INamedTypeSymbol { TypeKind: TypeKind.Interface } bi
                    && SymbolEqualityComparer.Default.Equals(ai.OriginalDefinition, bi.OriginalDefinition))
                    keeps = VarianceKeepsRepresentation(ai, bi) is var inner && inner == false ? false : inner == null ? null : keeps;
                else keeps = false;
            }
            if (keeps == true) return true;
            if (keeps == null) result = null;
        }
        return result;
    }

    /// <summary>
    /// A user-defined conversion: a call of the operator on the value, which a numeric conversion may first bring to
    /// the operator's parameter type (an int to the long it takes), yielding the operator's result. Other conversions
    /// around it are refused, and so is an array that one would natively make another array (Adapted; TO-DO "Native C#: An Array
    /// Whose Elements Change Their Representation Converted as the Same Array").
    /// </summary>
    Expr UserConversion(IMethodSymbol conversion, Expr value, ITypeSymbol from, ITypeSymbol? to, SyntaxNode at)
    {
        var parameter = conversion.Parameters[0].Type;
        if (!SymbolEqualityComparer.Default.Equals(from, parameter))
        {
            // A numeric conversion to the operator's parameter, or an implicit reference one (a derived class to its base).
            if (!(Type(from, at) is PrimitiveType && Type(parameter, at) is PrimitiveType) && !IsImplicitReference(from, parameter))
                return Fail<Expr>(at, "this user-defined conversion", new Const(null, HType.Null));
            if (Adapted(value, from, parameter, at) is not { } given)
                return Fail<Expr>(at, $"an array converted to '{Generically(parameter)}' for a user-defined conversion", new Const(null, HType.Null));
            value = given;
        }
        var converted = CallOn(conversion, null, false, [value], at);
        if (to is null || SymbolEqualityComparer.Default.Equals(conversion.ReturnType, to)) return converted;
        // The operator's result to the target by an implicit reference conversion.
        return IsImplicitReference(conversion.ReturnType, to)
            ? Adapted(converted, conversion.ReturnType, to, at) ?? Fail<Expr>(at, $"an array converted to '{Generically(to)}' after a user-defined conversion", new Const(null, HType.Null))
            : Fail<Expr>(at, "this user-defined conversion", new Const(null, HType.Null));
    }

    Expr Unconverted(ExpressionSyntax e)
    {
        // An operand an awaiting statement evaluated before its awaits, or an await's result (Async.cs).
        if (_spilled is not null && _spilled.TryGetValue(e, out var spilled)) return spilled;
        if (model.GetConstantValue(e) is { HasValue: true, Value: decimal constantDecimal }) return DecimalConstant(constantDecimal, e);
        if (PointerPlace(e) is { } pointed) return pointed;
        if (e is MemberAccessExpressionSyntax && model.GetSymbolInfo(e).Symbol is IPropertySymbol { ContainingType: var propertyType } vectorProperty
            && IsVectorClass(propertyType))
            return VectorProperty(vectorProperty, e) ?? Fail<Expr>(e, $"'{Generically(propertyType)}.{vectorProperty.Name}'", new Const(0, HType.I32));
        switch (e)
        {
            case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.AddressOfExpression, Operand: InvocationExpressionSyntax reference }
                when model.GetSymbolInfo(reference).Symbol is IMethodSymbol { Name: "GetReference", ContainingType.Name: "MemoryMarshal", TypeArguments: [var referenced] }
                    && reference.ArgumentList.Arguments is [var spanArgument]:
                // &MemoryMarshal.GetReference(span): the span's first element's address.
                return new H.Convert(CoreCall("NativeCore.Pointers", model.GetTypeInfo(spanArgument.Expression).Type?.Name == "Span" ? "SpanReference" : "Reference", e,
                        [TypeArgument(referenced, e)], Expr(spanArgument.Expression)),
                    Type(model.GetTypeInfo(e).Type, e)) { Span = At(e) };
            case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.AddressOfExpression } method
                when (model.GetTypeInfo(method).Type ?? model.GetTypeInfo(method).ConvertedType) is IFunctionPointerTypeSymbol
                    && (model.GetSymbolInfo(method).Symbol ?? model.GetSymbolInfo(method.Operand).Symbol) is IMethodSymbol addressed:
                // &Method, a function pointer, natively a void*: a function's address for the system to call ([UnmanagedCallersOnly])
                // or a static tail-call handler ([NativeTailHandler]).
                return addressed.GetAttributes().Any(a => a.AttributeClass?.Name is "UnmanagedCallersOnlyAttribute" or "NativeTailHandlerAttribute")
                    ? new FunctionAddress(CSharpFrontend.NameOf(addressed)) { Span = At(e) }
                    : Fail<Expr>(e, "the address of a method that is not [UnmanagedCallersOnly] or [NativeTailHandler]", new Const(0, HType.I32));
            case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.AddressOfExpression } address:
                return new AddressOf(Target(address.Operand)) { Span = At(e) };
            case StackAllocArrayCreationExpressionSyntax { Type: ArrayTypeSyntax { RankSpecifiers: [{ Sizes: [var count] }] } allocated, Initializer: null }
                when count is not OmittedArraySizeExpressionSyntax:
            {
                var element = model.GetTypeInfo(allocated.ElementType).Type!;
                if (model.GetTypeInfo(e).Type is IPointerTypeSymbol) return new StackAlloc(Type(element, e), Expr(count)) { Span = At(e) };
                // A stackalloc that is a span is one over the block, as long as its count, which is evaluated once: held where it is
                // not constant.
                Expr block, length;
                if (model.GetConstantValue(count).HasValue)
                {
                    block = new StackAlloc(Type(element, e), Expr(count)) { Span = At(e) };
                    length = Expr(count);
                }
                else
                {
                    var held = new LocalRef(Temporary(model.GetTypeInfo(count).ConvertedType ?? model.GetTypeInfo(count).Type, count)) { Span = At(count) };
                    block = new Sequence([new Assign(held, Expr(count)) { Span = At(count) }], new StackAlloc(Type(element, e), held) { Span = At(e) }) { Span = At(e) };
                    length = held;
                }
                return CoreCall("NativeCore.Pointers", "Span", e, [TypeArgument(element, e)], new H.Convert(block, new PointerType(HType.Void)) { Span = At(e) }, length);
            }
            case StackAllocArrayCreationExpressionSyntax { Initializer: { } explicitlyInitialized }:
                return InitializedStackAlloc(e, explicitlyInitialized);
            case ImplicitStackAllocArrayCreationExpressionSyntax implicitlyTyped:
                return InitializedStackAlloc(e, implicitlyTyped.Initializer);
            case SizeOfExpressionSyntax sized:
                return new SizeOf(Type(model.GetTypeInfo(sized.Type).Type, e)) { Span = At(e) };
            case ParenthesizedExpressionSyntax p:
                // Roslyn reports the conversion of (x) on x too: the caller converts it once.
                return Unconverted(p.Expression);
            case PostfixUnaryExpressionSyntax suppressed when suppressed.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                // And that of x! on x.
                return Unconverted(suppressed.Operand);
            case TupleExpressionSyntax tuple:
                return Tuple(tuple);
            case ThisExpressionSyntax or BaseExpressionSyntax:
                return ThisRef(e);
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.NullLiteralExpression):
                return new Const(null, HType.Null) { Span = At(e) };
            // A query expression, an anonymous object, and a range variable in a query's clause (TO-DO "M6: Binder: Query Expressions").
            case QueryExpressionSyntax query:
                return Query(query);
            case AnonymousObjectCreationExpressionSyntax anonymousObject:
                return AnonymousObject(anonymousObject);
            case IdentifierNameSyntax rangeVariable when model.GetSymbolInfo(rangeVariable).Symbol is IRangeVariableSymbol:
                return RangeVariable(rangeVariable);
            case IdentifierNameSyntax:
                return model.GetSymbolInfo(e).Symbol switch
                {
                    ILocalSymbol or IParameterSymbol => Variable(model.GetSymbolInfo(e).Symbol!, e),
                    IFieldSymbol { IsVolatile: true } volatileField => VolatileRead(Field(null, volatileField, e), volatileField, e),
                    IFieldSymbol f => Field(null, f, e),
                    IPropertySymbol property => PropertyGet(null, property, e),
                    // A field-like event read in its class: its delegate field, or a static one's global.
                    IEventSymbol ev when IsFieldLike(ev) && IsProgramType(ev.ContainingType) => EventField(ev, null, e),
                    _ => Fail<Expr>(e, "this name", new Const(0, HType.I32)),
                };
            case MemberAccessExpressionSyntax { Expression: TypeOfExpressionSyntax examined } access
                when model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "IsValueType", ContainingType: { } owner } && owner.ToDisplayString() == "System.Type"
                && model.GetTypeInfo(examined.Type).Type is { } examinedType && examinedType is not INamedTypeSymbol { IsUnboundGenericType: true }:
                // typeof(T).IsValueType: whether T is a value type, a constant once T is closed (TO-DO "M6: Binder: .NET Types the
                // Binder Uses"), as Roslyn's segmented collections ask; the type object's own IsValueType is not known natively.
                return new IsValueType(TypeArgument(examinedType, access)) { Span = At(access) };
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Type" } classRefType && IsClassRef(classRefType.ContainingType):
                // A class reference's Type: the type object of the handle's class, which keeps the handle (the object model's part 4).
                return CoreCall("NativeCore.RuntimeType", "OfHandle", access, [], NativeCore.Word(Expr(access.Expression)));
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "HasValue" or "Value" } member
                && NullableOf(member.ContainingType) is not null:
                return member.Name == "HasValue" ? new HasValue(Expr(access.Expression)) { Span = At(e) } : new ValueOf(Expr(access.Expression), true) { Span = At(e) };
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IFieldSymbol { Name: "Empty" } empty && IsString(empty.ContainingType):
                return new Const("", HType.String) { Span = At(e) };
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Length" } length && IsString(length.ContainingType):
                return new StringLength(Expr(access.Expression)) { Span = At(e) };
            case ElementAccessExpressionSyntax element when model.GetOperation(element) is IImplicitIndexerReferenceOperation implicitIndexer:
                return ImplicitIndexer(element, implicitIndexer);
            case PrefixUnaryExpressionSyntax hat when hat.IsKind(SyntaxKind.IndexExpression):
                // ^n: an index from the end (the core's System.Index).
                return CoreCall("System.Index", "FromEnd", hat, [], Expr(hat.Operand));
            case RangeExpressionSyntax range:
                // a..b: a range, from the start or to the end where an operand is left out.
                return CoreCall("NativeCore.Slicing", "Between", range, [],
                    range.LeftOperand is { } from ? Expr(from) : CoreCall("System.Index", "get_Start", range, []),
                    range.RightOperand is { } to ? Expr(to) : CoreCall("System.Index", "get_End", range, []));
            case ElementAccessExpressionSyntax when IsArrayElement(e, out var arrayAccess, out var arrayIndex) && IsIndex(arrayIndex):
            {
                // arr[^1]: C# indexes arrays by Index too, at the index's offset in the array's length.
                var held = new LocalRef(Temporary(model.GetTypeInfo(arrayAccess.Expression).Type, arrayAccess.Expression)) { Span = At(e) };
                return new Sequence([new Assign(held, Expr(arrayAccess.Expression)) { Span = At(e) }],
                    new ArrayElement(held, CoreCall("NativeCore.Slicing", "Offset", e, [], Expr(arrayIndex), new ArrayLength(held))) { Span = At(e) }) { Span = At(e) };
            }
            case ElementAccessExpressionSyntax when IsArrayElement(e, out var slicedAccess, out var sliceRange) && IsRange(sliceRange):
                // arr[a..b]: a new array of the range's elements, as .NET's RuntimeHelpers.GetSubArray, the array evaluated first
                // (IsArraySlice; TO-DO "Native C#: Slicing Arrays").
                return CoreCall("NativeCore.Slicing", "SubArray", e, [Type(((IArrayTypeSymbol)model.GetTypeInfo(slicedAccess.Expression).Type!).ElementType, e)],
                    Expr(slicedAccess.Expression), Expr(sliceRange));
            case ElementAccessExpressionSyntax when RectangularElement(e) is { } rectangularElement:
                return rectangularElement;
            case MemberAccessExpressionSyntax access when model.GetTypeInfo(access.Expression).Type is IArrayTypeSymbol { Rank: > 1 } rectangularOwner
                && model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Length" or "Rank" } arrayProperty:
                return RectangularMember(access.Expression, rectangularOwner, "get_" + arrayProperty.Name, [], access);
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: var rectangularReceiver } } rectangularCall
                when model.GetTypeInfo(rectangularReceiver).Type is IArrayTypeSymbol { Rank: > 1 } rectangularType
                && model.GetSymbolInfo(rectangularCall).Symbol is IMethodSymbol { Name: "GetLength" or "GetLowerBound" or "GetUpperBound" } rectangularMethod:
                return RectangularMember(rectangularReceiver, rectangularType, rectangularMethod.Name, [.. rectangularCall.ArgumentList.Arguments.Select(a => Expr(a.Expression))], rectangularCall);
            case ArrayCreationExpressionSyntax creation when model.GetTypeInfo(creation).Type is IArrayTypeSymbol { Rank: > 1 } rectangularCreated:
                return RectangularCreation(rectangularCreated, creation.Initializer, creation.Type.RankSpecifiers[0], creation);
            case InitializerExpressionSyntax rows when rows.IsKind(SyntaxKind.ArrayInitializerExpression)
                && (model.GetTypeInfo(rows).ConvertedType ?? model.GetTypeInfo(rows).Type) is IArrayTypeSymbol { Rank: > 1 } rectangularInitialized:
                return RectangularCreation(rectangularInitialized, rows, null, rows);
            case ElementAccessExpressionSyntax when IsArrayElement(e, out var arrayAccess, out var arrayIndex):
                return new ArrayElement(Expr(arrayAccess.Expression), Expr(arrayIndex)) { Span = At(e) };
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Length", ContainingType.SpecialType: SpecialType.System_Array }:
                // Of an array held as System.Array, the core's, which knows a rectangular array's object (TO-DO "Native C#: Rectangular Arrays as Objects").
                return model.GetTypeInfo(access.Expression).Type?.SpecialType == SpecialType.System_Array
                    ? CoreCall("NativeCore.ArrayMembers", "get_Length", access, [], Expr(access.Expression))
                    : new ArrayLength(Expr(access.Expression)) { Span = At(e) };
            case ArrayCreationExpressionSyntax creation when model.GetTypeInfo(creation).Type is IArrayTypeSymbol { Rank: 1 } arrayType:
                if (creation.Initializer is { } given) return ArrayOf(arrayType, given.Expressions, creation);
                if (creation.Type.RankSpecifiers[0].Sizes is [not OmittedArraySizeExpressionSyntax and var size])
                    return new NewArray(TypeArgument(arrayType.ElementType, creation), Expr(size)) { Span = At(e) };
                return Fail<Expr>(creation, "this array creation", new Const(null, HType.Null));
            // new[,] { ... } and more: a rectangular array of its initializer (TO-DO "Native C#: Arrays of Rank 3 and More").
            case ImplicitArrayCreationExpressionSyntax creation when model.GetTypeInfo(creation).Type is IArrayTypeSymbol { Rank: > 1 } implicitRectangular:
                return RectangularCreation(implicitRectangular, creation.Initializer, null, creation);
            case ImplicitArrayCreationExpressionSyntax creation when model.GetTypeInfo(creation).Type is IArrayTypeSymbol { Rank: 1 } arrayType:
                return ArrayOf(arrayType, creation.Initializer.Expressions, creation);
            case InitializerExpressionSyntax list when list.IsKind(SyntaxKind.ArrayInitializerExpression)
                && (model.GetTypeInfo(list).ConvertedType ?? model.GetTypeInfo(list).Type) is IArrayTypeSymbol { Rank: 1 } arrayType:
                return ArrayOf(arrayType, list.Expressions, list);
            case CollectionExpressionSyntax collection when model.GetTypeInfo(collection).ConvertedType is IArrayTypeSymbol { Rank: 1 } arrayType
                && collection.Elements.All(x => x is ExpressionElementSyntax):
                return ArrayOf(arrayType, [.. collection.Elements.Cast<ExpressionElementSyntax>().Select(x => x.Expression)], collection);
            case ElementAccessExpressionSyntax element when model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true } indexer
                && IsString(indexer.ContainingType) && element.ArgumentList.Arguments is [{ NameColon: null } index]:
                return new StringChar(Expr(element.Expression), Expr(index.Expression)) { Span = At(e) };
            case ElementAccessExpressionSyntax element when model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true } indexer:
                // x[i] with an indexer: a call of its get accessor, through the VMT or an interface when it is virtual.
                return Getter(indexer) is { } indexGetter ? CallOf(indexGetter, element.Expression, IndexArguments(element.ArgumentList, indexer), element)
                    : Fail<Expr>(element, "this indexer read", new Const(0, HType.I32));
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IFieldSymbol { IsVolatile: true } volatileField:
                return VolatileRead(Field(access.Expression, volatileField, access), volatileField, access);
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IFieldSymbol f:
                return Field(access.Expression, f, access);
            // A field-like event read through a member access (this.Changed, Program.Logged): its delegate.
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IEventSymbol ev && IsFieldLike(ev) && IsProgramType(ev.ContainingType):
                return EventField(ev, ev.IsStatic ? null : access.Expression, access);
            case MemberAccessExpressionSyntax access when model.GetSymbolInfo(access).Symbol is IPropertySymbol property:
                return PropertyGet(access.Expression, property, access);
            case FieldExpressionSyntax when model.GetSymbolInfo(e).Symbol is IFieldSymbol backing:
                // C# 14's `field` in an accessor: the property's backing field.
                return Field(null, backing, e);
            // A .NET struct the core stands in for is made by the core's New, as a .NET class is, but for C#'s implicit constructor.
            case BaseObjectCreationExpressionSyntax creation when model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } structConstructor
                && IsNativeStruct(structConstructor.ContainingType) && (structConstructor.IsImplicitlyDeclared || NativeCore.StandInStructName(structConstructor.ContainingType) is null):
            {
                // A struct is a value: zeroed, then its constructor runs on a temporary, unless it is C#'s implicit one.
                var structType = Type(structConstructor.ContainingType, creation);
                Expr made = new Default(structType) { Span = At(e) };
                if (!structConstructor.IsImplicitlyDeclared)
                {
                    var temporary = Temporary(structConstructor.ContainingType, creation);
                    made = new Sequence([new Assign(new LocalRef(temporary), made) { Span = At(e) },
                        new ExprStmt(new Call(CSharpFrontend.NameOf(structConstructor), [new LocalRef(temporary), .. Arguments(creation.ArgumentList, structConstructor)])
                            { TypeArguments = TypeArgumentsOf(structConstructor.ContainingType, creation) }) { Span = At(e) }],
                        new LocalRef(temporary)) { Span = At(e) };
                }
                return creation.Initializer is { } structInitializer ? ObjectInitializer(made, structConstructor.ContainingType, structInitializer) : made;
            }
            case ObjectCreationExpressionSyntax { Initializer: null } creation when model.GetTypeInfo(creation).Type is ITypeParameterSymbol createdParameter:
                return new NewOf(Type(createdParameter, creation)) { Span = At(e) };
            case DefaultExpressionSyntax:
                // default(T) is a T, converted afterwards as any value (a struct's boxed into an interface).
                return new Default(Type(model.GetTypeInfo(e).Type, e)) { Span = At(e) };
            case LiteralExpressionSyntax { RawKind: (int)SyntaxKind.DefaultLiteralExpression }:
                return new Default(Type(model.GetTypeInfo(e).ConvertedType ?? model.GetTypeInfo(e).Type, e)) { Span = At(e) };
            // new object(): an instance of the root class, as a lock or a marker (TO-DO "M6: Binder: Objects II").
            case BaseObjectCreationExpressionSyntax { Initializer: null } creation when model.GetTypeInfo(creation).Type?.SpecialType == SpecialType.System_Object
                && creation.ArgumentList is null or { Arguments.Count: 0 }:
                return new New(NativeCore.ObjectName, NativeCore.ConstructorOf(NativeCore.ObjectName), []) { Span = At(e) };
            // new D(M) and new D(lambda): the delegate of the method or the lambda, as a conversion to D makes it (TO-DO "M6: Binder: Objects II").
            case BaseObjectCreationExpressionSyntax creation when model.GetTypeInfo(creation).Type is INamedTypeSymbol { TypeKind: TypeKind.Delegate } createdDelegate
                && creation.ArgumentList?.Arguments is [{ Expression: var target }] && model.GetOperation(creation) is IDelegateCreationOperation made:
                return target is AnonymousFunctionExpressionSyntax createdLambda ? Lambda(createdLambda, createdDelegate)
                    : made.Target is IMethodReferenceOperation { Method: var delegated } ? MethodGroup(target, delegated, createdDelegate)
                    // Of another delegate of its signature: that delegate, which HNIR's structural delegate types share (.NET makes a new one).
                    : model.GetTypeInfo(target).Type is INamedTypeSymbol { TypeKind: TypeKind.Delegate } givenDelegate && Type(givenDelegate, target) == Type(createdDelegate, creation) ? Expr(target)
                    : Fail<Expr>(creation, "this delegate creation", new Const(null, HType.Null));
            // new T?(value) and new T?(): the nullable with the value, or without one (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest").
            case BaseObjectCreationExpressionSyntax { Initializer: null } creation when NullableOf(model.GetTypeInfo(creation).Type) is not null
                && model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } nullableConstructor:
                return nullableConstructor.Parameters.Length == 1
                    ? new MakeNullable(Arguments(creation.ArgumentList, nullableConstructor)[0]) { Span = At(e) }
                    : new Default(Type(model.GetTypeInfo(creation).Type, creation)) { Span = At(e) };
            // A .NET object the core makes, its initializer's members then set (new AssemblyName { Name = … }; TO-DO "M6: Binder: Types II").
            case BaseObjectCreationExpressionSyntax creation
                when model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } dotNetConstructor && !InProgram(dotNetConstructor)
                    && NativeCore.Implementation(dotNetConstructor, model.Compilation) is { } construction:
            {
                if (construction.IsExtern)
                    return Fail<Expr>(creation, $"'{dotNetConstructor.ToDisplayString()}', which the native core does not implement yet,", new Const(0, HType.I32));
                Expr constructed = new Call(CSharpFrontend.NameOf(construction), Arguments(creation.ArgumentList, dotNetConstructor)) { Span = At(e) };
                return creation.Initializer is { } dotNetInitializer ? ObjectInitializer(constructed, dotNetConstructor.ContainingType, dotNetInitializer) : constructed;
            }
            case BaseObjectCreationExpressionSyntax creation:
                if (model.GetSymbolInfo(creation).Symbol is not IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
                    || !(IsProgramClass(constructor.ContainingType) || NativeCore.Defines(constructor) && IsNativeClass(constructor.ContainingType)))
                    return Fail<Expr>(creation, "creating an object of this type", new Const(0, HType.I32));
                if (constructor.IsExtern && NativeCore.IsCore(constructor))
                    return Fail<Expr>(creation, $"'{constructor.ToDisplayString()}', which the native core does not implement yet,", new Const(0, HType.I32));
                // A class of another language's unit is made by its constructor's maker, which runs its language's protocol ("Across" slice 5,
                // Documents/architecture/pascal-csharp-across-draft.md, section 7.4); one without a maker is refused where it is used (NCP1010).
                if (CSharpFrontend.InDeclaredView(constructor))
                {
                    if (CSharpFrontend.t_declaredMakers is not { } makers || !makers.TryGetValue(constructor.OriginalDefinition, out var maker)) return new Const(null, HType.Null);
                    Expr madeByMaker = new Call(maker, Arguments(creation.ArgumentList, constructor))
                        { Span = At(e), TypeArguments = TypeArgumentsOf(constructor.ContainingType, creation) };
                    return creation.Initializer is { } viewInitializer ? ObjectInitializer(madeByMaker, constructor.ContainingType, viewInitializer) : madeByMaker;
                }
                var created = new New(ClassName(constructor.ContainingType), CSharpFrontend.NameOf(constructor), Arguments(creation.ArgumentList, constructor))
                    { Span = At(e), TypeArguments = TypeArgumentsOf(constructor.ContainingType, creation) };
                return creation.Initializer is { } initializer ? ObjectInitializer(created, constructor.ContainingType, initializer) : created;
            // +x without a user-defined operator: x, which Roslyn's conversion of the operand promotes (a byte to an int; TO-DO "M6: Binder: Expressions II").
            case PrefixUnaryExpressionSyntax plus when plus.IsKind(SyntaxKind.UnaryPlusExpression)
                && model.GetSymbolInfo(plus).Symbol is not IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator }:
                return Type(model.GetTypeInfo(plus.Operand).ConvertedType ?? model.GetTypeInfo(plus.Operand).Type, plus) == Type(model.GetTypeInfo(plus).Type, plus)
                    ? Expr(plus.Operand) : new H.Convert(Expr(plus.Operand), Type(model.GetTypeInfo(plus).Type, plus)) { Span = At(plus) };
            // (FormattableString)$"...": made as C# makes it (TO-DO "M6: Binder: the Platform's Stages").
            case CastExpressionSyntax cast when cast.Expression is InterpolatedStringExpressionSyntax castText
                && model.GetTypeInfo(cast).Type is { } castFormattable && castFormattable.ToDisplayString() is "System.FormattableString" or "System.IFormattable":
                return Formattable(castText, castFormattable, cast);
            // (D)M and (D)(lambda): the delegate a conversion makes of them (TO-DO "M6: Combined Delegates and Events": (Func<int>)One + Two).
            case CastExpressionSyntax cast when model.GetTypeInfo(cast).Type is INamedTypeSymbol { TypeKind: TypeKind.Delegate } castDelegate
                && (model.GetOperation(cast) is IConversionOperation { Operand: var castOperand } ? castOperand : model.GetOperation(cast)) is IDelegateCreationOperation { Target: var castTarget }
                && castTarget is IMethodReferenceOperation or IAnonymousFunctionOperation { Syntax: AnonymousFunctionExpressionSyntax }:
                return castTarget is IMethodReferenceOperation { Method: var castMethod } ? MethodGroup(cast.Expression, castMethod, castDelegate)
                    : Lambda((AnonymousFunctionExpressionSyntax)castTarget.Syntax, castDelegate);
            case CastExpressionSyntax cast when model.GetSymbolInfo(cast).Symbol is IMethodSymbol { MethodKind: MethodKind.Conversion } castOperator
                && model.GetTypeInfo(cast.Expression).Type is { } castFromType:
                // (T)x by a user-defined conversion: a call of it, on x converted to its parameter's type.
                return UserConversion(castOperator, Expr(cast.Expression), castFromType, model.GetTypeInfo(cast).Type, cast);
            case CastExpressionSyntax cast when model.GetTypeInfo(cast).Type is ITypeParameterSymbol || model.GetTypeInfo(cast.Expression).Type is ITypeParameterSymbol:
                // To or from a type parameter: a box, an unbox, a cast or nothing, as the specialization pass decides.
                return new H.Convert(Expr(cast.Expression), Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) };
            case CastExpressionSyntax cast when IsNullLiteral(cast.Expression) && NullableOf(model.GetTypeInfo(cast).Type) is not null:
                // (T?)null: a nullable without a value.
                return new Default(Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) };
            // GetConversion of a cast is its result's conversion; the cast's own is known from the two types.
            case CastExpressionSyntax cast when NullableOf(model.GetTypeInfo(cast).Type) is not null && model.GetTypeInfo(cast.Expression).Type is { } fromType
                && !SymbolEqualityComparer.Default.Equals(fromType, model.GetTypeInfo(cast).Type):
                // To T?: a value wrapped, a T? widened, or an object unboxed (null for null).
                return fromType.SpecialType == SpecialType.System_Object ? UnboxNullable(cast) : ToNullable(Expr(cast.Expression), fromType, model.GetTypeInfo(cast).Type!, cast);
            case CastExpressionSyntax cast when NullableOf(model.GetTypeInfo(cast.Expression).Type) is { } castFrom && NullableOf(model.GetTypeInfo(cast).Type) is null:
            {
                // From T? to a value: its value, checked (InvalidOperationException), then converted.
                var held = new ValueOf(Expr(cast.Expression), true) { Span = At(cast) };
                var target = Type(model.GetTypeInfo(cast).Type, cast);
                return target == Type(castFrom, cast) ? held : new H.Convert(held, target) { Span = At(cast) };
            }
            // (Delegate)x and (MulticastDelegate)x of an object: checked to be a delegate, of any type, as a cast to a delegate type is
            // natively (InvalidCastException), then as the object it is; of one another, every delegate being both, as it is (TO-DO
            // "Native C#: FileSystemWatcher's Site and SynchronizingObject").
            case CastExpressionSyntax cast when model.GetTypeInfo(cast).Type?.SpecialType is SpecialType.System_Delegate or SpecialType.System_MulticastDelegate
                && model.GetTypeInfo(cast.Expression).Type?.SpecialType is SpecialType.System_Object or SpecialType.System_Delegate or SpecialType.System_MulticastDelegate:
                return model.GetTypeInfo(cast.Expression).Type?.SpecialType == SpecialType.System_Object
                    ? new H.Convert(new H.Convert(Expr(cast.Expression), new DelegateType([], HType.Void)) { Span = At(cast) }, HType.Object) { Span = At(cast) }
                    : Expr(cast.Expression);
            case CastExpressionSyntax cast when model.GetTypeInfo(cast).Type?.SpecialType == SpecialType.System_Object
                && model.GetTypeInfo(cast.Expression).Type is { SpecialType: not SpecialType.System_Object } source:
                return ToObject(Expr(cast.Expression), source, cast);
            case CastExpressionSyntax cast when model.GetTypeInfo(cast.Expression).Type?.SpecialType is SpecialType.System_Object or SpecialType.System_Enum
                && model.GetTypeInfo(cast).Type is { IsValueType: true }:
                // A boxed primitive out of an object, or an enum out of an Enum (TO-DO "Native C#: The Enum Constraint"): the box's type is checked (InvalidCastException).
                return model.GetTypeInfo(cast).Type is { SpecialType: not SpecialType.None } or { TypeKind: TypeKind.Enum } || IsProgramStruct(model.GetTypeInfo(cast).Type)
                    || NativeCore.StandInStructName(model.GetTypeInfo(cast).Type) is not null || NativeCore.DefinesStruct(model.GetTypeInfo(cast).Type)
                    ? new Unbox(Expr(cast.Expression), Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) }
                    : Fail<Expr>(cast, "unboxing a struct", new Const(0, HType.I32));
            // An interface reference to a struct: its box's value, out of its object, the box's type checked (InvalidCastException; TO-DO "M6: Binder: the Platform's Stages").
            case CastExpressionSyntax cast when model.GetTypeInfo(cast.Expression).Type is { TypeKind: TypeKind.Interface } && CastConversion(cast) is { IsUnboxing: true }
                && model.GetTypeInfo(cast).Type is { TypeKind: TypeKind.Struct } unboxedStruct && NullableOf(unboxedStruct) is null
                && (IsProgramStruct(unboxedStruct) || NativeCore.StandInStructName(unboxedStruct) is not null || NativeCore.DefinesStruct(unboxedStruct)):
                return new Unbox(new H.Convert(Expr(cast.Expression), HType.Object) { Span = At(cast) }, Type(unboxedStruct, cast)) { Span = At(cast) };
            case CastExpressionSyntax cast when model.GetOperation(cast) is IConversionOperation castConversion && castConversion.GetConversion().IsSpan
                && model.GetTypeInfo(cast.Expression).Type is { } castFromSpan
                && model.GetTypeInfo(cast).Type is INamedTypeSymbol castToSpan:
                return SpanConversion(Expr(cast.Expression), castFromSpan, castToSpan, cast);
            // A rectangular array cast to object, System.Array, a non-generic collection interface or a rectangular array of a base of its
            // element type: as the implicit conversion makes it (TO-DO "Native C#: Rectangular Arrays as Objects").
            case CastExpressionSyntax cast when model.GetTypeInfo(cast.Expression).Type is IArrayTypeSymbol { Rank: > 1 } castRectangular
                && model.GetTypeInfo(cast).Type is { } castRectangularTarget && !SymbolEqualityComparer.Default.Equals(castRectangular, castRectangularTarget):
                return RectangularAs(Expr(cast.Expression), castRectangular, castRectangularTarget, cast)
                    ?? Fail(cast, $"a rectangular array converted to '{castRectangularTarget.ToDisplayString()}'", new Const(null, HType.Null));
            // An object, an interface reference or a type parameter's value to System.Array: the core's cast (ArrayFrom, InvalidCastException;
            // TO-DO "Native C#: Arrays' Last Gaps").
            case CastExpressionSyntax cast when model.GetTypeInfo(cast).Type?.SpecialType == SpecialType.System_Array && ArraySource(model.GetTypeInfo(cast.Expression).Type):
                return ArrayFrom(Expr(cast.Expression), model.GetTypeInfo(cast.Expression).Type, "AsArray", cast)!;
            // An object, a System.Array or an interface reference to a rectangular array: the core's cast (RectangularFrom, InvalidCastException).
            case CastExpressionSyntax cast when model.GetTypeInfo(cast).Type is IArrayTypeSymbol { Rank: > 1 } castToRectangular && model.GetTypeInfo(cast.Expression).Type is not (null or IArrayTypeSymbol):
                return RectangularFrom(Expr(cast.Expression), model.GetTypeInfo(cast.Expression).Type, castToRectangular, "As", cast)
                    ?? Fail(cast, "a cast to a rectangular array", new Const(null, HType.Null));
            case CastExpressionSyntax cast when model.GetTypeInfo(cast).Type is IArrayTypeSymbol { Rank: 1 } castArray && ObjectOrArray(model.GetTypeInfo(cast.Expression).Type):
                // An object or System.Array to an array type: checked by the array's descriptor (InvalidCastException).
                return new H.Convert(Expr(cast.Expression), Type(castArray, cast)) { Span = At(cast) };
            case CastExpressionSyntax cast when ArrayInSequence(model.GetTypeInfo(cast.Expression).Type, model.GetTypeInfo(cast).Type):
                // Back to the array: checked by the reference's table (InvalidCastException).
                return new H.Convert(Expr(cast.Expression), Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) };
            case CastExpressionSyntax cast when model.GetConversion(cast) is { IsReference: true } && IsString(model.GetTypeInfo(cast).Type):
                return new H.Convert(Expr(cast.Expression), HType.String) { Span = At(cast) };
            case CastExpressionSyntax cast when model.GetConversion(cast) is { IsReference: true } && IsNativeClass(model.GetTypeInfo(cast).Type):
                // To a native class: an upcast, or a downcast that HNIR checks (InvalidCastException).
                return new H.Convert(Expr(cast.Expression), Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) };
            case CastExpressionSyntax cast when InterfaceTested(model.GetTypeInfo(cast.Expression).Type, model.GetTypeInfo(cast).Type):
                // To a native interface from object, a class or an interface: the conversion, which the object's runtime
                // type decides when the static type does not implement the interface (InvalidCastException).
                return new H.Convert(Expr(cast.Expression), Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) };
            case CastExpressionSyntax cast when model.GetTypeInfo(cast.Expression).Type is { } implementer && IsNativeClass(implementer)
                && model.GetTypeInfo(cast).Type is { TypeKind: TypeKind.Interface } implemented && IsNativeInterface(implemented)
                && model.Compilation.ClassifyConversion(implementer, implemented) is { IsImplicit: true, IsReference: true }:
                // A native class object to an interface it implements, written as a cast: the implicit conversion.
                return new H.Convert(Expr(cast.Expression), Type(implemented, cast)) { Span = At(cast) };
            case InterpolatedStringExpressionSyntax interpolated:
                return Interpolated(interpolated);
            case TypeOfExpressionSyntax typeOf when model.GetTypeInfo(typeOf.Type).Type is INamedTypeSymbol { IsStatic: true, IsGenericType: false } staticClass:
                // typeof of a static class, which has no objects and so no descriptor: its runtime name.
                return CoreCall("NativeCore.RuntimeType", "Of", typeOf, [], new Const(RuntimeName(staticClass), HType.String) { Span = At(typeOf) });
            case TypeOfExpressionSyntax typeOf when model.GetTypeInfo(typeOf.Type).Type is INamedTypeSymbol { IsUnboundGenericType: true } unbound:
                // typeof of a generic definition (List<>): its runtime name, List`1 (TO-DO "M6: Binder: Type Reflection").
                return CoreCall("NativeCore.RuntimeType", "Of", typeOf, [], new Const(RuntimeName(unbound), HType.String) { Span = At(typeOf) });
            case TypeOfExpressionSyntax typeOf when model.GetTypeInfo(typeOf.Type).Type?.SpecialType == SpecialType.System_Enum:
                // typeof(Enum): its own type object, though System.Enum is object natively (TO-DO "Native C#: Convert of an Enum's
                // Box, and ChangeType to Enum"), so ChangeType to it and comparisons with it are .NET's.
                return CoreCall("NativeCore.RuntimeType", "Of", typeOf, [], new Const("System.Enum", HType.String) { Span = At(typeOf) });
            case TypeOfExpressionSyntax typeOf when model.GetTypeInfo(typeOf.Type).Type is IArrayTypeSymbol { Rank: > 1 } rectangularTyped:
                // typeof(X[,]): the type of the arrays of the rank of X, by X's runtime name, as a rectangular array's object names its type
                // (TO-DO "Native C#: Rectangular Arrays as Objects").
                return CoreCall("NativeCore.RuntimeType", "OfRectangular", typeOf, [], new TypeName(TypeArgument(rectangularTyped.ElementType, typeOf)) { Span = At(typeOf) },
                    new Const(rectangularTyped.Rank, HType.I32) { Span = At(typeOf) });
            case TypeOfExpressionSyntax typeOf when model.GetTypeInfo(typeOf.Type).Type is INamedTypeSymbol { TypeKind: TypeKind.Class, IsStatic: false, IsGenericType: false } typedClass
                && !InGenericType(typedClass) && NativeCore.StandInName(typedClass) is null && (IsProgramClass(typedClass) || NativeCore.Defines(typedClass)) && IsNativeClass(typedClass):
                // typeof(C) of a class: the type object of C's runtime name, which keeps C's handle (the object model's part 4,
                // Documents/architecture/object-model-v1-draft.md, section 4.6), whose descriptor BaseType and IsSubclassOf read.
                return CoreCall("NativeCore.RuntimeType", "OfClass", typeOf, [], new TypeName(TypeArgument(typedClass, typeOf)) { Span = At(typeOf) },
                    NativeCore.Word(new ClassHandle(ClassName(typedClass)) { Span = At(typeOf) }));
            case TypeOfExpressionSyntax typeOf when model.GetTypeInfo(typeOf.Type).Type is { } typed
                && typed is not INamedTypeSymbol { IsUnboundGenericType: true } && typed.SpecialType != SpecialType.System_Void && typed is not IPointerTypeSymbol:
                // typeof(T): the core's one type object of T's runtime name (TO-DO "M9: Type Identity").
                return CoreCall("NativeCore.RuntimeType", "Of", typeOf, [], new TypeName(TypeArgument(typed, typeOf)) { Span = At(typeOf) });
            case BinaryExpressionSyntax test when test.IsKind(SyntaxKind.AsExpression):
                return As(test);
            case IsPatternExpressionSyntax pattern:
                return Pattern(pattern);
            // An enum's value cast to an interface its boxes implement: its box, as the implicit conversion makes it (TO-DO
            // "Native C#: Interfaces of Strings and Enum Boxes"), not a box of its underlying type.
            case CastExpressionSyntax cast when model.GetTypeInfo(cast.Expression).Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } castEnum
                && model.GetTypeInfo(cast).Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } castEnumInterface:
                return IsNativeInterface(castEnumInterface) && NativeCore.EnumImplements(castEnumInterface)
                    ? new H.Convert(ToObject(Expr(cast.Expression), castEnum, cast), Type(castEnumInterface, cast)) { Span = At(cast) }
                    : Fail<Expr>(cast, $"an enum converted to '{castEnumInterface.ToDisplayString()}'", new Const(null, HType.Null));
            // A string cast to an interface strings implement natively: the string itself, as the implicit conversion makes it.
            case CastExpressionSyntax cast when IsString(model.GetTypeInfo(cast.Expression).Type)
                && model.GetTypeInfo(cast).Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } castStringInterface:
                return IsNativeInterface(castStringInterface) && NativeCore.StringImplements(castStringInterface, model.Compilation)
                    ? new H.Convert(Expr(cast.Expression), Type(castStringInterface, cast)) { Span = At(cast) }
                    : Fail<Expr>(cast, "a string converted to another type", new Const(null, HType.Null));
            case CastExpressionSyntax cast when model.GetConversion(cast) is { IsPointer: true } or { IsIntPtr: true }:
                return new H.Convert(Expr(cast.Expression), Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) };
            case CastExpressionSyntax cast when model.GetConversion(cast) is { IsNumeric: true } or { IsIdentity: true } or { IsEnumeration: true }
                || CastConversion(cast) is { IsNumeric: true } or { IsIdentity: true } or { IsEnumeration: true }:
            {
                // The operand lowered once, since lowering it again would lift its lambdas again (TO-DO "M6: Binder: the Platform's Stages").
                var converted = Expr(cast.Expression);
                // In a checked context, an explicit conversion to an integral type (or an enum's) is the core's checked one. Roslyn's
                // IsChecked is false for an enum's conversion, which C# checks too, so there the context is read from the syntax.
                if ((CastConversion(cast) is { IsExplicit: true, IsNumeric: true } && OwnConversion(cast) is { IsChecked: true }
                        || CastConversion(cast) is { IsExplicit: true, IsEnumeration: true } && InCheckedContext(cast))
                    && CheckedConversion(converted, model.GetTypeInfo(cast.Expression).Type, model.GetTypeInfo(cast).Type, cast) is { } checkedValue)
                    return checkedValue;
                // An array cast to a type its type converts to implicitly by reference, as Adapted converts it; to another array, up or
                // down, only as it is (SameReference): one that would natively be another array is refused (TO-DO "Native C#: An Array
                // Whose Elements Change Their Representation Converted as the Same Array").
                if (model.GetTypeInfo(cast.Expression).Type is IArrayTypeSymbol castArrayFrom && model.GetTypeInfo(cast).Type is { } castArrayTo)
                {
                    if (CastConversion(cast) is { IsImplicit: true, IsReference: true })
                        return Adapted(converted, castArrayFrom, castArrayTo, cast) ?? Fail(cast, $"an array converted to '{Generically(castArrayTo)}'", converted);
                    if (castArrayTo is IArrayTypeSymbol && !SameReference(castArrayFrom, castArrayTo))
                        return Fail(cast, $"an array converted to '{Generically(castArrayTo)}'", converted);
                }
                return DecimalConversion(converted, model.GetTypeInfo(cast.Expression).Type, model.GetTypeInfo(cast).Type, cast)
                    ?? new H.Convert(converted, Type(model.GetTypeInfo(cast).Type, cast)) { Span = At(cast) };
            }
            case BinaryExpressionSyntax test when test.IsKind(SyntaxKind.IsExpression):
                // x is K, where K names a constant (an enum member, a const), is C#'s constant pattern: x == K.
                if (model.GetConstantValue(test.Right).HasValue && Comparable(model.GetTypeInfo(test.Left).Type))
                    return new Binary(BinaryOp.Eq, Expr(test.Left), Expr(test.Right)) { Span = At(e) };
                var tested = model.GetTypeInfo(test.Right).Type;
                // A value of a type parameter is tested as it is; the specialization pass knows the answer for a value type.
                var testedValue = model.GetTypeInfo(test.Left).Type;
                // x is object, for a reference: whether it is not null.
                if (tested?.SpecialType == SpecialType.System_Object && testedValue is { IsReferenceType: true } and not ITypeParameterSymbol)
                    return new Binary(BinaryOp.Ne, NullComparable(Expr(test.Left), testedValue), new Const(null, HType.Null)) { Span = At(e) };
                // x is object of a type parameter's value (boxed as the specialization pass boxes it) or of a T? (TO-DO "M6: Binder: the Rest").
                if (tested?.SpecialType == SpecialType.System_Object && testedValue is ITypeParameterSymbol)
                    return new Binary(BinaryOp.Ne, new H.Convert(Expr(test.Left), HType.Object) { Span = At(e) }, new Const(null, HType.Null)) { Span = At(e) };
                if (tested?.SpecialType == SpecialType.System_Object && NullableOf(testedValue) is not null)
                    return new HasValue(Expr(test.Left)) { Span = At(e) };
                // x is Array: of an object, an interface reference or a type parameter's value, the core's test (ArrayFrom); of an array, whether
                // it is not null (TO-DO "Native C#: Arrays' Last Gaps").
                if (tested?.SpecialType == SpecialType.System_Array && ArraySource(testedValue))
                    return ArrayFrom(Expr(test.Left), testedValue, "IsArray", e)!;
                if (tested?.SpecialType == SpecialType.System_Array && testedValue is IArrayTypeSymbol arrayTested)
                    return new Binary(BinaryOp.Ne, arrayTested.Rank > 1 ? RectangularObject(Expr(test.Left), arrayTested, e) : Expr(test.Left), new Const(null, HType.Null)) { Span = At(e) };
                // x is T[,] of an object, a System.Array, an interface reference or another rectangular array: the core's test (RectangularFrom).
                if (tested is IArrayTypeSymbol { Rank: > 1 } rectangularTested && RectangularFrom(Expr(test.Left), testedValue, rectangularTested, "Is", e) is { } rectangularTest)
                    return rectangularTest;
                if (IsNativeClass(tested)) return ClassTest(Expr(test.Left), testedValue, tested!, e);
                if (ArrayInSequence(testedValue, tested)) return TypeTestOf(Expr(test.Left), Type(tested, test), e);
                if (InterfaceTested(testedValue, tested) || tested is IArrayTypeSymbol { Rank: 1 } && ObjectOrArray(testedValue))
                    return TypeTestOf(Expr(test.Left), Type(tested, test), e);
                return TestedType(tested) is { } testedType && testedValue is { IsReferenceType: true } or ITypeParameterSymbol
                    ? new TypeTest(Expr(test.Left), testedType) { Span = At(e) }
                    : Fail<Expr>(test, "a type test against this type", new Const(false, HType.Bool));
            // (a, b) == (c, d) and !=: C#'s tuple equality, element by element (TO-DO "Native C#: Tuple Equality").
            case BinaryExpressionSyntax b when b.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression && model.GetOperation(b) is ITupleBinaryOperation:
                return TupleEquality(b);
            case BinaryExpressionSyntax b when b.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression
                && (IsNullLiteral(b.Left) ? b.Right : IsNullLiteral(b.Right) ? b.Left : null) is { } compared && model.GetTypeInfo(compared).Type is ITypeParameterSymbol:
                // A value of a type parameter compared with null, without the box that Roslyn's conversion to object
                // implies: the specialization pass knows the answer for a value type.
                return new Binary(b.IsKind(SyntaxKind.EqualsExpression) ? BinaryOp.Eq : BinaryOp.Ne, Unconverted(compared), new Const(null, HType.Null)) { Span = At(b) };
            // COM references compared, with null or each other: their pointers, not the objects Roslyn's conversion to object implies (Com.cs).
            case BinaryExpressionSyntax b when b.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression
                && (IsComInterface(model.GetTypeInfo(b.Left).Type) || IsComInterface(model.GetTypeInfo(b.Right).Type))
                && model.GetSymbolInfo(b).Symbol is not IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator }:
                return new Binary(b.IsKind(SyntaxKind.EqualsExpression) ? BinaryOp.Eq : BinaryOp.Ne, IsNullLiteral(b.Left) ? new Const(null, HType.Null) : Unconverted(b.Left),
                    IsNullLiteral(b.Right) ? new Const(null, HType.Null) : Unconverted(b.Right)) { Span = At(b) };
            case BinaryExpressionSyntax b when BinaryOperator(b.Kind()) is { } vectorOp && model.GetSymbolInfo(b).Symbol is IMethodSymbol { ContainingType: { IsGenericType: true } vectorClass }
                && IsVectorClass(vectorClass):
                // A vector's +, -, *, &, | and ^: lane by lane.
                return vectorOp is BinaryOp.Add or BinaryOp.Sub or BinaryOp.Mul or BinaryOp.And or BinaryOp.Or or BinaryOp.Xor
                    ? new Binary(vectorOp, Expr(b.Left), Expr(b.Right)) { Span = At(b) }
                    : Fail<Expr>(b, "this vector operator", new Const(false, HType.Bool));
            case BinaryExpressionSyntax b when BinaryOperator(b.Kind()) is { } decimalOp && model.GetSymbolInfo(b).Symbol is IMethodSymbol { ContainingType.SpecialType: SpecialType.System_Decimal } decimalOperator:
                // decimal's operators: the core's arithmetic and comparison; lifted ones (decimal?) as C# lifts them (LiftedDecimal).
                return decimalOperator.Parameters.Any(p => NullableOf(p.Type) is not null) || NullableOf(model.GetTypeInfo(b.Left).ConvertedType) is not null
                    || NullableOf(model.GetTypeInfo(b.Right).ConvertedType) is not null
                    ? LiftedDecimal(decimalOp, b)
                    : DecimalBinary(decimalOp, Expr(b.Left), Expr(b.Right), b);
            case BinaryExpressionSyntax b when BinaryOperator(b.Kind()) is { } liftedOp && Lifted(b, liftedOp) is { } lifted:
                return lifted;
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.AddExpression) && IsString(model.GetTypeInfo(b).Type)
                && !(IsString(model.GetTypeInfo(b.Left).Type) && IsString(model.GetTypeInfo(b.Right).Type)):
                // A string and a value: C# concatenates the value's text.
                return new Binary(BinaryOp.Add, ConcatenationText(b.Left), ConcatenationText(b.Right)) { Span = At(b) };
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.UnsignedRightShiftExpression) && Type(model.GetTypeInfo(b).Type, b) is PrimitiveType shifted:
                return UnsignedShift(Expr(b.Left), Expr(b.Right), shifted, b);
            // a + b and a - b on delegates: their combination, or the removal of b from a (TO-DO "M6: Combined Delegates and Events").
            case BinaryExpressionSyntax b when b.Kind() is SyntaxKind.AddExpression or SyntaxKind.SubtractExpression && model.GetTypeInfo(b).Type is { TypeKind: TypeKind.Delegate }:
                return b.IsKind(SyntaxKind.AddExpression) ? new CombineDelegates(Expr(b.Left), Expr(b.Right)) { Span = At(b) }
                    : new RemoveDelegate(Expr(b.Left), Expr(b.Right)) { Span = At(b) };
            // a == b and a != b on two delegates, neither the null literal: Delegate's operators, by method and target (TO-DO "Native C#:
            // Delegates Equal by Method and Target"); with null, below, a reference comparison.
            case BinaryExpressionSyntax b when b.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression && !IsNullLiteral(b.Left) && !IsNullLiteral(b.Right)
                && DelegatesCompared(b) is { } compared:
                return b.IsKind(SyntaxKind.EqualsExpression) ? compared : new Unary(UnaryOp.Not, compared) { Span = At(b) };
            // A rectangular array compared with null: whether its items are, as Array2D's and ArrayND's default is C#'s null array (TO-DO "M6: Binder: the Platform's Stages").
            case BinaryExpressionSyntax b when b.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression && (IsNullLiteral(b.Left) || IsNullLiteral(b.Right))
                && model.GetTypeInfo(IsNullLiteral(b.Left) ? b.Right : b.Left).Type is IArrayTypeSymbol { Rank: > 1 } compared:
            {
                var owner = IsNullLiteral(b.Left) ? b.Right : b.Left;
                var array2D = RectangularOf(compared);
                var statements = new List<Stmt>();
                var place = Unconverted(owner);
                if (place is not (LocalRef or ParamRef))
                {
                    var copy = Temporary(array2D, owner);
                    statements.Add(new Assign(new LocalRef(copy), place) { Span = At(owner) });
                    place = new LocalRef(copy);
                }
                Expr items = new Binary(b.IsKind(SyntaxKind.EqualsExpression) ? BinaryOp.Eq : BinaryOp.Ne, new FieldRef(place, ClassName(array2D), "Items") { Span = At(b) },
                    new Const(null, HType.Null)) { Span = At(b) };
                return statements.Count == 0 ? items : new Sequence([.. statements], items) { Span = At(b) };
            }
            // x >>> n (C# 11; TO-DO "Native C#: Generic Math"): a user-defined operator, a static abstract one among them, is a
            // call; a primitive is shifted as its type's unsigned counterpart, which shifts zeros in.
            case BinaryExpressionSyntax unsignedShift when unsignedShift.IsKind(SyntaxKind.UnsignedRightShiftExpression):
            {
                if (model.GetSymbolInfo(unsignedShift).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } shiftOperator)
                    return CallOn(shiftOperator, null, false, [Operand(unsignedShift.Left, shiftOperator.Parameters[0]), Operand(unsignedShift.Right, shiftOperator.Parameters[1])], unsignedShift);
                var shifted = Type(model.GetTypeInfo(unsignedShift).Type, unsignedShift);
                HType? unsigned = shifted == HType.I32 ? HType.U32 : shifted == HType.I64 ? HType.U64
                    : shifted is PrimitiveType { Kind: PrimitiveKind.NInt } ? new PrimitiveType(PrimitiveKind.NUInt)
                    : shifted == HType.U32 || shifted == HType.U64 || shifted is PrimitiveType { Kind: PrimitiveKind.NUInt } ? shifted : null;
                if (unsigned is null) return Fail<Expr>(unsignedShift, "this >>> operation", new Const(0, HType.I32));
                Expr value = unsigned == shifted ? Expr(unsignedShift.Left) : new H.Convert(Expr(unsignedShift.Left), unsigned) { Span = At(unsignedShift) };
                Expr shift = new Binary(BinaryOp.Shr, value, Expr(unsignedShift.Right)) { Span = At(unsignedShift) };
                return unsigned == shifted ? shift : new H.Convert(shift, shifted) { Span = At(unsignedShift) };
            }
            case BinaryExpressionSyntax b when BinaryOperator(b.Kind()) is { } op:
                // A user-defined operator is a method call; lowering it as the built-in one would be wrong. String's
                // == and != are such operators in .NET; HNIR's string equality is theirs: ordinal and null-safe.
                // ClassRef<T>'s == and != (the object model's part 4): HNIR's comparison of the two handles.
                if (model.GetSymbolInfo(b).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator, Name: "op_Equality" or "op_Inequality" } classRefOperator
                    && IsClassRef(classRefOperator.ContainingType))
                    return new Binary(op, Expr(b.Left), Expr(b.Right)) { Span = At(b) };
                if (model.GetSymbolInfo(b).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } userOperator
                    && !(IsString(userOperator.ContainingType) && userOperator.Name is "op_Equality" or "op_Inequality"))
                    // A delegate compared with null: a reference comparison, which Delegate's operator is for null.
                    return userOperator.ContainingType.SpecialType is SpecialType.System_Delegate or SpecialType.System_MulticastDelegate
                        && (IsNullLiteral(b.Left) || IsNullLiteral(b.Right))
                        ? new Binary(op, Expr(IsNullLiteral(b.Left) ? b.Right : b.Left), new Const(null, HType.Null)) { Span = At(b) }
                        : CallOn(userOperator, null, false, [Operand(b.Left, userOperator.Parameters[0]), Operand(b.Right, userOperator.Parameters[1])], b);
                // In a checked context, the core's checked +, - and * (OverflowException where the result does not fit).
                if (model.GetOperation(b) is IBinaryOperation { IsChecked: true, Type: { } checkedType } && CheckedOperation(op, checkedType) is { } checkedName)
                    return CoreCall(NativeCore.CheckedName, checkedName, b, [], Expr(b.Left), Expr(b.Right));
                return new Binary(op, Expr(b.Left), Expr(b.Right)) { Span = At(b) };
            case PrefixUnaryExpressionSyntax u when u.Kind() is SyntaxKind.UnaryMinusExpression or SyntaxKind.UnaryPlusExpression && IsDecimal(model.GetTypeInfo(u).Type):
                return u.IsKind(SyntaxKind.UnaryPlusExpression) ? Expr(u.Operand) : CoreCall(NativeCore.DecimalName, "Negate", u, [], Expr(u.Operand));
            case PrefixUnaryExpressionSyntax u when model.GetSymbolInfo(u).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } unaryOperator
                && u.Kind() is not (SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression):
                return CallOn(unaryOperator, null, false, [Operand(u.Operand, unaryOperator.Parameters[0])], u);
            case PrefixUnaryExpressionSyntax u when NullableOf(model.GetTypeInfo(u.Operand).ConvertedType) is not null
                && u.Kind() is SyntaxKind.UnaryMinusExpression or SyntaxKind.LogicalNotExpression or SyntaxKind.BitwiseNotExpression:
            {
                // Lifted: null stays null.
                var held = Temporary(model.GetTypeInfo(u.Operand).ConvertedType, u.Operand);
                var op = u.Kind() switch { SyntaxKind.UnaryMinusExpression => UnaryOp.Neg, SyntaxKind.LogicalNotExpression => UnaryOp.Not, _ => UnaryOp.BitNot };
                Expr heldValue = new ValueOf(new LocalRef(held), false);
                // decimal?'s -: the core's Negate (TO-DO "Native C#: Lifted decimal Operators").
                var liftedValue = IsDecimal(NullableOf(model.GetTypeInfo(u.Operand).ConvertedType)) ? CoreCall(NativeCore.DecimalName, "Negate", u, [], heldValue) : new Unary(op, heldValue);
                return new Sequence([new Assign(new LocalRef(held), Expr(u.Operand)) { Span = At(u) }],
                    new Conditional(new HasValue(new LocalRef(held)), new MakeNullable(liftedValue), new Default(Type(model.GetTypeInfo(u).Type, u)))) { Span = At(u) };
            }
            case PrefixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.UnaryMinusExpression):
                return model.GetOperation(u) is IUnaryOperation { IsChecked: true, Type.SpecialType: SpecialType.System_Int32 or SpecialType.System_Int64 } negated
                    ? CoreCall(NativeCore.CheckedName, "Negate" + negated.Type!.Name, u, [], Expr(u.Operand))
                    : new Unary(UnaryOp.Neg, Expr(u.Operand)) { Span = At(u) };
            case PrefixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.LogicalNotExpression):
                return new Unary(UnaryOp.Not, Expr(u.Operand)) { Span = At(u) };
            case PrefixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.BitwiseNotExpression):
                return new Unary(UnaryOp.BitNot, Expr(u.Operand)) { Span = At(u) };
            case ConditionalExpressionSyntax c:
                return new Conditional(Expr(c.Condition), Expr(c.WhenTrue), Expr(c.WhenFalse)) { Span = At(c) };
            case PostfixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                // x! only silences the compiler.
                return Expr(u.Operand);
            case ThrowExpressionSyntax t:
                return new ThrowExpression(Thrown(Expr(t.Expression), t), Type(model.GetTypeInfo(t).ConvertedType ?? model.GetTypeInfo(t).Type, t)) { Span = At(t) };
            case BinaryExpressionSyntax coalesce when coalesce.IsKind(SyntaxKind.CoalesceExpression):
                return Coalesce(coalesce);
            case ConditionalAccessExpressionSyntax access:
                return ConditionalAccess(access);
            case MemberBindingExpressionSyntax binding when _receivers.Count > 0:
                return Bound(binding, model.GetSymbolInfo(binding).Symbol);
            // x?.F(a), F a field, a field-like event or a property of a delegate type: the delegate .F reads on the receiver (Bound),
            // invoked, as x.F(a) invokes it (Invocation); the call's symbol is the delegate's Invoke, whose receiver is the delegate,
            // not x. x?.Invoke(a) on a delegate x binds .Invoke to that method and goes on below (TO-DO "Native C#: A Conditional Call
            // of a Delegate a Property Holds").
            case InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax heldDelegate } delegateCall when _receivers.Count > 0
                && model.GetSymbolInfo(delegateCall).Symbol is IMethodSymbol { MethodKind: MethodKind.DelegateInvoke } delegateInvoke
                && model.GetSymbolInfo(heldDelegate).Symbol is not IMethodSymbol:
                return new Invoke(Expr(heldDelegate), Arguments(delegateCall.ArgumentList, delegateInvoke)) { Span = At(delegateCall) };
            // x?.GetHashCode(), and object's other methods, on a string or a primitive: the core's value method, as without ?.
            case InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax } valueCall when _receivers.Count > 0
                && model.GetSymbolInfo(valueCall).Symbol is IMethodSymbol { IsStatic: false } valued
                && (NativeCore.IsObjectMethod(valued) ? valued : NativeCore.ObjectMethodOf(valued)) is { } objectMethod
                && NativeCore.ValueTypeOf(valued.ContainingType) is { } valueType && NativeCore.ValueMethodName(valueType, objectMethod) is { } valueMethod:
                core.Add(valueMethod);
                return new Call(valueMethod, [_receivers.Peek(), .. Arguments(valueCall.ArgumentList, valued)]) { Span = At(valueCall) };
            // x?.GetType(): a value's type, known where it is written, or the object's (TO-DO "M6: Binder: Refusals IV").
            case InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax } typeCall when _receivers.Count > 0
                && model.GetSymbolInfo(typeCall).Symbol is IMethodSymbol { Name: "GetType", Parameters.IsEmpty: true, ContainingType.SpecialType: SpecialType.System_Object }
                && typeCall.Ancestors().OfType<ConditionalAccessExpressionSyntax>().First(c => c.WhenNotNull.Span.Contains(typeCall.Span)) is var typedAccess
                && model.GetTypeInfo(typedAccess.Expression).Type is { } typedReceiver:
            {
                var receiverType = NullableOf(typedReceiver) ?? typedReceiver;
                return receiverType is { IsValueType: true } and not ITypeParameterSymbol
                    ? CoreCall("NativeCore.RuntimeType", "Of", typeCall, [], new TypeName(TypeArgument(receiverType, typeCall)) { Span = At(typeCall) })
                    : CoreCall("NativeCore.RuntimeType", "OfObject", typeCall, [], new H.Convert(_receivers.Peek(), HType.Object) { Span = At(typeCall) });
            }
            // x?.M() with an extension method: the static method it is, the receiver its first argument, as for x.M().
            case InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax } extensionCall when _receivers.Count > 0
                && model.GetSymbolInfo(extensionCall).Symbol is IMethodSymbol { ReducedFrom: not null } reduced && reduced.GetConstructedReducedFrom() is { } boundExtension:
                return CallOf(boundExtension, null, [BoundReceiving(extensionCall, boundExtension.Parameters[0].Type), .. Arguments(extensionCall.ArgumentList, reduced)], extensionCall);
            // x?.M(), on a value of a type parameter through its constraint, as without ?. (BoundCall).
            case InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax binding } call when _receivers.Count > 0
                && model.GetSymbolInfo(call).Symbol is IMethodSymbol bound && !bound.IsStatic:
                return BoundCall(bound, Arguments(call.ArgumentList, bound), call);
            case ElementBindingExpressionSyntax { ArgumentList.Arguments: [{ NameColon: null } boundIndex] } when _receivers.Count > 0:
                return model.GetTypeInfo(e).Type?.SpecialType == SpecialType.System_Char && TypeOfReceiver() == HType.String
                    ? new StringChar(_receivers.Peek(), Expr(boundIndex.Expression)) { Span = At(e) }
                    : TypeOfReceiver() is ArrayType ? new ArrayElement(_receivers.Peek(), Expr(boundIndex.Expression)) { Span = At(e) }
                    // An indexer: its get accessor on the receiver, as x[i] calls it (TO-DO "M6: Binder: Expressions II"), through a
                    // type parameter's constraint too (BoundCall).
                    : model.GetSymbolInfo(e).Symbol is IPropertySymbol { IsIndexer: true } boundIndexer && Getter(boundIndexer) is { } boundGetter
                        ? BoundCall(boundGetter, IndexArguments(((ElementBindingExpressionSyntax)e).ArgumentList, boundIndexer), e)
                    : Fail<Expr>(e, "this ?[ ] access", new Const(0, HType.I32));
            case SwitchExpressionSyntax sw:
                return SwitchExpression(sw);
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: TypeOfExpressionSyntax described } } fieldsCall
                when model.GetSymbolInfo(fieldsCall).Symbol is IMethodSymbol { Name: "GetFields", ContainingType: var typeClass } && typeClass.ToDisplayString() == "System.Type":
                return FieldsOf(model.GetTypeInfo(described.Type).Type, fieldsCall);
            case InvocationExpressionSyntax inv:
                return Invocation(inv);
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.SimpleAssignmentExpression)
                && a.Left is not (TupleExpressionSyntax or DeclarationExpressionSyntax) && a.Right is not RefExpressionSyntax:
                return AssignmentValue(a);
            case AssignmentExpressionSyntax a when CompoundOperator(a.Kind()) is { } compoundOp:
                // x op= v as a value: the store, then x, which a target evaluated once can be read again for.
                return SingleEvaluation(a.Left) && model.GetSymbolInfo(a.Left).Symbol is not IPropertySymbol
                    ? new Sequence([Store(a.Left, Compute(compoundOp, a.Left, CompoundOperand(a, compoundOp), a), a)], Expr(a.Left)) { Span = At(a) }
                    : CompoundValue(a, compoundOp);
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when IncrementOf(e) is var (operand, incrementOp) && operand is not null:
                return IncrementValue(e, operand, incrementOp);
            case CheckedExpressionSyntax c:
                // unchecked is C#'s default, and this platform's; Roslyn marks each operation inside checked(...) as checked.
                // It reports the conversion of unchecked(x) on x too: the caller converts it once (TO-DO "M6: Binder: the Platform's Stages").
                return Unconverted(c.Expression);
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression) && !SingleEvaluation(a.Left)
                && IsArrayElement(a.Left, out var coalescedElement, out var coalescedIndex)
                && model.GetTypeInfo(a.Left).Type is { IsReferenceType: true } coalescedRef:
            {
                // a[i] ??= b as a value when a or i is not single-evaluation: hold a and i once, read element, fill if null.
                var array = new LocalRef(Temporary(model.GetTypeInfo(coalescedElement.Expression).Type, coalescedElement.Expression)) { Span = At(a) };
                var index = new LocalRef(Temporary(model.GetTypeInfo(coalescedIndex).ConvertedType ?? model.GetTypeInfo(coalescedIndex).Type, coalescedIndex)) { Span = At(a) };
                var place = new ArrayElement(array, index) { Span = At(a) };
                var current = new LocalRef(StatementTemporary(coalescedRef, a)) { Span = At(a) };
                var fill = new Conditional(new Binary(BinaryOp.Eq, NullComparable(current, coalescedRef), new Const(null, HType.Null)) { Span = At(a) },
                    new Sequence([new Assign(current, Expr(a.Right)) { Span = At(a) }, new Assign(place, current) { Span = At(a) }], current) { Span = At(a) }, current) { Span = At(a) };
                return new Sequence([new Assign(array, Expr(coalescedElement.Expression)) { Span = At(a) },
                    new Assign(index, Expr(coalescedIndex)) { Span = At(a) }, new Assign(current, place) { Span = At(a) }], fill) { Span = At(a) };
            }
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression) && SingleEvaluation(a.Left)
                && model.GetTypeInfo(a.Left).Type is { IsReferenceType: true } coalesced:
                // a ??= b as a value: when a is null, b stored and a read again; else a.
                return new Conditional(new Binary(BinaryOp.Eq, NullComparable(Expr(a.Left), coalesced), new Const(null, HType.Null)) { Span = At(a) },
                    new Sequence([Store(a.Left, Expr(a.Right), a)], Expr(a.Left)) { Span = At(a) }, Expr(a.Left)) { Span = At(a) };
            // a ??= b on a T?: its value, or b stored as a T? and read back (TO-DO "M6: Binder: Expressions III").
            case AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression) && SingleEvaluation(a.Left)
                && NullableOf(model.GetTypeInfo(a.Left).Type) is not null:
            {
                var keepsNullable = NullableOf(model.GetTypeInfo(a).Type) is not null;
                Expr Read() => keepsNullable ? Expr(a.Left) : new ValueOf(Expr(a.Left), false) { Span = At(a) };
                var stored = NullableOf(model.GetTypeInfo(a.Right).ConvertedType ?? model.GetTypeInfo(a.Right).Type) is null ? new MakeNullable(Expr(a.Right)) { Span = At(a.Right) } : Expr(a.Right);
                return new Conditional(new HasValue(Expr(a.Left)) { Span = At(a) }, Read(), new Sequence([Store(a.Left, stored, a)], Read()) { Span = At(a) }) { Span = At(a) };
            }
            // "…"u8: a span over a new array of its UTF-8 bytes, which C# encodes at compile time (TO-DO "M6: Binder: Expressions III").
            case LiteralExpressionSyntax utf8 when utf8.IsKind(SyntaxKind.Utf8StringLiteralExpression)
                && model.GetTypeInfo(utf8).Type is INamedTypeSymbol { Name: "ReadOnlySpan", TypeArguments: [var byteType] } utf8Span:
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(utf8.Token.ValueText);
                var byteArray = model.Compilation.CreateArrayTypeSymbol(byteType);
                var held = new LocalRef(Temporary(byteArray, utf8)) { Span = At(utf8) };
                var element = Type(byteType, utf8);
                var fill = new List<Stmt> { new Assign(held, new NewArray(element, new Const(bytes.Length, HType.I32)) { Span = At(utf8) }) { Span = At(utf8) } };
                for (int i = 0; i < bytes.Length; i++)
                    fill.Add(new Assign(new ArrayElement(held, new Const(i, HType.I32)) { Span = At(utf8) }, new Const(ConstantOf(bytes[i], element), element) { Span = At(utf8) }) { Span = At(utf8) });
                return new Sequence([.. fill], SpanConversion(held, byteArray, utf8Span, utf8)) { Span = At(utf8) };
            }
            case CollectionExpressionSyntax collection:
                return CollectionExpression(collection);
            case WithExpressionSyntax with:
                return With(with);
            default:
                return Fail<Expr>(e, "this expression", new Const(0, HType.I32));
        }
    }
}
