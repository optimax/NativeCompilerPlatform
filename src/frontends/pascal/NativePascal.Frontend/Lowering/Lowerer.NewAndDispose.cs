// New and Dispose, Initialize and Finalize (TO-DO-PAS "Native Pascal: New and Dispose"). New(P) gives P memory of the
// process's heap (System's _GetMem) for P^, zeroed, so that its strings, interfaces, dynamic arrays, variants and procedural
// values are nil, and calls its managed records' Initialize (Lowerer.ManagedRecords.cs); Dispose(P) finalizes P^ and frees
// it (_FreeMem). Finalize of a value calls its managed records' Finalize and makes its counted parts (strings but short
// ones, interfaces, dynamic arrays, variants, method pointers and anonymous methods) nil, which the platform's lifetimes
// release, in Delphi's order: a record's own Finalize, then its fields from the last; a static array's elements from the
// last. A method pointer is made nil too, which Delphi's leaves: Native Pascal's is a delegate the platform counts.
// Dispose of an untyped pointer frees its memory alone, as Delphi's.
// Initialize of a value makes its counted parts nil without releasing what they held (taken to be nothing, as memory of
// GetMem holds), then calls its managed records' Initialize. Initialize and Finalize of several values (a count) do so to
// each, from the first, as dcc64 37.0 does (LowerInitializeOrFinalize).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    readonly Dictionary<TypeSymbol, bool> finalized = [];

    /// <summary>The type a typed pointer's value points to; null for an untyped pointer or another type.</summary>
    TypeSymbol? PointedType(ExpressionSyntax pointer) =>
        TypeOf(pointer) is { } type && TypeRelations.Root(type) is { TypeKind: TypeKind.Pointer, ElementType: { } pointed } ? pointed : null;

    /// <summary>New(P): P^'s memory of the heap, zeroed, its managed records initialized, then P set to it.</summary>
    void LowerNew(ExpressionSyntax pointer, TypeSymbol pointed, SyntaxNode call, ImmutableArray<Stmt>.Builder into)
    {
        var made = NewMemory(TypeOf(pointer), pointed, call, into);
        into.Add(new Assign(Place(pointer), made) { Span = SpanOf(call) });
    }

    /// <summary>
    /// Memory of the heap for a value of the type a pointer type points to, zeroed, its managed records initialized: a temporary
    /// of the pointer type holding its address, which New(P) stores in P and New(PT, Init) gives (Lowerer.Objects.cs).
    /// </summary>
    LocalRef NewMemory(TypeSymbol? pointerType, TypeSymbol pointed, SyntaxNode call, ImmutableArray<Stmt>.Builder into)
    {
        var span = SpanOf(call);
        var lowered = Lower(pointerType, call);
        // In bytes, a NativeInt, as System's _GetMem and _FillChar take it.
        var size = new H.Convert(new SizeOf(Lower(pointed, call)), Lower(SystemType("NativeInt"), call));
        var made = new LocalRef(Temporary("new", lowered));
        into.Add(new Assign(made, new H.Convert(SystemCall("_GetMem", size), lowered)) { Span = span });
        into.Add(new ExprStmt(SystemCall("_FillChar", new H.Convert(made, new PointerType(HType.U8)), size, new Const((byte)0, HType.U8))) { Span = span });
        if (IsManaged(pointed)) InitializeValue(new Deref(made), pointed, call, into);
        return made;
    }

    /// <summary>Dispose(P): P^ finalized, then its memory freed.</summary>
    void LowerDispose(ExpressionSyntax pointer, TypeSymbol pointed, SyntaxNode call, ImmutableArray<Stmt>.Builder into)
    {
        var span = SpanOf(call);
        var held = Temporary("dispose", Lower(TypeOf(pointer), call));
        into.Add(new Assign(new LocalRef(held), LowerExpression(pointer)) { Span = span });
        FinalizeParts(new Deref(new LocalRef(held)), pointed, call, into);
        into.Add(new ExprStmt(SystemCall("_FreeMem", new H.Convert(new LocalRef(held), new PointerType(HType.Void)))) { Span = span });
    }

    /// <summary>
    /// Initialize(V) or Finalize(V): V's place taken once, its parts initialized or finalized; of a whole open array parameter
    /// (a var or an out one), each of its elements. With a count (Initialize(V, Count), Finalize(V, Count)), Count values of
    /// V's type from V's address on, each as V alone: V's place taken first, then the count, an Integer (a wider one cut to
    /// its low 32 bits); neither is evaluated where V's type needs neither, as dcc64 37.0 does (TO-DO-PAS "Native Pascal:
    /// Initialize and Finalize With a Count, as dcc64", its probes).
    /// </summary>
    void LowerInitializeOrFinalize(ExpressionSyntax value, ExpressionSyntax? count, bool finalize, SyntaxNode call, ImmutableArray<Stmt>.Builder into)
    {
        if (TypeOf(value) is not { } type) return;
        if (count is null && IsOpenArray(type))
        {
            if (TypeRelations.Root(type).ElementType is { } element && NeedsFinalization(element) && OpenParameter(value) is var (elements, high))
                EachValue(elements, new Binary(BinaryOp.Add, high, Int(1)), element, finalize, call, into);
            return;
        }
        if (!NeedsFinalization(type)) return;
        var address = new LocalRef(Temporary(finalize ? "finalized" : "initialized", new PointerType(Lower(type, call))));
        into.Add(new Assign(address, new AddressOf(Place(value))) { Span = SpanOf(call) });
        if (count is not null) EachValue(address, LowerTo(count, SystemType("Integer")), type, finalize, call, into);
        else if (finalize) FinalizeParts(new Deref(address), type, call, into);
        else InitializeParts(new Deref(address), type, call, into);
    }

    /// <summary>
    /// Count values of a type from the first's address on, each initialized or finalized as one alone (InitializeParts,
    /// FinalizeParts), from the first; none for a count of 0 or below, where dcc64 37.0's program goes on through memory.
    /// </summary>
    void EachValue(Expr first, Expr count, TypeSymbol type, bool finalize, SyntaxNode call, ImmutableArray<Stmt>.Builder into)
    {
        var span = SpanOf(call);
        var counted = new LocalRef(Temporary("count", HType.I64));
        into.Add(new Assign(counted, new H.Convert(count, HType.I64)) { Span = span });
        var index = new LocalRef(Temporary("element", HType.I64));
        into.Add(new Assign(index, new Const(0L, HType.I64)) { Span = span });
        var body = ImmutableArray.CreateBuilder<Stmt>();
        var item = new Deref(new Binary(BinaryOp.Add, first, index));
        if (finalize) FinalizeParts(item, type, call, body);
        else InitializeParts(item, type, call, body);
        body.Add(new Assign(index, new Binary(BinaryOp.Add, index, new Const(1L, HType.I64))));
        into.Add(new While(new Binary(BinaryOp.Lt, index, counted), new H.Block(body.ToImmutable())) { Span = span });
    }

    /// <summary>Whether a value of the type has a part Finalize does something to: a counted part or a managed record.</summary>
    bool NeedsFinalization(TypeSymbol type)
    {
        var root = TypeRelations.Root(type);
        if (finalized.TryGetValue(root, out var known)) return known;
        finalized[root] = false;
        bool result = root.TypeKind switch
        {
            TypeKind.Record => IsManaged(root) || root.Fields.Any(field => field.Type is { } fieldType && NeedsFinalization(fieldType)),
            TypeKind.Array => Shape(root).Element is { } element && NeedsFinalization(element),
            _ => IsCountedPart(root),
        };
        return finalized[root] = result;
    }

    /// <summary>A type whose values the platform counts: a string but a short one, an interface, a dynamic array, a variant, a procedural value but a plain procedure's address.</summary>
    static bool IsCountedPart(TypeSymbol root) => root.TypeKind switch
    {
        TypeKind.String => !TypeRelations.IsShortString(root),
        TypeKind.Interface or TypeKind.DynamicArray or TypeKind.Variant => true,
        TypeKind.Procedural => root.IsReference || root.IsMethodPointer,
        _ => false,
    };

    /// <summary>
    /// Finalize of a value, in Delphi's order (dcc64 37.0's, TO-DO-PAS "Native Pascal: Managed Global Records Finalized in
    /// Declaration Order"): a record's own Finalize, then its fields from the last; a static array's elements from the first,
    /// at once where each is a counted part alone; a counted part made nil.
    /// </summary>
    void FinalizeParts(Expr place, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        if (!NeedsFinalization(type)) return;
        var root = TypeRelations.Root(type);
        switch (root.TypeKind)
        {
            case TypeKind.Record:
                // A generic record's operator lowered once as a template: with its instance's type arguments (Lowerer.RecordTemplates.cs).
                if (ManagementOperator(root, "Finalize") is { } finalize)
                    into.Add(new ExprStmt(new H.Call(FunctionOf(finalize), [place]) { TypeArguments = TemplateArgumentsOf(finalize, at) }) { Span = SpanOf(at) });
                for (int i = root.Fields.Count - 1; i >= 0; i--)
                    if (root.Fields[i].Type is { } fieldType) FinalizeParts(FieldOf(place, type, root.Fields[i], at), fieldType, at, into);
                break;
            case TypeKind.Array:
                var element = Shape(root).Element!;
                // Its elements all counted parts: the array made zero, which releases them from the first, as the platform does.
                if (IsCountedPart(TypeRelations.Root(element)))
                {
                    into.Add(new Assign(place, new H.Default(Lower(type, at))) { Span = SpanOf(at) });
                    break;
                }
                EachElement(place, null, type, at, into, "Finalize", (item, _, body) => FinalizeParts(item, element, at, body));
                break;
            default:
                into.Add(new Assign(place, new H.Default(Lower(type, at))) { Span = SpanOf(at) });
                break;
        }
    }

    /// <summary>Initialize of a value: its counted parts made nil without releasing what they held, then its managed records' Initialize (their fields', then their own).</summary>
    void InitializeParts(Expr place, TypeSymbol type, SyntaxNode at, ImmutableArray<Stmt>.Builder into)
    {
        if (!NeedsFinalization(type)) return;
        var root = TypeRelations.Root(type);
        switch (root.TypeKind)
        {
            case TypeKind.Record:
                foreach (var field in root.Fields)
                    if (field.Type is { } fieldType) InitializeParts(FieldOf(place, type, field, at), fieldType, at, into);
                if (ManagementOperator(root, "Initialize") is { } initialize)
                    into.Add(new ExprStmt(new H.Call(FunctionOf(initialize), [place]) { TypeArguments = TemplateArgumentsOf(initialize, at) }) { Span = SpanOf(at) });
                break;
            case TypeKind.Array:
                var element = Shape(root).Element!;
                EachElement(place, null, type, at, into, "InitializeParts", (item, _, body) => InitializeParts(item, element, at, body));
                break;
            default:
                var lowered = Lower(type, at);
                into.Add(new ExprStmt(SystemCall("_FillChar", new H.Convert(new AddressOf(place), new PointerType(HType.U8)),
                    new H.Convert(new SizeOf(lowered), Lower(SystemType("NativeInt"), at)), new Const((byte)0, HType.U8))) { Span = SpanOf(at) });
                break;
        }
    }
}
