// Static arrays (TO-DO-PAS "Native Pascal: Strings, Arrays and Sets"): a value, copied when assigned or passed by value, as
// an HNIR struct of its elements laid out as Delphi lays them out. Its dimensions, nested arrays' too, are flattened: the
// struct holds every element of the innermost type, in a fixed-size buffer where that is a primitive type, else as one
// field each, or more than 4096 in parts of up to 4096 each, nested where there are more than 4096 parts. A[I, J] is the element (I - Low) * the row's count + (J - Low) after the first, through a
// pointer; A[I] alone is the row, a struct of its own laid out alike. A typed constant or an initialized variable of an array
// of numbers, Booleans or characters, each element a constant, is a global of its constant bytes (HNIR's Global.Data), which
// the image holds (ArrayData); one of another array type is set by $init, which the program runs before its main block (HNIR's
// Initializers), element by element, an array of numbers among its parts (a record's field) by copying its bytes from a
// string constant at once.
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The most fields an array's struct of a type that is not primitive has: its elements, or its parts' structs.</summary>
    const int MostFields = 4096;

    /// <summary>The arrays' structs made of parts, each a struct of up to MostFields elements or parts (ArrayStruct).</summary>
    readonly HashSet<string> partedArrays = new(StringComparer.Ordinal);

    readonly Dictionary<string, StructDef> structs = new(StringComparer.Ordinal);
    /// <summary>The globals $init sets (LowerInitializers), with the substitution an instance's typed constant's value is lowered with, null for the others.</summary>
    readonly List<(string Global, TypeSymbol Type, ExpressionSyntax Value, Specialization? Within)> initializers = [];

    /// <summary>A static array's dimensions, its nested arrays' after its own, each by its low bound and count; and the innermost element type.</summary>
    static (List<(long Low, long Count)> Dimensions, TypeSymbol? Element) Shape(TypeSymbol type)
    {
        var dimensions = new List<(long Low, long Count)>();
        TypeSymbol? element = type;
        var root = TypeRelations.Root(type);
        while (root.TypeKind == TypeKind.Array)
        {
            foreach (var index in root.IndexTypes)
            {
                if (index.Low is not { } low || index.High is not { } high) return (dimensions, null);
                dimensions.Add(((long)low, (long)(high - low + 1)));
            }
            element = root.ElementType;
            if (element is null) return (dimensions, null);
            root = TypeRelations.Root(element);
        }
        return (dimensions, element);
    }

    /// <summary>The struct of a static array type's elements.</summary>
    HType StaticArrayType(TypeSymbol type, SyntaxNode? at)
    {
        var (dimensions, element) = Shape(type);
        long count = 1;
        foreach (var (_, length) in dimensions) count *= length;
        if (element is null || count <= 0 || count > int.MaxValue)
        {
            Refuse(at, "the type " + TypeRelations.DisplayName(type));
            return HType.I32;
        }
        var lowered = ArrayStruct(Lower(element, at), count);
        // A static array of managed records' struct names its value hooks (Lowerer.ManagedRecords.cs), one of parts too, whose
        // elements they reach in a loop (EachElement).
        if (IsManaged(type)) ValueHooks(type, lowered, at);
        return lowered;
    }

    /// <summary>
    /// The struct of Count elements of an HNIR type, contiguous as Delphi lays them out: a primitive's in a fixed-size
    /// buffer; another type's one field each, or, of more than MostFields, parts of MostFields to a power each (the last of
    /// what is left), the structs of their elements (TO-DO-PAS "Native Pascal: The Refusal Table's Small Constructs").
    /// </summary>
    StructType ArrayStruct(HType inner, long count)
    {
        var name = $"array[{count}] of {inner}";
        if (structs.ContainsKey(name)) return new StructType(name);
        // Each a fixed-length array to the platform (HNIR's StructDef.FixedArray), a long one's parts too, so that a call's result
        // of one goes through a temporary of its statement, then the type's assignment, whatever its target, as dcc64 37.0 gives a
        // static array's result (Documents/architecture/strings-and-lifetime-v1-draft.md, section 9.3).
        if (inner is PrimitiveType) structs[name] = new StructDef(name, [new Field("items", new FixedBufferType(inner, (int)count))]) { FixedArray = true };
        else if (count <= MostFields) structs[name] = new StructDef(name, [.. Enumerable.Range(0, (int)count).Select(i => new Field("e" + i, inner))]) { FixedArray = true };
        else
        {
            long part = MostFields;
            while ((count + part - 1) / part > MostFields) part *= MostFields;
            var fields = new List<Field>();
            for (long done = 0; done < count; done += part)
                fields.Add(new Field("p" + fields.Count, ArrayStruct(inner, Math.Min(part, count - done))));
            structs[name] = new StructDef(name, [.. fields]) { FixedArray = true };
            partedArrays.Add(name);
        }
        return new StructType(name);
    }

    /// <summary>The address of a static array's first element of its innermost type: in an array of parts, its first part's first.</summary>
    Expr FirstElement(Expr place, StructType type)
    {
        var first = structs[type.Name].Fields[0];
        Expr field = new FieldRef(place, type.Name, first.Name);
        while (partedArrays.Contains(type.Name))
        {
            type = (StructType)first.Type;
            first = structs[type.Name].Fields[0];
            field = new FieldRef(field, type.Name, first.Name);
        }
        return new H.AddressOf(field);
    }

    /// <summary>Whether an expression is a place, whose address can be taken.</summary>
    bool IsPlace(ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => IsPlace(parenthesized.Expression),
        IdentifierNameSyntax or MemberAccessExpressionSyntax => SymbolOf(expression) switch
        {
            VariableSymbol or ParameterSymbol or ConstantSymbol { IsTyped: true } => true,
            // A function's name that begins an assignment's target, its Result (Lowerer.Places.cs).
            RoutineSymbol => IsResultBeginningTarget(expression),
            // A record's field is a place where the record is, or where a pointer points (P.X); X in a method is Self's.
            FieldSymbol field => field.IsClassVar || expression is not MemberAccessExpressionSyntax member || SymbolOf(member.Expression) is TypeSymbol
                || IsPlace(member.Expression) || TypeOf(member.Expression) is { } instance && TypeRelations.Root(instance).TypeKind is TypeKind.Pointer or TypeKind.Class,
            // A property a field reads, where @ takes the address of a part of it (@C.SA[1], @C.R.A[2]; Lowerer.Places.cs'
            // AddressOf): the field, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @ of an Element of a Static Array Property").
            PropertySymbol { Reader: FieldSymbol read, IndexSpecifier: null, Parameters.Count: 0 } when addressingParts => read.IsClassVar
                || expression is not MemberAccessExpressionSyntax owner || SymbolOf(owner.Expression) is TypeSymbol || IsPlace(owner.Expression)
                || TypeOf(owner.Expression) is { } holder && TypeRelations.Root(holder).TypeKind is TypeKind.Pointer or TypeKind.Class,
            _ => false,
        },
        DereferenceExpressionSyntax => true,
        // TVarData(V) of a variant; WordRec(W) of a place of a record's or an ordinal's size, TWMKey(M) of a TMessage
        // (Lowerer.RecordTypecasts.cs); T(X) of an untyped parameter and T(Ptr^) of an untyped pointer (Lowerer.Places.cs);
        // TPtrRec(S) of a string whose field an assignment writes, its bits' temporary (Lowerer.ReferenceBits.cs).
        InvocationExpressionSyntax cast => SameTypecast(cast) is not null || IsRecordOrdinalPlace(cast) || IsUntypedTypecast(cast) || UntypedDereference(cast) is not null
            || bitsPlaces.ContainsKey(cast),
        // An open array parameter's element too (Lowerer.OpenArrays.cs' OpenIndex), whose field an assignment writes in place
        // (A[I].X := 1; TO-DO-PAS "Native Pascal: A Value Open Array Parameter of Custom Managed Records, as dcc64").
        IndexExpressionSyntax index => TypeOf(index.Expression) is { } indexed
            && (TypeRelations.Root(indexed).TypeKind is TypeKind.Array or TypeKind.DynamicArray or TypeKind.Pointer || IsOpenArray(indexed)),
        _ => false,
    };

    /// <summary>
    /// A[I, J…] of a static array: its element, or the row that fewer indexes leave, through the first element's address;
    /// P[I, J…] of a pointer to a static array is P^[I, J…] (TO-DO-PAS "Native Pascal: A Pointer to an Array Indexed as the
    /// Array").
    /// </summary>
    Expr StaticIndex(IndexExpressionSyntax index)
    {
        var pointed = TypeRelations.IndexedArray(TypeOf(index.Expression));
        var arrayType = pointed ?? TypeOf(index.Expression)!;
        var (dimensions, _) = Shape(arrayType);
        if (Lower(arrayType, index) is not StructType type) return Refused(index, "this index");
        if (index.Indexes.Count > dimensions.Count) return Refused(index, "an index of an array's element in the array's brackets");
        Expr first;
        if (pointed is not null) first = FirstElement(new Deref(LowerExpression(index.Expression)) { Span = SpanOf(index.Expression) }, type);
        else if (IsPlace(index.Expression)) first = FirstElement(Place(index.Expression), type);
        else
        {
            var kept = Temporary("array", type);
            first = new Sequence([new Assign(new LocalRef(kept), LowerExpression(index.Expression))], FirstElement(new LocalRef(kept), type));
        }
        long stride = 1;
        foreach (var (_, count) in dimensions) stride *= count;
        Expr? offset = null;
        for (int i = 0; i < index.Indexes.Count; i++)
        {
            var position = index.Indexes[i];
            stride /= dimensions[i].Count;
            // Checked under {$R+} (Lowerer.Checks.cs).
            Expr term = IndexChecked(new Binary(BinaryOp.Sub, Coerce(LowerExpression(position), TypeOf(position), HType.I64, position), new Const(dimensions[i].Low, HType.I64)),
                dimensions[i].Low, dimensions[i].Count, position);
            if (stride != 1) term = new Binary(BinaryOp.Mul, term, new Const(stride, HType.I64));
            offset = offset is null ? term : new Binary(BinaryOp.Add, offset, term);
        }
        Expr address = new Binary(BinaryOp.Add, first, offset!);
        if (index.Indexes.Count < dimensions.Count) address = new H.Convert(address, new PointerType(Lower(TypeOf(index), index)));
        return new Deref(address) { Span = SpanOf(index) };
    }

    /// <summary>The syntax of a global's or a typed constant's initial value, null for none.</summary>
    static ExpressionSyntax? InitialSyntax(Symbol symbol) => symbol.Declaration switch
    {
        ConstDeclarationSyntax constant => constant.Value,
        VarDeclarationSyntax { InitializerToken.Text: "=", Initializer: { } initializer } => initializer,
        _ => null,
    };

    FunctionContext? initContext;
    readonly ImmutableArray<Stmt>.Builder initStatements = ImmutableArray.CreateBuilder<Stmt>();
    int initialized;

    /// <summary>Whether globals named since the last call still need their initial values set.</summary>
    bool InitializersPending => initialized < initializers.Count;

    /// <summary>
    /// The initial values of the globals named since the last call, into $init; an instance's typed constant's lowered with the
    /// instance's substitution (Lowerer.GenericTypedConstants.cs).
    /// </summary>
    void LowerInitializers()
    {
        current = initContext ??= new FunctionContext(null);
        for (; initialized < initializers.Count; initialized++)
        {
            var (global, type, value, within) = initializers[initialized];
            var outer = (template, specialization);
            (template, specialization) = (null, within);
            try
            {
                Initialize(new GlobalRef(global), type, value, initStatements);
            }
            finally
            {
                (template, specialization) = outer;
            }
        }
    }

    /// <summary>
    /// $init: the initial values of the globals of array types, set before the program starts; null if there are none. Never
    /// inlined (TO-DO-PAS "npas: -g and the Unhandled Exception's Frames"): its statements are of the units' files and it is of
    /// none, so inlined into the platform's start its code changes files there, and dbghelp then gives no call inlined into
    /// the start, the main block's among them, for a stack trace's frames (System.SysUtils' FrameNames).
    /// </summary>
    string? FinishInitializers(string name = "$init")
    {
        if (initContext is null) return null;
        functions.Add(new Function(name, FunctionKind.Static, null, [], HType.Void, [.. initContext.Locals], new H.Block(initStatements.ToImmutable())) { NoInline = true });
        return name;
    }

    /// <summary>A place set to an initial value: a static array element by element, a record field by field, anything else assigned.</summary>
    void Initialize(Expr place, TypeSymbol type, ExpressionSyntax value, ImmutableArray<Stmt>.Builder into)
    {
        if (TypeRelations.Root(type).TypeKind == TypeKind.Record && value is RecordConstantSyntax constant)
        {
            InitializeRecord(place, type, constant, into);
            return;
        }
        if (Lower(type, value) is not StructType structType || TypeRelations.Root(type).TypeKind != TypeKind.Array)
        {
            into.Add(new Assign(place, LowerTo(value, type)) { Span = SpanOf(value) });
            return;
        }
        var (dimensions, element) = Shape(type);
        var inner = Lower(element, value);
        // An array of numbers, Booleans or characters, each a constant: its bytes copied over it at once (ConstantBytes).
        if (inner is PrimitiveType && element is not null
            && ConstantBytes(dimensions.Count, dimensions[^1].Count, element, inner, value) is { } bytes)
        {
            usesStrings = true;
            into.Add(new ExprStmt(SystemCall("_Move", new H.Convert(SystemCall("_PCharOf", new Const(bytes.Text, HType.String)), BytePointer),
                new H.Convert(FirstElement(place, structType), BytePointer), ConstantValue(bytes.Count, Lower(SystemType("NativeInt"), value), value))) { Span = SpanOf(value) });
            return;
        }
        var pointer = Temporary("elements", new PointerType(inner));
        into.Add(new Assign(new LocalRef(pointer), FirstElement(place, structType)));
        long next = 0;
        void Fill(ExpressionSyntax item, int dimension)
        {
            if (dimension == dimensions.Count)
            {
                Initialize(new Deref(new Binary(BinaryOp.Add, new LocalRef(pointer), new Const(next++, HType.I64))), element!, item, into);
                return;
            }
            if (dimension == dimensions.Count - 1 && CharArrayUnits(item, element!, dimensions[dimension].Count) is { } units)
            {
                foreach (var character in units)
                    into.Add(new Assign(new Deref(new Binary(BinaryOp.Add, new LocalRef(pointer), new Const(next++, HType.I64))), ConstantValue(character, inner, item)));
                return;
            }
            IReadOnlyList<ExpressionSyntax>? items = item switch
            {
                ArrayConstantSyntax array => array.Elements,
                ParenthesizedExpressionSyntax single => [single.Expression],
                _ => null,
            };
            if (items is null)
            {
                Refuse(item, "this array constant");
                return;
            }
            foreach (var each in items) Fill(each, dimension + 1);
        }
        Fill(value, 0);
    }

    /// <summary>
    /// A static array constant of numbers, Booleans or characters, each element a constant, as a string whose UTF-16 units
    /// hold its bytes, two to a unit, the last padded, and the count of its bytes: $init copies them over the array at once
    /// (TO-DO-PAS "Native Pascal: Transcendental Functions"), where an assignment for each element made a function that LLVM's
    /// optimizer took minutes over for tables of thousands of words. Null where an element is not such a constant, which is
    /// then assigned as before.
    /// </summary>
    (string Text, long Count)? ConstantBytes(int dimensions, long lastCount, TypeSymbol element, HType inner, ExpressionSyntax value)
    {
        if (ConstantData(dimensions, lastCount, element, inner, value) is not { } bytes) return null;
        var units = new char[(bytes.Count + 1) / 2];
        for (int i = 0; i < bytes.Count; i++) units[i / 2] = (char)(units[i / 2] | (bytes[i] << (8 * (i % 2))));
        return (new string(units), bytes.Count);
    }

    /// <summary>
    /// The global of a typed constant or an initialized variable, outside generic bodies, of a static array of numbers, Booleans
    /// or characters whose elements are all constants: its bytes (ConstantData), as many as its struct's buffer takes, which the
    /// global holds as its data (HNIR's Global.Data; Documents/architecture/core-math-library-v1-draft.md, section 5.6), so that
    /// the image holds them and nothing copies them at the start, in a unit's .nlib too, its clients naming its global (TO-DO-PAS
    /// "Native Pascal: Typed Constants of Numbers as Read-Only Data"). Writable, under {$J-} too: dcc64 37.0 places a typed
    /// constant among the initialized variables, in its image's writable data, where a write through a pointer to one changes
    /// it (that task's probes). Null for any other global, which is set as before (GlobalOf, Initialize).
    /// </summary>
    ImmutableArray<byte>? ArrayData(Symbol symbol, TypeSymbol? type, HType lowered)
    {
        if (type is null || lowered is not StructType || symbol is not (ConstantSymbol { IsTyped: true, ValuedByInstance: false } or VariableSymbol { VariableKind: VariableKind.Global })
            || DeclaredInGeneric(symbol) || InitialSyntax(symbol) is not { } value || TypeRelations.Root(type).TypeKind != TypeKind.Array)
            return null;
        var (dimensions, element) = Shape(type);
        if (element is null || dimensions.Count == 0 || Lower(element, value) is not PrimitiveType inner || Global.DataBytes(inner) is not { } size) return null;
        long count = 1;
        foreach (var (_, length) in dimensions) count *= length;
        // Its elements lowered as constants in a function of their own, which nothing keeps: whatever is being lowered gets none of it.
        var outer = current;
        current = new FunctionContext(null);
        try
        {
            return ConstantData(dimensions.Count, dimensions[^1].Count, element, inner, value) is { } bytes && bytes.Count == count * size ? [.. bytes] : null;
        }
        finally
        {
            current = outer;
        }
    }

    /// <summary>Whether a symbol is declared in a generic routine or type, or in a routine or type within one, whose typed constants are each instance's.</summary>
    static bool DeclaredInGeneric(Symbol symbol)
    {
        for (var around = symbol.Container; around is not null and not UnitSymbol; around = around.Container)
            if (around is RoutineSymbol { Arity: > 0 } or TypeSymbol { Arity: > 0 }) return true;
        return false;
    }

    /// <summary>
    /// The bytes of a static array constant of numbers, Booleans or characters, each element a constant, in their order, each
    /// element's of its size, little-endian; null where an element is not such a constant.
    /// </summary>
    List<byte>? ConstantData(int dimensions, long lastCount, TypeSymbol element, HType inner, ExpressionSyntax value)
    {
        if (TypeRelations.Root(element).TypeKind is not (TypeKind.Integer or TypeKind.Boolean or TypeKind.Char or TypeKind.Real or TypeKind.Enumeration or TypeKind.Subrange))
            return null;
        var bytes = new List<byte>();
        bool Add(Expr constant)
        {
            long? bits = constant is not Const { Value: { } known } ? null : known switch
            {
                sbyte v => v, byte v => v, short v => v, ushort v => v, int v => v, uint v => v, long v => v, ulong v => unchecked((long)v),
                char v => v, bool v => v ? 1 : 0, float v => BitConverter.SingleToInt32Bits(v), double v => BitConverter.DoubleToInt64Bits(v),
                _ => null,
            };
            int size = inner == HType.Bool || inner == HType.U8 || inner == HType.I8 ? 1 : inner == HType.U16 || inner == HType.I16 || inner == HType.Char ? 2
                : inner == HType.U32 || inner == HType.I32 || inner == HType.F32 ? 4 : Sized(inner) == HType.U64 || Sized(inner) == HType.I64 || inner == HType.F64 ? 8 : 0;
            if (bits is not { } each || size == 0) return false;
            for (int i = 0; i < size; i++) bytes.Add(unchecked((byte)(each >> (8 * i))));
            return true;
        }
        bool Walk(ExpressionSyntax item, int dimension)
        {
            if (dimension == dimensions)
                return compilation.GetConstantValue(item) is long or ulong or char or double or bool && Add(LowerTo(item, element));
            if (dimension == dimensions - 1 && CharArrayUnits(item, element, lastCount) is { } characters)
            {
                foreach (var character in characters)
                    if (!Add(ConstantValue(character, inner, item))) return false;
                return true;
            }
            IReadOnlyList<ExpressionSyntax>? items = item switch
            {
                ArrayConstantSyntax array => array.Elements,
                ParenthesizedExpressionSyntax single => [single.Expression],
                _ => null,
            };
            if (items is null) return false;
            foreach (var each in items)
                if (!Walk(each, dimension + 1)) return false;
            return true;
        }
        return Walk(value, 0) ? bytes : null;
    }

    /// <summary>
    /// The elements a string or a character constant gives an array of characters, as dcc64 37.0 sets them (TO-DO-PAS "Native
    /// Pascal: A String Constant Assigned to an Array of Char"; Binder.FitsCharArray): its characters, of an array of AnsiChar
    /// their bytes in the ANSI code page ('a€' $61 $80 of code page 1252), an AnsiChar constant's byte as it is, of an array
    /// of Char the character the code page makes of it; then #0 up to <paramref name="count"/>. Null for another value or
    /// another element type.
    /// </summary>
    List<char>? CharArrayUnits(ExpressionSyntax item, TypeSymbol element, long count)
    {
        var value = compilation.GetConstantValue(item);
        if (value is not (string or char) || TypeRelations.Root(element) is not { TypeKind: TypeKind.Char } character) return null;
        bool bytes = character.Size == 1, ansiChar = value is char && TextOf(TypeOf(item)) == Text.AnsiChar;
        var chars = new List<char>();
        foreach (var each in value is char single ? single.ToString() : (string)value)
            chars.Add(ansiChar ? (bytes ? each : Binding.AnsiCodePage.Widen((byte)each))
                : bytes && each >= 0x80 ? (char)Binding.AnsiCodePage.Narrow(each, out _) : each);
        while (chars.Count < count) chars.Add('\0');
        return chars;
    }
}
