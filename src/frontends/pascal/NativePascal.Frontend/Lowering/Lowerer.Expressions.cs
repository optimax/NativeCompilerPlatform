// Expressions as HNIR's (TO-DO-PAS "Native Pascal: The First Programs"): a constant expression is the binder's value; a
// name its variable, parameter, typed constant or the call of its routine; a call's arguments converted to their parameters'
// types, var and out ones passed as places, those left out their defaults; a typecast a conversion. Each expression has the
// HNIR type of the type the binder gave it, and LowerTo converts it to the type its place takes.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>An expression's type, the instance's in an instance's body (Lowerer.Generics.cs).</summary>
    TypeSymbol? TypeOf(ExpressionSyntax expression) => Substitute(compilation.GetType(expression));

    Symbol? SymbolOf(ExpressionSyntax expression) => expression switch
    {
        MemberAccessExpressionSyntax member => SymbolAt(member.Name) ?? SymbolAt(member),
        InheritedExpressionSyntax { Name: { } inheritedName } => SymbolAt(inheritedName) ?? SymbolAt(expression),
        ParenthesizedExpressionSyntax parenthesized => SymbolOf(parenthesized.Expression),
        _ => SymbolAt(expression),
    };

    /// <summary>An expression converted to a type, a constant one made of that type at once.</summary>
    Expr LowerTo(ExpressionSyntax expression, TypeSymbol? target)
    {
        // A record's class operator Implicit, from or to it, as the binder chose it (Lowerer.Methods.cs), its result converted
        // to the target (a record's operator to Cardinal given to a Word, its operator to a set given to a set); one from a
        // procedural type the binder recorded on a procedure's value or an anonymous method it takes (R := Q, R := PA, RR :=
        // procedure begin end; Binder.ProceduralImplicit), which the operator's parameter takes as its procedural value.
        if (target is not null && (ProceduralOperator(expression, target)
            ?? (TypeOf(expression) is { } from ? ConversionOperator(expression, from, target, typecast: false) : null)) is { } conversion)
        {
            // A managed record it makes: kept in a temporary the statement finalizes (Lowerer.ManagedRecords.cs); in a template of a
            // generic record's method, one of the record's own type given to a parameter of its method in a temporary of the
            // statement too, which ends it by the struct's value hooks (Lowerer.Templates.cs' TemplateMade; Lowerer.RecordTemplates.cs'
            // ImplicitArgument), Exit's and an assignment's taking the call's result as AssignTemplateValue gives it.
            var converted = CallOperator(conversion, [expression], expression);
            if (IsManaged(conversion.ReturnType)) converted = Made(converted, conversion.ReturnType!, expression);
            else if (template is not null && ValuedParameter(conversion.ReturnType) is StructType convertedStruct && ContextOf(expression) is ArgumentSyntax { Parent: var givenTo }
                && givenTo?.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { } invocation && NamedSymbol(invocation.Expression) is RoutineSymbol { Intrinsic: Intrinsic.None })
                converted = TemplateMade(converted, convertedStruct, conversion.ReturnType!, expression, TemplateKept(convertedStruct, conversion.ReturnType!), begins: false);
            return ConvertedBy(conversion, converted, target, expression);
        }
        if (target is not null && TypeRelations.Root(target).TypeKind == TypeKind.Set) return LowerSet(expression, target);
        // A zero-based array of characters as a PChar, a PAnsiChar or a string (Lowerer.CharArrays.cs).
        if (target is not null && CharArrayConversion(expression, target) is { } chars) return chars;
        if (NarrowConversion(expression, target) is { } narrow) return narrow;
        // An object where a reference to type its class implements is expected: its interface of the type (Lowerer.ReferenceInterfaces.cs).
        if (ReferenceOfObject(expression, target) is { } ofObject) return ofObject;
        // A routine, a method or an anonymous method where a procedural type is expected: a delegate of it (Lowerer.Procedural.cs).
        if (target is not null && TypeRelations.Root(target).TypeKind == TypeKind.Procedural && ProceduralValue(expression, target) is { } procedural)
            return procedural;
        // An untyped pointer where a plain procedural type is expected, F := GetProcAddress(…): the delegate that calls the
        // code it points to (Lowerer.NativeDelegates.cs).
        if (IsPlainProcedural(target) && TypeOf(expression) is { } untyped && TypeRelations.Root(untyped) is { TypeKind: TypeKind.Pointer, ElementType: null })
            return NativeDelegate(LowerExpression(expression), target!, expression);
        // A non-reference procedural value (variable, method pointer, typecast) given to a reference to type whose signature
        // has a value interface parameter: wrapped so the reference's Invoke holds each such argument as dcc64 37.0's does.
        if (IsReferenceType(target) && TypeOf(expression) is { } procFrom
            && TypeRelations.Root(procFrom) is { TypeKind: TypeKind.Procedural, IsReference: false }
            && TypeRelations.Root(target!).Signature is { } refSignature && HasValueInterfaceParameter(refSignature))
            return ReferenceInterfaceWrapped(Coerce(LowerExpression(expression), procFrom, Lower(target, expression), expression),
                target!, SpanOf(expression), nullable: true);
        // A class type as a value: its class reference (Lowerer.ClassReferences.cs); as a pointer its bits, P := TFoo (TO-DO-PAS
        // "npas: Untyped Pointers Assigned to Classes and Class References").
        if (target is not null && ClassTypeName(expression) is { } named)
            return Coerce(ClassReference(named, expression), HandleType(named, expression), Lower(target, expression), expression);
        // An interface type as a TGUID: its GUID (Lowerer.Interfaces.cs).
        if (target is not null && SymbolOf(expression) is TypeSymbol guidOf && IsInterfaceType(guidOf)) return InterfaceGuid(guidOf, expression);
        // To or from a variant (Lowerer.Variants.cs), a constant too; a Variant to an OleVariant, which takes OLE's kinds.
        if (target is not null && (IsVariant(target) || IsVariant(TypeOf(expression)))
            && (!(IsVariant(target) && IsVariant(TypeOf(expression))) || IsOleVariant(target) && !IsOleVariant(TypeOf(expression))))
            return VariantConversion(LowerExpression(expression), TypeOf(expression), Lower(target, expression), target, expression)!;
        // A truth as a ByteBool, a WordBool or a LongBool: all ones for True (Lowerer.WideBooleans.cs).
        if (WideBooleanConversion(expression, target, typecast: false) is { } wide) return wide;
        var type = Lower(target, expression);
        if (type is ArrayType && expression is SetConstructorSyntax list) return ArrayOf(list, target);
        // A join of bracketed lists as a dynamic array's elements, [1, 2] + [3] (Binder.BindJoinedElements): one new array of
        // them all (Lowerer.Arrays.cs).
        if (type is ArrayType && expression is BinaryExpressionSyntax && Binder.IsListJoin(expression)) return JoinedListsArray(expression, target);
        // A constant given to C#'s System.Object: boxed as C# boxes its literal (Lowerer.CSharp.cs).
        if (type is H.ObjectType && compilation.GetConstantValue(expression) is { } boxed and not NilValue) return ObjectConstant(boxed, expression);
        // A string or a character constant as an array of characters (C5 := 'abc'; Binder.FitsCharArray): a temporary set as a
        // typed constant's value is, the rest #0 (Lowerer.StaticArrays.cs' CharArrayUnits).
        if (type is StructType charArray && target is not null && TypeRelations.Root(target).TypeKind == TypeKind.Array
            && compilation.GetConstantValue(expression) is string or char)
        {
            var kept = Temporary("chars", charArray);
            var setting = ImmutableArray.CreateBuilder<Stmt>();
            Initialize(new LocalRef(kept), target, expression, setting);
            return new Sequence(setting.ToImmutable(), new LocalRef(kept));
        }
        if (compilation.GetConstantValue(expression) is { } value) return ConstantValue(value, type, expression);
        // An operation dcc64 37.0 computes unsigned (PascalCompilation.IsComputedUnsigned) widened to a wider integer or to a
        // real: read as the unsigned type of its size first, N := W * W of a Word W 4294836225 and R := S + U of an Int64 S
        // and a UInt64 U unsigned, as dcc64 widens them (TO-DO-PAS "Native Pascal: An Unsigned Integer Operation Widened,
        // Divided and Compared as dcc64"); Write and overloads take it as its own signed type.
        if (Lower(TypeOf(expression), expression) is var held && ComputedUnsigned(expression, held)
            && (type.IsFloating || held == HType.I32 && (Sized(type) == HType.I64 || Sized(type) == HType.U64)))
            return UnsignedOperand(expression, held, type);
        return Coerce(LowerExpression(expression), TypeOf(expression), type, expression);
    }

    /// <summary>
    /// The class operator Implicit from a procedural type that the binder recorded on a value converted to its record
    /// (Binder.ProceduralImplicit), not on a typecast's call, which records its own; null for any other value and where the
    /// operator's parameter is what the value is lowered to.
    /// </summary>
    RoutineSymbol? ProceduralOperator(ExpressionSyntax expression, TypeSymbol target) =>
        expression is not (InvocationExpressionSyntax or BinaryExpressionSyntax or UnaryExpressionSyntax)
        && OperatorAt(expression) is { Name: "Implicit", Parameters: [{ Type: { } parameter }], ReturnType: { } result } conversion
        && TypeRelations.Root(parameter).TypeKind == TypeKind.Procedural && TypeRelations.Root(result) == TypeRelations.Root(target) ? conversion : null;

    Expr Coerce(Expr value, TypeSymbol? from, HType to, SyntaxNode at) =>
        // A C# enumeration's value into System.Object, boxed with its enumeration (Lowerer.CSharp.cs).
        CSharpBox(value, from, to, at) is { } boxed ? boxed :
        // A C# class's object as the TObject of SysUtils' Supports, its bits (Lowerer.CSharp.cs).
        CSharpAsObject(value, from, to, at) is { } taken ? taken :
        // To or from a variant (Lowerer.Variants.cs).
        VariantConversion(value, from, to, null, at) is { } variant ? variant :
        // A PAnsiChar as a string: its bytes up to their #0, in the system's code page (Lowerer.AnsiStrings.cs).
        to is StringType && TextOf(from) == Text.PAnsiChar
            ? SystemCall("_UStrFromLStr", SystemCall("_LStrFromPChar", Coerce(value, Lower(from, at), BytePointer, at), CodePage(0, at))) :
        // An AnsiChar as a string: the character the system's code page makes of its byte (S := A of A = #128 '€'), as dcc64
        // 37.0 converts it (TO-DO-PAS "Native Pascal: Character Literals #128 to #255 as AnsiChar Values").
        to is StringType && TextOf(from) == Text.AnsiChar ? SystemCall("_UStrFromLStr", SystemCall("_LStrOfChar", value, CodePage(0, at))) :
        // An object as an interface its class delegates to a property of an interface type: the property's reference (Lowerer.Delegation.cs).
        to is InterfaceType target && IsClassType(from) && DelegatedTo(from!, target, at) is { } delegation
            ? Coerce(DelegateValue(delegation.Property, value, at), delegation.Property.Type, to, at) :
        // An old-style object type's value as an ancestor's: its ancestor's part (Lowerer.Objects.cs).
        from is not null && TypeRelations.Root(from).IsObject && to is StructType && AncestorPart(value, from, to, at) is { } part ? part :
        // A method reference as an IInterface: the reference's own (Lowerer.ReferenceInterfaces.cs).
        InterfaceOfReference(value, from, to, at) is { } held ? held :
        // A procedural value as one of NativeInt's other type whose open array's elements differ (Lowerer.Procedural.cs).
        ProceduralConversion(value, from, to, at) is { } procedural ? procedural
            : Coerce(value, Lower(from, at), to, at);

    /// <summary>
    /// Ord of an enumeration, a ByteBool or a WordBool (<paramref name="at"/>, of the HNIR type <paramref name="held"/> of its
    /// type, Binder.OrdResult) widened to an integer of 2 or 4 bytes where the argument is of its type's size: by the argument's
    /// own sign, an enumeration's of values from 0 without it and a ByteBool's or a WordBool's with it, as dcc64 37.0 widens it
    /// (Write(Ord(E)) 144 of a three values' ShortInt holding 144, I := Ord(BB) -1 of True, W := Ord(BB) 65535, Ord(BB) = I of
    /// an Integer -1 True), while it takes the type's own sign to 8 bytes (L := Ord(BB) 255 of an Int64) and among overloads
    /// (TO-DO-PAS "Native Pascal: Ord of an Enumeration and of a ByteBool or WordBool as dcc64's"); null for any other value.
    /// </summary>
    Expr? OrdWidening(Expr value, HType held, HType to, SyntaxNode at) =>
        to is PrimitiveType { IsInteger: true } wide && ByteSize(wide) <= 4 && ByteSize(wide) > ByteSize(held) && OrdOwnType(at, held) is { } own
            ? new H.Convert(new H.Convert(value, own), to) : null;

    /// <summary>
    /// Of Ord of an enumeration, a ByteBool or a WordBool that is no constant (<paramref name="at"/>, of the HNIR type
    /// <paramref name="held"/> of its type), its argument's own HNIR type where it is of that type's size and of the other
    /// sign (a ShortInt's of three values U8, a Byte's of a ByteBool I8), which OrdWidening widens it by; null for any other.
    /// </summary>
    HType? OrdOwnType(SyntaxNode at, HType held)
    {
        if (held is not PrimitiveType { IsInteger: true }) return null;
        var node = at;
        while (node is ParenthesizedExpressionSyntax parenthesized) node = parenthesized.Expression;
        if (node is not InvocationExpressionSyntax { Arguments.Arguments: [{ Expression: var argument }] } ord
            || SymbolOf(ord.Expression) is not RoutineSymbol { Intrinsic: Intrinsic.Ord } || compilation.GetConstantValue(ord) is not null
            || TypeOf(argument) is not { } argumentType || TypeRelations.Root(argumentType).TypeKind is not (TypeKind.Enumeration or TypeKind.Boolean)
            || TypeOf(ord) is not { } ordType || Lower(ordType, at) != held)
            return null;
        var own = Lower(argumentType, at);
        return own != held && own is PrimitiveType { IsInteger: true } && ByteSize(own) == ByteSize(held) ? own : null;
    }

    /// <summary>An HNIR integer's size in bytes.</summary>
    int ByteSize(HType integer) => Sized(integer) switch
    {
        var t when t == HType.I8 || t == HType.U8 => 1,
        var t when t == HType.I16 || t == HType.U16 => 2,
        var t when t == HType.I32 || t == HType.U32 => 4,
        _ => 8,
    };

    /// <summary>A value of one HNIR type as another: numbers and characters converted, Booleans to and from 0 and 1, pointers.</summary>
    Expr Coerce(Expr value, HType from, HType to, SyntaxNode at)
    {
        if (from == to) return value;
        // Ord of an enumeration, a ByteBool or a WordBool widened to 2 or 4 bytes by its argument's sign.
        if (OrdWidening(value, from, to, at) is { } widened) return widened;
        // Into or out of C#'s System.Object, HNIR's object slot (Lowerer.CSharp.cs).
        if ((from is H.ObjectType || to is H.ObjectType) && ObjectSlotConversion(value, from, to, at) is { } slot) return slot;
        // To or from a Currency or a Comp (Lowerer.Currency.cs).
        if ((IsScaled(from) || IsScaled(to)) && !IsReal48(from) && !IsReal48(to) && ScaledConversion(value, from, to, at) is { } scaled) return scaled;
        // To or from a Real48, through a Double (Lowerer.Real48.cs).
        if ((IsReal48(from) || IsReal48(to)) && Real48Conversion(value, from, to, at) is { } real48) return real48;
        if (to == HType.Bool && from is PrimitiveType)
            return new Binary(BinaryOp.Ne, value, ConstantValue(0L, from, at));
        if (from == HType.Bool && to is PrimitiveType)
            return new Conditional(value, ConstantValue(1L, to, at), ConstantValue(0L, to, at));
        if (to is StringType && (from == HType.Char || from == HType.U8)) return CharToString(value, from);
        if (to is StringType && from is PointerType)
            return new H.Call(SystemFunction("_StrOfPChar"), [from == new PointerType(HType.Char) ? value : new H.Convert(value, new PointerType(HType.Char))]);
        if (from is StringType && to is PointerType { Element: VoidType })
            // Pointer(S): nil for the empty string, as Delphi's.
            return OnceOrRead(value, text => new Conditional(new Binary(BinaryOp.Eq, StringLengthOf(text), Int(0)),
                new H.Convert(NullConstant, to), new H.Convert(new H.Call(SystemFunction("_PCharOf"), [text]), to)));
        if (from is ArrayType && to is PointerType)
            // Pointer(A) of a dynamic array: its first element's address, nil for an empty one, as Delphi's (TO-DO-PAS
            // "Native Pascal: Finalization Sections, ParamStr and Untyped Places"), an element of an array of arrays kept by
            // nothing, as dcc64 37.0 keeps it (ArrayReadAlone).
            return ArrayReadAlone(value, from, array => new Conditional(
                new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Eq, array, NullConstant), new Binary(BinaryOp.Eq, new ArrayLength(array), Int(0))),
                new H.Convert(NullConstant, to), new H.Convert(new H.AddressOf(new ArrayElement(array, Int(0))), to)));
        // A dynamic array as one of alike elements, TBytes(Kinds) of an array of an enumeration: the same array, HNIR's view of it as
        // the other (Documents/architecture/pascal-csharp-across-draft.md, section 6.14).
        if (from is ArrayType fromArray && to is ArrayType toArray && ElementsAlike(fromArray.Element, toArray.Element)) return new H.Convert(value, to);
        if (from is StringType && to is PointerType)
        {
            Expr chars = new H.Call(SystemFunction("_PCharOf"), [value]);
            return to == new PointerType(HType.Char) ? chars : new H.Convert(chars, to);
        }
        if (from is PrimitiveType && to is PrimitiveType || from is PointerType or NullType && to is PointerType
            || from is PointerType && to.IsInteger || from.IsInteger && to is PointerType)
            return new H.Convert(value, to);
        // A Boolean as a pointer, 0 or 1 widened, and a pointer as a Boolean, true where its low byte is not 0, as dcc64 37.0
        // casts them (Pointer(B), Boolean(List[0]) of the VCL's Vcl.ExtCtrls; TO-DO-PAS "Native Pascal: E2089 for Integers
        // Cast to Strings and Procedural Values"), as an object's are below.
        if (from == HType.Bool && to is PointerType) return Coerce(Coerce(value, HType.Bool, HType.U8, at), HType.U8, to, at);
        if (from is PointerType && to == HType.Bool) return Coerce(Coerce(value, from, HType.U8, at), HType.U8, HType.Bool, at);
        // A class reference, its class's handle, as a related class's, a pointer, an ordinal or an object, and those and nil as one
        // (Lowerer.ClassReferences.cs).
        if (from is ClassHandleType || to is ClassHandleType) return HandleConversion(value, from, to, at);
        // An object as another class's: an ancestor's as it is, a descendant's checked; nil as an object (Lowerer.Classes.cs).
        if (from is ClassType or NullType && to is ClassType) return new H.Convert(value, to);
        // nil as a procedural value (Lowerer.Procedural.cs).
        if (from is NullType && to is DelegateType) return value;
        // A procedural value as one of NativeInt's other type, the same delegate where they pass alike (Lowerer.Procedural.cs'
        // DelegatesPassAlike; TO-DO-PAS "Native Pascal: A Procedural Value Assigned to a Variable of NativeInt's Other Type").
        if (from is DelegateType fromDelegate && to is DelegateType toDelegate && DelegatesPassAlike(fromDelegate, toDelegate)) return new H.Convert(value, to);
        // A COM reference as IInterface, Delphi's IUnknown: the program's object's IInterface, another's object wrapped (Lowerer.Com.cs).
        if (from is InterfaceType com && comNames.Contains(com.Name) && to is InterfaceType pascal && !comNames.Contains(pascal.Name))
            return pascal == new InterfaceType(InterfaceOf(IInterfaceType, at)) ? ComAsUnknown(value, com, at)
                : Refused(at, "a COM reference converted to an interface that is not a COM one or IInterface");
        // A Native Pascal interface cast to a COM interface, ICom(U): the pointer it holds, as dcc64 37.0 reads it (Lowerer.Com.cs' ComPointerAs).
        if (from is InterfaceType source && !comNames.Contains(source.Name) && to is InterfaceType target && comNames.Contains(target.Name))
            return ComPointerAs(value, source, target);
        // An object or an interface as an interface it implements or descends from, nil as an interface, an interface as an object (Lowerer.Interfaces.cs).
        if (from is ClassType or InterfaceType or NullType && to is InterfaceType || from is InterfaceType && to is ClassType) return new H.Convert(value, to);
        // An object as a pointer and a pointer as an object, as Delphi's (TList's items, TO-DO-PAS "Native Pascal: The Run-Time Library").
        if (from is ClassType && to is PointerType || from is PointerType && to is ClassType) return Reinterpret(value, from, to);
        // An object or a class reference as an ordinal and an ordinal as one, as Delphi's (TObject(W), Integer(O), Boolean(O);
        // TO-DO-PAS "Native Pascal: Typecasts Between Ordinals and Objects"): the reference's bits as a pointer's, cut to the
        // ordinal's size (a Boolean true where its byte is not 0), and the ordinal widened by its sign as a pointer (a Boolean
        // 0 or 1), as dcc64 37.0 casts them.
        if (from is ClassType && (to.IsInteger || to == HType.Bool))
        {
            var bits = Coerce(Reinterpret(value, from, BytePointer), BytePointer, to == HType.Bool ? HType.U8 : to, at);
            return to == HType.Bool ? Coerce(bits, HType.U8, HType.Bool, at) : bits;
        }
        if ((from.IsInteger || from == HType.Bool) && to is ClassType)
        {
            var ordinal = from == HType.Bool ? Coerce(value, HType.Bool, HType.U8, at) : value;
            return Reinterpret(Coerce(ordinal, from == HType.Bool ? HType.U8 : from, BytePointer, at), BytePointer, to);
        }
        // A method pointer as a TMethod and a TMethod as a method pointer (Lowerer.MethodPointers.cs).
        if (MethodPointerConversion(value, from, to, at) is { } method) return method;
        // An interface as an 8-byte integer or a pointer and back, NativeInt(I) and IFoo(N) (Lowerer.InterfaceBits.cs).
        if (InterfaceBits(value, from, to, at) is { } interfaceBits) return interfaceBits;
        // A template's value of a type parameter of the class constraint as a class and back, nil as one (Lowerer.Templates.cs):
        // HNIR's conversions of a reference type parameter, an upcast, and a checked one as an object's to a descendant's.
        if (from is TypeParameterType && to is ClassType || from is ClassType && to is TypeParameterType) return new H.Convert(value, to);
        if (from is NullType && to is TypeParameterType) return value;
        return Refused(at, $"a conversion from {from} to {to}");
    }

    /// <summary>
    /// Whether arrays of two element types are each other's as they are, as HNIR's Convert takes them: the same type, integers of
    /// one size and enumerations over them, nint and nuint of long's (ArrayType.ConvertKind: a TArray&lt;NativeInt&gt; as a
    /// TArray&lt;Int64&gt;, one array to dcc64 37.0 on Win64; TO-DO-PAS "Native Pascal: TArray&lt;NativeInt&gt; as
    /// TArray&lt;Int64&gt;, as dcc64's"), or arrays of alike elements in turn.
    /// </summary>
    static bool ElementsAlike(HType from, HType to) => from == to
        || from is ArrayType fromArray && to is ArrayType toArray && ElementsAlike(fromArray.Element, toArray.Element)
        || new ArrayType(from).ConvertKind is { } kind && kind == new ArrayType(to).ConvertKind;

    /// <summary>
    /// A value's bits as another type's of a pointer's size, through a temporary's address, since HNIR converts no reference
    /// to a pointer or back: an object and a pointer. Native Pascal's objects are not counted, so their bits are all a
    /// reference to one is.
    /// </summary>
    Expr Reinterpret(Expr value, HType from, HType to)
    {
        // A call's result kept in its hidden local (Lowerer.DiscardedResults.cs): read there, not held again by a copy.
        if (AsKeptResult(value) is var (keeping, local))
        {
            Expr read = new Deref(new H.Convert(new AddressOf(local), new PointerType(to)));
            return keeping.IsEmpty ? read : new Sequence(keeping, read);
        }
        var kept = Temporary("bits", from);
        return new Sequence([new Assign(new LocalRef(kept), value)], new Deref(new H.Convert(new AddressOf(new LocalRef(kept)), new PointerType(to))));
    }

    /// <summary>A value's address: a place's own (a const record passed by reference), else a temporary's that holds it.</summary>
    Expr AddressOfValue(Expr value, HType type)
    {
        if (IsHnirPlace(value)) return new AddressOf(value);
        var kept = Temporary("value", type);
        return new Sequence([new Assign(new LocalRef(kept), value)], new AddressOf(new LocalRef(kept)));
    }

    /// <summary>A constant value of the binder's (long, ulong, double, bool, char, string, nil) as a constant of an HNIR type.</summary>
    Expr ConstantValue(object value, HType type, SyntaxNode? at)
    {
        // A Currency's or a Comp's, folded (Lowerer.Currency.cs).
        if (ScaledConstant(value, type, at) is { } scaled) return scaled;
        // A Real48's, converted when the program runs (Lowerer.Real48.cs).
        if (Real48Constant(value, type, at) is { } real48) return real48;
        // A string given to a TGUID, which the binder checked: System's _MakeGUID of its parts (TO-DO-PAS "Native Pascal: GUID
        // Constants from Strings").
        if (value is string guidText && type is StructType && type == Lower(SystemTypeSymbol("TGUID"), at) && Guid.TryParse(guidText, out var guid))
            return new H.Call(SystemFunction("_MakeGUID"), GuidParts(guid)) { Span = SpanOf(at) };
        switch (value)
        {
            case NilValue:
                // nil as a pointer or an interface (IComparer<T>(nil)) is converted to it: an interface's nil is two of HNIR's.
                return type is PointerType or InterfaceType ? new H.Convert(new Const(null, HType.Null), type) : new Const(null, HType.Null);
            case PointerValue pointer when type is PointerType:
                // A constant pointer, PChar(10): its address converted.
                return new H.Convert(Integral((long)pointer.Address, HType.U64, at), type);
            case PointerValue pointer when type.IsInteger:
                return Integral((long)pointer.Address, type, at);
            case PointerValue pointer when type is ClassType:
                // An object's reference of a constant address, TWinControl($FFFFFFFF): the address's bits (Reinterpret).
                return Reinterpret(new H.Convert(Integral((long)pointer.Address, HType.U64, at), new PointerType(HType.U8)), new PointerType(HType.U8), type);
            case string text when type is StringType:
                return new Const(text, type);
            // An AnsiChar's of #128 to #255 the character the ANSI code page makes of it (S := #128 '€'), as dcc64 37.0 converts
            // it (TO-DO-PAS "Native Pascal: Character Literals #128 to #255 as AnsiChar Values").
            case char character when type is StringType && character is >= (char)0x80 and <= (char)0xFF && at is ExpressionSyntax narrow
                && TextOf(TypeOf(narrow)) == Text.AnsiChar:
                return new Const(Binding.AnsiCodePage.Widen((byte)character).ToString(), type);
            // A byte string constant's of such a byte (UTF8String(#233); Binder.FoldTypecast) the character its code page makes of
            // it (TO-DO-PAS "Native Pascal: An Indexed Byte String Constant").
            case char character when type is StringType && character >= (char)0x80 && at is ExpressionSyntax bytes && TypeOf(bytes) is { } byteString
                && TextOf(byteString) == Text.Bytes:
                return new Const(Binding.AnsiCodePage.Widen((byte)character, Binder.ByteCodePage(byteString)).ToString(), type);
            case char character when type is StringType:
                return new Const(character.ToString(), type);
            case bool flag when type == HType.Bool:
                return new Const(flag, type);
            case bool flag:
                return Integral(flag ? 1 : 0, type, at);
            case double real when type == HType.F64:
                return new Const(real, type);
            case double real when type == HType.F32:
                return new Const((float)real, type);
            case long or ulong or char when type == HType.Bool:
                return new Const(Bits(value) != 0, type);
            case long or ulong or char when type == HType.F64:
                return new Const(value is ulong unsigned ? (double)unsigned : (double)Bits(value), type);
            case long or ulong or char when type == HType.F32:
                return new Const(value is ulong large ? (float)large : (float)Bits(value), type);
            // A string literal as a PChar, a PWideChar or a PAnsiChar (P := 'Text'): its characters, ending with #0
            // (Lowerer.AnsiStrings.cs, LiteralChars). An AnsiChar's of #128 to #255 the character the ANSI code page makes of it,
            // as where a string takes it, so a PAnsiChar's byte its own (#$80 128, a PChar's '€'), as dcc64 37.0 gives them
            // (TO-DO-PAS "Native Pascal: #$80 Given to a PAnsiChar as dcc64's Byte").
            case char character when type is PointerType ansi && (ansi.Element == HType.Char || ansi.Element == HType.U8)
                && character is >= (char)0x80 and <= (char)0xFF
                && at is ExpressionSyntax narrowed && TextOf(TypeOf(narrowed)) == Text.AnsiChar:
                return LiteralChars(Binding.AnsiCodePage.Widen((byte)character).ToString(), ansi, at);
            case string or char when type is PointerType pointer && (pointer.Element == HType.Char || pointer.Element == HType.U8):
                return LiteralChars(value is char single ? single.ToString() : (string)value, pointer, at);
            case long or ulong or char:
                return Integral(Bits(value), type, at);
            default:
                return Refused(at, value is SetValue ? "sets" : "a constant of this type");
        }
    }

    static long Bits(object value) => value switch
    {
        long signed => signed,
        ulong unsigned => unchecked((long)unsigned),
        char character => character,
        _ => 0,
    };

    /// <summary>An integer's bits as a constant of an integer type, a character or a pointer, wrapped to its size.</summary>
    Expr Integral(long bits, HType type, SyntaxNode? at) => type switch
    {
        PrimitiveType { Kind: PrimitiveKind.I8 } => new Const(unchecked((sbyte)bits), type),
        PrimitiveType { Kind: PrimitiveKind.U8 } => new Const(unchecked((byte)bits), type),
        PrimitiveType { Kind: PrimitiveKind.I16 } => new Const(unchecked((short)bits), type),
        PrimitiveType { Kind: PrimitiveKind.U16 } => new Const(unchecked((ushort)bits), type),
        PrimitiveType { Kind: PrimitiveKind.I32 } => new Const(unchecked((int)bits), type),
        PrimitiveType { Kind: PrimitiveKind.U32 } => new Const(unchecked((uint)bits), type),
        PrimitiveType { Kind: PrimitiveKind.I64 or PrimitiveKind.NInt } => new Const(bits, type),
        PrimitiveType { Kind: PrimitiveKind.U64 or PrimitiveKind.NUInt } => new Const(unchecked((ulong)bits), type),
        PrimitiveType { Kind: PrimitiveKind.Char } => new Const(unchecked((char)bits), type),
        PrimitiveType { Kind: PrimitiveKind.Bool } => new Const(bits != 0, type),
        PointerType => new H.Convert(new Const(bits, HType.I64), type),
        _ => Refused(at, $"an integer constant of type {type}"),
    };
}
