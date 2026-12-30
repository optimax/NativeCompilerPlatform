// Places and values (6.3): what is read, converted and stored.
using NativeC.Caesar.Syntax;
using NativeCompiler.Hnir;
using HConvert = NativeCompiler.Hnir.Convert;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    HType StorageOf(CType type) => type.IsComplete ? program.Storage(type) : HType.U8;

    /// <summary>The place of a type at an address.</summary>
    Operand Place(CType type, Expr address, (Linked Object, long Distance)? constant = null) =>
        new() { Type = type, IsPlace = true, Node = Nodes.At(address, StorageOf(type)), Static = constant };

    Operand PlaceOf(Linked entity, CType type) => type.IsAggregate || !type.IsComplete
        ? Place(type, Constants.Address(entity, 0), entity.IsThreadLocal ? null : (entity, 0))
        : new Operand { Type = type, IsPlace = true, Node = new GlobalRef(entity.HnirName), Static = entity.IsThreadLocal ? null : (entity, 0) };

    // A place some bytes into another, of a member or an element.
    Operand Within(Operand place, long distance, CType type, Member? bitField = null)
    {
        var address = Nodes.Offset(Nodes.AddressOf(place.Node!), distance);
        // A bit-field's place is its whole unit's, of as many bits as its type has.
        return new Operand
        {
            Type = type, IsPlace = true, Node = Nodes.At(address, StorageOf(type)), BitField = bitField,
            Static = bitField is null && place.Static is { } s ? (s.Object, s.Distance + distance) : null,
        };
    }

    /// <summary>A place's address as a pointer to its type.</summary>
    Operand AddressOf(Operand place)
    {
        var type = CType.Pointer(place.Type);
        if (place.Static is { } s) return ConstantOf(new Constant(s.Distance, 0, s.Object), type);
        return Value(type, Nodes.AddressOf(place.Node!));
    }

    /// <summary>An operand's value (6.3.2.1): a place read, an array's first element's address, a function's address.</summary>
    Operand Rvalue(Operand operand, SyntaxNode at)
    {
        if (IsWrong(operand)) return operand;
        if (operand.Function is { } named)
        {
            if (named.Import is not null) named.NeedsForwarder = true;
            return ConstantOf(new Constant(0, 0, named), CType.Pointer(operand.Type));
        }
        if (!operand.IsPlace) return operand;
        var type = operand.Type;
        if (type.Kind == CKind.Array)
        {
            var pointer = CType.Pointer(type.Element!);
            return operand.Static is { } s ? ConstantOf(new Constant(s.Distance, 0, s.Object), pointer) : Value(pointer, Nodes.AddressOf(operand.Node!));
        }
        if (type.Kind == CKind.Function) return Value(CType.Pointer(type), Nodes.AddressOf(operand.Node!));
        if (!type.IsComplete) { Error(DiagnosticIds.Incomplete, $"a value of the incomplete type '{type}'", at); return Wrong; }
        if ((type.Qualifiers & (Qualifiers.Volatile | Qualifiers.Atomic)) != 0 && Watched(operand, at)) return Value(type, Kept(new Atomic(AtomicOp.Read, operand.Node, null, null), StorageOf(type)));
        if (operand.BitField is { } field) return Value(type, Extracted(operand.Node!, field, type));
        return Value(type, operand.Node!);
    }

    // Whether a volatile or atomic place can be read and written as one, which HNIR does for 4 and 8 bytes: others are refused.
    bool Watched(Operand place, SyntaxNode at)
    {
        if (place.BitField is null && place.Type.IsScalar && layout.SizeOf(place.Type) >= 4) return true;
        Error(DiagnosticIds.NotSupported, $"a volatile or atomic '{place.Type.Unqualified}' is not supported: only scalars of 4 and 8 bytes are", at);
        return false;
    }

    // A bit-field's value: its bits moved to the unit's top and back down, which extends the sign of a signed one.
    Expr Extracted(Expr unit, Member field, CType type)
    {
        var kept = layout.Scalar(type);
        bool wide = layout.SizeOf(type) == 8, unsigned = type.IsUnsigned;
        HType computed = wide ? unsigned ? HType.U64 : HType.I64 : unsigned ? HType.U32 : HType.I32;
        int bits = wide ? 64 : 32;
        var value = Nodes.Convert(unit, kept, computed);
        int left = bits - field.Bit - field.Width!.Value, right = bits - field.Width.Value;
        if (left > 0) value = new Binary(BinaryOp.Shl, value, Nodes.Int(left));
        if (right > 0) value = new Binary(BinaryOp.Shr, value, Nodes.Int(right));
        return Nodes.Convert(value, computed, kept);
    }

    /// <summary>Stores a value of the place's type into it, and gives the value stored where it is asked for.</summary>
    Operand Store(Operand place, Operand value, SyntaxNode at, bool used)
    {
        var type = place.Type.Unqualified;
        if (value.Node is null) return Wrong;
        var node = value.Node;
        if (place.BitField is { } field)
        {
            if (used || node is not (Const or LocalRef)) node = Kept(node, layout.Scalar(type));
            bool wide = layout.SizeOf(type) == 8;
            HType computed = wide ? HType.U64 : HType.U32, kept = layout.Scalar(type);
            ulong mask = field.Width == 64 ? ulong.MaxValue : (1UL << field.Width!.Value) - 1, whole = wide ? ulong.MaxValue : uint.MaxValue;
            Expr Bits(ulong bits) => new Const(wide ? bits : (object)(uint)bits, computed);
            var inserted = new Binary(BinaryOp.And, Nodes.Convert(node, kept, computed), Bits(mask));
            var moved = field.Bit == 0 ? inserted : new Binary(BinaryOp.Shl, inserted, Nodes.Int(field.Bit));
            var rest = new Binary(BinaryOp.And, Nodes.Convert(place.Node!, kept, computed), Bits(~(mask << field.Bit) & whole));
            Emit(new Assign(place.Node!, Nodes.Convert(new Binary(BinaryOp.Or, rest, moved), computed, kept)), at);
            // The value is what the field holds: cut to its width.
            return used ? Value(type, Extracted(node, field with { Bit = 0 }, type)) : value;
        }
        if (used && value.Constant is null) node = Kept(node, StorageOf(type));
        if ((place.Type.Qualifiers & (Qualifiers.Volatile | Qualifiers.Atomic)) != 0 && Watched(place, at)) Emit(new ExprStmt(new Atomic(AtomicOp.Write, place.Node, node, null)), at);
        else Emit(new Assign(place.Node!, node), at);
        return new Operand { Type = type, Node = node, Constant = value.Constant, IsPlace = type.Kind == CKind.Struct };
    }

    /// <summary>A condition's truth: whether a scalar is not 0.</summary>
    Expr Truth(Operand operand, SyntaxNode at)
    {
        operand = Rvalue(operand, at);
        if (IsWrong(operand)) return new Const(false, HType.Bool);
        if (!operand.Type.IsScalar) { Error(DiagnosticIds.BadOperand, $"a condition is a number or a pointer, not '{operand.Type}'", at); return new Const(false, HType.Bool); }
        if (operand.Truth is not null) return operand.Truth;
        if (operand.Constant is { } constant) return new Const(IsTrue(constant, operand.Type), HType.Bool);
        return new Binary(BinaryOp.Ne, operand.Node!, operand.Type.IsPointer ? new Default(Nodes.VoidPointer) : Constants.Node(default, operand.Type, layout));
    }

    static bool IsTrue(Constant constant, CType type) => constant.Target is not null || (type.IsFloating ? constant.Real != 0 : constant.Bits != 0);

    /// <summary>An int of 1 or 0 for a condition.</summary>
    Operand OfTruth(Expr condition) => condition is Const { Value: bool known } ? Number(known ? 1 : 0, CType.Int)
        : new Operand { Type = CType.Int, Node = new Conditional(condition, Nodes.Int(1), Nodes.Int(0)), Truth = condition };

    /// <summary>A value converted to a scalar type, as a cast converts it.</summary>
    Operand Converted(Operand value, CType to, SyntaxNode at)
    {
        if (IsWrong(value) || IsWrong(to)) return Wrong;
        to = to.Unqualified;
        if (to.Kind == CKind.Struct) return value;
        if (value.Constant is { } constant && Constants.Converted(constant, value.Type, to, layout) is { } converted) return ConstantOf(converted, to);
        if (to.Kind == CKind.Bool)
        {
            if (value.Type.Kind == CKind.Bool) return value;
            var truth = Truth(value, at);
            return new Operand { Type = to, Node = new Conditional(truth, new Const((byte)1, HType.U8), new Const((byte)0, HType.U8)), Truth = truth };
        }
        return new Operand { Type = to, Node = Nodes.Convert(value.Node!, layout.Scalar(value.Type), layout.Scalar(to)) };
    }

    /// <summary>
    /// A value converted as an assignment converts it (6.5.16.1): numbers to one another, a pointer to a compatible one, to void* and
    /// from it, null to any pointer, a struct to its own type. Anything else is an error, but a warning between pointers to types
    /// that differ in their sign or drop a qualifier, which much C does.
    /// </summary>
    Operand Assigned(Operand value, CType to, SyntaxNode at, string what)
    {
        value = Rvalue(value, at);
        if (IsWrong(value) || IsWrong(to)) return Wrong;
        var from = value.Type;
        if (to.IsArithmetic && from.IsArithmetic || to.Kind == CKind.Bool && from.IsPointer) return Converted(value, to, at);
        if (to.Kind == CKind.Struct && from.Kind == CKind.Struct && CType.Compatible(to.Unqualified, from.Unqualified)) return value;
        if (to.IsPointer && value.IsNullConstant) return Converted(value, to, at);
        if (to.IsPointer && from.IsPointer)
        {
            CType target = to.Element!, source = from.Element!;
            bool same = target.Kind == CKind.Void || source.Kind == CKind.Void || CType.Compatible(target.Unqualified, source.Unqualified);
            bool sign = !same && target.IsInteger && source.IsInteger && layout.Scalar(target) is var a && layout.SizeOf(target) == layout.SizeOf(source) && a != HType.Void;
            if (!same && !sign) Error(DiagnosticIds.Conversion, $"{what} of '{to}' from '{from}', an incompatible pointer", at);
            else if (sign) Warning(DiagnosticIds.PointerConversion, $"{what} of '{to}' from '{from}', whose signs differ", at);
            else if ((source.Qualifiers & ~target.Qualifiers) != Qualifiers.None) Warning(DiagnosticIds.PointerConversion, $"{what} of '{to}' from '{from}' drops a qualifier", at);
            return Converted(value, to, at);
        }
        Error(DiagnosticIds.Conversion, from.Kind == CKind.Void ? $"{what} of '{to}' from an expression without a value"
            : $"{what} of '{to}' from '{from}'" + (to.IsPointer && from.IsInteger || to.IsInteger && from.IsPointer ? " needs a cast" : ""), at);
        return Wrong;
    }

    // Arithmetic types

    /// <summary>The integer promotions (6.3.1.1): anything smaller than int is an int.</summary>
    CType Promoted(CType type) => type.Kind is CKind.Bool or CKind.Char or CKind.SignedChar or CKind.UnsignedChar or CKind.Short or CKind.UnsignedShort or CKind.Enum ? CType.Int : type.Unqualified;

    Operand Promoted(Operand value, SyntaxNode at)
    {
        // A bit-field narrower than an int is one, unsigned ones too, since an int holds all its values.
        var type = Promoted(value.Type);
        return Converted(value, type, at);
    }

    /// <summary>The type two numbers are computed in (6.3.1.8).</summary>
    CType Common(CType a, CType b)
    {
        if (a.Kind == CKind.LongDouble || b.Kind == CKind.LongDouble) return CType.LongDouble;
        if (a.Kind == CKind.Double || b.Kind == CKind.Double) return CType.Double;
        if (a.Kind == CKind.Float || b.Kind == CKind.Float) return CType.Float;
        a = Promoted(a);
        b = Promoted(b);
        if (a.Kind == b.Kind) return a;
        static int Rank(CType type) => ((int)type.Kind - (int)CKind.Int) / 2;
        if (a.IsUnsigned == b.IsUnsigned) return Rank(a) > Rank(b) ? a : b;
        var (unsigned, signed) = a.IsUnsigned ? (a, b) : (b, a);
        if (Rank(unsigned) >= Rank(signed)) return unsigned;
        if (layout.SizeOf(signed) > layout.SizeOf(unsigned)) return signed;
        return signed.Kind == CKind.Long ? CType.UnsignedLong : CType.UnsignedLongLong;
    }

    // Constant expressions

    /// <summary>An expression that is read as the program is compiled: what it would do is not written.</summary>
    Operand Constantly(ExpressionSyntax expression)
    {
        var (outer, live) = (code, reachable);
        code = new();
        reachable = true;
        var value = Rvalue(Expression(expression), expression);
        // One that does something is not constant, whatever its value.
        if (code.Count > 0 && value.Constant is not null) value = Value(value.Type, value.Node!);
        (code, reachable) = (outer, live);
        return value;
    }

    /// <summary>An integer constant expression's value (6.6, 6); null, reported, where it is none.</summary>
    long? IntegerConstant(ExpressionSyntax expression, string what)
    {
        var value = Constantly(expression);
        if (IsWrong(value)) return null;
        if (value.Type.IsInteger && value.Constant is { Target: null } constant) return constant.Bits;
        Error(DiagnosticIds.NotConstant, $"{what} is an integer constant", expression);
        return null;
    }

    int unevaluated;

    /// <summary>An expression whose type alone is asked for (sizeof, _Generic): it is not run, and what it names not used.</summary>
    Operand Unevaluated(ExpressionSyntax expression)
    {
        var (outer, live) = (code, reachable);
        code = new();
        unevaluated++;
        var operand = Expression(expression);
        unevaluated--;
        (code, reachable) = (outer, live);
        return operand;
    }
}
