// The lowering's stackalloc and fixed (Lowering.cs).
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
    /// stackalloc with an initializer, its element type written or not (`stackalloc int[] { 1, 2 }`, `stackalloc[] { 1, 2 }`;
    /// TO-DO "Native C#: Stackalloc With an Initializer, and a Span's Element Through a Field or a Call"): a block of as many
    /// elements as the initializer gives, held, each element stored in C#'s order, then the block, or a span over it.
    /// </summary>
    Expr InitializedStackAlloc(ExpressionSyntax e, InitializerExpressionSyntax initializer)
    {
        var allocated = model.GetTypeInfo(e).Type;
        var element = allocated switch
        {
            IPointerTypeSymbol pointerType => pointerType.PointedAtType,
            INamedTypeSymbol { TypeArguments: [var spanned] } => spanned,
            _ => null,
        };
        if (element is null) return Fail<Expr>(e, "a stackalloc of this type", new Const(0, HType.I32));
        var values = initializer.Expressions;
        var count = new Const(values.Count, HType.I32) { Span = At(e) };
        var pointer = new LocalRef(Temporary(model.Compilation.CreatePointerTypeSymbol(element), e)) { Span = At(e) };
        var steps = new List<Stmt> { new Assign(pointer, new StackAlloc(Type(element, e), count) { Span = At(e) }) { Span = At(e) } };
        for (int i = 0; i < values.Count; i++)
            steps.Add(new Assign(PointerElement(pointer, new Const(i, HType.I32), values[i]), Expr(values[i])) { Span = At(values[i]) });
        Expr block = new Sequence([.. steps], pointer) { Span = At(e) };
        return allocated is IPointerTypeSymbol ? block
            : CoreCall("NativeCore.Pointers", "Span", e, [TypeArgument(element, e)], new H.Convert(block, new PointerType(HType.Void)) { Span = At(e) }, count);
    }

    /// <summary>What p points to at p + index: C#'s p[i], a place.</summary>
    Expr PointerElement(Expr pointer, Expr index, SyntaxNode at) =>
        new Deref(new Binary(BinaryOp.Add, pointer, index) { Span = At(at) }) { Span = At(at) };

    /// <summary>
    /// A fixed statement's initializer as the pointer it gives: an address as it is; an array's first element's, or
    /// null for a null or empty array; a span's first element's (null when empty), as GetPinnableReference gives it.
    /// Pinning is free here: nothing moves objects.
    /// </summary>
    Expr Pinned(ExpressionSyntax init, HType pointer, SyntaxNode at)
    {
        var type = model.GetTypeInfo(init).Type;
        if (init is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.AddressOfExpression } || type is IPointerTypeSymbol) return Expr(init);
        if (type is IArrayTypeSymbol { Rank: 1 })
        {
            var held = Temporary(type, init);
            var array = new LocalRef(held) { Span = At(init) };
            var empty = new Binary(BinaryOp.LogicalOr, new Binary(BinaryOp.Eq, array, new Const(null, HType.Null)) { Span = At(at) },
                new Binary(BinaryOp.Eq, new ArrayLength(array) { Span = At(at) }, new Const(0, HType.I32)) { Span = At(at) }) { Span = At(at) };
            return new Sequence([new Assign(array, Unconverted(init)) { Span = At(init) }],
                new Conditional(empty, new H.Convert(new Const(null, HType.Null), pointer) { Span = At(at) },
                    new AddressOf(new ArrayElement(array, new Const(0, HType.I32)) { Span = At(at) }) { Span = At(at) }) { Span = At(at) }) { Span = At(at) };
        }
        if (type is INamedTypeSymbol { Name: "Span" or "ReadOnlySpan", TypeArguments: [var element] } && NativeCore.IsCore(type))
            return new H.Convert(CoreCall("NativeCore.Pointers", type.Name == "Span" ? "SpanReference" : "Reference", at, [TypeArgument(element, at)], Unconverted(init)), pointer) { Span = At(at) };
        // A string: its first char's address, null for null; an empty one's a terminating zero's, as .NET's (an immortal
        // literal's char; TO-DO "M6: Binder: the Rest").
        if (IsString(type))
        {
            var text = new LocalRef(Temporary(type, init)) { Span = At(init) };
            Expr First(Expr of) => new H.Convert(new AddressOf(new StringChar(of, new Const(0, HType.I32)) { Span = At(at) }) { Span = At(at) }, pointer) { Span = At(at) };
            return new Sequence([new Assign(text, Unconverted(init)) { Span = At(init) }],
                new Conditional(new Binary(BinaryOp.Eq, text, new Const(null, HType.Null)) { Span = At(at) }, new H.Convert(new Const(null, HType.Null), pointer) { Span = At(at) },
                    new Conditional(new Binary(BinaryOp.Eq, new StringLength(text) { Span = At(at) }, new Const(0, HType.I32)) { Span = At(at) },
                        First(new Const("\0", HType.String) { Span = At(at) }), First(text)) { Span = At(at) }) { Span = At(at) }) { Span = At(at) };
        }
        return Fail<Expr>(init, "a fixed statement over this type", new H.Convert(new Const(null, HType.Null), pointer));
    }
}
