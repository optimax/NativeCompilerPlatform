// Open arrays (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"): a parameter of type array of T is two of HNIR's, as
// Delphi passes it: the address of the first element (nil for none) and High, its parameter's name with $high. A dynamic
// array is passed as its own elements, a place's (a variable's, a field's, an element's) without a reference of the call's,
// as dcc64 37.0 passes it, a call's result kept until the statement ends, a static array as its own (the
// first dimension's rows of a multi-dimensional one), [A, B, C] as a new array's, kept by the caller until the statement
// ends (TO-DO-PAS "Native Pascal: Temporaries Released at the Statement's End"); an open array parameter as it is; a single
// value of the element type as an array of one element (TO-DO-PAS "Native Pascal: A Single Value Given to an Open Array
// Parameter"). A const or var open array is the caller's elements; a value one is copied on entry, as Delphi copies it, so
// that what the routine writes stays its own, one of managed records as dcc64 37.0 copies it (CopyManagedOpenArray), a list
// given to it as its elements' bits (OpenArrayBits). A[I] is the element I after the first, a place; Length is High + 1
// and Low 0.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    static bool IsOpenArray(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind is TypeKind.OpenArray or TypeKind.ArrayOfConst;

    /// <summary>The element type of an open array parameter, lowered.</summary>
    HType OpenElement(TypeSymbol type, SyntaxNode? at)
    {
        if (TypeRelations.Root(type).ElementType is { } element) return Lower(element, at);
        Refuse(at, "an open array without an element type");
        return HType.I32;
    }

    /// <summary>
    /// An open array parameter's address and High, when the expression names one: its routine's own, or, in a routine nested
    /// in its routine, those its routine's frame holds (Lowerer.Closures.cs' CapturedHigh; TO-DO-PAS "Native Pascal: An Outer
    /// Routine's Open Array Parameter in a Nested Routine").
    /// </summary>
    (Expr Elements, Expr High)? OpenParameter(ExpressionSyntax expression)
    {
        if (SymbolOf(expression) is not ParameterSymbol parameter || !IsOpenArray(parameter.Type)) return null;
        if (parameter.Container == current.Routine)
            return current.TryGetName(parameter, out var name) && current.TryGetHigh(parameter, out var high) ? (new ParamRef(name), new ParamRef(high)) : null;
        var key = new CapturedHigh(parameter);
        return CapturedOwner(parameter) is { } owner && owner.Fields.ContainsKey(key)
            ? (CapturedPlace(parameter, owner, expression), CapturedPlace(key, owner, expression))
            : null;
    }

    /// <summary>
    /// An argument for an open array parameter of the element type, a var or out one's (written): its elements' address and
    /// High. Elements of NativeInt given to an open array of Int64 and back (NativeUInt and UInt64 alike), one type to dcc64
    /// 37.0 on Win64 (TypeRelations.IsWin64Identical; TO-DO-PAS "Native Pascal: NativeInt as Int64 for var Parameters, Arrays
    /// and Overloads, as dcc64's"), are the same memory, their address converted, so that a var one's writes are the caller's.
    /// Copied: a value parameter's, which the routine copies (a list of managed records passed as its elements' bits,
    /// NewOpenArray).
    /// </summary>
    (Expr Elements, Expr High) OpenArgument(ExpressionSyntax argument, TypeSymbol parameterType, bool written, bool copied = false)
    {
        var elementType = TypeRelations.Root(parameterType).ElementType;
        var element = OpenElement(parameterType, argument);
        var pointer = new PointerType(element);
        // Slice(A, Count) (Binder.Intrinsics.cs' BindSlice): A's elements as A's are passed, High Count - 1, unchecked, as dcc64
        // 37.0 passes them.
        if (argument is InvocationExpressionSyntax { Arguments.Arguments: { Count: 2 } sliced } slice
            && SymbolOf(slice.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Slice })
        {
            var (elements, _) = OpenArgument(sliced[0].Expression, parameterType, written);
            var count = sliced[1].Expression;
            return (elements, new Binary(BinaryOp.Sub, Coerce(LowerExpression(count), TypeOf(count), HType.I32, count), Int(1)));
        }
        if (OpenParameter(argument) is { } forwarded)
            return TypeOf(argument) is { } opened && OpenElement(opened, argument) != element
                ? (new H.Convert(forwarded.Elements, pointer), forwarded.High) : forwarded;
        // An array of const's elements, each a TVarRec of its value (Lowerer.ArrayOfConst.cs); an array of TVarRec as any array.
        if (TypeRelations.Root(parameterType).TypeKind == TypeKind.ArrayOfConst && argument is SetConstructorSyntax constants) return ConstArgument(constants, parameterType);
        // [A, B..C] with a range: a new array made as a dynamic array's (Lowerer.Arrays.cs, RangedArray), its first element's address (nil for none) and High.
        if (argument is SetConstructorSyntax ranged && elementType is not null && ranged.Elements.Any(item => item is RangeExpressionSyntax))
        {
            var array = new LocalRef(StatementArray("open", new ArrayType(element)));
            var length = new Conditional(new Binary(BinaryOp.Eq, array, NullConstant), Int(0), new ArrayLength(array));
            var elements = new Conditional(new Binary(BinaryOp.Eq, length, Int(0)), new H.Convert(NullConstant, pointer), new H.AddressOf(new ArrayElement(array, Int(0))));
            return (new Sequence([new Assign(array, RangedArray(ranged, elementType, new ArrayType(element)))], elements), new Binary(BinaryOp.Sub, length, Int(1)));
        }
        if (argument is SetConstructorSyntax list)
        {
            if (list.Elements.Count == 0) return (new H.Convert(NullConstant, pointer), Int(-1));
            return NewOpenArray(list.Elements, element, elementType, argument, copied);
        }
        var type = TypeOf(argument);
        // A single value of the element type, an array of one element, High 0, as dcc64 37.0 passes it (TO-DO-PAS "Native
        // Pascal: A Single Value Given to an Open Array Parameter"): a var or out parameter's variable by its own address,
        // written there and, for out, cleared first (ClearedOpenArgument); a const or value one's variable, field or element
        // by its own address too (IsSinglePlace; a value one's copied on entry); any other value, a function's result, in a
        // new array as [A]'s.
        if (elementType is not null && type is not null
            && (type == elementType || TypeRelations.SameType(type, elementType) || TypeRelations.IsWin64Identical(type, elementType)))
        {
            if (!written && !IsSinglePlace(argument)) return NewOpenArray([argument], element, elementType, argument, copied);
            Expr address = new H.AddressOf(Place(argument));
            return (Lower(type, argument) == element ? address : new H.Convert(address, pointer), Int(0));
        }
        var root = type is null ? null : TypeRelations.Root(type);
        if (root?.TypeKind == TypeKind.DynamicArray)
        {
            // A local variable's or a value parameter's array: its own elements, without a reference of the call's, as Delphi
            // passes it, so that the array ends where its last reference goes (TO-DO-PAS "Native Pascal: Temporaries Released
            // at the Statement's End"). Any other place's (a global's, a field's, an element's, P^, a var parameter's, an outer
            // routine's variable's): its elements through its reference's bits, read once where it is (ArrayBits), since the
            // address of the place's own element keeps the array for the call (the lifetime lowering's retain of a place a
            // call may change), where dcc64 37.0 keeps none, so that the array ends where the routine lets go of its last
            // other reference (TO-DO-PAS "Native Pascal: A Global's or an Element's Dynamic Array Given to an Open Array
            // Parameter Unkept, as dcc64"); a place reached after statements (an object's field a call gives) those first.
            // Any other value's (a call's result) in a temporary the statement releases when it ends.
            var arrayType = Lower(type, argument);
            var value = IsArrayVariable(argument) ? Place(argument) : LowerExpression(argument);
            Expr array = value;
            ImmutableArray<Stmt> kept = [];
            if (value is LocalRef || value is ParamRef && !IsReferenceArgument(argument)) { }
            else if (value is Sequence { Value: var last } reached && IsHnirPlace(last))
            {
                var (read, alone) = ArrayBits(last, arrayType);
                (kept, array) = ([.. reached.Statements, read], alone);
            }
            else if (IsHnirPlace(value))
            {
                var (read, alone) = ArrayBits(value, arrayType);
                (kept, array) = ([read], alone);
            }
            else
            {
                array = new LocalRef(StatementArray("open", arrayType));
                kept = [new Assign(array, value)];
            }
            var length = new Conditional(new Binary(BinaryOp.Eq, array, NullConstant), Int(0), new ArrayLength(array));
            Expr first = new H.AddressOf(new ArrayElement(array, Int(0)));
            if (root.ElementType is { } given && Lower(given, argument) != element) first = new H.Convert(first, pointer);
            var elements = new Conditional(new Binary(BinaryOp.Eq, length, Int(0)), new H.Convert(NullConstant, pointer), first);
            return (kept.IsEmpty ? elements : new Sequence(kept, elements), new Binary(BinaryOp.Sub, length, Int(1)));
        }
        if (root?.TypeKind == TypeKind.Array && Lower(type, argument) is StructType structType)
        {
            var (dimensions, _) = Shape(type!);
            Expr first;
            // A static array a property a field reads holds: the field's elements, as dcc64 37.0 passes them (InParts).
            if (InParts(() => IsPlace(argument))) first = FirstElement(InParts(() => Place(argument)), structType);
            else
            {
                var kept = Temporary("open", structType);
                first = new Sequence([new Assign(new LocalRef(kept), LowerExpression(argument))], FirstElement(new LocalRef(kept), structType));
            }
            return (new H.Convert(first, pointer), Int((int)dimensions[0].Count - 1));
        }
        return (Refused(argument, "this argument for an open array"), Int(0));
    }

    /// <summary>
    /// A new array of values for an open array ([A, B]'s, a single value's that is no place), each converted to the element
    /// type, kept by the caller until the statement ends: its first element's address and High. For a value parameter
    /// (<paramref name="copied"/>), managed records are passed as their bits (OpenArrayBits), and other counted types
    /// (interfaces, COM interfaces, strings, dynamic arrays, variants, procedural values, records/static arrays holding them)
    /// are stored uncounted into raw 64-bit word storage (OpenArrayUncounted), matching dcc64 37.0. For a const parameter, the
    /// list stays counted (or initialized, assigned and finalized for managed records) by the caller so nothing leaks (user's
    /// answer (b) to TO-DO-PAS "Native Pascal: An Object Given as an Interface in an Open Array Constructor Counted as dcc64's").
    /// </summary>
    (Expr Elements, Expr High) NewOpenArray(IReadOnlyList<ExpressionSyntax> values, HType element, TypeSymbol? elementType, ExpressionSyntax at,
        bool copied)
    {
        if (copied && elementType is not null && IsManaged(elementType)) return OpenArrayBits(values, element, elementType);
        if (copied && elementType is not null && NeedsFinalization(elementType)) return OpenArrayUncounted(values, element, elementType);
        var made = StatementArray("open", new ArrayType(element));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        // Of managed records, each element initialized and assigned, and ended when the array is, as a record's whose fields
        // dcc64 releases from the last is (Lowerer.ManagedArrays.cs).
        FinalizedElement(elementType, element, at);
        FillArray(new LocalRef(made), element, elementType, values, statements);
        return (new Sequence(statements.ToImmutable(), new H.AddressOf(new ArrayElement(new LocalRef(made), Int(0)))), Int(values.Count - 1));
    }

    /// <summary>
    /// Values of a counted type (an interface, a COM interface, a string, a dynamic array, a variant, a procedural value, or a
    /// non-managed record or static array holding one; NeedsFinalization) for a value open array ([A, B]'s, a single value's
    /// that is no place) as dcc64 37.0 passes them (TO-DO-PAS "Native Pascal: An Object Given as an Interface in an Open Array
    /// Constructor Counted as dcc64's", the user's answer (b); Documents/architecture/uncounted-reference-store-v1-draft.md):
    /// each element stored uncounted (StoreUncounted) into raw 64-bit word storage that the statement releases without
    /// releasing its elements, so that the caller neither retains nor releases the element in the argument array (the callee's
    /// copy is a new object's only holder, so A[0] := nil frees it at once). An expression whose lowered value is freshly owned
    /// without a routine hidden local (e.g. string concatenation, a new delegate, a COM QueryInterface or move) is kept in a
    /// statement temporary first so LifetimeLowering does not release it before the call runs.
    /// </summary>
    (Expr Elements, Expr High) OpenArrayUncounted(IReadOnlyList<ExpressionSyntax> values, HType element, TypeSymbol elementType)
    {
        usesUncountedStore = true;
        var made = new LocalRef(StatementArray("bits", new ArrayType(HType.U64)));
        var bytes = new Binary(BinaryOp.Mul, new H.Convert(new SizeOf(element), HType.I32), Int(values.Count));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        statements.Add(new Assign(made, new NewArray(HType.U64, new Binary(BinaryOp.Div, new Binary(BinaryOp.Add, bytes, Int(7)), Int(8)))));
        Expr first = new H.Convert(new H.AddressOf(new ArrayElement(made, Int(0))), new PointerType(element));
        for (int i = 0; i < values.Count; i++)
        {
            var value = values[i];
            var lowered = LowerTo(value, elementType);
            if (!IsBorrowedForUncounted(lowered, value, elementType))
            {
                var kept = new LocalRef(StatementTemporary("open", element));
                statements.Add(new Assign(kept, lowered) { Span = SpanOf(value) });
                lowered = kept;
            }
            Expr slot = i == 0 ? first : new Binary(BinaryOp.Add, first, new H.Convert(Int(i), HType.I64));
            statements.Add(new StoreUncounted(slot, lowered) { Span = SpanOf(value) });
        }
        return (new Sequence(statements.ToImmutable(), first), Int(values.Count - 1));
    }

    /// <summary>
    /// Whether an HNIR expression read by StoreUncounted (LifetimeLowering.ReadUncounted) is borrowed or uncounted rather than
    /// producing a freshly owned temporary that InPlace would release before the call runs. Places (not fields/elements of
    /// unkept owned expressions), constants, defaults, sequences/conditionals of them, and non-owning conversions (a class
    /// object converted to an interface, a derived interface to its base, nil to an interface, _IComIInterface to IInterface)
    /// are borrowed; an unkept call, string concatenation, delegate creation, COM QueryInterface or COM count move is owned and
    /// kept in a statement temporary first.
    /// </summary>
    bool IsBorrowedForUncounted(Expr expr, ExpressionSyntax? syntax, TypeSymbol targetType)
    {
        var innerSyntax = syntax is null ? null : WithoutParentheses(syntax);
        switch (expr)
        {
            case LocalRef or ParamRef or GlobalRef or ResultPlace or Const or Default:
                return true;
            case FieldRef field:
                return !structs.ContainsKey(field.Class) || IsSafeUncountedPlace(field.Instance);
            case ArrayElement element:
                return IsSafeUncountedPlace(element.Array);
            case Deref:
                return true;
            case Sequence sequence:
                return IsBorrowedForUncounted(sequence.Value, innerSyntax, targetType);
            case Conditional conditional:
            {
                var condSyntax = innerSyntax as ConditionalExpressionSyntax;
                return IsBorrowedForUncounted(conditional.Then, condSyntax?.WhenTrue, targetType)
                    && IsBorrowedForUncounted(conditional.Else, condSyntax?.WhenFalse, targetType);
            }
            case H.Convert converted:
                if (converted.Value is Const { Value: null }) return true;
                if (converted.To is InterfaceType targetInterface)
                {
                    if (converted.Value is New) return true;
                    if (innerSyntax is not null && UncountedTarget(innerSyntax) is not null) return true;
                    var sourceType = innerSyntax is null ? null : TypeOf(innerSyntax);
                    if (sourceType is not null && TypeRelations.Root(sourceType).TypeKind == TypeKind.Class) return true;
                    if (converted.Value is LocalRef local && LocalTypeOf(local.Name) is { } localType)
                    {
                        if (localType is ClassType) return true;
                        if (localType is InterfaceType fromIface && !comNames.Contains(fromIface.Name) && !comNames.Contains(targetInterface.Name))
                            return true;
                    }
                    if (sourceType is not null && TypeRelations.Root(sourceType).TypeKind == TypeKind.Interface)
                    {
                        bool fromCom = IsComInterface(sourceType);
                        bool toCom = comNames.Contains(targetInterface.Name);
                        if (fromCom && !toCom) return false;
                        if (fromCom && toCom && !IsInterfaceBaseOrSame(sourceType, targetType)) return false;
                        return IsBorrowedForUncounted(converted.Value, innerSyntax, targetType);
                    }
                    return false;
                }
                if (converted.To is DelegateType) return false;
                return IsBorrowedForUncounted(converted.Value, innerSyntax, targetType);
            default:
                return false;
        }
    }

    /// <summary>Whether an HNIR expression is a place (or class object) whose field or element read will not allocate a short-lived temporary.</summary>
    bool IsSafeUncountedPlace(Expr place) => place switch
    {
        LocalRef or ParamRef or GlobalRef or ResultPlace or Deref => true,
        FieldRef field => !structs.ContainsKey(field.Class) || IsSafeUncountedPlace(field.Instance),
        ArrayElement element => IsSafeUncountedPlace(element.Array),
        Sequence sequence => IsSafeUncountedPlace(sequence.Value),
        _ => false,
    };

    /// <summary>Whether target is source or an ancestor interface of source.</summary>
    static bool IsInterfaceBaseOrSame(TypeSymbol source, TypeSymbol target)
    {
        var wanted = TypeRelations.Root(target);
        for (var walk = TypeRelations.Root(source); walk is not null; walk = walk.BaseType is { } parent ? TypeRelations.Root(parent) : null)
            if (walk == wanted) return true;
        return false;
    }

    /// <summary>The HNIR type of a local declared in the current function context, or null if not found.</summary>
    HType? LocalTypeOf(string name)
    {
        foreach (var local in current.Locals)
            if (local.Name == name) return local.Type;
        return null;
    }

    /// <summary>
    /// Values of managed records (custom managed records, records or static arrays holding them) for a value open array
    /// ([A, B]'s, a single value's that is no place) as dcc64 37.0 passes them (its probes; TO-DO-PAS "Native Pascal: A Value
    /// Open Array Parameter of Custom Managed Records, as dcc64"): each one's bits moved, in order, into memory of no type the
    /// lowering counts (an array of 64-bit words), which the statement keeps until it ends, and no operator called for them,
    /// a value that is no variable's in the temporary that keeps it (a call's, finalized when the statement ends, AsPlace)
    /// first; its first element's address and High, which the routine copies (CopyManagedOpenArray).
    /// </summary>
    (Expr Elements, Expr High) OpenArrayBits(IReadOnlyList<ExpressionSyntax> values, HType element, TypeSymbol elementType)
    {
        var made = new LocalRef(StatementArray("bits", new ArrayType(HType.U64)));
        var bytes = new Binary(BinaryOp.Mul, new H.Convert(new SizeOf(element), HType.I32), Int(values.Count));
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        statements.Add(new Assign(made, new NewArray(HType.U64, new Binary(BinaryOp.Div, new Binary(BinaryOp.Add, bytes, Int(7)), Int(8)))));
        Expr first = new H.Convert(new H.AddressOf(new ArrayElement(made, Int(0))), new PointerType(element));
        for (int i = 0; i < values.Count; i++)
        {
            var value = values[i];
            var same = TypeOf(value) is { } from && TypeRelations.Root(from) == TypeRelations.Root(elementType);
            var source = AsPlace(same && IsPlace(value) ? Place(value) : LowerTo(value, elementType), element, statements);
            statements.Add(MoveBits(new H.AddressOf(source), new Binary(BinaryOp.Add, first, new H.Convert(Int(i), HType.I64)), element, value));
        }
        return (new Sequence(statements.ToImmutable(), first), Int(values.Count - 1));
    }

    /// <summary>A value's bits moved from one address to another (System's _Move, as Move moves them), counting nothing it holds.</summary>
    Stmt MoveBits(Expr from, Expr to, HType type, SyntaxNode at) =>
        new ExprStmt(SystemCall("_Move", new H.Convert(from, BytePointer), new H.Convert(to, BytePointer),
            new H.Convert(new SizeOf(type), Lower(SystemType("NativeInt"), at)))) { Span = SpanOf(at) };

    /// <summary>
    /// Whether a single value given to a const or value open array is passed by its own address, as dcc64 37.0 passes it: a
    /// place (IsPlace), an open array parameter's element, a property's that reads a field of a place or of an object, but
    /// a [Weak] or [Unsafe] reference, which only an assignment writes (Lowerer.WeakReferences.cs).
    /// </summary>
    bool IsSinglePlace(ExpressionSyntax argument)
    {
        var inner = WithoutParentheses(argument);
        if (inner is IdentifierNameSyntax or MemberAccessExpressionSyntax && UncountedTarget(inner) is not null) return false;
        if (SymbolOf(inner) is PropertySymbol { Reader: FieldSymbol, IndexSpecifier: null, Parameters.Count: 0 })
            return inner is not MemberAccessExpressionSyntax member || IsPlace(member.Expression)
                || TypeOf(member.Expression) is { } instance && TypeRelations.Root(instance).TypeKind is TypeKind.Pointer or TypeKind.Class;
        return IsPlace(inner) || inner is IndexExpressionSyntax index && IsOpenArray(TypeOf(index.Expression));
    }

    /// <summary>
    /// Whether an argument names a variable, a parameter or a field (Self's, a with statement's object's), whose place reads
    /// the same each time and has no effect of its own.
    /// </summary>
    bool IsArrayVariable(ExpressionSyntax argument) =>
        WithoutParentheses(argument) is IdentifierNameSyntax name && SymbolOf(name) is VariableSymbol or ParameterSymbol or FieldSymbol;

    /// <summary>Whether an argument names a parameter the routine takes by reference: a var or out one, or one it takes as the caller's variable.</summary>
    bool IsReferenceArgument(ExpressionSyntax argument) =>
        SymbolOf(WithoutParentheses(argument)) is ParameterSymbol parameter
        && (parameter.Modifier is ParameterModifier.Var or ParameterModifier.Out || PassedByReference(parameter));

    /// <summary>Length, High and Low of an open array parameter.</summary>
    Expr? OpenArrayIntrinsic(Intrinsic intrinsic, SyntaxNode call, ExpressionSyntax argument)
    {
        if (OpenParameter(argument) is not var (_, high)) return null;
        var resultType = Lower(TypeOf((ExpressionSyntax)call), call);
        return intrinsic switch
        {
            Intrinsic.High => Coerce(high, HType.I32, resultType, call),
            Intrinsic.Length => Coerce(new Binary(BinaryOp.Add, high, Int(1)), HType.I32, resultType, call),
            Intrinsic.Low => ConstantValue(0L, resultType, call),
            _ => null,
        };
    }

    /// <summary>
    /// SizeOf of an open array parameter, value, const, var or out (its routine's own or, in a routine nested in it, the
    /// one its frame holds, OpenParameter): its elements' size in bytes, Length times the element type's size (Pascal's,
    /// Symbols\TypeLayout.cs; HNIR's SizeOf of a template's element of a type parameter), 0 for an empty array, an Integer,
    /// as dcc64 37.0 gives it (its probes; TO-DO-PAS "Native Pascal: SizeOf of an Open Array Parameter, as dcc64"). Null for
    /// another argument.
    /// </summary>
    Expr? OpenArraySize(ExpressionSyntax argument, SyntaxNode call)
    {
        if (OpenParameter(argument) is not var (_, high) || TypeOf(argument) is not { } type) return null;
        Expr size = TypeRelations.Root(type).ElementType is { Size: { } known } ? Int((int)known) : new H.Convert(new SizeOf(OpenElement(type, call)), HType.I32);
        return Coerce(new Binary(BinaryOp.Mul, new Binary(BinaryOp.Add, high, Int(1)), size), HType.I32, Lower(TypeOf((ExpressionSyntax)call), call), call);
    }

    /// <summary>
    /// A[I] of an open array parameter. Under {$R+} an index above High, the two compared as unsigned 64-bit numbers, fails
    /// as an index out of range, as dcc64 37.0's check (its probes; TO-DO-PAS "Native Pascal: An Open Array's Index Checked
    /// Under {$R+}, as dcc64"): a negative index too, and an Int64's beyond 32 bits, but none of an empty array's, whose High
    /// -1 is the greatest. A constant index is checked where it is reached; under {$R-} the element is unchecked.
    /// </summary>
    Expr OpenIndex(IndexExpressionSyntax index)
    {
        if (index.Indexes.Count != 1 || OpenParameter(index.Expression) is not var (elements, high)) return Refused(index, "this index");
        var position = index.Indexes[0];
        var offset = Coerce(LowerExpression(position), TypeOf(position), HType.I64, position);
        if (RangeChecks(position))
        {
            var kept = new LocalRef(Temporary("index", HType.I64));
            var outside = new Binary(BinaryOp.Gt, new H.Convert(kept, HType.U64), new H.Convert(new H.Convert(high, HType.I64), HType.U64));
            offset = new Sequence([new Assign(kept, offset)], new Conditional(outside, RangeFailing(HType.I64), kept));
        }
        return new Deref(new Binary(BinaryOp.Add, elements, offset)) { Span = SpanOf(index) };
    }

    /// <summary>
    /// A value open array parameter's elements copied on entry: a new array the routine keeps, its address the parameter's,
    /// released with the parameters the routine copies (Lowerer.ManagedRecords.cs' CopiedParametersRelease).
    /// </summary>
    void CopyOpenArray(ParameterSymbol parameter, string name, string high, ImmutableArray<Stmt>.Builder into)
    {
        var element = OpenElement(parameter.Type!, parameter.Declaration);
        var copy = Temporary("copy", new ArrayType(element));
        current.OpenArrayCopies[parameter] = (copy, new ArrayType(element));
        // A record's elements whose fields dcc64 releases from the last ended so (Lowerer.ManagedArrays.cs).
        FinalizedElement(TypeRelations.Root(parameter.Type!).ElementType, element, parameter.Declaration);
        Expr elements = new ParamRef(name), last = new ParamRef(high), i = new LocalRef(Temporary("i", HType.I32));
        into.Add(new If(new Binary(BinaryOp.Ge, last, Int(0)), H.Block.Of(
            new Assign(new LocalRef(copy), new NewArray(element, new Binary(BinaryOp.Add, last, Int(1)))),
            new Assign(i, Int(0)),
            new While(new Binary(BinaryOp.Le, i, last), H.Block.Of(
                new Assign(new ArrayElement(new LocalRef(copy), i), new Deref(new Binary(BinaryOp.Add, elements, new H.Convert(i, HType.I64)))),
                new Assign(i, new Binary(BinaryOp.Add, i, Int(1))))),
            new Assign(elements, new H.AddressOf(new ArrayElement(new LocalRef(copy), Int(0))))), null));
    }

    /// <summary>
    /// A value open array parameter of managed records (custom managed records, records or static arrays holding them) that
    /// the routine names: its own copy, made as dcc64 37.0 makes it (its probes; TO-DO-PAS "Native Pascal: A Value Open Array
    /// Parameter of Custom Managed Records, as dcc64"): a new array of the elements' bits, each element then begun, the first
    /// first (its counted parts made nil, then its records' Initialize, InitializeParts), then each assigned its argument's
    /// element, the first first (Assign, or field by field, AssignValue), so that an operator meets the argument's bits in
    /// what it has not begun. Where an element's Initialize raises, those begun before it are ended, from the last, and the
    /// array left to no one with nothing more of it ended (Lowerer.Arrays.cs' Dropped); where an Assign raises, the array is
    /// left so, nothing of it ended. Its first element's address is the parameter's, and that of the frame of the routines
    /// nested in it that use it, which the frame was given before (Lowerer.Closures.cs' MakeFrame); it is released with the
    /// parameters the routine copies, its elements finalized from the first (Lowerer.ManagedRecords.cs'
    /// CopiedParametersRelease, <paramref name="release"/>).
    /// </summary>
    void CopyManagedOpenArray(ParameterSymbol parameter, SyntaxNode at, ImmutableArray<Stmt>.Builder into, List<Stmt> release)
    {
        if (!current.TryGetName(parameter, out var name) || !current.TryGetHigh(parameter, out var high)) return;
        var elementType = TypeRelations.Root(parameter.Type!).ElementType!;
        var element = OpenElement(parameter.Type!, parameter.Declaration);
        var arrayType = new ArrayType(element);
        var copy = new LocalRef(Temporary("copy", arrayType));
        current.OpenArrayCopies[parameter] = (copy.Name, arrayType);
        FinalizedElement(elementType, element, parameter.Declaration);
        Expr elements = new ParamRef(name), last = new ParamRef(high);
        var i = new LocalRef(Temporary("i", HType.I32));
        var j = new LocalRef(Temporary("j", HType.I32));
        var done = new LocalRef(Temporary("done", HType.Bool));
        Expr Given(Expr index) => new Deref(new Binary(BinaryOp.Add, elements, new H.Convert(index, HType.I64)));
        var begin = ImmutableArray.CreateBuilder<Stmt>();
        begin.Add(MoveBits(new H.AddressOf(Given(i)), new H.AddressOf(new ArrayElement(copy, i)), element, at));
        InitializeParts(new ArrayElement(copy, i), elementType, at, begin);
        begin.Add(new Assign(i, new Binary(BinaryOp.Add, i, Int(1))));
        var ended = new List<Stmt>();
        FinalizeValue(new ArrayElement(copy, j), elementType, at, ended);
        ended.Add(new Assign(j, new Binary(BinaryOp.Sub, j, Int(1))));
        var assign = ImmutableArray.CreateBuilder<Stmt>();
        AssignValue(new ArrayElement(copy, i), Given(i), elementType, at, assign);
        assign.Add(new Assign(i, new Binary(BinaryOp.Add, i, Int(1))));
        usesFinally = true;
        var made = ImmutableArray.CreateBuilder<Stmt>();
        made.Add(new Assign(copy, new NewArray(element, new Binary(BinaryOp.Add, last, Int(1)))));
        made.Add(new Assign(done, new Const(false, HType.Bool)));
        made.Add(new Try(H.Block.Of(new Assign(i, Int(0)), new While(new Binary(BinaryOp.Le, i, last), new H.Block(begin.ToImmutable())),
            new Assign(done, new Const(true, HType.Bool))), [],
            H.Block.Of(new If(new Unary(UnaryOp.Not, done), H.Block.Of(new Assign(j, new Binary(BinaryOp.Sub, i, Int(1))),
                new While(new Binary(BinaryOp.Ge, j, Int(0)), new H.Block([.. ended])), Dropped(copy)), null))));
        made.Add(new Assign(done, new Const(false, HType.Bool)));
        made.Add(new Try(H.Block.Of(new Assign(i, Int(0)), new While(new Binary(BinaryOp.Le, i, last), new H.Block(assign.ToImmutable())),
            new Assign(done, new Const(true, HType.Bool))), [],
            H.Block.Of(new If(new Unary(UnaryOp.Not, done), H.Block.Of(Dropped(copy)), null))));
        made.Add(new Assign(elements, new H.AddressOf(new ArrayElement(copy, Int(0)))));
        if (current.FrameLocal is { } frame && current.Owner is { FrameClass: { } frameClass } owner && owner.Fields.TryGetValue(parameter, out var field))
            made.Add(new Assign(new FieldRef(new LocalRef(frame), frameClass, field), elements));
        into.Add(new If(new Binary(BinaryOp.Ge, last, Int(0)), new H.Block(made.ToImmutable()), null) { Span = SpanOf(at) });
        release.Add(new Assign(copy, new Default(arrayType)) { Span = SpanOf(at) });
    }

    /// <summary>
    /// Whether a routine's syntax (a routine nested in it among it) names a value open array parameter but as the one
    /// argument of Length, High, Low or SizeOf, which read its High alone, or where the name is folded away (SizeOf(A[0]),
    /// Length(A[0].Arr) of a static array field; Lowerer.InterfaceParameters.cs' FoldedAway): where dcc64 37.0 copies the
    /// array (its probes; TO-DO-PAS "Native Pascal: A Value Open Array Parameter of Custom Managed Records, as dcc64",
    /// "Native Pascal: SizeOf of an Open Array Parameter, as dcc64"), as NamesParameter tells for another parameter.
    /// </summary>
    bool NamesOpenArray(SyntaxNode body, ParameterSymbol parameter)
    {
        foreach (var node in body.DescendantNodes<SyntaxNode>())
            switch (node)
            {
                case InheritedExpressionSyntax:
                    return true;
                case IdentifierNameSyntax name when name.FirstAncestorOrSelf<ParameterSyntax>() is null
                    && (ReferenceEquals(SymbolAt(name), parameter) || ReferenceEquals(compilation.GetSymbol(name), parameter)) && !AsksHigh(name)
                    && !FoldedAway(name):
                    return true;
            }
        return false;
    }

    /// <summary>Whether a name is the one argument of Length, High, Low or SizeOf.</summary>
    bool AsksHigh(IdentifierNameSyntax name) =>
        name.FirstAncestorOrSelf<InvocationExpressionSyntax>() is { Arguments.Arguments: [var only] } call && ReferenceEquals(only.Expression, name)
        && SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Length or Intrinsic.High or Intrinsic.Low or Intrinsic.SizeOf };
}
