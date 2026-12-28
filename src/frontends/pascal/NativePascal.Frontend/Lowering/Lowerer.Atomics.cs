// The System routines AtomicIncrement, AtomicDecrement, AtomicExchange and AtomicCmpExchange (TO-DO-PAS "Native Pascal:
// Threads"): HNIR's Atomic on their target's place, sequentially consistent, as Delphi's are. AtomicIncrement and
// AtomicDecrement give the new value, AtomicExchange and AtomicCmpExchange the old one, and AtomicCmpExchange's fourth
// argument is set to whether it stored. A target is an integer of any size, an exchange's a pointer or an object too, as
// the binder checks them (Binder.AtomicArgumentRefused; TO-DO-PAS "Native Pascal: AtomicCmpExchange of a Type Parameter
// and of 8- and 16-bit Integers"): an 8- or 16-bit integer exchanged by HNIR's Atomic of its size, incremented by System's
// _AtomicAdd8 and _AtomicAdd16, a compare-exchange of its size again until no other thread changed it between (NarrowStep),
// its new value wrapped in its type, as dcc64 37.0's.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>An atomic routine's call; null for another intrinsic.</summary>
    Expr? AtomicIntrinsic(Intrinsic intrinsic, SyntaxNode call, IReadOnlyList<ArgumentSyntax> arguments)
    {
        bool adds = intrinsic is Intrinsic.AtomicIncrement or Intrinsic.AtomicDecrement;
        if (!adds && intrinsic is not (Intrinsic.AtomicExchange or Intrinsic.AtomicCmpExchange)) return null;
        var target = arguments[0].Expression;
        var targetType = TypeOf(target);
        var type = Lower(targetType, target);
        bool integer = type is PrimitiveType { Kind: PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.I64 or PrimitiveKind.U64 or PrimitiveKind.NInt or PrimitiveKind.NUInt };
        bool narrow = type is PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 or PrimitiveKind.I16 or PrimitiveKind.U16 };
        if (!integer && !narrow && (adds || type is not (PointerType or ClassType))) return Refused(call, intrinsic + " of this type");
        var place = Place(target);
        Expr Argument(int i) => LowerTo(arguments[i].Expression, targetType);
        if (adds && narrow) return NarrowStep(intrinsic == Intrinsic.AtomicIncrement, place, type, arguments, call);
        if (adds)
        {
            Expr amount = arguments.Count > 1 ? Argument(1) : ConstantValue(1L, type, call);
            if (intrinsic == Intrinsic.AtomicDecrement) amount = new Binary(BinaryOp.Sub, ConstantValue(0L, type, call), amount);
            var step = Temporary("step", type);
            return new Sequence([new Assign(new LocalRef(step), amount)],
                new Binary(BinaryOp.Add, new Atomic(AtomicOp.Add, place, new LocalRef(step), null), new LocalRef(step)));
        }
        if (intrinsic == Intrinsic.AtomicExchange) return new Atomic(AtomicOp.Exchange, place, Argument(1), null);
        if (arguments.Count < 4) return new Atomic(AtomicOp.CompareExchange, place, Argument(1), Argument(2));
        var value = Temporary("value", type);
        var comparand = Temporary("comparand", type);
        var old = Temporary("old", type);
        return new Sequence([
            new Assign(new LocalRef(value), Argument(1)),
            new Assign(new LocalRef(comparand), Argument(2)),
            new Assign(new LocalRef(old), new Atomic(AtomicOp.CompareExchange, place, new LocalRef(value), new LocalRef(comparand))),
            new Assign(Place(arguments[3].Expression), new Binary(BinaryOp.Eq, new LocalRef(old), new LocalRef(comparand)))],
            new LocalRef(old));
    }

    /// <summary>
    /// AtomicIncrement or AtomicDecrement of an 8- or 16-bit integer, which HNIR adds atomically only at 32 and 64 bits:
    /// System's _AtomicAdd8 or _AtomicAdd16 of the place's address and the amount in 64 bits, negated for a decrement, which
    /// adds it by a compare-exchange of its size again until no other thread changed it between, its result the new value
    /// in the place's type (AtomicIncrement(B, 10) of a Byte 250 gives 4, of a ShortInt 120 -126, as dcc64 37.0's).
    /// </summary>
    Expr NarrowStep(bool increment, Expr place, HType type, IReadOnlyList<ArgumentSyntax> arguments, SyntaxNode call)
    {
        bool bytes = type is PrimitiveType { Kind: PrimitiveKind.I8 or PrimitiveKind.U8 };
        var unsigned = bytes ? HType.U8 : HType.U16;
        Expr amount = arguments.Count > 1
            ? Coerce(LowerExpression(arguments[1].Expression), TypeOf(arguments[1].Expression), HType.I64, arguments[1].Expression)
            : new Const(1L, HType.I64);
        if (!increment) amount = new Binary(BinaryOp.Sub, new Const(0L, HType.I64), amount);
        var added = SystemCall(bytes ? "_AtomicAdd8" : "_AtomicAdd16", new H.Convert(new H.AddressOf(place), new PointerType(unsigned)), amount) with { Span = SpanOf(call) };
        return type == unsigned ? added : new H.Convert(added, type);
    }
}
