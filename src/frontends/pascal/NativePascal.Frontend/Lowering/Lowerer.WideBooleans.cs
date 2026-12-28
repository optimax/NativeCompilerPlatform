// ByteBool, WordBool and LongBool as dcc64 37.0 stores them (TO-DO-PAS "Native Pascal: ByteBool, WordBool and LongBool's True
// as All Ones"): each a signed integer of its size, true where it is not 0, whose True is all ones ($FF, -1, -1), so that Ord of
// one is -1 and Integer(B) sign-extends it. A truth converted to one is all ones or 0: a constant (ByteBool(1) too, which the
// binder folds to True), a Boolean (a variable, a comparison, not, and, or and xor, which the binder types Boolean), another of
// them of a different type, a variant's Boolean; assigned, passed, returned, a default parameter's, a typed constant's. Its bits
// are kept from one of the same type and from an integer's typecast (ByteBool(X)), and in a typecast of a Boolean of its own
// size (ByteBool(Flag), 1), as dcc64's typecast reads the bits there. Booleans of any size compare as Booleans: W = True of a
// WordBool of 1 is True. For another language, System's declarations make each a type of its own with its two conversions to and
// from Boolean, functions of System's code made of these rules (WideBooleanConversions; the across draft's section 6.14).
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>
    /// A constant as a value of its type: ConstantValue's, but a ByteBool's, a WordBool's or a LongBool's True all ones, and a
    /// set's elements as its shape holds them (SetConstant; a default parameter's [], TO-DO-PAS "Native Pascal: TObject.ClassInfo
    /// and Published Properties' Type Information").
    /// </summary>
    Expr ConstantOf(object value, TypeSymbol? type, HType lowered, SyntaxNode? at) =>
        value is bool flag && TypeRelations.IsWideBoolean(type) && lowered.IsInteger ? Integral(flag ? -1 : 0, lowered, at)
        : value is SetValue set && ShapeOf(type) is { } shape ? SetConstant(set, shape, at)
        : ConstantValue(value, lowered, at);

    /// <summary>A truth (HNIR's bool) as a ByteBool's, a WordBool's or a LongBool's bits: all ones for True, 0 for False.</summary>
    Expr WideTruth(Expr truth, HType type, SyntaxNode? at) =>
        truth is Const { Value: bool flag } ? Integral(flag ? -1 : 0, type, at) : new Conditional(truth, Integral(-1, type, at), Integral(0, type, at));

    /// <summary>
    /// An expression converted to ByteBool, WordBool or LongBool where its True becomes all ones: a constant, a Boolean, or one of
    /// the others of a different size; in a typecast, not a Boolean of the target's size. Null where its bits are kept, or the
    /// target is no such type.
    /// </summary>
    Expr? WideBooleanConversion(ExpressionSyntax expression, TypeSymbol? target, bool typecast)
    {
        if (!TypeRelations.IsWideBoolean(target)) return null;
        var type = Lower(target, expression);
        if (!type.IsInteger) return null;
        if (compilation.GetConstantValue(expression) is bool flag) return Integral(flag ? -1 : 0, type, expression);
        if (TypeOf(expression) is not { } from || TypeRelations.Root(from).TypeKind != TypeKind.Boolean) return null;
        var fromType = Lower(from, expression);
        if (fromType == type) return null;
        if (typecast && TypeLayout.Of(from).Size == TypeLayout.Of(target!).Size) return null;
        return WideTruth(Coerce(LowerExpression(expression), fromType, HType.Bool, expression), type, expression);
    }

    /// <summary>
    /// A ByteBool's, a WordBool's or a LongBool's two conversions, which System's declarations name as its members for another language
    /// (Documents/architecture/pascal-csharp-across-draft.md, section 6.14), and their names: Type.$toBoolean(Value), true where Value
    /// is not 0, and Type.$ofBoolean(Value), all ones for True and 0 for False, made once of Pascal's own conversions (Coerce,
    /// WideTruth), so that each means what a Pascal assignment means. A program that calls neither prunes them.
    /// </summary>
    (string ToBoolean, string OfBoolean) WideBooleanConversions(EnumType type, SyntaxNode at)
    {
        var (toBoolean, ofBoolean) = (type.Name + ".$toBoolean", type.Name + ".$ofBoolean");
        if (functions.Exists(function => function.Name == toBoolean)) return (toBoolean, ofBoolean);
        var integer = type.Underlying;
        functions.Add(new Function(toBoolean, FunctionKind.Static, null, [new Parameter("Value", integer)], HType.Bool, [],
            H.Block.Of(new Return(Coerce(new ParamRef("Value"), integer, HType.Bool, at)))));
        functions.Add(new Function(ofBoolean, FunctionKind.Static, null, [new Parameter("Value", HType.Bool)], integer, [],
            H.Block.Of(new Return(WideTruth(new ParamRef("Value"), integer, at)))));
        return (toBoolean, ofBoolean);
    }

    /// <summary>
    /// Two Booleans compared where one is a ByteBool, a WordBool or a LongBool: each as a truth, true where it is not 0, ordered
    /// with False before True, as dcc64 compares them; null for other operands.
    /// </summary>
    Expr? BooleanComparison(BinaryOp kind, BinaryExpressionSyntax binary, HType leftType, HType rightType)
    {
        var (left, right) = (TypeOf(binary.Left), TypeOf(binary.Right));
        if (left is null || right is null || TypeRelations.Root(left).TypeKind != TypeKind.Boolean || TypeRelations.Root(right).TypeKind != TypeKind.Boolean
            || !TypeRelations.IsWideBoolean(left) && !TypeRelations.IsWideBoolean(right))
            return null;
        var leftTruth = Coerce(LowerExpression(binary.Left), leftType, HType.Bool, binary.Left);
        var rightTruth = Coerce(LowerExpression(binary.Right), rightType, HType.Bool, binary.Right);
        if (kind is BinaryOp.Eq or BinaryOp.Ne) return new Binary(kind, leftTruth, rightTruth);
        return new Binary(kind, Coerce(leftTruth, HType.Bool, HType.U8, binary.Left), Coerce(rightTruth, HType.Bool, HType.U8, binary.Right));
    }
}
