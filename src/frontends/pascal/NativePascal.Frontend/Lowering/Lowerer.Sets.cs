// Sets (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"), laid out as Delphi lays them out: the bytes from the element
// type's Min div 8 to its Max div 8 (3 of them held in 4, 5 to 7 in 8, and a subrange of WideChar from #127 or below over
// 0..255, as Delphi 13 holds them: TypeLayout.SetRange), the bit of an element E
// the bit E - Base, Base the first byte's first element. A set of 1, 2, 4 or 8 bytes is an integer of that size, whose operators are the integer's (+ or, - and not, * and); any other
// size an HNIR struct of its bytes, set[N], whose operators are the System unit's routines over the bytes. A set of one
// type given to another is copied element by element (shifted, or _SetCopy). E in [A, B..C] compares E with each item;
// E in S tests E's bit, False for an E outside S's bytes.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>A set's layout: the element of its first bit (a multiple of 8) and its size in bytes.</summary>
    readonly record struct SetShape(int Base, int Size)
    {
        public bool IsInteger => Size is 1 or 2 or 4 or 8;
        public int Bits => Size * 8;
    }

    static bool IsSet(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Set;

    static SetShape? ShapeOf(TypeSymbol? type)
    {
        if (type is null || TypeRelations.Root(type) is not { TypeKind: TypeKind.Set } set) return null;
        if (TypeLayout.SetRange(set.ElementType) is not var (min, max) || min < 0 || max > 255) return null;
        int first = (int)Math.Floor(min / 8), last = (int)Math.Floor(max / 8);
        // 3 bytes held in 4 and 5 to 7 in 8, as TypeLayout lays the set out, the bytes past its last element 0.
        return Normalized(new SetShape(first * 8, last - first + 1));
    }

    HType SetType(SetShape shape)
    {
        switch (shape.Size)
        {
            case 1: return HType.U8;
            case 2: return HType.U16;
            case 4: return HType.U32;
            case 8: return HType.U64;
        }
        var name = $"set[{shape.Size}]";
        if (!structs.ContainsKey(name)) structs[name] = new StructDef(name, [new Field("bytes", new FixedBufferType(HType.U8, shape.Size))]);
        return new StructType(name);
    }

    HType LowerSetType(TypeSymbol type, SyntaxNode? at)
    {
        if (ShapeOf(type) is { } shape) return SetType(shape);
        Refuse(at, "the type " + TypeRelations.DisplayName(type));
        return HType.I32;
    }

    /// <summary>A set's bytes, where it is in a place.</summary>
    static Expr BytesOf(Expr place, SetShape shape, HType type) =>
        shape.IsInteger ? new H.Convert(new H.AddressOf(place), new PointerType(HType.U8)) : new H.AddressOf(new FieldRef(place, ((StructType)type).Name, "bytes"));

    /// <summary>A value in a place: a local or a parameter as it is, anything else in a temporary, assigned by the statements given.</summary>
    Expr InPlace(Expr value, HType type, List<Stmt> statements)
    {
        if (value is LocalRef or ParamRef) return value;
        var kept = new LocalRef(Temporary("set", type));
        statements.Add(new Assign(kept, value));
        return kept;
    }

    static long? Ordinal(object? value) => value switch
    {
        long number => number,
        ulong number => (long)number,
        char character => character,
        bool flag => flag ? 1 : 0,
        _ => null,
    };

    /// <summary>A set's elements as a constant of the shape: an integer's bits, or a new set[N] with its bytes set.</summary>
    Expr SetConstant(SetValue value, SetShape shape, SyntaxNode? at)
    {
        var type = SetType(shape);
        if (shape.IsInteger)
        {
            ulong bits = 0;
            foreach (var ordinal in value.Ordinals)
                if (ordinal >= shape.Base && ordinal < shape.Base + shape.Bits) bits |= 1UL << (ordinal - shape.Base);
            return Integral(unchecked((long)bits), type, at);
        }
        var bytes = new byte[shape.Size];
        foreach (var ordinal in value.Ordinals)
            if (ordinal >= shape.Base && ordinal < shape.Base + shape.Bits) bytes[(ordinal - shape.Base) >> 3] |= (byte)(1 << ((ordinal - shape.Base) & 7));
        var made = new LocalRef(Temporary("set", type));
        var statements = new List<Stmt> { new Assign(made, new Default(type)) };
        for (int i = 0; i < bytes.Length; i++)
            if (bytes[i] != 0) statements.Add(new Assign(new Deref(new Binary(BinaryOp.Add, BytesOf(made, shape, type), new Const((long)i, HType.I64))), new Const(bytes[i], HType.U8)));
        return new Sequence([.. statements], made);
    }

    /// <summary>An expression as a set of a type: a constructor made in that type's shape, any other set copied into it.</summary>
    Expr LowerSet(ExpressionSyntax expression, TypeSymbol target)
    {
        if (ShapeOf(target) is not { } shape) return Refused(expression, "the type " + TypeRelations.DisplayName(target));
        // A set evaluated first, a set operator's left operand or a call's value (Lowerer.Order.cs).
        if (EvaluatedSet(expression, shape) is { } evaluated) return evaluated;
        if (compilation.GetConstantValue(expression) is SetValue constant) return SetConstant(constant, shape, expression);
        if (expression is SetConstructorSyntax list) return SetOf(list, shape);
        if (expression is ParenthesizedExpressionSyntax parenthesized) return LowerSet(parenthesized.Expression, target);
        // A + B, A - B and A * B made in the target's shape, whatever type the binder gave them.
        if (expression is BinaryExpressionSyntax { SecondOperatorToken: null } binary && binary.OperatorToken.Text is "+" or "-" or "*")
            return SetOperation(binary.OperatorToken.Text, binary, target);
        // Concat of bracketed lists alone given to a set, their union (Binder.ListConcatSet), made in the target's shape too.
        if (expression is InvocationExpressionSyntax call && IsListConcat(call))
        {
            var lists = call.Arguments.Arguments;
            var union = LowerSet(lists[0].Expression, target);
            for (int i = 1; i < lists.Count; i++) union = CombinedSets("+", union, LowerSet(lists[i].Expression, target), shape);
            return union;
        }
        var from = ShapeOf(TypeOf(expression));
        if (from is null) return Refused(expression, "this set");
        return CopySet(LowerExpression(expression), from.Value, shape);
    }

    /// <summary>A set of one shape as another: the same elements, those outside the new one's bytes dropped.</summary>
    Expr CopySet(Expr value, SetShape from, SetShape to)
    {
        if (from == to) return value;
        var target = SetType(to);
        if (from.IsInteger && to.IsInteger)
        {
            int shift = from.Base - to.Base;
            if (Math.Abs(shift) >= 64) return Integral(0, target, null);
            Expr wide = new H.Convert(value, HType.U64);
            if (shift > 0) wide = new Binary(BinaryOp.Shl, wide, Int(shift));
            else if (shift < 0) wide = new Binary(BinaryOp.Shr, wide, Int(-shift));
            return new H.Convert(wide, target);
        }
        var statements = new List<Stmt>();
        var source = InPlace(value, SetType(from), statements);
        var made = new LocalRef(Temporary("set", target));
        statements.Add(new ExprStmt(new H.Call(SystemFunction("_SetCopy"),
            [BytesOf(made, to, target), Int(to.Base), Int(to.Size), BytesOf(source, from, SetType(from)), Int(from.Base), Int(from.Size)])));
        return new Sequence([.. statements], made);
    }

    /// <summary>[A, B..C] as a set of the shape: its constant items' bits, then each other item's.</summary>
    Expr SetOf(SetConstructorSyntax list, SetShape shape)
    {
        var type = SetType(shape);
        var constant = new SetValue();
        var variable = new List<ExpressionSyntax>();
        foreach (var item in list.Elements)
        {
            if (item is RangeExpressionSyntax range && Ordinal(compilation.GetConstantValue(range.Low)) is { } low
                && Ordinal(compilation.GetConstantValue(range.High)) is { } high)
            {
                for (long ordinal = Math.Max(low, 0); ordinal <= Math.Min(high, 255); ordinal++) constant.Add((int)ordinal);
            }
            else if (item is not RangeExpressionSyntax && Ordinal(compilation.GetConstantValue(item)) is { } ordinal)
            {
                if (ordinal is >= 0 and <= 255) constant.Add((int)ordinal);
            }
            else variable.Add(item);
        }
        var made = SetConstant(constant, shape, list);
        if (variable.Count == 0) return made;
        // The item's ordinal from the set's base, an Integer.
        Expr Offset(ExpressionSyntax item) => new Binary(BinaryOp.Sub, Coerce(LowerExpression(item), TypeOf(item), HType.I32, item), Int(shape.Base));
        if (shape.IsInteger)
        {
            Expr bits = new H.Convert(made, HType.U64);
            foreach (var item in variable)
            {
                Expr added = item is RangeExpressionSyntax range
                    ? new H.Call(SystemFunction("_SetRangeBits"), [Offset(range.Low), Offset(range.High)])
                    : Once(Offset(item), HType.I32, offset => new Conditional(new Binary(BinaryOp.Lt, new H.Convert(offset, HType.U32), new Const((uint)shape.Bits, HType.U32)),
                        new Binary(BinaryOp.Shl, new Const(1UL, HType.U64), offset), new Const(0UL, HType.U64)));
                bits = new Binary(BinaryOp.Or, bits, added);
            }
            return new H.Convert(bits, type);
        }
        var statements = new List<Stmt>();
        var place = new LocalRef(Temporary("set", type));
        statements.Add(new Assign(place, made));
        foreach (var item in variable)
        {
            if (item is RangeExpressionSyntax range)
                statements.Add(new ExprStmt(new H.Call(SystemFunction("_SetAddRange"), [BytesOf(place, shape, type), Int(shape.Size), Offset(range.Low), Offset(range.High)])));
            else statements.Add(IncludeBit(place, shape, type, Offset(item), include: true));
        }
        return new Sequence([.. statements], place);
    }

    /// <summary>The bit of an offset from the base set or cleared in a set in a place; nothing for an offset outside its bytes.</summary>
    Stmt IncludeBit(Expr place, SetShape shape, HType type, Expr offset, bool include)
    {
        if (!shape.IsInteger)
            return new ExprStmt(new H.Call(SystemFunction(include ? "_SetInclude" : "_SetExclude"), [BytesOf(place, shape, type), Int(shape.Size), offset]));
        var at = new LocalRef(Temporary("offset", HType.I32));
        var inside = new Binary(BinaryOp.Lt, new H.Convert(at, HType.U32), new Const((uint)shape.Bits, HType.U32));
        Expr bit = new Conditional(inside, new H.Convert(new Binary(BinaryOp.Shl, new Const(1UL, HType.U64), at), type), Integral(0, type, null));
        Expr changed = include ? new Binary(BinaryOp.Or, place, bit) : new Binary(BinaryOp.And, place, new H.Unary(UnaryOp.BitNot, bit));
        return H.Block.Of(new Assign(at, offset), new Assign(place, changed));
    }

    /// <summary>Include(S, E) and Exclude(S, E).</summary>
    Stmt IncludeOrExclude(bool include, IReadOnlyList<ArgumentSyntax> arguments)
    {
        var set = arguments[0].Expression;
        var element = arguments[1].Expression;
        if (ShapeOf(TypeOf(set)) is not { } shape) return new ExprStmt(Refused(set, "this set"));
        var offset = new Binary(BinaryOp.Sub, Coerce(LowerExpression(element), TypeOf(element), HType.I32, element), Int(shape.Base));
        return IncludeBit(Place(set), shape, SetType(shape), offset, include);
    }

    /// <summary>E in S: E compared with each item of a constructor or each run of a constant set, else E's bit of S.</summary>
    Expr LowerIn(BinaryExpressionSyntax binary)
    {
        var element = binary.Left;
        var value = Coerce(LowerExpression(element), Lower(TypeOf(element), element), HType.I64, element);
        var set = binary.Right is ParenthesizedExpressionSyntax parenthesized ? parenthesized.Expression : binary.Right;
        SetShape shape;
        Expr setValue;
        if (compilation.GetConstantValue(set) is SetValue constant)
        {
            if (Runs(constant) is { Count: <= 4 } runs)
                return Once(value, HType.I64, e => runs.Aggregate((Expr)new Const(false, HType.Bool), (test, run) => new Binary(BinaryOp.LogicalOr, test, Between(e, run.Low, run.High))));
            shape = ShapeFor(constant);
            setValue = SetConstant(constant, shape, set);
        }
        else if (set is SetConstructorSyntax list) return Once(value, HType.I64, e => Items(e, list));
        else if (ShapeOf(TypeOf(set)) is { } typed)
        {
            shape = typed;
            setValue = LowerExpression(set);
        }
        else return Refused(set, "this set");
        var type = SetType(shape);
        var offset = new LocalRef(Temporary("offset", HType.I64));
        var inside = new Binary(BinaryOp.Lt, new H.Convert(offset, HType.U64), new Const((ulong)shape.Bits, HType.U64));
        Expr test;
        var statements = new List<Stmt> { new Assign(offset, new Binary(BinaryOp.Sub, value, new Const((long)shape.Base, HType.I64))) };
        if (shape.IsInteger)
        {
            var bits = new LocalRef(Temporary("bits", HType.U64));
            statements.Add(new Assign(bits, new H.Convert(setValue, HType.U64)));
            test = new Binary(BinaryOp.Ne, new Binary(BinaryOp.And, new Binary(BinaryOp.Shr, bits, new H.Convert(offset, HType.I32)), new Const(1UL, HType.U64)),
                new Const(0UL, HType.U64));
        }
        else
        {
            var place = InPlace(setValue, type, statements);
            var target = new Deref(new Binary(BinaryOp.Add, BytesOf(place, shape, type), new Binary(BinaryOp.Shr, offset, Int(3))));
            test = new Binary(BinaryOp.Ne, new Binary(BinaryOp.And, new H.Convert(target, HType.I32),
                new Binary(BinaryOp.Shl, Int(1), new H.Convert(new Binary(BinaryOp.And, offset, new Const(7L, HType.I64)), HType.I32))), Int(0));
        }
        return new Sequence([.. statements], new Binary(BinaryOp.LogicalAnd, inside, test));
    }

    /// <summary>The shape that holds a constant set's elements, an integer's where four or eight bytes hold them.</summary>
    static SetShape ShapeFor(SetValue set)
    {
        if (set.IsEmpty) return new SetShape(0, 1);
        int first = set.Ordinals.First() / 8, last = set.Ordinals.Last() / 8;
        return Normalized(new SetShape(first * 8, last - first + 1));
    }

    /// <summary>A shape of 3, 5, 6 or 7 bytes widened to the integer that holds it.</summary>
    static SetShape Normalized(SetShape shape) => shape.Size switch
    {
        3 => shape with { Size = 4 },
        5 or 6 or 7 => shape with { Size = 8 },
        _ => shape,
    };

    /// <summary>Whether a value is one of a constructor's items, each compared in turn.</summary>
    Expr Items(Expr value, SetConstructorSyntax list)
    {
        Expr test = new Const(false, HType.Bool);
        foreach (var item in list.Elements)
        {
            Expr matches = item is RangeExpressionSyntax range
                ? new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ge, value, Coerce(LowerExpression(range.Low), TypeOf(range.Low), HType.I64, range.Low)),
                    new Binary(BinaryOp.Le, value, Coerce(LowerExpression(range.High), TypeOf(range.High), HType.I64, range.High)))
                : new Binary(BinaryOp.Eq, value, Coerce(LowerExpression(item), TypeOf(item), HType.I64, item));
            test = new Binary(BinaryOp.LogicalOr, test, matches);
        }
        return test;
    }

    static Expr Between(Expr value, int low, int high) => low == high
        ? new Binary(BinaryOp.Eq, value, new Const((long)low, HType.I64))
        : new Binary(BinaryOp.LogicalAnd, new Binary(BinaryOp.Ge, value, new Const((long)low, HType.I64)), new Binary(BinaryOp.Le, value, new Const((long)high, HType.I64)));

    /// <summary>A constant set's runs of consecutive elements.</summary>
    static List<(int Low, int High)> Runs(SetValue set)
    {
        var runs = new List<(int Low, int High)>();
        foreach (var ordinal in set.Ordinals)
        {
            if (runs.Count > 0 && runs[^1].High == ordinal - 1) runs[^1] = (runs[^1].Low, ordinal);
            else runs.Add((ordinal, ordinal));
        }
        return runs;
    }

    /// <summary>A + B, A - B and A * B of sets, in the result's type.</summary>
    Expr SetOperation(string op, BinaryExpressionSyntax binary, TypeSymbol resultType)
    {
        if (ShapeOf(resultType) is not { } shape) return Refused(binary, "the type " + TypeRelations.DisplayName(resultType));
        var left = LowerSet(binary.Left, resultType);
        var right = LowerSet(binary.Right, resultType);
        return CombinedSets(op, left, right, shape);
    }

    /// <summary>
    /// Concat of bracketed lists alone (joins of lists among them) that the binder took for a set, given to no dynamic array
    /// (Binder.ListConcatSet; TO-DO-PAS "Native Pascal: Concat of Bracketed Lists Given to Other Than a Dynamic Array as a Set").
    /// </summary>
    bool IsListConcat(InvocationExpressionSyntax call) =>
        call.Arguments.Arguments.Count > 0 && SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Concat }
        && !(TypeOf(call) is { } type && TypeRelations.Root(type).TypeKind == TypeKind.DynamicArray)
        && call.Arguments.Arguments.All(argument => Binder.IsListJoin(argument.Expression));

    /// <summary>Two sets of one shape combined by + (union), - (difference) or * (intersection).</summary>
    Expr CombinedSets(string op, Expr left, Expr right, SetShape shape)
    {
        var type = SetType(shape);
        if (shape.IsInteger)
            return op switch
            {
                "+" => new Binary(BinaryOp.Or, left, right),
                "-" => new Binary(BinaryOp.And, left, new H.Unary(UnaryOp.BitNot, right)),
                _ => new Binary(BinaryOp.And, left, right),
            };
        var statements = new List<Stmt>();
        var a = InPlace(left, type, statements);
        var b = InPlace(right, type, statements);
        var made = new LocalRef(Temporary("set", type));
        statements.Add(new ExprStmt(new H.Call(SystemFunction("_SetOp"),
            [Int(op switch { "+" => 0, "-" => 1, _ => 2 }), BytesOf(made, shape, type), BytesOf(a, shape, type), BytesOf(b, shape, type), Int(shape.Size)])));
        return new Sequence([.. statements], made);
    }

    /// <summary>=, <>, <= (a subset) and >= (a superset) of sets, both in a shape that holds either's elements.</summary>
    Expr SetComparison(BinaryOp kind, BinaryExpressionSyntax binary)
    {
        if (kind is BinaryOp.Lt or BinaryOp.Gt) return Refused(binary, "comparing these sets");
        SetShape? ShapeOfSide(ExpressionSyntax side) => compilation.GetConstantValue(side) switch
        {
            SetValue { IsEmpty: true } => null,
            SetValue constant => ShapeFor(constant),
            _ => side is SetConstructorSyntax ? null : ShapeOf(TypeOf(side)),
        };
        var leftShape = ShapeOfSide(binary.Left);
        var rightShape = ShapeOfSide(binary.Right);
        if (leftShape is null && rightShape is null) return Refused(binary, "comparing these sets");
        SetShape shape;
        if (leftShape is null || rightShape is null || leftShape == rightShape) shape = (leftShape ?? rightShape)!.Value;
        else
        {
            var (a, b) = (leftShape.Value, rightShape.Value);
            int first = Math.Min(a.Base, b.Base), last = Math.Max(a.Base + a.Bits, b.Base + b.Bits);
            shape = Normalized(new SetShape(first, (last - first) / 8));
        }
        var type = SetType(shape);
        Expr Side(ExpressionSyntax side) =>
            compilation.GetConstantValue(side) is SetValue constant ? SetConstant(constant, shape, side)
            : side is SetConstructorSyntax list ? SetOf(list, shape)
            : ShapeOf(TypeOf(side)) is { } from ? CopySet(LowerExpression(side), from, shape) : Refused(side, "this set");
        var left = Side(binary.Left);
        var right = Side(binary.Right);
        if (kind == BinaryOp.Ge) (left, right) = (right, left);
        if (shape.IsInteger)
            return kind is BinaryOp.Eq or BinaryOp.Ne
                ? new Binary(kind, left, right)
                : new Binary(BinaryOp.Eq, new Binary(BinaryOp.And, left, new H.Unary(UnaryOp.BitNot, right)), Integral(0, type, binary));
        var statements = new List<Stmt>();
        var x = InPlace(left, type, statements);
        var y = InPlace(right, type, statements);
        Expr test = new H.Call(SystemFunction(kind is BinaryOp.Eq or BinaryOp.Ne ? "_SetEqual" : "_SetSubset"),
            [BytesOf(x, shape, type), BytesOf(y, shape, type), Int(shape.Size)]);
        if (kind == BinaryOp.Ne) test = new H.Unary(UnaryOp.Not, test);
        return new Sequence([.. statements], test);
    }
}
