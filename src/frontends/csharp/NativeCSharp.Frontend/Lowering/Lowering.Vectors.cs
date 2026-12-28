// The lowering's vectors (Lowering.cs).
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
    /// <summary>Vector64, Vector128 or Vector256, the static class or the generic struct (TO-DO "M8: SIMD").</summary>
    static bool IsVectorClass(ITypeSymbol? t) => t is INamedTypeSymbol { Name: "Vector64" or "Vector128" or "Vector256" } n
        && n.ContainingNamespace.ToDisplayString() == "System.Runtime.Intrinsics";

    static int VectorBits(INamedTypeSymbol t) => t.Name switch { "Vector64" => 64, "Vector128" => 128, _ => 256 };

    /// <summary>A vector method's definition and arguments, an extension method's receiver first.</summary>
    (IMethodSymbol Method, ImmutableArray<Expr> Arguments) VectorArguments(IMethodSymbol target, InvocationExpressionSyntax inv) =>
        target.ReducedFrom is not null && target.GetConstructedReducedFrom() is { } extension && inv.Expression is MemberAccessExpressionSyntax on
            ? (extension, [Receiving(on.Expression, extension.Parameters[0].Type), .. Arguments(inv.ArgumentList, target)])
            : (target, Arguments(inv.ArgumentList, target));

    /// <summary>
    /// A method of the static vector classes as HNIR's vector operations: Create of each element or of one for all,
    /// Load and the arithmetic and bitwise methods, GetElement and ToScalar, and the As reinterpretations; GetLower,
    /// GetUpper, Shuffle and the shifts element by element (TO-DO "M6: Binder: .NET Members III"); null for another.
    /// </summary>
    Expr? VectorCall(IMethodSymbol method, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        HType result = Type(method.ReturnType, at);
        BinaryOp? op = method.Name switch
        {
            "Add" => BinaryOp.Add, "Subtract" => BinaryOp.Sub, "Multiply" => BinaryOp.Mul,
            "BitwiseAnd" => BinaryOp.And, "BitwiseOr" => BinaryOp.Or, "Xor" => BinaryOp.Xor, _ => null,
        };
        if (op is { } operation && arguments.Length == 2) return new Binary(operation, arguments[0], arguments[1]) { Span = At(at) };
        switch (method.Name)
        {
            case "Create" when result is VectorType made && method.Parameters.All(p => Type(p.Type, at) == made.Element)
                && (arguments.Length == 1 || arguments.Length == made.Count):
                return new MakeVector(made, arguments) { Span = At(at) };
            case "Load" when result is VectorType loaded && method.Parameters is [{ Type: IPointerTypeSymbol }]:
                return new Deref(new H.Convert(arguments[0], new PointerType(loaded)) { Span = At(at) }) { Span = At(at) };
            case "GetElement" when arguments.Length == 2:
                return new VectorElement(arguments[0], arguments[1]) { Span = At(at) };
            case "ToScalar" when arguments.Length == 1:
                return new VectorElement(arguments[0], new Const(0, HType.I32)) { Span = At(at) };
            case var name when name.StartsWith("As", StringComparison.Ordinal) && arguments.Length == 1 && result is VectorType:
                return new BitCast(arguments[0], result) { Span = At(at) };
            case "GetLower" or "GetUpper" when arguments.Length == 1 && result is VectorType { Count: { } half } halved:
                return ByElement(halved, half, at, [arguments[0]], method,
                    (lane, held) => new VectorElement(held[0], Int(lane + (method.Name == "GetUpper" ? half : 0), at)) { Span = At(at) });
            case "Shuffle" when arguments.Length == 2 && result is VectorType { Count: { } count } shuffled:
                // Each element the one its index picks, the element type's 0 where the index is past the end (or negative), as .NET's.
                return ByElement(shuffled, count, at, arguments, method, (lane, held) =>
                {
                    Expr index = new H.Convert(new VectorElement(held[1], Int(lane, at)) { Span = At(at) }, HType.U64) { Span = At(at) };
                    return new Conditional(new Binary(BinaryOp.Lt, index, new Const((ulong)count, HType.U64) { Span = At(at) }) { Span = At(at) },
                        new VectorElement(held[0], new H.Convert(index, HType.I32) { Span = At(at) }) { Span = At(at) },
                        new Const(ConstantOf(0, shuffled.Element), shuffled.Element) { Span = At(at) }) { Span = At(at) };
                });
            case "ShiftLeft" or "ShiftRightLogical" or "ShiftRightArithmetic" when arguments.Length == 2 && result is VectorType { Count: { } count, Element: PrimitiveType { IsInteger: true } element } shifted:
            {
                // Each element shifted by the count masked to its bits, as .NET's: logically as its unsigned bits, arithmetically as a long.
                var bits = VectorType.ElementBytes(element)!.Value * 8;
                var unsigned = element.Kind switch { PrimitiveKind.I8 => HType.U8, PrimitiveKind.I16 => HType.U16, PrimitiveKind.I32 => HType.U32, PrimitiveKind.I64 => HType.U64, _ => element };
                return ByElement(shifted, count, at, arguments, method, (lane, held) =>
                {
                    Expr value = new VectorElement(held[0], Int(lane, at)) { Span = At(at) };
                    value = method.Name == "ShiftRightArithmetic" ? new H.Convert(value, HType.I64) { Span = At(at) }
                        : new H.Convert(new H.Convert(value, unsigned) { Span = At(at) }, HType.U64) { Span = At(at) };
                    var masked = new Binary(BinaryOp.And, held[1], Int(bits - 1, at)) { Span = At(at) };
                    return new H.Convert(new Binary(method.Name == "ShiftLeft" ? BinaryOp.Shl : BinaryOp.Shr, value, masked) { Span = At(at) }, element) { Span = At(at) };
                });
            }
            default:
                return null;
        }
    }

    static Const Int(int value, SyntaxNode at) => new(value, HType.I32) { Span = At(at) };

    /// <summary>
    /// A vector made element by element from its arguments, each held in a temporary first so that it is evaluated once,
    /// in order: element(lane, held) for each lane.
    /// </summary>
    Expr ByElement(VectorType result, int count, SyntaxNode at, ImmutableArray<Expr> arguments, IMethodSymbol method, Func<int, LocalRef[], Expr> element)
    {
        var held = new LocalRef[arguments.Length];
        var assigned = new List<Stmt>();
        for (int i = 0; i < arguments.Length; i++)
        {
            held[i] = new LocalRef(Temporary(method.Parameters[i].Type, at)) { Span = At(at) };
            assigned.Add(new Assign(held[i], arguments[i]) { Span = At(at) });
        }
        return new Sequence([.. assigned], new MakeVector(result, [.. Enumerable.Range(0, count).Select(lane => element(lane, held))]) { Span = At(at) }) { Span = At(at) };
    }

    /// <summary>
    /// A vector property: IsHardwareAccelerated (128 bits, which every x64 processor has; not 64 or 256 bits, which the
    /// backend's target does not promise), a vector type's Count and Zero; null for another.
    /// </summary>
    Expr? VectorProperty(IPropertySymbol property, SyntaxNode at)
    {
        var owner = (INamedTypeSymbol)property.ContainingType;
        if (property.Name == "IsHardwareAccelerated") return new Const(VectorBits(owner) == 128, HType.Bool) { Span = At(at) };
        if (!owner.IsGenericType || Type(owner, at) is not VectorType vector) return null;
        return property.Name switch
        {
            "Count" => vector.Element is not PrimitiveType { Kind: PrimitiveKind.NInt or PrimitiveKind.NUInt } && vector.Count is { } count
                ? new Const(count, HType.I32) { Span = At(at) }
                : new Binary(BinaryOp.Div, new Const(vector.Bits / 8, HType.I32), new SizeOf(vector.Element) { Span = At(at) }) { Span = At(at) },
            "Zero" => new Default(vector) { Span = At(at) },
            _ => null,
        };
    }
}
