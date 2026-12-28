// Variants (TO-DO-PAS "Native Pascal: Variants"): a Variant or an OleVariant is System's TVarData, laid out as Delphi's
// (VType, the value at offset 8, an object of System.Variants' at offset 16 for a string, an interface or a variant array,
// which the platform counts), so that a variant is copied and released as a record holding an interface is, and
// TVarData(V) is V. A value converted to a variant is System.Variants' _VarFromInt, _VarFromReal, _VarFromCurr,
// _VarFromBool, _VarFromStr or _VarFromIntf, given the kind (VType) of the value's type, a constant's or an integer
// operation's the one dcc64 gives it (VariantConstant, OperationVariantKind); a variant converted to a type _VarToInt (given the target's kind), _VarToReal, _VarToDate, _VarToCurr,
// _VarToBool, _VarToStr or _VarToIntf; an operator on one _VarOp, _VarCmp, _VarNeg or _VarNot. The compilation links
// System.Variants where the program uses variants (PascalCompilation.LinkVariants), as Delphi's compiler does.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The struct of System's TVarData, which a variant is; null until a variant type is lowered.</summary>
    string? variantStruct;

    /// <summary>A Variant's or an OleVariant's HNIR type: System's TVarData's struct.</summary>
    HType VariantType(SyntaxNode? at)
    {
        var type = Lower(SystemTypeSymbol("TVarData"), at);
        if (type is StructType structType) variantStruct = structType.Name;
        return type;
    }

    bool IsVariantType(HType type) => variantStruct is not null && type is StructType { Name: var name } && name == variantStruct;

    static bool IsVariant(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Variant;

    static bool IsOleVariant(TypeSymbol? type) =>
        type is not null && TypeRelations.Root(type).Name.Equals("OleVariant", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a type is a Char (a WideChar), which dcc64 makes an OleStr as an operand of a variant operator and in Variant(C).</summary>
    static bool IsWideChar(TypeSymbol? type) => type is not null && TypeRelations.Root(type) is { TypeKind: TypeKind.Char, Size: 2 };

    /// <summary>
    /// Variant(X) or OleVariant(X) of a value: X converted to the variant type, as dcc64 37.0 converts it (TO-DO-PAS "Native
    /// Pascal: Operators on OleVariants as dcc64's"): OleVariant(X) to OLE's kinds, a Variant to them by _VarToOle, and a
    /// character an OleStr; TArr(V) of a variant and a dynamic array type its elements (VariantDynamicArray); null where
    /// the type is no variant's.
    /// </summary>
    Expr? VariantTypecast(ExpressionSyntax argument, TypeSymbol type, SyntaxNode at)
    {
        if (IsVariant(TypeOf(argument)) && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray)
            return FromVariant(LowerExpression(argument), Lower(type, at), type, at);
        if (!IsVariant(type) || TypeOf(argument) is not { } from) return null;
        var target = IsWideChar(from) ? SystemTypeSymbol("OleVariant") : type;
        return VariantConversion(LowerExpression(argument), from, Lower(type, at), target, at);
    }

    /// <summary>Whether a real type is a date (TDateTime, TDate, TTime), which a variant holds as varDate.</summary>
    static bool IsDateType(TypeSymbol? type)
    {
        var name = type?.Name;
        return name is not null && (name.Equals("TDateTime", StringComparison.OrdinalIgnoreCase) || name.Equals("TDate", StringComparison.OrdinalIgnoreCase)
            || name.Equals("TTime", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>A routine of System.Variants' called: the unit the compilation linked where the program uses variants.</summary>
    Expr VariantCall(string name, SyntaxNode at, params Expr[] arguments)
    {
        // A const TVarData its function takes by reference, a place or a temporary (Lowerer.ConstReferences.cs).
        if (VariantRoutine(name) is { } routine) return new H.Call(FunctionOf(routine), [.. ReferencesFor(routine, arguments)]) { Span = SpanOf(at) };
        return Refused(at, "a variant without System.Variants' " + name);
    }

    /// <summary>A routine of System.Variants' interface by its name; null where the compilation linked no System.Variants.</summary>
    RoutineSymbol? VariantRoutine(string name)
    {
        foreach (var unit in compilation.ImplicitUnits.Concat(compilation.InitializationOrder))
            if (string.Equals(unit.Name, PascalCompilation.VariantsUnitName, StringComparison.OrdinalIgnoreCase))
                foreach (var symbol in unit.Interface.Find(name) ?? [])
                    if (symbol is RoutineSymbol routine) return routine;
        return null;
    }

    /// <summary>
    /// An interface converted to a variant (_VarFromIntf's call, ToVariant) assigned to a place, a hidden local that keeps a
    /// Variant argument's variant among them (Lowerer.DiscardedResults.cs' KeptVariant): the variant built where it lands, as
    /// dcc64 37.0 builds it, so that the interface is counted once, an _AddRef, where the function's TVarData result copied
    /// into the place counted it once more, an _AddRef and a _Release (TO-DO-PAS "Native Pascal: An Interface Made Into a
    /// Variant Counted as dcc64"): the place made empty first, the value it held released, then its kind varUnknown and the
    /// interface stored in it, read where it is (a global's too, which a call would hold for itself). An IDispatch's variant
    /// (_VarFromDisp's call) is _VarFromDisp's result, moved into the place made empty first, so that the value it held is
    /// released before the IDispatch is counted, as dcc64 37.0 releases it (TO-DO-PAS "Native Pascal: A Variant Given to an
    /// Interface Other Than IInterface, as dcc64"). Null for another value, and where the place or the interface is not read
    /// again the same (a call in it), which the call's result takes.
    /// </summary>
    Stmt? VariantBuiltInPlace(Expr target, Expr value, SyntaxNode at)
    {
        if (value is not H.Call { Arguments: [var source] } call || !ReadAgain(target)) return null;
        bool dispatch = VariantRoutine("_VarFromDisp") is { } fromDispatch && functionNames.TryGetValue(fromDispatch, out var dispatchName)
            && call.Function == dispatchName;
        if (!dispatch && (VariantRoutine("_VarFromIntf") is not { } routine || call.Function != FunctionOf(routine)))
            return null;
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        // The interface's own statements first (a call's result kept in its hidden local), then the place emptied.
        var interfaceValue = source;
        while (interfaceValue is Sequence inner) interfaceValue = inner.Value;
        if (!ReadAgain(interfaceValue)) return null;
        var part = source;
        while (part is Sequence sequence)
        {
            statements.AddRange(sequence.Statements);
            part = sequence.Value;
        }
        var variant = SystemTypeSymbol("TVarData");
        var type = Lower(variant, at);
        FieldSymbol Field(string name) => (variant.Members?.Find(name) ?? []).OfType<FieldSymbol>().First();
        statements.Add(new Assign(target, new Default(type)) { Span = SpanOf(at) });
        if (dispatch)
        {
            statements.Add(new Assign(target, new H.Call(call.Function, [interfaceValue]) { Span = call.Span }) { Span = SpanOf(at) });
            return new H.Block(statements.ToImmutable()) { Span = SpanOf(at) };
        }
        statements.Add(new Assign(FieldOf(target, variant, Field("VType"), at), new Const((ushort)0x0D, HType.U16)) { Span = SpanOf(at) });
        statements.Add(new Assign(FieldOf(target, variant, Field("VRef"), at), interfaceValue) { Span = SpanOf(at) });
        return new H.Block(statements.ToImmutable()) { Span = SpanOf(at) };
    }

    /// <summary>
    /// A variant read from a place (a variable, a parameter, a field, an element, a pointer's target, a call's result kept in
    /// its hidden local) assigned to a variant place, a Variant or an OleVariant taken as it is: the place's old value released
    /// first, then the variant copied in and counted, nothing done where both are one place (V := V, a var parameter given its
    /// own argument), as dcc64 37.0 copies a variant (TO-DO-PAS "Native Pascal: A Variant Field Assigned, the Old Value
    /// Released First"), where the platform's copy counts the new value before it releases the old. Whether they are one place
    /// is asked as the program runs, by their addresses, only where it can be (MayBeOnePlace); the platform takes addresses
    /// that are only compared as no escape of their places (Borrowing's WriteWalk.Compares). A kept result's statements run
    /// first, where the place is reached through variables alone (StablePlace). A dynamic array's element, which its data's
    /// address reaches after its index is kept and checked (CountedElement), is reached first, the value's before the
    /// place's, and read again through that address. Null for another value (a conversion, a call's result, an operator's),
    /// and where the place is not read again the same (a call in it).
    /// </summary>
    Stmt? VariantCopy(Expr target, Expr value, TypeSymbol? targetType, ExpressionSyntax valueSyntax, SyntaxNode at)
    {
        if (!IsVariant(targetType) || !IsVariant(TypeOf(valueSyntax))) return null;
        static ImmutableArray<Stmt> Reached(ref Expr place)
        {
            if (place is not Deref { Pointer: Sequence reaching } || !VariantPlace(new Deref(reaching.Value))) return [];
            place = new Deref(reaching.Value);
            return reaching.Statements;
        }
        var targetReached = Reached(ref target);
        if (!VariantPlace(target)) return null;
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        if (value is Sequence { Value: LocalRef kept } sequence && keptResults.Contains(kept.Name) && StablePlace(target))
        {
            statements.AddRange(sequence.Statements);
            value = kept;
        }
        statements.AddRange(Reached(ref value));
        statements.AddRange(targetReached);
        if (!VariantPlace(value)) return null;
        var span = SpanOf(at);
        if (SamePlace(target, value)) return new H.Block(statements.ToImmutable()) { Span = span };
        var copied = H.Block.Of(new Assign(target, new Default(Lower(targetType!, at))) { Span = span },
            new Assign(target, value) { Span = span });
        if (!MayBeOnePlace(target, value)) statements.AddRange(copied.Statements);
        else
        {
            var differ = new Binary(BinaryOp.Ne, new H.Convert(new AddressOf(target), BytePointer),
                new H.Convert(new AddressOf(value), BytePointer));
            statements.Add(new If(differ, copied, null) { Span = span });
        }
        return statements.Count == 1 ? statements[0] : new H.Block(statements.ToImmutable()) { Span = span };
    }

    /// <summary>Whether two places are written alike (V := V, H.FV := H.FV), their spans aside: one place.</summary>
    static bool SamePlace(Expr a, Expr b) => (a, b) switch
    {
        (LocalRef x, LocalRef y) => x.Name == y.Name,
        (ParamRef x, ParamRef y) => x.Name == y.Name,
        (GlobalRef x, GlobalRef y) => x.Name == y.Name,
        (Const x, Const y) => Equals(x.Value, y.Value) && x.Type == y.Type,
        (FieldRef x, FieldRef y) => x.Class == y.Class && x.Field == y.Field && SamePlace(x.Instance, y.Instance),
        (ArrayElement x, ArrayElement y) => SamePlace(x.Array, y.Array) && SamePlace(x.Index, y.Index),
        (Deref x, Deref y) => SamePlace(x.Pointer, y.Pointer),
        (AddressOf x, AddressOf y) => SamePlace(x.Place, y.Place),
        (H.Convert x, H.Convert y) => x.To == y.To && SamePlace(x.Value, y.Value),
        (Binary x, Binary y) => x.Op == y.Op && SamePlace(x.Left, y.Left) && SamePlace(x.Right, y.Right),
        _ => false,
    };

    /// <summary>
    /// Where a place is: in a local variable, in a parameter, behind a pointer's value, or elsewhere (a global, an object's
    /// field, a dynamic array's element).
    /// </summary>
    enum PlaceKind { Elsewhere, Local, Parameter, Pointer }

    /// <summary>A place's kind (PlaceKind), through a record's fields and a static array's elements.</summary>
    PlaceKind PlaceKindOf(Expr place) => place switch
    {
        LocalRef => PlaceKind.Local,
        ParamRef => PlaceKind.Parameter,
        FieldRef field when structs.ContainsKey(field.Class) => PlaceKindOf(field.Instance),
        Deref deref => AddressKindOf(deref.Pointer),
        _ => PlaceKind.Elsewhere,
    };

    /// <summary>
    /// The kind of the place an address points into: a place's address, moved by an offset or converted; a pointer's value
    /// otherwise.
    /// </summary>
    PlaceKind AddressKindOf(Expr address) => address switch
    {
        AddressOf addressOf => PlaceKindOf(addressOf.Place),
        Binary binary => AddressKindOf(binary.Left) is var left and not PlaceKind.Pointer ? left : AddressKindOf(binary.Right),
        H.Convert convert => AddressKindOf(convert.Value),
        _ => PlaceKind.Pointer,
    };

    /// <summary>
    /// Whether two places of different forms may be one place as the program runs: not a local and anything but a pointer's
    /// target (a local's address taken makes it one), nor anything and a local but a pointer's target; parameters, which may
    /// be the caller's variables, globals, objects' fields, elements and pointers' targets may.
    /// </summary>
    bool MayBeOnePlace(Expr target, Expr value) => (PlaceKindOf(target), PlaceKindOf(value)) switch
    {
        (PlaceKind.Local, _) => PlaceKindOf(value) == PlaceKind.Pointer,
        (_, PlaceKind.Local) => PlaceKindOf(target) == PlaceKind.Pointer,
        _ => true,
    };

    /// <summary>
    /// A place a variant is read from or written to where it is: a variable, a parameter, a field, an element or a pointer's
    /// target (a static array's element among them) reached with nothing run.
    /// </summary>
    static bool VariantPlace(Expr place) => place switch
    {
        LocalRef or ParamRef or GlobalRef => true,
        FieldRef field => ReadAgain(field.Instance) || VariantPlace(field.Instance),
        ArrayElement element => ReadAgain(element.Array) && ReadAgain(element.Index),
        Deref deref => AddressAgain(deref.Pointer),
        _ => false,
    };

    /// <summary>
    /// An address computed with nothing run: a place's address, a value read again, and sums, differences and conversions of
    /// them.
    /// </summary>
    static bool AddressAgain(Expr address) => address switch
    {
        AddressOf addressOf => VariantPlace(addressOf.Place),
        Binary binary => AddressAgain(binary.Left) && AddressAgain(binary.Right),
        H.Convert convert => AddressAgain(convert.Value),
        _ => ReadAgain(address),
    };

    /// <summary>
    /// A place no call can move: a variable, a parameter, a global itself, a record's field in such a place, or an object's
    /// field, an element or a pointer's target reached through locals and parameters alone.
    /// </summary>
    bool StablePlace(Expr place) => place switch
    {
        LocalRef or ParamRef or GlobalRef => true,
        FieldRef field when structs.ContainsKey(field.Class) => StablePlace(field.Instance),
        FieldRef field => field.Instance is LocalRef or ParamRef,
        ArrayElement element => element.Array is LocalRef or ParamRef && element.Index is LocalRef or ParamRef or Const,
        Deref deref => StableAddress(deref.Pointer),
        _ => false,
    };

    /// <summary>An address of a stable place (StablePlace), or one computed from locals, parameters and constants alone.</summary>
    bool StableAddress(Expr address) => address switch
    {
        LocalRef or ParamRef or Const => true,
        AddressOf addressOf => StablePlace(addressOf.Place),
        Binary binary => StableAddress(binary.Left) && StableAddress(binary.Right),
        H.Convert convert => StableAddress(convert.Value),
        _ => false,
    };

    /// <summary>A value read again with nothing run: a variable, a constant, a field, an element or a pointer's target reached through such values, converted or not.</summary>
    static bool ReadAgain(Expr value) => value switch
    {
        LocalRef or ParamRef or GlobalRef or Const => true,
        FieldRef field => ReadAgain(field.Instance),
        ArrayElement element => ReadAgain(element.Array) && ReadAgain(element.Index),
        Deref deref => ReadAgain(deref.Pointer),
        H.Convert convert => ReadAgain(convert.Value),
        _ => false,
    };

    /// <summary>The variant kind (VType) of an integer's HNIR type (Sized).</summary>
    int IntegerKind(HType type) =>
        type == HType.I8 ? 0x10 : type == HType.U8 ? 0x11 : type == HType.I16 ? 0x02 : type == HType.U16 ? 0x12
        : Sized(type) == HType.U32 ? 0x13 : Sized(type) == HType.I64 ? 0x14 : Sized(type) == HType.U64 ? 0x15 : 0x03;

    /// <summary>
    /// The variant kind of an integer value of a type held as HNIR's type: an 8-byte subrange within an Int64's bounds,
    /// which npas holds as a UInt64 where its values are from 0 (0..5000000000), an Int64 (varInt64), as dcc64 37.0 takes
    /// it (Conversions.IntegerSizeAndSign; TO-DO-PAS "Native Pascal: An 8-Byte Subrange From 0 as an Int64 Variant");
    /// another its HNIR type's kind (IntegerKind).
    /// </summary>
    int ValueIntegerKind(TypeSymbol type, HType held) =>
        held == HType.U64 && Conversions.IntegerSizeAndSign(type) is (8, true) ? 0x14 : IntegerKind(held);

    /// <summary>
    /// A value converted to or from a variant: null where neither side is one. target, where it is known, tells a date
    /// from a real and a string type's kind.
    /// </summary>
    Expr? VariantConversion(Expr value, TypeSymbol? from, HType to, TypeSymbol? target, SyntaxNode at)
    {
        bool fromVariant = IsVariant(from), toVariant = IsVariant(target) || IsVariantType(to);
        if (!fromVariant && !toVariant) return null;
        bool ole = IsOleVariant(target);
        // A Variant stored into an OleVariant takes OLE's kinds (_VarToOle), as dcc64 37.0 converts it; an OleVariant holds them.
        if (fromVariant && toVariant) return ole && !IsOleVariant(from) ? VariantCall("_VarToOle", at, value) : value;
        // A TVarData as a Variant: the same struct.
        if (toVariant && from is not null && TypeRelations.Root(from).TypeKind == TypeKind.Record && IsVariantType(Lower(from, at))) return value;
        return toVariant ? ToVariant(value, from, at, ole) : FromVariant(value, to, target, at);
    }

    /// <summary>
    /// A value of a type a variant holds as a variant of its kind, a constant or an integer operation of the kind dcc64
    /// gives it (VariantConstant, OperationVariantKind); Ole where the variant is an OleVariant.
    /// </summary>
    Expr ToVariant(Expr value, TypeSymbol? from, SyntaxNode at, bool ole = false)
    {
        var root = from is null ? null : TypeRelations.Root(from);
        var type = Lower(from, at);
        if (at is ExpressionSyntax expression && from is not null && TypeOf(expression) == from && VariantConstant(expression, root, ole) is { } constant)
            return constant;
        switch (root?.TypeKind)
        {
            case TypeKind.Integer or TypeKind.Enumeration:
            {
                // In an OleVariant an integer of fewer than 64 bits is an Integer (a Cardinal wrapping), as dcc64 37.0 stores it.
                int integerKind = ole ? (root.TypeKind == TypeKind.Integer && !Wide(type) ? 0x03 : ValueIntegerKind(from!, type))
                    : at is ExpressionSyntax operation && from is not null && TypeOf(operation) == from
                    && OperationVariantKind(operation) is { } operationKind ? operationKind : ValueIntegerKind(from!, type);
                return VariantCall("_VarFromInt", at, Coerce(value, type, HType.I64, at), Int(integerKind));
            }
            case TypeKind.Boolean:
                return VariantCall("_VarFromBool", at, Coerce(value, from, HType.Bool, at));
            case TypeKind.Real when IsCurrency(type):
                return VariantCall("_VarFromCurr", at, value);
            case TypeKind.Real:
                // A Single's kind varDouble, as dcc64 gives it.
                int kind = IsDateType(from) ? 0x07 : 0x05;
                return VariantCall("_VarFromReal", at, Coerce(value, from, HType.F64, at), Int(kind));
            case TypeKind.Char or TypeKind.String:
            {
                // A UnicodeString's kind varUString, a WideString's varOleStr, a byte string's or an AnsiChar's varString;
                // in an OleVariant any one's varOleStr, as dcc64 37.0 stores it.
                int textKind = ole ? 0x08 : root.TypeKind == TypeKind.Char ? (root.Size == 1 ? 0x100 : 0x102)
                    : root.Name.Equals("WideString", StringComparison.OrdinalIgnoreCase) ? 0x08
                    : type is StringType ? 0x102 : 0x100;
                return VariantCall("_VarFromStr", at, Coerce(value, from, HType.String, at), Int(textKind));
            }
            // An IDispatch, an interface that descends from it and a dispinterface a varDispatch, as dcc64 37.0 makes them (TO-DO-PAS
            // "Native Pascal: A Variant of an IDispatch as dcc64's"); any other interface a varUnknown.
            case TypeKind.Interface when IsDispatchInterface(root):
                return VariantCall("_VarFromDisp", at, Coerce(value, from, Lower(SystemTypeSymbol("IDispatch"), at), at));
            case TypeKind.Interface:
                return VariantCall("_VarFromIntf", at, Coerce(value, from, Lower(SystemTypeSymbol("IInterface"), at), at));
            // A method reference no name reads (V := PR^, V := GetRI): a varUnknown of the reference's IInterface, one for
            // each reference, as dcc64 37.0 holds the reference's own (_VarFromRef, System's _IntfFromRef; TO-DO-PAS "Native
            // Pascal: A Variant From a Reference-to Value", Lowerer.ReferenceInterfaces.cs), given its bits where it is or
            // through a temporary, which holds a call's result until the routine ends, as Delphi holds it
            // (ReferenceOrdinalTypecast's).
            case TypeKind.Procedural when root.IsReference:
                return VariantCall("_VarFromRef", at, ReferenceBits(value, type, at));
            // A dynamic array a variant array of its elements, as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: A Dynamic
            // Array Assigned to a Variant, as dcc64").
            case TypeKind.DynamicArray:
                return DynamicArrayVariant(value, from!, at);
            default:
                return Refused(at, "a conversion of " + (from is null ? "this value" : TypeRelations.DisplayName(from)) + " to a variant");
        }
    }

    /// <summary>
    /// Whether a variant of an interface is a varDispatch, as dcc64 37.0 makes it (TO-DO-PAS "Native Pascal: A Variant of an
    /// IDispatch as dcc64's"): System's IDispatch, an interface that descends from it, or a dispinterface.
    /// </summary>
    static bool IsDispatchInterface(TypeSymbol type)
    {
        var current = TypeRelations.Root(type);
        for (int depth = 0; depth <= 64 && current is { TypeKind: TypeKind.Interface }; depth++)
        {
            if (TypeLayout.IsDispatch(current) || TypeLayout.IsDispinterface(current)) return true;
            current = current.BaseType is { } parent ? TypeRelations.Root(parent) : null;
        }
        return false;
    }

    /// <summary>
    /// A constant as a variant of the kind dcc64 gives it (TO-DO-PAS "Native Pascal: Variant Operators as dcc64's"): an
    /// untyped integer constant (UntypedConstant) of the least kind that holds its value, in the order Byte, ShortInt,
    /// Word, Smallint, Cardinal, Integer, Int64, UInt64, but in an OleVariant (Ole), which dcc64 gives an integer's
    /// OLE kinds; a real one written as a Currency (CurrencyConstant) a Currency; null for another, which takes its type's
    /// kind.
    /// </summary>
    Expr? VariantConstant(ExpressionSyntax expression, TypeSymbol? root, bool ole)
    {
        var value = compilation.GetConstantValue(expression);
        if (!ole && root?.TypeKind == TypeKind.Integer && value is long or ulong && compilation.IsUntypedConstant(expression))
        {
            bool huge = value is ulong unsigned && unsigned > long.MaxValue;
            long bits = value is ulong big ? unchecked((long)big) : (long)value;
            int kind = huge ? 0x15 : bits switch
            {
                >= 0L and <= 255L => 0x11,
                >= -128L and < 0L => 0x10,
                >= 0L and <= 65535L => 0x12,
                >= -32768L and < 0L => 0x02,
                >= 0L and <= 4294967295L => 0x13,
                >= -2147483648L and < 0L => 0x03,
                _ => 0x14,
            };
            return VariantCall("_VarFromInt", expression, new Const(bits, HType.I64), Int(kind));
        }
        if (root?.TypeKind == TypeKind.Real && value is double && CurrencyConstant(expression, 0) is { } scaled)
            return VariantCall("_VarFromCurr", expression, OfBits(new Const(scaled, HType.I64), ScaledType(CurrencyName)));
        // SizeOf's value, or a constant declared as one, a Cardinal (varLongWord), as dcc64 37.0 gives it, where overloads
        // and arithmetic take it as an Integer, as npas types it (TO-DO-PAS "Native Pascal: SizeOf's Type as dcc64's").
        if (!ole && root?.TypeKind == TypeKind.Integer && value is long size && compilation.IsSizeOfConstant(expression))
            return VariantCall("_VarFromInt", expression, new Const(size, HType.I64), Int(0x13));
        return null;
    }

    /// <summary>
    /// An integer's type as dcc64 37.0 takes it for a variant: its HNIR type, and whether it is unsigned (a Byte, a Word or
    /// a Cardinal; an Integer dcc64 takes as unsigned, which a variant holds as a Cardinal where overloads take an Integer).
    /// </summary>
    readonly record struct OperationKind(HType Type, bool Unsigned);

    /// <summary>
    /// The variant kind dcc64 37.0 gives an integer operation (TO-DO-PAS "Native Pascal: Variant Kinds of Arithmetic With a
    /// Small Unsigned Operand"), learnt from its probes: + * div mod of two unsigned operands (a Byte, a Word, an untyped
    /// constant from 0, SizeOf's value, or such an operation) a Cardinal, else an Integer, - an Integer; with a Cardinal a
    /// Cardinal beside an unsigned operand, else an Int64; and or xor the least type that holds both, an untyped constant
    /// taken as the least type of its partner's sign that holds it (B and 2 a Byte, S and 2 a ShortInt, B and -2 a
    /// Smallint), an Integer of two unsigned operands a Cardinal, with a Cardinal a Cardinal beside an unsigned operand or
    /// for and, else an Int64; shl shr its left operand's sign; + and not their operand's, - an Integer; Succ, Pred, Abs and
    /// Sqr of a small type an Integer, Sqr of an Integer taken as unsigned one too (TO-DO-PAS "Native Pascal: The Types of
    /// Integer Operations as dcc64's"); a subrange as an integer type of its size and sign, 1..70000 an Integer of values
    /// from 0 (TypedKind). Null where the operation's own type's kind is right: one of 64 bits, another expression. A
    /// constant's operation, named by an untyped constant declared as one too (DeclaredOperation), as its operation's (K
    /// = +5 a varLongWord; K = High(UInt64) + Int64(0) a varUInt64; TO-DO-PAS "Native Pascal: A Variant Given an 8-Byte
    /// Operation's Constant, as dcc64's").
    /// </summary>
    int? OperationVariantKind(ExpressionSyntax expression)
    {
        if (OrdOfUntypedConstantKind(expression) is { } ord) return IntegerKind(ord.Type);
        expression = DeclaredOperation(expression);
        if (expression is not (BinaryExpressionSyntax or UnaryExpressionSyntax or InvocationExpressionSyntax)) return null;
        // An Int64 operation dcc64 computes unsigned (a UInt64 beside a signed operand, PascalCompilation.IsComputedUnsigned):
        // a UInt64 (varUInt64), V := S + U, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A UInt64 Beside a Signed Operand as dcc64").
        if (TypeOf(expression) is { } operationType && Sized(Lower(operationType, expression)) == HType.I64 && compilation.IsComputedUnsigned(expression)) return 0x15;
        if (OperationKindOf(expression, 0) is not { } kind || Wide(kind.Type)) return null;
        return kind.Type == HType.I32 && kind.Unsigned ? 0x13 : IntegerKind(kind.Type);
    }

    bool Wide(HType type) => Sized(type) == HType.I64 || Sized(type) == HType.U64;

    /// <summary>
    /// An expression without its parentheses, and an untyped integer constant's name its declaration's operator, as far as
    /// such names go; a name of another constant (K = Sqr(MaxInt), an Int64's varInt64) stays, of its type's kind.
    /// </summary>
    ExpressionSyntax DeclaredOperation(ExpressionSyntax expression)
    {
        for (int depth = 0; depth <= 8; depth++)
        {
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (SymbolOf(expression) is not ConstantSymbol { IsTyped: false, Value: long or ulong, ValueSyntax: { } declared, Type: { } type }
                || TypeRelations.Root(type).TypeKind != TypeKind.Integer) break;
            var value = declared;
            while (value is ParenthesizedExpressionSyntax parenthesized) value = parenthesized.Expression;
            if (value is not (BinaryExpressionSyntax or UnaryExpressionSyntax) && SymbolOf(value) is not ConstantSymbol) break;
            expression = declared;
        }
        return expression;
    }

    /// <summary>An integer expression's type as dcc64 takes it (OperationVariantKind); null where it is not an integer's.</summary>
    OperationKind? OperationKindOf(ExpressionSyntax expression, int depth)
    {
        expression = DeclaredOperation(expression);
        if (depth > 32 || TypeOf(expression) is not { } type || TypeRelations.Root(type).TypeKind != TypeKind.Integer) return null;
        if (OrdOfUntypedConstantKind(expression) is { } ord) return ord;
        switch (expression)
        {
            case BinaryExpressionSyntax { SecondOperatorToken: null } binary:
                return BinaryOperationKind(binary, depth);
            case UnaryExpressionSyntax unary:
            {
                if (OperandKindOf(unary.Operand, depth) is not { } operand) return null;
                var kind = operand.Constant is { } constant ? ConstantKind(constant) : operand.Kind;
                if (kind is not { } known) return null;
                string op = unary.OperatorToken.Text;
                if (op.Equals("not", StringComparison.OrdinalIgnoreCase)) return known;
                if (known.Type == HType.U32 || Wide(known.Type)) return op == "+" ? known : null;
                return new OperationKind(HType.I32, op == "+" && known.Unsigned);
            }
            case InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call
                when SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Succ or Intrinsic.Pred or Intrinsic.Abs or Intrinsic.Sqr } routine:
            {
                // Sqr of an Integer taken as unsigned is one too (Sqr(W + 1)), as dcc64 37.0 takes it; a constant's of an Int64's
                // type its type's (Sqr(MaxInt) a varInt64, Binder.FoldIntrinsic).
                if (OperationKindOf(call.Arguments.Arguments[0].Expression, depth + 1) is not { } argument) return null;
                if (argument.Type == HType.U32 || Wide(argument.Type) || Wide(Lower(type, expression))) return TypedKind(Lower(type, expression));
                return new OperationKind(HType.I32, routine.Intrinsic == Intrinsic.Sqr && argument.Type == HType.I32 && argument.Unsigned);
            }
        }
        if (compilation.IsSizeOfConstant(expression)) return new OperationKind(HType.I32, true);
        if (OrdOfEnumerationAsWord(expression, type)) return new OperationKind(HType.U16, true);
        return TypedKind(type, expression);
    }

    /// <summary>
    /// Ord of an untyped integer constant's type as dcc64 37.0 takes it for a variant and in an operation (TO-DO-PAS "Native
    /// Pascal: A Variant of Ord of an Integer Constant as dcc64's"), parenthesized, named by an untyped constant declared as
    /// one or of another such Ord (PascalCompilation.IsSizedByValue), learnt from its probes: by the constant's value, from
    /// 0 to 127 a ShortInt, to 255 a Byte, to 65535 a Word, to 4294967295 a Cardinal, from -128 to -1 a ShortInt, from
    /// -32768 a SmallInt, else an Integer, and an Integer where the constant is beyond 32 bits (Ord(4294967296) the Integer
    /// 0, its value cut by Binder.FoldIntrinsic): Ord(300) a varWord, Ord(300) + B of a Byte a varLongWord, Ord(5) and B a
    /// varSmallint. Null for another expression.
    /// </summary>
    OperationKind? OrdOfUntypedConstantKind(ExpressionSyntax expression)
    {
        if (!compilation.IsSizedByValue(expression) || compilation.IsUntypedConstant(expression)) return null;
        for (int depth = 0; depth <= 8; depth++)
        {
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (compilation.IsUntypedConstant(expression))
            {
                object? constant = compilation.GetConstantValue(expression);
                if (constant is ulong unsigned)
                    return unsigned <= 127 ? new OperationKind(HType.I8, false)
                        : unsigned <= 255 ? new OperationKind(HType.U8, true)
                        : unsigned <= 65535 ? new OperationKind(HType.U16, true)
                        : unsigned <= 4294967295 ? new OperationKind(HType.U32, true)
                        : new OperationKind(HType.I32, false);
                if (constant is not long value) return null;
                return value switch
                {
                    >= 0 and <= 127 => new OperationKind(HType.I8, false),
                    >= 0 and <= 255 => new OperationKind(HType.U8, true),
                    >= 0 and <= 65535 => new OperationKind(HType.U16, true),
                    >= 0 and <= 4294967295 => new OperationKind(HType.U32, true),
                    >= -128 and < 0 => new OperationKind(HType.I8, false),
                    >= -32768 and < 0 => new OperationKind(HType.I16, false),
                    _ => new OperationKind(HType.I32, false),
                };
            }
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } ord && SymbolOf(ord.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Ord })
                expression = ord.Arguments.Arguments[0].Expression;
            else if (SymbolOf(expression) is ConstantSymbol { IsTyped: false, ValueSyntax: { } declared })
                expression = declared;
            else
                return null;
        }
        return null;
    }

    /// <summary>
    /// Whether an expression is Ord of an enumeration of values from 0 that a SmallInt holds and a Byte does not (0..256): a
    /// SmallInt for overloads and SizeOf (Binder.OrdResult), but a Word in a variant (varWord) and in an operation's (Ord(G) +
    /// 0 a Cardinal, varLongWord), as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Ord of an Enumeration and of a ByteBool
    /// or WordBool as dcc64's").
    /// </summary>
    bool OrdOfEnumerationAsWord(ExpressionSyntax expression, TypeSymbol type) =>
        expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } ord && SymbolOf(ord.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Ord }
        && TypeOf(ord.Arguments.Arguments[0].Expression) is { } ordinal && TypeRelations.Root(ordinal).TypeKind == TypeKind.Enumeration
        && (ordinal.Low ?? TypeRelations.Root(ordinal).Low) >= 0 && Lower(type, expression) == HType.I16;

    /// <summary>An operand of an integer operation: an untyped constant's value, or another's type as dcc64 takes it.</summary>
    (OperationKind? Kind, long? Constant)? OperandKindOf(ExpressionSyntax expression, int depth)
    {
        if (compilation.GetConstantValue(expression) is long value && compilation.IsUntypedConstant(expression)) return (null, value);
        return OperationKindOf(expression, depth + 1) is { } kind ? (kind, null) : null;
    }

    /// <summary>A binary integer operation's type as dcc64 takes it (OperationVariantKind).</summary>
    OperationKind? BinaryOperationKind(BinaryExpressionSyntax binary, int depth)
    {
        string op = binary.OperatorToken.Text.ToLowerInvariant();
        if (op is not ("+" or "-" or "*" or "div" or "mod" or "and" or "or" or "xor" or "shl" or "shr")) return null;
        if (OperandKindOf(binary.Left, depth) is not { } left) return null;
        if (op is "shl" or "shr")
        {
            if ((left.Constant is { } shifted ? ConstantKind(shifted) : left.Kind) is not { } shiftedKind || Wide(shiftedKind.Type)) return null;
            return shiftedKind.Type == HType.U32 ? shiftedKind : new OperationKind(HType.I32, shiftedKind.Unsigned);
        }
        if (OperandKindOf(binary.Right, depth) is not { } right || left.Constant is not null && right.Constant is not null) return null;
        OperationKind? first, second;
        if (op is "and" or "or" or "xor")
        {
            first = left.Constant is { } leftMask ? MaskConstantKind(leftMask, right.Kind!.Value) : left.Kind;
            second = right.Constant is { } rightMask ? MaskConstantKind(rightMask, left.Kind!.Value) : right.Kind;
        }
        else
        {
            first = left.Constant is { } leftValue ? ConstantKind(leftValue) : left.Kind;
            second = right.Constant is { } rightValue ? ConstantKind(rightValue) : right.Kind;
        }
        if (first is not { } a || second is not { } b || Wide(a.Type) || Wide(b.Type)) return null;
        if (a.Type == HType.U32 || b.Type == HType.U32)
        {
            var other = a.Type == HType.U32 ? b : a;
            return CardinalOrInt64(other.Unsigned || op == "and");
        }
        if (op is "and" or "or" or "xor")
        {
            var (low, high) = (Math.Min(RangeOf(a.Type).Low, RangeOf(b.Type).Low), Math.Max(RangeOf(a.Type).High, RangeOf(b.Type).High));
            var common = new[] { HType.I8, HType.U8, HType.I16, HType.U16 }.FirstOrDefault(t => RangeOf(t).Low <= low && high <= RangeOf(t).High) ?? HType.I32;
            return new OperationKind(common, common == HType.U8 || common == HType.U16 || a.Unsigned && b.Unsigned);
        }
        return new OperationKind(HType.I32, op != "-" && a.Unsigned && b.Unsigned);
    }

    static OperationKind CardinalOrInt64(bool cardinal) => cardinal ? new OperationKind(HType.U32, true) : new OperationKind(HType.I64, false);

    /// <summary>An untyped constant's type beside an operand of + - * div mod shl shr: an Integer, unsigned from 0; a Cardinal above an Integer.</summary>
    static OperationKind? ConstantKind(long value) => value switch
    {
        >= 0 and <= int.MaxValue => new OperationKind(HType.I32, true),
        >= int.MinValue and < 0 => new OperationKind(HType.I32, false),
        > int.MaxValue and <= uint.MaxValue => new OperationKind(HType.U32, true),
        _ => null,
    };

    /// <summary>An untyped constant's type beside an operand of and or xor: the least type of the partner's sign that holds it.</summary>
    static OperationKind? MaskConstantKind(long value, OperationKind partner)
    {
        if (partner.Unsigned && value >= 0)
            return value <= byte.MaxValue ? new OperationKind(HType.U8, true) : value <= ushort.MaxValue ? new OperationKind(HType.U16, true)
                : value <= uint.MaxValue ? new OperationKind(HType.U32, true) : null;
        return value is >= sbyte.MinValue and <= sbyte.MaxValue ? new OperationKind(HType.I8, false)
            : value is >= short.MinValue and <= short.MaxValue ? new OperationKind(HType.I16, false)
            : value is >= int.MinValue and <= int.MaxValue ? new OperationKind(HType.I32, false) : null;
    }

    /// <summary>An integer HNIR type as an operand's type (OperationKind, Sized); null for another.</summary>
    OperationKind? TypedKind(HType type)
    {
        var sized = Sized(type);
        return sized == HType.U8 || sized == HType.U16 || sized == HType.U32 || sized == HType.U64 ? new OperationKind(sized, true)
            : sized == HType.I8 || sized == HType.I16 || sized == HType.I32 || sized == HType.I64 ? new OperationKind(sized, false) : null;
    }

    /// <summary>
    /// An integer type as an operand's type (OperationKind): a subrange's as dcc64 37.0 takes it (Conversions.IntegerSizeAndSign;
    /// 1..70000 an Integer of values from 0, unsigned as SizeOf's value is), another's HNIR type's.
    /// </summary>
    OperationKind? TypedKind(TypeSymbol type, SyntaxNode at)
    {
        if (type.TypeKind != TypeKind.Subrange) return TypedKind(Lower(type, at));
        var (size, signed) = Conversions.IntegerSizeAndSign(type);
        var hnir = size switch
        {
            1 => signed ? HType.I8 : HType.U8,
            2 => signed ? HType.I16 : HType.U16,
            4 => signed ? HType.I32 : HType.U32,
            _ => signed ? HType.I64 : HType.U64,
        };
        return new OperationKind(hnir, !signed || type.Low is { } low && low >= 0);
    }

    /// <summary>
    /// A real constant that dcc64 makes a variant's Currency, its ten-thousandths: a literal written with four decimals or
    /// fewer and no exponent, signed or parenthesized, a sum or a difference of two, a constant declared as one, within a
    /// Currency's range; null for another (2.5 * 2, 1/4, 2.50000, 2.5e0, Pi), which is a Double.
    /// </summary>
    long? CurrencyConstant(ExpressionSyntax expression, int depth)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized:
                return CurrencyConstant(parenthesized.Expression, depth);
            case LiteralExpressionSyntax { Token: { Kind: SyntaxKind.RealLiteralToken } token }:
            {
                var text = token.Text;
                int point = text.IndexOf('.');
                bool written = text.IndexOf('e') < 0 && text.IndexOf('E') < 0 && (point < 0 || text.Length - point - 1 <= 4);
                return written ? ScaledText(text, 4, false) : null;
            }
            case UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.MinusToken } negated:
                return CurrencyConstant(negated.Operand, depth) is { } positive && positive != long.MinValue ? -positive : null;
            case UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken } signed:
                return CurrencyConstant(signed.Operand, depth);
            case BinaryExpressionSyntax { SecondOperatorToken: null } binary when binary.OperatorToken.Text is "+" or "-":
            {
                if (CurrencyConstant(binary.Left, depth) is not { } left || CurrencyConstant(binary.Right, depth) is not { } right) return null;
                long sum = binary.OperatorToken.Text == "+" ? unchecked(left + right) : unchecked(left - right);
                bool overflows = binary.OperatorToken.Text == "+" ? ((left ^ sum) & (right ^ sum)) < 0 : ((left ^ right) & (left ^ sum)) < 0;
                return overflows ? null : sum;
            }
            default:
                return depth <= 8 && SymbolOf(expression) is ConstantSymbol { IsTyped: false, ValueSyntax: { } declared } ? CurrencyConstant(declared, depth + 1) : null;
        }
    }

    /// <summary>
    /// A variant's text for a byte string or a short string: System.Variants' _VarToLStr, whose EVariantTypeCastError for
    /// Null names String, as dcc64 37.0's (TO-DO-PAS "Native Pascal: The Type a Variant's Text Conversion Error Names").
    /// </summary>
    Expr VariantByteText(ExpressionSyntax expression) => VariantCall("_VarToLStr", expression, LowerExpression(expression));

    /// <summary>A variant as a value of a type: its kind converted as Delphi's System.Variants converts it.</summary>
    Expr FromVariant(Expr value, HType to, TypeSymbol? target, SyntaxNode at)
    {
        var root = target is null ? null : TypeRelations.Root(target);
        // A ByteBool's, a WordBool's or a LongBool's True all ones (Lowerer.WideBooleans.cs).
        if (TypeRelations.IsWideBoolean(target) && to.IsInteger) return WideTruth(VariantCall("_VarToBool", at, value), to, at);
        if (to == HType.Bool || root?.TypeKind == TypeKind.Boolean)
            return Coerce(VariantCall("_VarToBool", at, value), HType.Bool, to, at);
        if (root?.TypeKind == TypeKind.Char || to == HType.Char) return Refused(at, "a variant converted to a character");
        if (to.IsInteger) return Coerce(VariantCall("_VarToInt", at, value, Int(IntegerKind(to))), HType.I64, to, at);
        if (to.IsFloating)
            return Coerce(VariantCall(IsDateType(target) ? "_VarToDate" : "_VarToReal", at, value), HType.F64, to, at);
        if (IsCurrency(to)) return VariantCall("_VarToCurr", at, value);
        if (IsScaled(to) || IsReal48(to)) return Coerce(VariantCall("_VarToReal", at, value), HType.F64, to, at);
        if (to is StringType) return VariantCall("_VarToStr", at, value);
        if (root?.TypeKind == TypeKind.String) return Coerce(VariantCall("_VarToStr", at, value), SystemTypeSymbol("UnicodeString"), to, at);
        // Kept until the routine's end, as dcc64 keeps it, but where an assignment's place takes it (Lowerer.DiscardedResults.cs);
        // to an IDispatch a varDispatch's, as dcc64 37.0 converts it (_VarToDisp; TO-DO-PAS "Native Pascal: A Variant of an
        // IDispatch as dcc64's"), a typecast's too, IDispatch(V), whose type only its HNIR type gives (TO-DO-PAS "Native Pascal:
        // A Variant Given to an Interface Other Than IInterface, as dcc64").
        if (to is InterfaceType && (TypeLayout.IsDispatch(target) || target is null && to == Lower(SystemTypeSymbol("IDispatch"), at)))
            return KeptConversion(VariantCall("_VarToDisp", at, value), at, SystemTypeSymbol("IDispatch"));
        if (to is InterfaceType)
            return Coerce(KeptConversion(VariantCall("_VarToIntf", at, value), at), SystemTypeSymbol("IInterface"), to, at);
        if (root?.TypeKind == TypeKind.DynamicArray && VariantDynamicArray(value, target!, at) is { } elements) return elements;
        return Refused(at, "a variant converted to " + (target is null ? "this type" : TypeRelations.DisplayName(target)));
    }

    /// <summary>
    /// T(V) of a variant as a dynamic array, D := V and an argument too, an array of arrays for each further dimension, as
    /// dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: A Variant Cast to a Dynamic Array", "Native Pascal: A Variant Given
    /// to a Dynamic Array Without a Typecast"): each dimension's count first (System.Variants' _VarArrayCount,
    /// EVariantInvalidArgError where V is no array), then EVariantTypeCastError for elements of Booleans, characters, an
    /// enumeration, a subrange, a Comp, a short string, a record, an old-style object, an object, a class reference, a pointer,
    /// a set, a static array, a procedural type or a method pointer (_VarDynArrayCastError; TO-DO-PAS "Native Pascal: A Variant
    /// Cast to a Dynamic Array of Short Strings, Records, Objects, Pointers or Sets"); else each element V's at its indexes
    /// from 0 (_VarArrayGet, EVariantBadIndexError beyond V's bounds) converted to the element's type: an integer of 4 bytes at
    /// most as an Integer, one of 8 as an Int64, a real or a date as a Double, then to the element's type, a Variant's or an
    /// OleVariant's as it is (a varByte kept), an IInterface's and another as a variant converts to it (FromVariant). An array
    /// of no elements nil. Null for elements of another interface or a reference to type, which dcc64 takes as the IInterface
    /// a variant holds, unasked, and which are refused.
    /// </summary>
    Expr? VariantDynamicArray(Expr value, TypeSymbol target, SyntaxNode at)
    {
        var levels = new List<TypeSymbol>();
        var element = target;
        while (TypeRelations.Root(element) is { TypeKind: TypeKind.DynamicArray, ElementType: { } inner })
        {
            levels.Add(element);
            element = inner;
        }
        var root = TypeRelations.Root(element);
        var kind = root.TypeKind;
        // A subrange's root is its host type: an integer's subrange refused too (1..10), where the integer types are not.
        bool subrange = false;
        for (var type = element; type != root && !subrange; type = type.BaseType!) subrange = type.TypeKind == TypeKind.Subrange;
        bool refused = subrange || kind is TypeKind.Boolean or TypeKind.Char or TypeKind.Enumeration or TypeKind.Record
            or TypeKind.Class or TypeKind.ClassReference or TypeKind.Pointer or TypeKind.Set or TypeKind.Array
            || kind == TypeKind.Procedural && !root.IsReference || kind == TypeKind.Real && root.Name == "Comp" || TextOf(element) == Text.Short;
        if (!refused && kind is not (TypeKind.Integer or TypeKind.Real or TypeKind.String or TypeKind.Variant) && !IsUnknownType(element))
            return null;
        var arrayType = (ArrayType)Lower(target, at);
        var variantType = VariantType(at);
        if (refused)
        {
            // The counts, then the error, no element read: no loop, so no function of its own.
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            var variant = new LocalRef(Temporary("variant", variantType));
            statements.Add(new Assign(variant, value) { Span = SpanOf(at) });
            for (int dimension = 0; dimension < levels.Count; dimension++)
                statements.Add(new ExprStmt(VariantCall("_VarArrayCount", at, variant, Int(dimension + 1))) { Span = SpanOf(at) });
            statements.Add(new ExprStmt(VariantCall("_VarDynArrayCastError", at)) { Span = SpanOf(at) });
            var none = new LocalRef(Temporary("elements", arrayType));
            statements.Add(new Assign(none, NullConstant));
            return new Sequence(statements.ToImmutable(), none);
        }
        var elementType = Lower(element, at);
        // The element's conversion, which with the array's HNIR type makes the function's body (VariantArrayFunction).
        string conversion = elementType.IsInteger ? (TypeLayout.Of(element).Size == 8 ? "int64" : "int") : elementType.IsFloating ? "real"
            : TextOf(element) == Text.Bytes ? "bytes" + TypeRelations.CodePageOf(element) : "value";
        var name = "$VarToDynArray<" + arrayType + "," + conversion + ">";
        if (variantArrayFunctions.Add(name)) VariantArrayFunction(name, arrayType, levels.Count, element, variantType, at);
        return new H.Call(name, [ReferenceTo(value, variantType)]) { Span = SpanOf(at) };
    }

    /// <summary>The functions VariantDynamicArray made, by name.</summary>
    readonly HashSet<string> variantArrayFunctions = new(StringComparer.Ordinal);

    /// <summary>
    /// $VarToDynArray&lt;T, conversion&gt;(const V): a function of its own, since HNIR's sequence expression holds no loop,
    /// named by the array's HNIR type and the element's conversion, which make its body, so that a unit's .nlib and the
    /// program make one alike: each dimension's count, a new array of each (nil for none) filled in a loop over its indexes
    /// from 0, each element V's at those indexes converted (VariantDynamicArray).
    /// </summary>
    void VariantArrayFunction(string name, ArrayType arrayType, int dimensions, TypeSymbol element, HType variantType, SyntaxNode at)
    {
        var outer = current;
        current = new FunctionContext(null);
        try
        {
            var variant = new ParamRef("v");
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            var counts = new LocalRef[dimensions];
            for (int dimension = 0; dimension < dimensions; dimension++)
            {
                counts[dimension] = new LocalRef(Temporary("count", HType.I32));
                statements.Add(new Assign(counts[dimension], VariantCall("_VarArrayCount", at, variant, Int(dimension + 1))));
            }
            var indexes = new LocalRef(Temporary("indexes", new ArrayType(HType.I32)));
            statements.Add(new Assign(indexes, new NewArray(HType.I32, Int(dimensions))));
            var elementType = Lower(element, at);
            Expr Converted()
            {
                var item = VariantCall("_VarArrayGet", at, variant, new H.AddressOf(new ArrayElement(indexes, Int(0))), Int(dimensions - 1));
                if (elementType.IsInteger)
                {
                    var kind = Int(TypeLayout.Of(element).Size == 8 ? 0x14 : 0x03);
                    return Coerce(VariantCall("_VarToInt", at, item, kind), HType.I64, elementType, at);
                }
                if (elementType.IsFloating) return Coerce(VariantCall("_VarToReal", at, item), HType.F64, elementType, at);
                // A byte string's text in its code page, as a variant assigned to one (ToBytes).
                if (TextOf(element) == Text.Bytes)
                    return SystemCall("_LStrFromUStr", VariantCall("_VarToLStr", at, item), CodePage(TypeRelations.CodePageOf(element), at));
                // A Variant's or an OleVariant's the element as it is, of its own kind (a varByte kept, no _VarToOle).
                if (IsVariant(element)) return item;
                return FromVariant(item, elementType, element, at);
            }
            // Each dimension's array filled in a loop over its count, its elements the next dimension's arrays or the values.
            void Fill(int dimension, ArrayType type, LocalRef array, ImmutableArray<Stmt>.Builder into)
            {
                var i = new LocalRef(Temporary("i", HType.I32));
                var body = ImmutableArray.CreateBuilder<Stmt>();
                body.Add(new Assign(new ArrayElement(indexes, Int(dimension)), i));
                if (dimension + 1 < dimensions)
                {
                    var row = new LocalRef(Temporary("row", type.Element));
                    Fill(dimension + 1, (ArrayType)type.Element, row, body);
                    body.Add(new Assign(new ArrayElement(array, i), row));
                }
                else body.Add(new Assign(new ArrayElement(array, i), Converted()));
                body.Add(new Assign(i, Add(i, Int(1))));
                into.Add(new Assign(array, NullConstant));
                into.Add(new If(new Binary(BinaryOp.Gt, counts[dimension], Int(0)),
                    H.Block.Of(new Assign(array, NewElements(type.Element, counts[dimension]))), null));
                into.Add(new Assign(i, Int(0)));
                into.Add(new While(new Binary(BinaryOp.Lt, i, counts[dimension]), new H.Block(body.ToImmutable())));
            }
            var made = new LocalRef(Temporary("elements", arrayType));
            Fill(0, arrayType, made, statements);
            statements.Add(new Return(made));
            functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("v", variantType) { ByRef = true }], arrayType,
                [.. current.Locals], new H.Block(statements.ToImmutable())));
        }
        finally
        {
            current = outer;
        }
    }

    /// <summary>
    /// A dynamic array as a variant (V := D, Variant(D), a Variant argument), as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal:
    /// A Dynamic Array Assigned to a Variant, as dcc64"): a variant array of as many dimensions as the array has levels (an array
    /// of arrays two), each from 0, of the elements' kind (DynamicArrayKind), each element converted to it, the array's elements
    /// copied, by a function of its own (DynamicArrayVariantFunction); EVariantTypeCastError (_VarDynArrayCastError) for elements
    /// of a type dcc64 converts none of, whatever the array holds, the array evaluated first.
    /// </summary>
    Expr DynamicArrayVariant(Expr value, TypeSymbol from, SyntaxNode at)
    {
        int dimensions = 0;
        var element = from;
        while (TypeRelations.Root(element) is { TypeKind: TypeKind.DynamicArray, ElementType: { } inner })
        {
            dimensions++;
            element = inner;
        }
        var arrayType = (ArrayType)Lower(from, at);
        var variantType = VariantType(at);
        int kind = DynamicArrayKind(element, Lower(element, at));
        if (kind < 0)
            return new Sequence([new Assign(new LocalRef(Temporary("elements", arrayType)), value) { Span = SpanOf(at) },
                new ExprStmt(VariantCall("_VarDynArrayCastError", at)) { Span = SpanOf(at) }], new H.Default(variantType));
        // The kind, which with the array's HNIR type makes the function's body.
        var name = "$DynArrayToVar<" + arrayType + "," + kind.ToString("x") + ">";
        if (dynamicArrayVariantFunctions.Add(name)) DynamicArrayVariantFunction(name, arrayType, dimensions, element, kind, variantType, at);
        return new H.Call(name, [value]) { Span = SpanOf(at) };
    }

    /// <summary>
    /// The variant kind of a dynamic array's elements, as dcc64 37.0 makes a variant array of them (DynamicArrayVariant): a
    /// ShortInt's varShortInt, a Byte's varByte, a SmallInt's varSmallint, a Word's varWord, an Integer's and a Cardinal's
    /// varInteger, an 8-byte integer's, a subrange's of one too, varInt64, a Single's varSingle, a Double's and an Extended's
    /// varDouble, a date's varDate, a Currency's varCurrency, a string's (a byte string's and a WideString's too) varOleStr,
    /// a Variant's and an OleVariant's varVariant, an IDispatch's varDispatch, another interface's and a reference to type's
    /// varUnknown; -1 for any other, which dcc64 converts none of: a Boolean, a character, an enumeration, a subrange of fewer
    /// than 8 bytes, a Comp, a Real48, a short string, a record, an object, a class reference, a pointer, a set, a static array,
    /// a procedural type.
    /// </summary>
    int DynamicArrayKind(TypeSymbol element, HType lowered)
    {
        var root = TypeRelations.Root(element);
        bool subrange = false;
        for (var type = element; type != root && !subrange; type = type.BaseType!) subrange = type.TypeKind == TypeKind.Subrange;
        return root.TypeKind switch
        {
            TypeKind.Integer when subrange && TypeLayout.Of(element).Size != 8 => -1,
            TypeKind.Integer => lowered == HType.I32 || lowered == HType.U32 ? 0x03 : Sized(lowered) == HType.I64 || Sized(lowered) == HType.U64 ? 0x14 : IntegerKind(lowered),
            TypeKind.Real when IsCurrency(lowered) => 0x06,
            TypeKind.Real when IsScaled(lowered) || IsReal48(lowered) => -1,
            TypeKind.Real => IsDateType(element) ? 0x07 : lowered == HType.F32 ? 0x04 : 0x05,
            TypeKind.String when TextOf(element) != Text.Short => 0x08,
            TypeKind.Variant => 0x0C,
            TypeKind.Interface => IsDispatchInterface(root) ? 0x09 : 0x0D,
            TypeKind.Procedural when root.IsReference => 0x0D,
            _ => -1,
        };
    }

    /// <summary>The functions DynamicArrayVariant made, by name.</summary>
    readonly HashSet<string> dynamicArrayVariantFunctions = new(StringComparer.Ordinal);

    /// <summary>
    /// $DynArrayToVar&lt;T, kind&gt;(A): a function of its own, since HNIR's sequence expression holds no loop, named by the array's
    /// HNIR type and the kind, which make its body, so that a unit's .nlib and the program make one alike: each dimension's count, the array's and its first element's at each level (0 below an empty one); each
    /// row's count checked against its dimension's, EVariantTypeCastError where one differs, as dcc64 37.0 refuses a ragged
    /// array; a variant array of those counts, from 0, of the kind (VarArrayCreate); and each element converted to the kind
    /// and put at its indexes (_VarArrayPut, which holds a Variant's string as an OleStr, as dcc64 does).
    /// </summary>
    void DynamicArrayVariantFunction(string name, ArrayType arrayType, int dimensions, TypeSymbol element, int kind, HType variantType, SyntaxNode at)
    {
        var outer = current;
        current = new FunctionContext(null);
        try
        {
            var array = new ParamRef("a");
            var statements = ImmutableArray.CreateBuilder<Stmt>();
            var counts = new LocalRef[dimensions];
            var levels = new ArrayType[dimensions];
            LocalRef? first = null;
            for (int dimension = 0; dimension < dimensions; dimension++)
            {
                levels[dimension] = dimension == 0 ? arrayType : (ArrayType)levels[dimension - 1].Element;
                counts[dimension] = new LocalRef(Temporary("count", HType.I32));
                var row = new LocalRef(Temporary("first", levels[dimension]));
                if (first is null) statements.Add(new Assign(row, array));
                else
                {
                    statements.Add(new Assign(row, NullConstant));
                    statements.Add(new If(new Binary(BinaryOp.Gt, counts[dimension - 1], Int(0)), H.Block.Of(new Assign(row, new ArrayElement(first, Int(0)))), null));
                }
                statements.Add(new Assign(counts[dimension], LengthOf(row)));
                first = row;
            }
            // A loop over a row's elements, from 0, each given to the body with its index and the row's element.
            void Walk(int dimension, Expr row, ImmutableArray<Stmt>.Builder into, Action<LocalRef, Expr, ImmutableArray<Stmt>.Builder> each)
            {
                var i = new LocalRef(Temporary("i", HType.I32));
                var body = ImmutableArray.CreateBuilder<Stmt>();
                each(i, new ArrayElement(row, i), body);
                body.Add(new Assign(i, Add(i, Int(1))));
                into.Add(new Assign(i, Int(0)));
                into.Add(new While(new Binary(BinaryOp.Lt, i, counts[dimension]), new H.Block(body.ToImmutable())));
            }
            // Each row of a further dimension of its dimension's count.
            void Check(int dimension, Expr row, ImmutableArray<Stmt>.Builder into) => Walk(dimension, row, into, (_, item, body) =>
            {
                var next = new LocalRef(Temporary("row", levels[dimension + 1]));
                body.Add(new Assign(next, item));
                body.Add(new If(new Binary(BinaryOp.Ne, LengthOf(next), counts[dimension + 1]), H.Block.Of(new ExprStmt(VariantCall("_VarDynArrayCastError", at))), null));
                if (dimension + 2 < dimensions) Check(dimension + 1, next, body);
            });
            if (dimensions > 1) Check(0, array, statements);
            var bounds = new LocalRef(Temporary("bounds", new ArrayType(HType.I32)));
            statements.Add(new Assign(bounds, new NewArray(HType.I32, Int(2 * dimensions))));
            for (int dimension = 0; dimension < dimensions; dimension++)
            {
                statements.Add(new Assign(new ArrayElement(bounds, Int(2 * dimension)), Int(0)));
                statements.Add(new Assign(new ArrayElement(bounds, Int(2 * dimension + 1)), new Binary(BinaryOp.Sub, counts[dimension], Int(1))));
            }
            var made = new LocalRef(Temporary("variant", variantType));
            statements.Add(new Assign(made, VariantCall("VarArrayCreate", at, new H.AddressOf(new ArrayElement(bounds, Int(0))), Int(2 * dimensions - 1),
                new Const((ushort)kind, HType.U16))));
            var indexes = new LocalRef(Temporary("indexes", new ArrayType(HType.I32)));
            statements.Add(new Assign(indexes, new NewArray(HType.I32, Int(dimensions))));
            var elementType = Lower(element, at);
            Expr Converted(Expr item) => kind switch
            {
                0x03 when elementType == HType.U32 => VariantCall("_VarFromInt", at, Coerce(new H.Convert(item, HType.I32), HType.I32, HType.I64, at), Int(kind)),
                0x10 or 0x11 or 0x02 or 0x12 or 0x03 or 0x14 => VariantCall("_VarFromInt", at, Coerce(item, elementType, HType.I64, at), Int(kind)),
                0x04 or 0x05 or 0x07 => VariantCall("_VarFromReal", at, Coerce(item, element, HType.F64, at), Int(kind)),
                // A byte string's characters by its code page (Lowerer.AnsiStrings.cs' NarrowToUnicode).
                0x08 when TextOf(element) == Text.Bytes => VariantCall("_VarFromStr", at, SystemCall("_UStrFromLStr", item), Int(kind)),
                0x08 => VariantCall("_VarFromStr", at, Coerce(item, element, HType.String, at), Int(kind)),
                0x0C => item,
                _ => ToVariant(item, element, at),
            };
            // Each dimension's rows in a loop, the last one's elements put at their indexes.
            void Fill(int dimension, Expr row, ImmutableArray<Stmt>.Builder into) => Walk(dimension, row, into, (i, item, body) =>
            {
                body.Add(new Assign(new ArrayElement(indexes, Int(dimension)), i));
                if (dimension + 1 < dimensions)
                {
                    var next = new LocalRef(Temporary("row", levels[dimension + 1]));
                    body.Add(new Assign(next, item));
                    Fill(dimension + 1, next, body);
                }
                else body.Add(new ExprStmt(VariantCall("_VarArrayPut", at, made, new H.AddressOf(new ArrayElement(indexes, Int(0))), Int(dimensions - 1), Converted(item))));
            });
            Fill(0, array, statements);
            statements.Add(new Return(made));
            functions.Add(new Function(name, FunctionKind.Static, null, [new Parameter("a", arrayType)], variantType, [.. current.Locals],
                new H.Block(statements.ToImmutable())));
        }
        finally
        {
            current = outer;
        }
    }

    /// <summary>
    /// The place a typecast names where it is one: TVarData(V) of a variant, or Variant(D) of a TVarData, the type cast to a
    /// record or a variant of the same HNIR type as the place's, which an assignment, a field's and a var argument's write;
    /// TTextRec(F) of a file variable, which is laid out as the System unit's TFileRec (TO-DO-PAS "Native Pascal: Text Files'
    /// Device Drivers"), and file(F) of one or of a TFileRec, another file type of that layout (TO-DO-PAS "Native Pascal: The
    /// file Keyword in an Expression").
    /// </summary>
    ExpressionSyntax? SameTypecast(InvocationExpressionSyntax cast)
    {
        var type = SymbolOf(cast.Expression) as TypeSymbol ?? (cast.Expression is FileTypeSyntax ? TypeOf(cast) : null);
        if (type is null || cast.Arguments.Arguments.Count != 1) return null;
        var argument = cast.Arguments.Arguments[0].Expression;
        if (TypeOf(argument) is not { } from || !IsPlace(argument)) return null;
        var (to, of) = (TypeRelations.Root(type).TypeKind, TypeRelations.Root(from).TypeKind);
        if (to is TypeKind.Record or TypeKind.File && of == TypeKind.File || to == TypeKind.File && of == TypeKind.Record)
            return Lower(type, cast).Equals(Lower(from, cast)) ? argument : null;
        if (to is not (TypeKind.Record or TypeKind.Variant) || of is not (TypeKind.Record or TypeKind.Variant) || to == of && to == TypeKind.Variant) return null;
        if (to == TypeKind.Record && of == TypeKind.Record) return null;
        return Lower(type, cast).Equals(Lower(from, cast)) ? argument : null;
    }

    /// <summary>A variant array's indexes as an open array of Integer: a new array's first element's address and High.</summary>
    (Expr Elements, Expr High) VariantIndexes(IndexExpressionSyntax index)
    {
        var integer = SystemTypeSymbol("Integer");
        var made = new LocalRef(Temporary("indexes", new ArrayType(HType.I32)));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        statements.Add(new Assign(made, new NewArray(HType.I32, Int(index.Indexes.Count))));
        for (int i = 0; i < index.Indexes.Count; i++)
            statements.Add(new Assign(new ArrayElement(made, Int(i)), LowerTo(index.Indexes[i], integer)));
        return (new Sequence(statements.ToImmutable(), new H.AddressOf(new ArrayElement(made, Int(0)))), Int(index.Indexes.Count - 1));
    }

    /// <summary>V[I, J…] of a variant: System.Variants' _VarArrayGet of its element.</summary>
    Expr VariantIndex(IndexExpressionSyntax index)
    {
        var (elements, high) = VariantIndexes(index);
        return VariantCall("_VarArrayGet", index, LowerExpression(index.Expression), elements, high);
    }

    /// <summary>V[I, J…] := X of a variant in a place: System.Variants' _VarArrayPut, which copies an array another variant shares.</summary>
    Expr VariantIndexPut(IndexExpressionSyntax index, ExpressionSyntax value)
    {
        if (!IsPlace(index.Expression)) return Refused(index, "an element of a variant array that is not in a variable");
        var (elements, high) = VariantIndexes(index);
        return VariantCall("_VarArrayPut", index, Place(index.Expression), elements, high, LowerTo(value, SystemTypeSymbol("Variant")));
    }

    /// <summary>The operators' codes System.Variants' _VarOp and _VarCmp take.</summary>
    static int VariantOperator(string op) => op switch
    {
        "+" => 0, "-" => 1, "*" => 2, "/" => 3, "div" => 4, "mod" => 5, "shl" => 6, "shr" => 7, "and" => 8, "or" => 9, "xor" => 10,
        "=" => 20, "<>" => 21, "<" => 22, "<=" => 23, ">" => 24, ">=" => 25,
        _ => -1,
    };

    /// <summary>
    /// A binary operator where an operand is a variant: both as variants, then _VarOp's variant or _VarCmp's Boolean; null
    /// for none. A variant operand is taken as it is; the other is converted to the first variant operand's type, as dcc64
    /// 37.0 converts it (TO-DO-PAS "Native Pascal: Operators on OleVariants as dcc64's"): beside an OleVariant to OLE's
    /// kinds (S + O an OleStr, a Cardinal an Integer), and a character, which dcc64 makes an OleStr there, as an OleVariant.
    /// The variant made of an operand whose release runs code (an interface, a reference no name reads, V = PR^) is kept
    /// until the routine's end among the calls' kept results, the last made first, as dcc64 37.0 keeps it (KeptVariant;
    /// TO-DO-PAS "Native Pascal: A Variant Made From a Reference for a Comparison Released as dcc64").
    /// </summary>
    Expr? VariantBinary(string op, BinaryExpressionSyntax binary)
    {
        if (!IsVariant(TypeOf(binary.Left)) && !IsVariant(TypeOf(binary.Right))) return null;
        int code = VariantOperator(op);
        if (code < 0) return Refused(binary, "the operator " + op + " on a variant");
        var variant = SystemTypeSymbol("Variant");
        var operation = IsVariant(TypeOf(binary.Left)) ? TypeOf(binary.Left)! : TypeOf(binary.Right)!;
        TypeSymbol OperandTarget(ExpressionSyntax operand) =>
            IsVariant(TypeOf(operand)) ? variant : IsOleVariant(operation) || IsWideChar(TypeOf(operand)) ? SystemTypeSymbol("OleVariant") : variant;
        Expr Operand(ExpressionSyntax operand) => KeptVariant(LowerTo(operand, OperandTarget(operand)), OperandTarget(operand), operand);
        var left = Operand(binary.Left);
        if (code < 20 && IsHnirPlace(left) && !current.Evaluated.ContainsKey(binary.Left))
        {
            // The left variable copied before the right operand is evaluated, as dcc64 copies it: _VarOp takes its operands by
            // reference (Lowerer.ConstReferences.cs), which would read the variable after the right operand's calls; a
            // comparison reads it where it is, as dcc64's does.
            var copy = new LocalRef(StatementTemporary("left", Lower(variant, binary)));
            left = new Sequence([new Assign(copy, left) { Span = SpanOf(binary) }], copy);
        }
        var right = Operand(binary.Right);
        return code >= 20 ? VariantCall("_VarCmp", binary, left, right, Int(code)) : VariantCall("_VarOp", binary, left, right, Int(code));
    }

    /// <summary>
    /// Inc and Dec of a variant in a place, as dcc64 37.0 does them (TO-DO-PAS "Native Pascal: Inc and Dec of a Variant"):
    /// _VarOp's V + N or V - N, N converted as + converts its operand (VariantBinary), 1 where none is given (an untyped
    /// constant's variant, a Byte, in an OleVariant an Integer); an OleVariant's result in OLE's kinds, as assigned to it.
    /// </summary>
    Expr VariantIncrement(Intrinsic intrinsic, ExpressionSyntax call, IReadOnlyList<ArgumentSyntax> arguments, Expr place)
    {
        bool ole = IsOleVariant(TypeOf(arguments[0].Expression));
        var variant = SystemTypeSymbol("Variant");
        Expr amount;
        if (arguments.Count > 1)
        {
            var operand = arguments[1].Expression;
            var target = IsVariant(TypeOf(operand)) ? variant : ole || IsWideChar(TypeOf(operand)) ? SystemTypeSymbol("OleVariant") : variant;
            amount = KeptVariant(LowerTo(operand, target), target, operand);
        }
        else amount = VariantCall("_VarFromInt", call, new Const(1L, HType.I64), Int(ole ? 0x03 : 0x11));
        var result = VariantCall("_VarOp", call, place, amount, Int(VariantOperator(intrinsic == Intrinsic.Inc ? "+" : "-")));
        return ole ? VariantCall("_VarToOle", call, result) : result;
    }

    /// <summary>-V, not V and +V of a variant; null where the operand is none.</summary>
    Expr? VariantUnary(string op, UnaryExpressionSyntax unary)
    {
        if (!IsVariant(TypeOf(unary.Operand))) return null;
        var operand = LowerExpression(unary.Operand);
        return op switch
        {
            "-" => VariantCall("_VarNeg", unary, operand),
            "not" => VariantCall("_VarNot", unary, operand),
            _ => operand,
        };
    }
}
