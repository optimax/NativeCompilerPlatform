// The lifetime lowering, LNIR's first pass (Plan §8A.4; Documents/architecture/strings-and-lifetime-v1-draft.md,
// sections 3 and 4). A frontend leaves lifetimes implicit; this pass rewrites a verified module so that every retain
// and release is explicit, by the draft's ownership convention, and marks it LifetimesExplicit. The backend lowers
// those operations and decides no ownership itself. The result is HNIR still: the CFG, SSA and cleanup edges of the
// full LNIR come later, under the same rules.
using System.Collections.Immutable;
using NativeCompiler.Hnir;

namespace NativeCompiler.Lnir;

public static class LifetimeLowering
{
    /// <summary>
    /// The module with its lifetimes explicit; one that already has them is returned unchanged. <paramref name="closed"/>: every call
    /// of the module's functions but the platform's is in the module (an executable, or a DLL any program loads, which joins the core;
    /// not the core's DLL, a library's or a program linked against them), so that callers may hand arguments over (HandedOver).
    /// </summary>
    public static Module Lower(Module module, bool closed = false)
    {
        if (module.LifetimesExplicit) return module;
        var context = new ModuleContext(module, closed);
        return module with
        {
            Functions = [.. module.Functions.Select(f => new FunctionLowering(context, f).Lower())],
            LifetimesExplicit = true,
        };
    }

    /// <summary>
    /// Whether values of a type are reference counted: strings and arrays, so far (boxes and delegates later). A struct
    /// with counted fields is counted too, field by field, which only its module can say (ModuleContext.IsCounted).
    /// </summary>
    public static bool IsCounted(HType type) => type.IsCounted;
}

/// <summary>What the expressions of every function need to know: field, global and function types.</summary>
sealed class ModuleContext(Module module, bool closed = false)
{
    public readonly Dictionary<string, ClassDef> Classes = module.Classes.ToDictionary(c => c.Name, StringComparer.Ordinal);
    public readonly Dictionary<string, StructDef> Structs = module.Structs.ToDictionary(s => s.Name, StringComparer.Ordinal);
    public readonly Dictionary<string, InterfaceDef> Interfaces = module.Interfaces.ToDictionary(i => i.Name, StringComparer.Ordinal);
    public readonly Dictionary<string, HType> Globals = module.Globals.ToDictionary(g => g.Name, g => g.Type, StringComparer.Ordinal);
    public readonly Dictionary<string, Function> Functions = module.Functions.ToDictionary(f => f.Name, StringComparer.Ordinal);
    Borrowing? _borrowing;
    Addresses? _addresses;
    Dictionary<string, ulong>? _handedOver;
    readonly Dictionary<HType, bool> _quiet = [];

    /// <summary>What the module's functions may write, for the reads without a retain (Borrowing): summarized once, when first asked.</summary>
    public Borrowing Borrowing => _borrowing ??= new Borrowing(this, module);

    /// <summary>
    /// Where the addresses of the module's counted parameters may be written through (Addresses), its pointer fields followed only in a
    /// closed module (LifetimeLowering.Lower): found once, when first asked.
    /// </summary>
    public Addresses Addresses => _addresses ??= new Addresses(this, module, closed);

    /// <summary>
    /// The by-value parameters of a function, a bit each by index, whose arguments its callers hand over, owned (HandedOver; the LNIR
    /// implementation.md, "Parameters handed over"); none but in a closed module (LifetimeLowering.Lower). Found once, when first asked.
    /// </summary>
    public ulong Consumed(string function) =>
        closed && (_handedOver ??= HandedOver.Parameters(this, module)).TryGetValue(function, out var handed) ? handed : 0;

    /// <summary>
    /// Whether a counted value may be moved at its last use (LastUses): its end runs no code, so a move changes no more than when it
    /// is freed. A string, an array of such values or of values that are not counted, a struct or nullable of them without a
    /// finalizer. An object slot's, an interface's or a counted class's reference may hold an object whose last release runs code (a
    /// destructor, a struct's finalizer, a self-counting object's release), whose moment a move would change; so may a delegate's
    /// target, a closure that holds such a reference (a Pascal anonymous method's frame holding an interface, whose destructor dcc64
    /// runs at the routine's end: TO-DO "LNIR: Pascal's AnonymousMethods and SupportsObjects Against main's Lifetime Changes"). Nor a
    /// struct the backend copies in memory (InMemory), whose move costs code that grows with its fields and saves nothing.
    /// </summary>
    public bool Movable(HType type) => IsCounted(type) && EndsQuietly(type) && !InMemory(type);

    /// <summary>The size beyond which the backend copies, clears, retains and releases a struct in memory: its LargeStructBytes.</summary>
    const long LargeStructBytes = 256;

    readonly Dictionary<string, (long Size, long Alignment)> _layouts = new(StringComparer.Ordinal);

    /// <summary>
    /// Whether the backend handles a struct in memory, beyond LargeStructBytes as it lays the struct out (the LLVM implementation.md,
    /// "Large structs"; TO-DO "LNIR: A Large Struct Moved at Its Last Use Without a Copy That Grows the Code"). Such a struct is not
    /// moved at its last use: the move's result local is a slot only llvm.memcpy writes and reads, which LLVM's SROA makes a value of
    /// the whole struct at -O2, copied field by field (a struct of 4,096 strings boxed and stored into a dictionary grew the code by
    /// 100 KB); and its variable's release where the function ends walks its counted fields in memory, cleared or not, where a small
    /// struct's cleared value folds away, so the move would trade the retain's walk for a copy and a clear.
    /// </summary>
    public bool InMemory(HType type) => type is StructType && Layout(type).Size > LargeStructBytes;

    /// <summary>A value's bytes and alignment as the backend lays it out: LLVM's natural layout of its type on x64 (Backend.LlvmType).</summary>
    (long Size, long Alignment) Layout(HType type)
    {
        switch (type)
        {
            case PrimitiveType p:
            {
                long bytes = p.Kind switch
                {
                    PrimitiveKind.Bool or PrimitiveKind.I8 or PrimitiveKind.U8 => 1,
                    PrimitiveKind.Char or PrimitiveKind.I16 or PrimitiveKind.U16 => 2,
                    PrimitiveKind.I32 or PrimitiveKind.U32 or PrimitiveKind.F32 => 4,
                    _ => 8,
                };
                return (bytes, bytes);
            }
            case EnumType e:
                return Layout(e.Underlying);
            case VectorType v:
                return (v.Bits / 8, v.Bits / 8);
            case FixedBufferType f:
            {
                var (size, alignment) = Layout(f.Element);
                return (size * f.Length, alignment);
            }
            case NullableType n:
            {
                var (size, alignment) = Layout(n.Value);
                return (Aligned(size + 1, alignment), alignment);
            }
            // An interface's reference is the object and its dispatch table; a COM interface's, the COM object's pointer.
            case InterfaceType i:
                return Interfaces.TryGetValue(i.Name, out var com) && com.ComId is not null ? (8, 8) : (16, 8);
            case StructType s:
            {
                if (_layouts.TryGetValue(s.Name, out var known)) return known;
                long offset = 0, alignment = 1;
                if (Structs.TryGetValue(s.Name, out var definition))
                    foreach (var field in definition.Fields)
                    {
                        var (size, fieldAlignment) = Layout(field.Type);
                        offset = Aligned(offset, fieldAlignment) + size;
                        alignment = Math.Max(alignment, fieldAlignment);
                    }
                return _layouts[s.Name] = (Aligned(offset, alignment), alignment);
            }
            default:
                // A string, an array, an object, a class's, a delegate's or a pointer: an address.
                return (8, 8);
        }
    }

    static long Aligned(long offset, long alignment) => (offset + alignment - 1) / alignment * alignment;

    bool EndsQuietly(HType type)
    {
        switch (type)
        {
            case StringType or PrimitiveType or EnumType or PointerType or VectorType or FixedBufferType or NullType or VoidType or ClassHandleType:
                return true;
            case DelegateType:
                return false;
            case ClassType or InterfaceType:
                return !IsCounted(type);
            case ArrayType or StructType or NullableType:
            {
                if (_quiet.TryGetValue(type, out var known)) return known;
                // A struct reached again through its own arrays is taken as not quiet: never wrongly quiet.
                _quiet[type] = false;
                var quiet = type switch
                {
                    ArrayType a => EndsQuietly(a.Element),
                    NullableType n => EndsQuietly(n.Value),
                    StructType s => Structs.TryGetValue(s.Name, out var definition) && definition.Finalizer is null && definition.Fields.All(f => EndsQuietly(f.Type)),
                    _ => false,
                };
                _quiet[type] = quiet;
                return quiet;
            }
            default:
                return false;
        }
    }

    /// <summary>
    /// A counted type: a string or an array, or a struct with a counted field, directly or in a struct field. Retaining
    /// or releasing such a struct retains or releases each counted field (NC-004's copy and finalize). A counted
    /// interface's references are counted too: arrays implement it (Documents/architecture/enumerables-v1-draft.md).
    /// A nullable of a counted struct is counted as its value is (TO-DO "M6: Binder: ImmutableArray"). So is a counted
    /// class's reference (C#'s tasks; TO-DO "Async and Await", the user's answer (b) to question 1).
    /// </summary>
    public bool IsCounted(HType type) => type switch
    {
        StructType s when Structs.TryGetValue(s.Name, out var definition) => definition.Fields.Any(f => IsCounted(f.Type)),
        NullableType n => IsCounted(n.Value),
        // A COM interface's references are counted by its AddRef and Release (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal").
        InterfaceType i => Interfaces.TryGetValue(i.Name, out var definition) && (definition.Counted || definition.ComId is not null),
        ClassType c => Classes.TryGetValue(c.Name, out var definition) && definition.Counted,
        _ => LifetimeLowering.IsCounted(type),
    };

    /// <summary>
    /// Whether an interface's references may be counted by their objects' own retain and release (InterfaceDef.Retain and Release: Pascal's
    /// IInterface and its kin), as the tables of a class that is not counted count them; the object slot counts no class object, so such a
    /// reference converted to object is retained and released as the interface's (FunctionLowering.Lower).
    /// </summary>
    public bool CountsItself(HType type) => type is InterfaceType i && Interfaces.TryGetValue(i.Name, out var definition)
        && definition.Counted && definition.Retain is not null && definition.Release is not null;

    /// <summary>
    /// A conversion of a COM reference to a COM interface that is neither its own nor a base of it nor one of IUnknown's ID, which
    /// every COM reference is (InterfaceDef.IsUnknown; TO-DO-PAS "Platform: A Class or a COM Reference Converted to COM's IUnknown
    /// Without a Query"): QueryInterface's new reference, which the caller owns (InterfaceDef.ComId).
    /// </summary>
    public bool IsQuery(HType from, HType to) => from is InterfaceType source && to is InterfaceType target && source.Name != target.Name
        && Interfaces.TryGetValue(source.Name, out var definition) && definition.ComId is not null
        && Interfaces.TryGetValue(target.Name, out var wanted) && wanted.ComId is not null && !wanted.IsUnknown && !ComBases(definition).Contains(target.Name);

    /// <summary>
    /// A conversion of a COM reference to a counted interface of the platform's (TO-DO-PAS "Platform: Atomic Exchange of a COM
    /// Reference and a COM Reference Moved Into a Counted Interface"): the reference's count moved into the one it gives, the
    /// source the conversion's own, released by it where it gives null (an object not the program's, or one whose class does
    /// not implement the interface).
    /// </summary>
    public bool MovesComCount(HType from, HType to) => from is InterfaceType source && to is InterfaceType target
        && Interfaces.TryGetValue(source.Name, out var definition) && definition.ComId is not null
        && Interfaces.TryGetValue(target.Name, out var wanted) && wanted.ComId is null && wanted.Counted;

    /// <summary>A COM interface's bases, nearest first: each has at most one.</summary>
    IEnumerable<string> ComBases(InterfaceDef definition)
    {
        for (var d = definition; d.Bases is [var b] && Interfaces.TryGetValue(b.Name, out var next); d = next) yield return b.Name;
    }

    /// <summary>
    /// A Free of an object slot whose operand is a class's reference that is not counted, or an interface's that is not COM's, converted to
    /// object (a type parameter's value, which the specialization pass converts so; TO-DO "Native C#: Object.Free of a Pascal Object Held as
    /// object or a Type Parameter"): that reference, freed as its own type's Free frees it; null for any other Free.
    /// </summary>
    public Expr? FreedThrough(Free free, Typing types) =>
        free.Instance is Hnir.Convert { To: ObjectType } cv && types.TypeOf(cv.Value) is var from
        && (from is ClassType && !IsCounted(from) || from is InterfaceType i && Interfaces.TryGetValue(i.Name, out var definition) && definition.ComId is null) ? cv.Value : null;

    /// <summary>
    /// Whether a Free takes its operand over: one of an object slot that is not freed through its own type (FreedThrough). It frees a class
    /// object and releases a counted value, so its operand is owned, and an owned variable's value is taken and the variable cleared
    /// (FunctionLowering.Taken), so that no release of the slot reads a class object freed (the root implementation.md's trap "An object
    /// slot must not outlive the class object in it").
    /// </summary>
    public bool TakesFreed(Free free, Typing types) => types.TypeOf(free.Instance) is ObjectType && FreedThrough(free, types) is null;

    public HType FieldType(string className, string field)
    {
        if (Structs.TryGetValue(className, out var structDef)) return structDef.Fields.First(f => f.Name == field).Type;
        for (string? c = className; c is not null && Classes.TryGetValue(c, out var definition); c = definition.Base)
            if (definition.Fields.FirstOrDefault(f => f.Name == field) is { } found) return found.Type;
        throw new InvalidOperationException($"class '{className}' has no field '{field}' (the module was not verified)");
    }
}

/// <summary>
/// The types of a function's expressions, as the verifier types them, by its variables' (its own and the lowering's temporaries,
/// which it adds as it makes them) and its result's, ResultPlace's type: what the lowering and the walk of a function's writes
/// (Borrowing) both ask.
/// </summary>
sealed class Typing(ModuleContext module, Dictionary<string, HType> variables, HType? result = null)
{
    public ModuleContext Module => module;

    /// <summary>The type of the first of two operands, or of the second where the first is null: the first typed once, since
    /// typing it twice made a chain of n operands cost 2^n (TO-DO "M6: Binder: DateTime Members").</summary>
    HType TypeOfEither(Expr first, Expr second)
    {
        var type = TypeOf(first);
        return type is NullType ? TypeOf(second) : type;
    }

    public HType TypeOf(Expr e) => e switch
    {
        Const c => c.Type,
        LocalRef l => variables[l.Name],
        ParamRef p => variables[p.Name],
        FieldRef f => module.FieldType(f.Class, f.Field),
        GlobalRef g => module.Globals[g.Name],
        Call c => module.Functions[c.Function].Return,
        VirtualCall vc => module.Functions[vc.Function].Return,
        New n => new ClassType(n.Class),
        CopyOf co => new ClassType(co.Class),
        ClassHandle ch => new ClassHandleType(ch.Class),
        ClassOf cof => TypeOf(cof.Instance) is ClassType instance ? new ClassHandleType(instance.Name) : HType.Void,
        NewThrough nt => TypeOf(nt.Handle) is ClassHandleType handle ? handle.Instance : HType.Void,
        BeginInstance bi => TypeOf(bi.Handle) is ClassHandleType begun ? begun.Instance : HType.Void,
        ClassHandleCall hc => ClassHandleCall.ResultType(hc.Op),
        Binary { Op: BinaryOp.Eq or BinaryOp.Ne or BinaryOp.Lt or BinaryOp.Le or BinaryOp.Gt or BinaryOp.Ge
            or BinaryOp.LogicalAnd or BinaryOp.LogicalOr } => HType.Bool,
        // Two pointers subtracted: a long count of their elements, as the verifier types it.
        Binary { Op: BinaryOp.Sub } b when TypeOf(b.Left) is PointerType && TypeOf(b.Right) is PointerType => HType.I64,
        Binary b => TypeOfEither(b.Left, b.Right),
        Unary u => TypeOf(u.Operand),
        Hnir.Convert cv => cv.To,
        BitCast bc => bc.To,
        SquareRoot sr => TypeOf(sr.Value),
        FusedMultiplyAdd fma => TypeOf(fma.X),
        MultiplyHigh => HType.U64,
        LeadingZeroCount => HType.I32,
        SystemValue sv => sv.Kind switch { SystemValueKind.ProcessorCount => HType.I32, SystemValueKind.ModulePath => HType.String, _ => HType.I64 },
        RegionCall rc => rc.Op is RegionOp.Use or RegionOp.Hold or RegionOp.Release ? HType.Void : HType.I64,
        ElementTypeCall et => ElementTypeCall.ResultType(et.Op),
        ContainsReferences or IsValueType => HType.Bool,
        AddressOf ao => TypeOf(ao.Place) is FixedBufferType buffer ? new PointerType(buffer.Element) : new PointerType(TypeOf(ao.Place)),
        Deref d => TypeOf(d.Pointer) is PointerType pointer ? pointer.Element : HType.Void,
        StackAlloc sa => new PointerType(sa.Element),
        SizeOf or FieldOffset => HType.I32,
        MakeVector mv => mv.Type,
        VectorElement ve => TypeOf(ve.Vector) is VectorType vector ? vector.Element : HType.Void,
        IsInstance => HType.Bool,
        Conditional cd => TypeOfEither(cd.Then, cd.Else),
        Sequence sq => TypeOf(sq.Value),
        Default d => d.Type,
        StringLength or LiveObjects or IdentityHash => HType.I32,
        TypeNameOf or TypeName => HType.String,
        Box => HType.Object,
        MakeDelegate md => md.Type,
        Invoke iv => TypeOf(iv.Delegate) is DelegateType d ? d.Return : HType.Void,
        CombineDelegates cd => TypeOf(cd.Left) is DelegateType left ? left : TypeOf(cd.Right),
        DelegatesEqual => HType.Bool,
        DelegateCode or DelegateTarget or FunctionCode => new PointerType(HType.Void),
        DelegateOf dof => dof.Type,
        RemoveDelegate rd => TypeOf(rd.Source) is DelegateType source ? source : TypeOf(rd.Value),
        ThrowExpression te => te.Type,
        MakeNullable mn => new NullableType(TypeOf(mn.Value)),
        HasValue => HType.Bool,
        ValueOf vo => TypeOf(vo.Nullable) is NullableType n ? n.Value : HType.Void,
        Unbox ub => ub.Type,
        TypeTest => HType.Bool,
        StringChar => HType.Char,
        StringOf => HType.String,
        UniqueString => new PointerType(HType.Char),
        Retain r => TypeOf(r.Value),
        Take tk => TypeOf(tk.Place),
        // Results with value hooks given by the caller (the lifetime draft's section 9): the result's place, and a call given its storage.
        ResultPlace => result ?? HType.Void,
        GivenCall => HType.Void,
        ArrayElement ae => TypeOf(ae.Array) is ArrayType a ? a.Value : HType.Void,
        ArrayLength => HType.I32,
        NewArray na => new ArrayType(na.Element),
        ArrayIsUnique => HType.Bool,
        ResizeArray => HType.Void,
        Atomic { Op: AtomicOp.Write or AtomicOp.Fence } => HType.Void,
        Atomic at => TypeOf(at.Place!),
        FunctionAddress => new PointerType(HType.Void),
        _ => HType.Void,
    };
}

/// <summary>
/// One function. Owned slots (counted locals, counted parameters the function assigns, and owned temporaries) are
/// released by a finally around the body, so every exit releases them: each return, the end, and an exception.
/// </summary>
sealed class FunctionLowering(ModuleContext module, Function function)
{
    enum Ownership { Borrowed, Owned }

    readonly Dictionary<string, HType> _variables = function.Parameters.Select(p => (p.Name, p.Type))
        .Concat(function.Locals.Select(l => (l.Name, l.Type))).ToDictionary(v => v.Name, v => v.Type, StringComparer.Ordinal);
    readonly List<Local> _added = [];
    readonly List<string> _ownedTemporaries = [];
    // The owned temporaries of the full expression being lowered, released when it has been evaluated.
    List<string> _pending = [];
    // Whether a catch clause's filter is being lowered (Filter, Stale).
    bool _inFilter;
    int _next;
    // Temporaries shared by the statements that do not overlap and by the branches of a ?: (Shared, Branches): the owned ones
    // each use takes, in order (a try's catch clauses release those of its body); the owned ones free, and those released since
    // the statement at the top began, free once it ends; the results free and those in use; the owned ones a finally block may
    // not take; and how deep in an expression's sequences the statement being lowered is.
    readonly List<string> _ownedUses = [];
    readonly List<string> _freeOwned = [];
    readonly List<string> _releasedOwned = [];
    readonly List<string> _freeResults = [];
    readonly List<string> _resultsInUse = [];
    HashSet<string> _hiddenOwned = new(StringComparer.Ordinal);
    int _inExpression;
    // The types of the expressions (Typing); and for the reads without a retain (Borrowing), the function's variables as the walk of
    // writes needs them, and the variables a call it cannot see may write (Exposed).
    Typing? _types;
    Scope? _scope;
    HashSet<string>? _exposed;
    Typing Types => _types ??= new(module, _variables, function.Return);
    Scope Scope => _scope ??= new(function, Types);
    // The owned variables a use that takes ownership may move at its last use (Own), and those reads, found when first asked (LastUses).
    readonly HashSet<string> _movable = new(StringComparer.Ordinal);
    // The parameters the function owns (those it assigns, those its callers hand over), whose value a Free of an object slot takes (Taken).
    readonly HashSet<string> _ownedParameters = new(StringComparer.Ordinal);
    LastUses? _lastUses;
    LastUses Uses => _lastUses ??= new(module, Types, function, _movable.Where(v => !Exposed.Contains(v)));

    // The return that is the function's last statement, outside any try and loop (FinalReturn), which may move its local.
    Return? _finalReturn;
    // The flag that the final return of a struct the backend copies in memory sets, and its local, which the final finally then
    // does not release (KeptAtEnd).
    (string Flag, string Local)? _keptAtEnd;

    public Function Lower()
    {
        if (function.IsAbstract || function.ImportLibrary is not null) return function;
        _finalReturn = FinalReturn(function.Body);
        var assigned = new HashSet<string>(StringComparer.Ordinal);
        Assigned(function.Body, assigned);
        // The parameters the callers hand over arrive owned (HandedOver). A by-reference parameter never owns: the caller's place does.
        var handed = module.Consumed(function.Name);
        var handedParameters = function.Parameters.Where((p, i) => LastUses.Takes(handed, i)).ToList();
        var assignedParameters = function.Parameters.Where((p, i) => !p.ByRef && module.IsCounted(p.Type) && assigned.Contains(p.Name) && !LastUses.Takes(handed, i)).ToList();
        foreach (var l in function.Locals) if (!l.ByRef && module.Movable(l.Type)) _movable.Add(l.Name);
        foreach (var p in assignedParameters.Concat(handedParameters))
        {
            _ownedParameters.Add(p.Name);
            if (module.Movable(p.Type)) _movable.Add(p.Name);
        }
        var body = LowerBlock(function.Body);
        var owned = function.Locals.Where(l => !l.ByRef && module.IsCounted(l.Type)).Select(l => (Expr)new LocalRef(l.Name))
            .Concat(assignedParameters.Concat(handedParameters).Select(p => (Expr)new ParamRef(p.Name)))
            .Concat(_ownedTemporaries.Select(t => (Expr)new LocalRef(t))).ToList();
        if (owned.Count > 0)
        {
            // A parameter the function assigns becomes owned on entry: borrowed from the caller, retained here. The local the final
            // return writes at its caller's place, released only where that return has not run (KeptAtEnd).
            var prologue = assignedParameters.Select(p => (Stmt)new Assign(new ParamRef(p.Name), new Retain(new ParamRef(p.Name))));
            if (_keptAtEnd is var (flag, _)) prologue = prologue.Append(new Assign(new LocalRef(flag), new Const(false, HType.Bool)));
            var releases = owned.Select(slot => _keptAtEnd is var (kept, local) && slot is LocalRef { Name: var name } && name == local
                ? new If(new Unary(UnaryOp.Not, new LocalRef(kept)), new Block([new Release(slot)]), null)
                : (Stmt)new Release(slot));
            body = new Block([.. prologue, new Try(body, [], new Block([.. releases])) { Span = function.Span }]);
        }
        return function with { Locals = [.. function.Locals, .. _added], Body = body };
    }

    // ----- Statements -----

    Block LowerBlock(Block b) => new([.. b.Statements.SelectMany(LowerStatement)]);

    /// <summary>
    /// A statement, after which, when it is no expression's (in a sequence), the shared temporaries it released and the
    /// results it used are free for the statements after it: each is assigned before it is read and dead once its statement
    /// ends, an owned one null again (Shared). Within an expression they wait for its statement's end, since an expression's
    /// parts need not run in the order they are lowered in.
    /// </summary>
    IEnumerable<Stmt> LowerStatement(Stmt s)
    {
        var results = _resultsInUse.Count;
        var lowered = LowerOne(s).ToList();
        if (_inExpression == 0)
        {
            _freeResults.AddRange(_resultsInUse.Skip(results));
            _resultsInUse.RemoveRange(results, _resultsInUse.Count - results);
            // Each once: one that both branches of a ?: used may have been released by each (Branches).
            foreach (var released in _releasedOwned)
                if (!_freeOwned.Contains(released)) _freeOwned.Add(released);
            _releasedOwned.Clear();
        }
        return lowered;
    }

    /// <summary>The statements of an expression's sequence (LowerStatement).</summary>
    ImmutableArray<Stmt> InExpression(ImmutableArray<Stmt> statements)
    {
        _inExpression++;
        var lowered = statements.SelectMany(LowerStatement).ToImmutableArray();
        _inExpression--;
        return lowered;
    }

    IEnumerable<Stmt> LowerOne(Stmt s)
    {
        switch (s)
        {
            case Block b:
                return [LowerBlock(b)];
            case ExprStmt e when TypeOf(e.Expression) is var type && module.IsCounted(type):
                // A result nobody keeps is released.
                return [new Release(Full(e.Expression, owned: true)) { Span = e.Span }];
            case ExprStmt e:
                return InPlace(() => new ExprStmt(Value(e.Expression)) { Span = e.Span });
            case Assign a when module.IsCounted(TypeOf(a.Target)):
                return Store(a);
            case Assign a:
                return InPlace(() => new Assign(StoreTarget(a.Target, a.Value), Value(a.Value)) { Span = a.Span });
            case StoreUncounted su:
                return UncountedStore(su);
            case If i:
                return [new If(Full(i.Condition), LowerBlock(i.Then), i.Else is null ? null : LowerBlock(i.Else)) { Span = i.Span }];
            case While w:
                return [new While(Full(w.Condition), LowerBlock(w.Body)) { Span = w.Span, Step = w.Step is null ? null : LowerBlock(w.Step) }];
            case BreakableBlock bb:
                return [new BreakableBlock(LowerBlock(bb.Body)) { Span = bb.Span }];
            case Return { Value: { } place } r when function.ReturnsByRef:
                // A returned reference is a place's address; nothing is owned.
                return [new Return(Target(place)) { Span = r.Span }];
            case BindRef b:
                return [new BindRef(b.Local, Target(b.Place)) { Span = b.Span }];
            case Return { Value: LocalRef returned } r when ReferenceEquals(r, _finalReturn) && MovedAtEnd(returned) is { } type:
                // The function's last statement returns an owned local (FinalReturn): its value handed on as it is, the local
                // cleared, since nothing reads it after; retained, the final finally's release would count it once more.
                return [new Return(Moved(returned, returned, type, r.Span)) { Span = r.Span }];
            case Return { Value: LocalRef returned } r when ReferenceEquals(r, _finalReturn) && KeptAtEnd(returned):
                // A struct the backend copies in memory (InMemory), returned so: written at its caller's place as it is, and the
                // final finally told not to release the local (KeptAtEnd), with no copy and no clear.
                _keptAtEnd = ($"$kept{_next++}", returned.Name);
                _added.Add(new Local(_keptAtEnd.Value.Flag, HType.Bool));
                _variables[_keptAtEnd.Value.Flag] = HType.Bool;
                return [new Return(new Sequence([new Assign(new LocalRef(_keptAtEnd.Value.Flag), new Const(true, HType.Bool)) { Span = r.Span }], returned) { Span = r.Span }) { Span = r.Span }];
            case Return { Value: { } value } r:
                // The result is owned by the caller; the finally around the body then releases the owned slots.
                return [new Return(Full(value, owned: module.IsCounted(TypeOf(value)))) { Span = r.Span }];
            case Free f when module.FreedThrough(f, Types) is { } through:
                // A class's or an interface's reference converted to object (a type parameter's value): freed as its own type's, which
                // the backend frees by its root's Free role directly where the class is under one.
                return [new Free(Full(through)) { Span = f.Span, InstanceOnly = f.InstanceOnly }];
            case Free f when module.TakesFreed(f, Types):
                // An object slot's value, handed over to the Free (ModuleContext.TakesFreed): an owned variable's taken, the variable cleared.
                return [new Free(Full(f.Instance, Taken)) { Span = f.Span, InstanceOnly = f.InstanceOnly }];
            case Free f:
                return [new Free(Full(f.Instance)) { Span = f.Span, InstanceOnly = f.InstanceOnly }];
            case EndInstance e:
                // The object's fields ended as Free with InstanceOnly ends them, its memory kept (the object model draft, section 6.5): the
                // object is only read, of a class that is not counted.
                return [new EndInstance(Full(e.Instance)) { Span = e.Span }];
            case Throw t:
                return [new Throw(Full(t.Exception)) { Span = t.Span }];
            case FailFast { Message: { } message } ff:
                return [new FailFast(Full(message)) { Span = ff.Span }];
            case Try t:
            {
                var first = _ownedUses.Count;
                var body = LowerBlock(t.Body);
                var filters = t.Catches.Select(c => c.Filter is null ? null : Filter(c.Filter)).ToList();
                // The temporaries of the body's expressions and of the filters (one that throws declines), which an
                // exception that a clause catches can leave holding what they own: each clause releases them as it
                // begins, when every filter has run, so that nothing they held outlives the catch (TO-DO "Native C#:
                // Temporaries of an Expression That Throws").
                var skipped = _ownedUses.Skip(first).Distinct(StringComparer.Ordinal).ToList();
                ImmutableArray<Catch> catches = [.. t.Catches.Select((c, i) => c with
                {
                    Filter = filters[i],
                    Body = new Block([.. Releases(skipped), .. LowerBlock(c.Body).Statements]),
                })];
                if (t.Finally is null) return [new Try(body, catches, null) { Span = t.Span }];
                // The finally block runs while an exception unwinds: what the body's and the clauses' owned temporaries
                // still hold is released by a clause further out or by the finally around the function, so the block
                // takes none of them (Shared).
                var hidden = _hiddenOwned;
                _hiddenOwned = [.. hidden, .. _ownedUses.Skip(first)];
                var lowered = LowerBlock(t.Finally);
                _hiddenOwned = hidden;
                return [new Try(body, catches, lowered) { Span = t.Span }];
            }
            default:   // Return without a value, Break, Continue, Rethrow
                return [s];
        }
    }

    /// <summary>
    /// A store into a counted slot: the new value owned (moved, or retained when borrowed), then the old value
    /// released, then the store. Releasing after the value is computed makes `s = s` safe. A field's object is
    /// evaluated first, once, as C# evaluates the target before the value.
    /// </summary>
    IEnumerable<Stmt> Store(Assign a)
    {
        var statements = new List<Stmt>();
        var held = new List<string>();
        var type = TypeOf(a.Target);
        var covariant = a.Target is ArrayElement && type is ObjectType or ArrayType;
        // An element's array is written where it is, unheld, when neither the index nor the value can write what it depends on
        // (Leaves) and the old value's release runs no code before the store: it comes after the store (covariant), or it is a
        // string's, which only frees (TO-DO "Native C#: A Store Into a Field's Array at Speed").
        var target = Stable(a.Target, statements, held, a.Span, inPlace: covariant || type is StringType ? a.Value : null);
        if (covariant)
        {
            // An element of an array of objects or of arrays, whose store the backend checks (array covariance): the new
            // value stored first, in an owned temporary that the finally releases should the check fail, then the old
            // one released (TO-DO "M3: Array Covariance and System.Array").
            var moved = OwnedTemporary(type);
            var old = Result(type);
            statements.AddRange(Stale(moved, a.Span));
            statements.Add(new Assign(new LocalRef(moved), Full(a.Value, owned: true)) { Span = a.Span });
            statements.Add(new Assign(new LocalRef(old), target) { Span = a.Span });
            statements.Add(new Assign(target, new LocalRef(moved)) { Span = a.Span });
            statements.Add(new Assign(new LocalRef(moved), new Default(type)) { Span = a.Span });
            statements.Add(new Release(new LocalRef(old)) { Span = a.Span });
            statements.AddRange(Releases(held));
            Released([moved, .. held]);
            return statements;
        }
        var value = Result(type);
        statements.Add(new Assign(new LocalRef(value), Full(a.Value, owned: true)) { Span = a.Span });
        statements.Add(new Release(target) { Span = a.Span });
        statements.Add(new Assign(target, new LocalRef(value)) { Span = a.Span });
        statements.AddRange(Releases(held));
        Released(held);
        return statements;
    }

    /// <summary>
    /// A place that can be used twice, for the release of its old value and for the store: what evaluating could
    /// change or repeat is evaluated once, first, as C# evaluates a target before the value. A class object or an array
    /// goes into a temporary, an index too; a struct in a place stays in its place, since a copy would take the store.
    /// With <paramref name="inPlace"/>, the value to be stored where the old value's release runs no code before the store, an
    /// element's array that can be read where it is while the index and that value are evaluated (InUse, Leaves) goes into a
    /// result local unretained, as Indexed reads it (Store).
    /// </summary>
    Expr Stable(Expr place, List<Stmt> statements, List<string> held, SourceSpan? span, Expr? inPlace = null)
    {
        switch (place)
        {
            case FieldRef f when module.Structs.ContainsKey(f.Class):
                return f with { Instance = Stable(f.Instance, statements, held, span, inPlace) };
            case FieldRef { Instance: not (LocalRef or ParamRef) } f:
            {
                var instance = Result(TypeOf(f.Instance));
                statements.Add(new Assign(new LocalRef(instance), Full(f.Instance)) { Span = span });
                return f with { Instance = new LocalRef(instance) };
            }
            case Call c when module.Functions[c.Function].ReturnsByRef:
            {
                // The place a call returns, bound to a reference: the call is made once, as C# makes it.
                var reference = $"$ref{_next++}";
                _added.Add(new Local(reference, TypeOf(c)) { ByRef = true });
                _variables[reference] = TypeOf(c);
                statements.Add(new BindRef(reference, Target(c)) { Span = span });
                return new LocalRef(reference);
            }
            case ArrayElement element:
            {
                // The array is counted: an owned temporary holds it for the statement, unless it is a variable.
                var array = element.Array;
                if (inPlace is not null && array is not (LocalRef or ParamRef) && InUse(array, element.Index) && (Quiet(inPlace) || Leaves(inPlace, array)))
                {
                    var unheld = Result(TypeOf(array));
                    statements.Add(new Assign(new LocalRef(unheld), Full(array, read => Indexed(read, element.Index))) { Span = span });
                    array = new LocalRef(unheld);
                }
                else if (array is not (LocalRef or ParamRef))
                {
                    var temporary = OwnedTemporary(TypeOf(array));
                    statements.AddRange(Stale(temporary, span));
                    statements.Add(new Assign(new LocalRef(temporary), Full(array, owned: true)) { Span = span });
                    array = new LocalRef(temporary);
                    held.Add(temporary);
                }
                var index = element.Index;
                if (index is not (LocalRef or ParamRef or Const))
                {
                    var position = Result(TypeOf(index));
                    statements.Add(new Assign(new LocalRef(position), Full(index)) { Span = span });
                    index = new LocalRef(position);
                }
                return element with { Array = array, Index = index };
            }
            default:
                return place;
        }
    }

    /// <summary>A statement whose expressions are evaluated in place, followed by the release of their owned temporaries.</summary>
    IEnumerable<Stmt> InPlace(Func<Stmt> build)
    {
        var saved = _pending;
        _pending = [];
        var statement = build();
        var releases = Releases(_pending);
        Released(_pending);
        _pending = saved;
        return [statement, .. releases];
    }

    /// <summary>
    /// An uncounted store through a pointer (Documents/architecture/uncounted-reference-store-v1-draft.md): lowered to a plain
    /// assignment through Deref with no release of the overwritten slot and no retain of the stored value (places and pass-through
    /// conversions read directly without retaining). Inserts Default or Convert when Value's type differs from the pointer's
    /// element type so the LLVM store always has the exact target representation (e.g. a 16-byte interface pair).
    /// </summary>
    IEnumerable<Stmt> UncountedStore(StoreUncounted su) => InPlace(() =>
    {
        var target = ((PointerType)TypeOf(su.Pointer)).Element;
        var pointer = Value(su.Pointer);
        var value = ReadUncounted(su.Value);
        var sourceType = TypeOf(su.Value);
        if (sourceType != target)
            value = sourceType is NullType ? new Default(target) { Span = su.Value.Span } : new Hnir.Convert(value, target) { Span = su.Span };
        return new Assign(new Deref(pointer) { Span = su.Pointer.Span }, value) { Span = su.Span };
    });

    /// <summary>
    /// A value read for an uncounted store: places and pass-through conversions, sequences, conditionals, nullables and unboxes
    /// are read without retaining; an owned value (a call, a new counted object, a box, a COM query) is held as Value holds it
    /// and released when the statement finishes.
    /// </summary>
    Expr ReadUncounted(Expr e) => e switch
    {
        LocalRef or ParamRef or GlobalRef or ResultPlace => e,
        FieldRef f => f with { Instance = module.Structs.ContainsKey(f.Class) && IsPlace(f.Instance) ? ReadPlace(f.Instance) : Value(f.Instance) },
        ArrayElement ae => ae with { Array = Indexed(ae.Array, ae.Index), Index = Value(ae.Index) },
        Deref d => d with { Pointer = Value(d.Pointer) },
        Call c when module.Functions[c.Function].ReturnsByRef => c with { Arguments = Arguments(module.Borrowing.FunctionNode(c.Function), c.Function, c.Arguments, 0) },
        Hnir.Convert cv when !OwnsConversion(cv) => cv with { Value = ReadUncounted(cv.Value) },
        Sequence sq => sq with { Statements = InExpression(sq.Statements), Value = ReadUncounted(sq.Value) },
        Conditional cd => Branches(cd, ReadUncounted),
        MakeNullable mn when module.IsCounted(TypeOf(mn)) => mn with { Value = ReadUncounted(mn.Value) },
        ValueOf vo when module.IsCounted(TypeOf(vo)) => vo with { Nullable = ReadUncounted(vo.Nullable) },
        Unbox ub => ub with { Object = Value(ub.Object) },
        _ => Value(e),
    };

    /// <summary>Whether a conversion allocates or transfers an owned counted reference rather than passing its operand's view on.</summary>
    bool OwnsConversion(Hnir.Convert cv)
    {
        var from = TypeOf(cv.Value);
        return (from is StructType or PrimitiveType && cv.To is InterfaceType)
            || module.IsQuery(from, cv.To)
            || module.MovesComCount(from, cv.To)
            || (cv.To is DelegateType && from is PointerType);
    }

    /// <summary>Each temporary released, then set to its type's zero (null, or a struct of nulls), so nothing releases it twice.</summary>
    IEnumerable<Stmt> Releases(List<string> temporaries) => temporaries.SelectMany(t =>
        new Stmt[] { new Release(new LocalRef(t)), new Assign(new LocalRef(t), new Default(_variables[t])) });

    // ----- Expressions -----

    /// <summary>
    /// A full expression (a statement's operand, a condition, a filter), whose owned temporaries are released once it
    /// has been evaluated. With <paramref name="owned"/>, a counted value is owned when it is yielded.
    /// </summary>
    Expr Full(Expr e, bool owned = false) => Full(e, owned ? Own : Value);

    /// <summary>A full expression lowered for the use given (Own, Value, or a store's array read where it is: Stable).</summary>
    Expr Full(Expr e, Func<Expr, Expr> use)
    {
        var saved = _pending;
        _pending = [];
        var value = use(e);
        var pending = _pending;
        _pending = saved;
        if (pending.Count == 0) return value;
        var result = Result(TypeOf(e));
        Released(pending);
        return new Sequence([new Assign(new LocalRef(result), value), .. Releases(pending)], new LocalRef(result)) { Span = e.Span };
    }

    /// <summary>A value for a use that only reads it: an owned one is held in a temporary until the full expression ends.</summary>
    Expr Value(Expr e)
    {
        var (value, ownership) = Lower(e);
        if (ownership == Ownership.Borrowed || !module.IsCounted(TypeOf(e))) return value;
        var temporary = OwnedTemporary(TypeOf(e));
        // One the other branch of a ?: holds already is released once (Branches).
        if (!_pending.Contains(temporary)) _pending.Add(temporary);
        return new Sequence([.. Stale(temporary, e.Span), new Assign(new LocalRef(temporary), value)], new LocalRef(temporary)) { Span = e.Span };
    }

    /// <summary>
    /// A clause's filter, a full expression whose temporaries are released before they are assigned (Stale): an exception
    /// inside the filter makes it decline, and a nested dispatch (a finally that raises while the second pass runs) can run
    /// the filter again before any clause begins and releases them.
    /// </summary>
    Expr Filter(Expr filter)
    {
        var saved = _inFilter;
        _inFilter = true;
        var lowered = Full(filter);
        _inFilter = saved;
        return lowered;
    }

    /// <summary>
    /// What a temporary may still hold as it is assigned, released: only in a filter (Filter). Elsewhere a temporary is null
    /// whenever its expression runs, since it is released after its full expression, at the start of the clause that
    /// catches an exception which skipped that, or by the finally around the body when the exception leaves the function;
    /// so code that never throws does not pay for it (TO-DO "Native C#: Temporaries of an Expression That Throws").
    /// </summary>
    IEnumerable<Stmt> Stale(string temporary, SourceSpan? span) => _inFilter ? [new Release(new LocalRef(temporary)) { Span = span }] : [];

    /// <summary>
    /// A value the consumer takes ownership of: a borrowed counted value is retained, but an owned variable's at its last use (LastUses),
    /// which is moved: its value handed on and the variable cleared, where the retained copy's original was released as the function
    /// ended (TO-DO "Native C#: A Last Use Moved, Not Retained and Released").
    /// </summary>
    Expr Own(Expr e)
    {
        var (value, ownership) = Lower(e);
        if (ownership == Ownership.Owned || !module.IsCounted(TypeOf(e))) return value;
        if (_movable.Count > 0 && LastUses.MovedRead(module, Types, e) is { } read && _movable.Contains(NameOf(read)) && Uses.IsLast(read))
            return Moved(value, read, TypeOf(e), e.Span);
        return new Retain(value) { Span = e.Span };
    }

    /// <summary>
    /// The return that is a function's last statement, in its body or in blocks at its end, outside any try, loop or branch
    /// (TO-DO-PAS "Native Pascal: A Variant or Record Result Holding an Interface Written Into the Caller's Variable"): nothing
    /// runs after it but the final finally's releases, so the local it returns is read for the last time, whatever its type,
    /// and the move ends nothing sooner (the caller holds the value), where a retain and that release would count it once
    /// more, which an object counting itself shows (a Pascal function's record or variant result holding an interface, as
    /// dcc64 37.0 writes the caller's place and counts it once). Null where the last statement is no return.
    /// </summary>
    static Return? FinalReturn(Block body)
    {
        Stmt? last = body.Statements.LastOrDefault();
        while (last is Block block) last = block.Statements.LastOrDefault();
        return last as Return;
    }

    /// <summary>
    /// The type of an owned local (not by reference) that the final return may move (FinalReturn): a counted one, but a struct
    /// the backend copies in memory (InMemory), whose move costs a copy that grows the code; null for another.
    /// </summary>
    HType? MovedAtEnd(LocalRef returned) =>
        function.Locals.FirstOrDefault(l => l.Name == returned.Name) is { ByRef: false } local
        && module.IsCounted(local.Type) && !module.InMemory(local.Type)
            ? local.Type : null;

    /// <summary>
    /// Whether the final return (FinalReturn) returns an owned local (not by reference) of a counted struct the backend copies
    /// in memory (InMemory), which it writes at its caller's place before the finally blocks run (the LLVM lowering's
    /// ResultByAddress), so that the value goes to the caller as it is and the final finally skips the local's release, by a
    /// flag the return sets (_keptAtEnd), where a retain and that release counted it once more (TO-DO-PAS "Native Pascal: A
    /// Record Result Over 256 Bytes and a COM Result of Exit(V) Counted Once, as dcc64"): no result local, whose copy LLVM's
    /// SROA makes a value of the whole struct, and no clear.
    /// </summary>
    bool KeptAtEnd(LocalRef returned) =>
        function.Locals.FirstOrDefault(l => l.Name == returned.Name) is { ByRef: false } local
        && module.IsCounted(local.Type) && module.InMemory(local.Type);

    /// <summary>A variable's value, as a use that takes ownership reads it, handed on: into a result local, the variable cleared.</summary>
    Expr Moved(Expr value, Expr read, HType type, SourceSpan? span)
    {
        var name = NameOf(read);
        var result = Result(type);
        Expr variable = read is LocalRef ? new LocalRef(name) : new ParamRef(name);
        return new Sequence([new Assign(new LocalRef(result), value) { Span = span }, new Assign(variable, new Default(_variables[name])) { Span = span }],
            new LocalRef(result)) { Span = span };
    }

    /// <summary>
    /// The operand of a Free that takes it over (ModuleContext.TakesFreed): an owned variable's value handed on and the variable cleared,
    /// wherever the variable is read after it, since a release of the slot would read the class object the Free frees; so a field's, a
    /// global's and an element's place that reading again finds the same (Quiet: a captured or hoisted local, a type parameter's field, an
    /// object[]'s element), cleared without a release; another value owned (Own). A borrowed parameter is retained, which a class object's
    /// retain does not count, and its caller's slot is the caller's.
    /// </summary>
    Expr Taken(Expr e)
    {
        if (e is LocalRef local && function.Locals.Any(l => l.Name == local.Name && !l.ByRef) || e is ParamRef parameter && _ownedParameters.Contains(parameter.Name))
            return Moved(e, e, TypeOf(e), e.Span);
        if (e is FieldRef or GlobalRef or ArrayElement && Quiet(e) && IsPlace(e))
        {
            var result = Result(TypeOf(e));
            return new Sequence([new Assign(new LocalRef(result), Target(e)) { Span = e.Span }, new Assign(Target(e), new Const(null, HType.Null)) { Span = e.Span }],
                new LocalRef(result)) { Span = e.Span };
        }
        return Own(e);
    }

    /// <summary>
    /// A Take lowered (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"; the LNIR implementation.md,
    /// "Moves at a last use"): a variable's value handed on as a move at its last use hands it (Moved), the variable cleared; another
    /// place evaluated once (TakenPlace), its value into a result local and the place given its type's zero, with no retain and no release.
    /// </summary>
    Expr Handed(Take take)
    {
        var type = TypeOf(take.Place);
        if (take.Place is LocalRef or ParamRef) return Moved(take.Place, take.Place, type, take.Span);
        var statements = new List<Stmt>();
        var place = TakenPlace(take.Place, statements, take.Span);
        var result = Result(type);
        statements.Add(new Assign(new LocalRef(result), place) { Span = take.Span });
        statements.Add(new Assign(place, new Default(type)) { Span = take.Span });
        return new Sequence([.. statements], new LocalRef(result)) { Span = take.Span };
    }

    /// <summary>
    /// The place a Take reads and then clears, evaluated once, as a store's target is (Stable): a struct's field in its place, a pointer's
    /// target by its pointer in a result local, a sequence's statements lowered first, an element's array held where it is not a variable,
    /// which the full expression's end releases.
    /// </summary>
    Expr TakenPlace(Expr place, List<Stmt> statements, SourceSpan? span)
    {
        switch (place)
        {
            case LocalRef or ParamRef or GlobalRef:
                return place;
            case FieldRef f when module.Structs.ContainsKey(f.Class):
                return f with { Instance = TakenPlace(f.Instance, statements, span) };
            case Deref { Pointer: not (LocalRef or ParamRef or Const) } d:
            {
                var pointer = Result(TypeOf(d.Pointer));
                statements.Add(new Assign(new LocalRef(pointer), Full(d.Pointer)) { Span = span });
                return d with { Pointer = new LocalRef(pointer) };
            }
            case Deref:
                return place;
            case Sequence sq:
                statements.AddRange(InExpression(sq.Statements));
                return TakenPlace(sq.Value, statements, span);
            default:
            {
                var held = new List<string>();
                var stable = Stable(place, statements, held, span);
                foreach (var temporary in held) if (!_pending.Contains(temporary)) _pending.Add(temporary);
                return stable;
            }
        }
    }

    static string NameOf(Expr variable) => variable is LocalRef l ? l.Name : ((ParamRef)variable).Name;

    /// <summary>
    /// An array or a string only indexed or measured, whose element, character or length is read, or an operator's operand (TO-DO
    /// "Native C#: An Array Read Through a Closure's or a Static Field at Speed"). A field, global, element or reference read is retained because a call while
    /// the value is in use could store another value there and release it; this one is in use only while the index is evaluated, so
    /// where the index can write nothing it depends on (Quiet, or Leaves: TO-DO "Native C#: A Borrowed Reference Neither Retained
    /// Nor Released") it is read where it is: a loop over a static's or a closure's array paid a retain and a release, two atomic
    /// operations, for each read. A variable the index may write is held for the full expression instead (Held), unless its count is
    /// one the program sees (CountSeen).
    /// </summary>
    Expr Indexed(Expr e, Expr? index)
    {
        if (InUse(e, index)) return ReadWhere(e);
        return e is LocalRef or ParamRef && index is not null && !CountSeen(e) && Borrowable(e) is { } variable && Touches(WritesOf(index), variable)
            ? Held(e) : Value(e);
    }

    /// <summary>
    /// Whether a variable's count is one the program sees, so that it is never held for its full expression (Held) where what is
    /// evaluated meanwhile may write it: a counted interface's, whose retain and release run the object's own _AddRef and _Release
    /// (a Pascal interface's, and its destructor). It is passed as dcc64 passes a variable, unretained, as all variables were before
    /// TO-DO "Native C#: A Borrowed Reference Neither Retained Nor Released" (TO-DO "LNIR: Pascal's AnonymousMethods and
    /// SupportsObjects Against main's Lifetime Changes").
    /// </summary>
    bool CountSeen(Expr variable) => TypeOf(variable) is InterfaceType type && module.IsCounted(type);

    /// <summary>
    /// A read where it is, without a retain: a field's instance and an element's array read as Indexed reads them, and a place converted to
    /// object (InUse) read so itself.
    /// </summary>
    Expr ReadWhere(Expr e) => e switch
    {
        Hnir.Convert { To: ObjectType } cv => cv with { Value = ReadWhere(cv.Value) },
        FieldRef f => f with { Instance = module.Structs.ContainsKey(f.Class) && IsPlace(f.Instance) ? ReadPlace(f.Instance) : Value(f.Instance) },
        ArrayElement ae => ae with { Array = Indexed(ae.Array, ae.Index), Index = Value(ae.Index) },
        _ => e,
    };

    /// <summary>
    /// Whether an array or a string can be read where it is (Indexed) for a use while the index is evaluated; or an operand converted to
    /// object that only reinterprets it (Reinterpreted), as C# compares a reference with null (`field != null` of an interface, an array
    /// or a class), which needs no count (TO-DO "Platform: A Self-Counting Interface Compared With Null May Keep a Retain").
    /// </summary>
    bool InUse(Expr e, Expr? index) => e is Hnir.Convert { To: ObjectType } cv
        ? Reinterpreted(TypeOf(cv.Value)) && InUse(cv.Value, index)
        : e is GlobalRef or FieldRef or ArrayElement or LocalRef or ParamRef && Quiet(e) && (index is null || Quiet(index) || Leaves(index, e));

    /// <summary>
    /// Whether a conversion to object only reinterprets a reference, which the backend makes without a call: a class's, a string's, an
    /// array's or a delegate's reference as it is, an interface's that is not COM's as the object of its pair.
    /// </summary>
    bool Reinterpreted(HType from) => from is ClassType or StringType or ArrayType or DelegateType or ObjectType
        || from is InterfaceType i && module.Interfaces.TryGetValue(i.Name, out var definition) && definition.ComId is null;

    /// <summary>
    /// The place a store into a slot that is not counted writes, as Target gives it, but an element's array written where it is
    /// (Indexed) when the value can write nothing the array depends on either (Quiet, Leaves; TO-DO "Native C#: A Store Into a Field's
    /// Array at Speed"): C# evaluates the array, the index and the value, then stores, so the array is in use while the index and the
    /// value are.
    /// </summary>
    Expr StoreTarget(Expr place, Expr value) => place switch
    {
        FieldRef f when module.Structs.ContainsKey(f.Class) => f with { Instance = StoreTarget(f.Instance, value) },
        ArrayElement ae when Quiet(value) || Leaves(value, ae.Array) => ae with { Array = Indexed(ae.Array, ae.Index), Index = Value(ae.Index) },
        _ => Target(place),
    };

    // ----- Reads without a retain (TO-DO "Native C#: A Borrowed Reference Neither Retained Nor Released"; Borrowing) -----

    /// <summary>
    /// What a counted value read where it is depends on, or null where it cannot be read so: a variable (not a reference), which only
    /// this function writes but through the references it passes; or a field, global or element read through variables and constants
    /// alone (Quiet), whose slot and whose instance's or array's slots a write could release it through (Depends). A read through a
    /// reference (a by-reference parameter or local) is not one: its place may be any place of its type.
    /// </summary>
    Depends? Borrowable(Expr e)
    {
        if (!module.IsCounted(TypeOf(e))) return null;
        if (e is LocalRef or ParamRef)
        {
            var name = e is LocalRef l ? l.Name : ((ParamRef)e).Name;
            if (Scope.IsByRef(name)) return null;
            var variable = new Depends();
            variable.Variables.Add(name);
            return variable;
        }
        if (e is not (FieldRef or GlobalRef or ArrayElement) || !Quiet(e)) return null;
        var depends = new Depends();
        return DependsOn(e, depends) ? depends : null;
    }

    /// <summary>The slots and variables a read where it is depends on (Borrowable); false where its root is a reference or no variable.</summary>
    bool DependsOn(Expr e, Depends depends)
    {
        var keys = module.Borrowing.Keys;
        switch (e)
        {
            case LocalRef or ParamRef:
            {
                var name = e is LocalRef l ? l.Name : ((ParamRef)e).Name;
                if (Scope.IsByRef(name)) return false;
                depends.Variables.Add(name);
                return true;
            }
            case GlobalRef g:
                depends.Slots.Add(keys.Global(g.Name));
                depends.Slots.AddRange(keys.StructParts(TypeOf(g)));
                return true;
            case FieldRef f:
            {
                var (key, type) = keys.Field(f.Class, f.Field);
                depends.Slots.Add(key);
                depends.Slots.AddRange(keys.StructParts(type));
                // A class's object holds the field until it is freed (Free writes its fields); a struct's or a counted object's
                // holder may itself be written or released.
                var instance = TypeOf(f.Instance);
                if (module.Structs.ContainsKey(f.Class) || module.IsCounted(instance)) return DependsOn(f.Instance, depends);
                return f.Instance is LocalRef or ParamRef or GlobalRef or FieldRef or ArrayElement && Rooted(f.Instance);
            }
            case ArrayElement ae:
            {
                var element = TypeOf(e);
                depends.Slots.Add(keys.Element(element));
                depends.Slots.AddRange(keys.StructParts(element));
                return DependsOn(ae.Array, depends);
            }
            default:
                return false;
        }
    }

    /// <summary>Whether a quiet place's root is a variable that is not a reference, or a global.</summary>
    bool Rooted(Expr e) => e switch
    {
        LocalRef l => !Scope.IsByRef(l.Name),
        ParamRef p => !Scope.IsByRef(p.Name),
        GlobalRef => true,
        FieldRef f => Rooted(f.Instance),
        ArrayElement ae => Rooted(ae.Array),
        _ => false,
    };

    /// <summary>Whether evaluating an expression (an index, an operand, a value stored) may write nothing a read where it is depends on.</summary>
    bool Leaves(Expr evaluated, Expr read) => Borrowable(read) is { } depends && !Touches(WritesOf(evaluated), depends);

    /// <summary>What evaluating an expression of this function may write (Borrowing).</summary>
    Writes WritesOf(Expr e)
    {
        var writes = new Writes();
        new WriteWalk(module.Borrowing, Scope, writes, null).Walk(e);
        return writes;
    }

    /// <summary>
    /// Whether writes reach what a read depends on: a slot it depends on, a variable it depends on, or anything, which reaches every
    /// slot and the variables whose places a call this function cannot see may reach (Exposed).
    /// </summary>
    bool Touches(Writes writes, Depends depends)
    {
        if (writes.Any)
        {
            if (depends.Slots.Count > 0) return true;
            foreach (var v in depends.Variables) if (Exposed.Contains(v)) return true;
        }
        if (writes.Slots is { } slots) foreach (var key in depends.Slots) if (slots.Contains(key)) return true;
        if (writes.Variables is { } variables) foreach (var v in depends.Variables) if (variables.Contains(v)) return true;
        return false;
    }

    /// <summary>
    /// The variables whose places a call may reach other than through its own arguments: one whose address is taken or to which a
    /// reference is bound, one passed by reference to a callee that lets the place escape it (or that cannot be seen), and one a
    /// filter writes, since a filter further in may run while a callee is on the stack, before its finally blocks.
    /// </summary>
    HashSet<string> Exposed => _exposed ??= ExposedVariables();

    HashSet<string> ExposedVariables()
    {
        var exposed = new HashSet<string>(StringComparer.Ordinal);
        var walk = new WriteWalk(module.Borrowing, Scope, new Writes(), null);
        var stack = new List<object> { function.Body };
        var children = new List<object>();
        void Passed(Function callee, Writes summary, ImmutableArray<Expr> arguments, int first)
        {
            for (int i = 0; i < arguments.Length; i++)
                if (first + i < callee.Parameters.Length && callee.Parameters[first + i].ByRef && (summary.Escapes & Writes.Bit(first + i)) != 0
                    && walk.Root(arguments[i]) is { } root)
                    exposed.Add(root);
        }
        while (stack.Count > 0)
        {
            var node = stack[^1];
            stack.RemoveAt(stack.Count - 1);
            switch (node)
            {
                case AddressOf ao when walk.Root(ao.Place) is { } addressed: exposed.Add(addressed); break;
                case BindRef b when walk.Root(b.Place) is { } bound: exposed.Add(bound); break;
                case Call c: Passed(module.Functions[c.Function], module.Borrowing.Of(module.Borrowing.FunctionNode(c.Function)), c.Arguments, 0); break;
                case VirtualCall vc: Passed(module.Functions[vc.Function], module.Borrowing.Of(module.Borrowing.VirtualNode(vc.Function)), vc.Arguments, 0); break;
                case New n: Passed(module.Functions[n.Constructor], module.Borrowing.Of(module.Borrowing.FunctionNode(n.Constructor)), n.Arguments, 1); break;
                case NewThrough nt: Passed(module.Functions[nt.Constructor], module.Borrowing.Of(module.Borrowing.VirtualNode(nt.Constructor)), nt.Arguments, 1); break;
                case Invoke iv:
                    for (int i = 0; i < iv.Arguments.Length; i++)
                        if (((DelegateType)TypeOf(iv.Delegate)).IsByRef(i) && walk.Root(iv.Arguments[i]) is { } passed) exposed.Add(passed);
                    break;
                // A call given its storage, which its callee may let go as a by-reference parameter's place (Scope.ResultVariable).
                case GivenCall g when walk.Root(g.Storage) is { } stored && ResultEscapes(g.Call):
                    exposed.Add(stored);
                    break;
                case Catch { Filter: { } filter }:
                    if (WritesOf(filter) is { Variables: { } written }) exposed.UnionWith(written);
                    break;
                // Addresses compared go nowhere (WriteWalk.Compared): their places are walked, not taken.
                case Binary b when WriteWalk.Compares(b):
                    stack.Add(WriteWalk.Compared(b.Left));
                    stack.Add(WriteWalk.Compared(b.Right));
                    continue;
            }
            children.Clear();
            Nodes.AddChildren(node, children);
            stack.AddRange(children);
        }
        return exposed;
    }

    /// <summary>Whether a call given its storage may let the storage's place go: its callee's summary lets its ResultPlace go (Scope.ResultVariable), or a delegate's.</summary>
    bool ResultEscapes(Expr call) => call switch
    {
        Call c => (module.Borrowing.Of(module.Borrowing.FunctionNode(c.Function)).Escapes & Writes.Bit(module.Functions[c.Function].Parameters.Length)) != 0,
        VirtualCall vc => (module.Borrowing.Of(module.Borrowing.VirtualNode(vc.Function)).Escapes & Writes.Bit(module.Functions[vc.Function].Parameters.Length)) != 0,
        _ => true,
    };

    /// <summary>A variable's value held for its full expression, retained into a temporary as an owned value is (Value): where what is evaluated while it is in use may write the variable.</summary>
    Expr Held(Expr e)
    {
        var temporary = OwnedTemporary(TypeOf(e));
        // One the other branch of a ?: holds already is released once (Branches).
        if (!_pending.Contains(temporary)) _pending.Add(temporary);
        return new Sequence([.. Stale(temporary, e.Span), new Assign(new LocalRef(temporary), new Retain(e) { Span = e.Span })], new LocalRef(temporary)) { Span = e.Span };
    }

    /// <summary>A struct's place a field is read in, as Target gives it, but an element's array only indexed (Indexed).</summary>
    Expr ReadPlace(Expr place) => place switch
    {
        FieldRef f when module.Structs.ContainsKey(f.Class) => f with { Instance = ReadPlace(f.Instance) },
        ArrayElement ae => ae with { Array = Indexed(ae.Array, ae.Index), Index = Value(ae.Index) },
        _ => Target(place),
    };

    /// <summary>
    /// Whether evaluating an expression can neither call nor store, so that nothing replaces what it leaves in use meanwhile:
    /// constants, variables, fields, globals, elements, characters and lengths, and the operators and the conversions to a
    /// primitive type of them, which the backend makes inline or by the runtime. A failure it raises leaves the expression.
    /// </summary>
    static bool Quiet(Expr e) => e switch
    {
        Const or LocalRef or ParamRef or GlobalRef or Default => true,
        FieldRef f => Quiet(f.Instance),
        ArrayElement ae => Quiet(ae.Array) && Quiet(ae.Index),
        ArrayLength al => Quiet(al.Array),
        StringChar sc => Quiet(sc.String) && Quiet(sc.Index),
        StringLength sl => Quiet(sl.String),
        Binary b => Quiet(b.Left) && Quiet(b.Right),
        Unary u => Quiet(u.Operand),
        Hnir.Convert { To: PrimitiveType } cv => Quiet(cv.Value),
        _ => false,
    };

    /// <summary>A place, as the verifier defines it: a field of a struct is one when its instance is.</summary>
    bool IsPlace(Expr e) => e switch
    {
        LocalRef or ParamRef or GlobalRef or ArrayElement or ResultPlace => true,
        FieldRef f => !module.Structs.ContainsKey(f.Class) || IsPlace(f.Instance),
        Sequence s => IsPlace(s.Value),
        _ => false,
    };

    /// <summary>
    /// A local that owns a counted value for a while; the finally around the body releases it too. It is one of its type
    /// released before (Shared) where one is free, the finally block of a try that used it aside.
    /// </summary>
    string OwnedTemporary(HType type)
    {
        string temporary;
        var free = !Shared ? -1 : _freeOwned.FindIndex(t => _variables[t].Equals(type) && !_hiddenOwned.Contains(t));
        if (free >= 0)
        {
            temporary = _freeOwned[free];
            _freeOwned.RemoveAt(free);
        }
        else
        {
            temporary = $"$rc{_next++}";
            _added.Add(new Local(temporary, type));
            _variables[temporary] = type;
            _ownedTemporaries.Add(temporary);
        }
        _ownedUses.Add(temporary);
        return temporary;
    }

    /// <summary>
    /// A local that carries a value out of a sequence to its consumer; never released, since it never owns. It is one of its
    /// type a statement before used (Shared) where one is free, and free again once its statement ends (LowerStatement).
    /// </summary>
    string Result(HType type)
    {
        var shared = Shared;
        var free = shared ? _freeResults.FindIndex(t => _variables[t].Equals(type)) : -1;
        string name;
        if (free >= 0)
        {
            name = _freeResults[free];
            _freeResults.RemoveAt(free);
        }
        else
        {
            name = $"$r{_next++}";
            _added.Add(new Local(name, type));
            _variables[name] = type;
        }
        if (shared) _resultsInUse.Add(name);
        return name;
    }

    /// <summary>
    /// Whether the temporaries being made are shared, of every type: by the statements whose uses do not overlap, and by the
    /// branches of a ?: (Branches). Each local is a stack slot of its own, which LLVM does not share at -O0 (TO-DO "Backend:
    /// -O0's Large Temporaries Sharing Their Stack Space": a function of many calls of a large struct overflowed its stack); and
    /// at -O2 an owned one, which the finally around the body releases, is a value that every call that may throw hands that
    /// finally, stored before each call: a switch's cases, each with temporaries of its own, stored those of every case before
    /// each call, and a switch expression's full expression released those of every arm (TO-DO "Native C#: A Switch's Slots
    /// Cleared Once"). A filter's are its own: it runs while the statement it interrupted holds its temporaries, which that
    /// statement's callees may still read in their finally blocks, as these run after it.
    /// </summary>
    bool Shared => !_inFilter;

    /// <summary>
    /// A ?:, its condition read and its branches lowered for the use given (Own, Value). Only one branch runs, so the else branch
    /// takes the owned temporaries the then branch used where it needs one of their type (Shared): on its path they are null, and
    /// the full expression's end releases each once. A switch expression is a chain of ?:, whose arms so share their temporaries,
    /// where its full expression's end released those of every arm (TO-DO "Native C#: A Switch's Slots Cleared Once").
    /// </summary>
    Conditional Branches(Conditional cd, Func<Expr, Expr> use)
    {
        var condition = Value(cd.Condition);
        var uses = _ownedUses.Count;
        var then = use(cd.Then);
        List<string> taken = Shared ? [.. _ownedUses.Skip(uses).Distinct(StringComparer.Ordinal).Where(t => !_freeOwned.Contains(t))] : [];
        _freeOwned.AddRange(taken);
        var otherwise = use(cd.Else);
        // Those the else branch left are the then branch's until the full expression ends.
        _freeOwned.RemoveAll(taken.Contains);
        return cd with { Condition = condition, Then = then, Else = otherwise };
    }

    /// <summary>Shared owned temporaries released after their full expression: free once the statement at the top ends (LowerStatement).</summary>
    void Released(IEnumerable<string> temporaries)
    {
        if (Shared) _releasedOwned.AddRange(temporaries);
    }

    /// <summary>A call's arguments, the callee by its node (Borrowing): values read, and the places passed by reference kept as places (CallArguments).</summary>
    ImmutableArray<Expr> Arguments(int node, string callee, ImmutableArray<Expr> arguments, int first, int? alsoRuns = null)
    {
        var parameters = module.Functions[callee].Parameters;
        return CallArguments(node, arguments, i => parameters[first + i].ByRef, first, module.Consumed(callee), parameters, alsoRuns);
    }

    /// <summary>
    /// A call's arguments: the places passed by reference kept as places, and the values read (TO-DO "Native C#: A Borrowed Reference
    /// Neither Retained Nor Released"). A counted one that can be read where it is (Borrowable) is read so, without a retain, where
    /// neither the call (its callee's summary, and its writes through the places passed by reference) nor the arguments after it may
    /// write what it depends on (Touches); else a field's, global's or element's is retained, as it was, and a variable held for the
    /// full expression (Held). Decided right to left, as what may be written while an argument is in use grows; lowered left to right.
    /// An argument of a parameter the callee takes over (<paramref name="handed"/>, a bit each by parameter; HandedOver) is owned (Own):
    /// moved at its last use, retained otherwise, a new value passed as it is. Where an argument after one handed over may throw, those
    /// before it wait in owned temporaries, which a clause or the finally around the body releases should it throw, and are cleared
    /// once it has been evaluated, as the call takes them over; HandedOver hands none over that has a by-reference parameter after it.
    /// What the platform runs besides the callee while the arguments are in use (<paramref name="alsoRuns"/>, a node: a new object's
    /// fields' value initializers) counts as the call's too.
    /// </summary>
    ImmutableArray<Expr> CallArguments(int node, ImmutableArray<Expr> arguments, Func<int, bool> byRef, int first, ulong handed = 0,
        ImmutableArray<Parameter> parameters = default, int? alsoRuns = null)
    {
        Depends?[]? borrowable = null;
        var leftmost = -1;
        for (int i = arguments.Length - 1; i >= 0; i--)
            if (!byRef(i) && !LastUses.Takes(handed, first + i) && Borrowable(arguments[i]) is { } depends)
            {
                borrowable ??= new Depends?[arguments.Length];
                borrowable[i] = depends;
                leftmost = i;
            }
        var held = new bool[arguments.Length];
        if (borrowable is not null)
        {
            var after = CallWrites(node, arguments, byRef, first, alsoRuns);
            for (int i = arguments.Length - 1; i >= leftmost; i--)
            {
                if (borrowable[i] is { } depends) held[i] = Touches(after, depends);
                if (i > leftmost) after.Add(WritesOf(arguments[i]));
            }
        }
        // The last argument after one handed over that may throw (anything but a constant or a variable): those handed over before it wait.
        var waitFor = -1;
        if (handed != 0)
            for (int i = 0, takenBefore = 0; i < arguments.Length; i++)
            {
                if (takenBefore > 0 && arguments[i] is not (Const or Default or LocalRef or ParamRef)) waitFor = i;
                if (LastUses.Takes(handed, first + i)) takenBefore++;
            }
        List<string>? waiting = null;
        var lowered = new Expr[arguments.Length];
        for (int i = 0; i < arguments.Length; i++)
        {
            var argument = arguments[i];
            Expr value;
            if (LastUses.Takes(handed, first + i))
            {
                value = Own(argument);
                if (i < waitFor)
                {
                    var temporary = OwnedTemporary(parameters[first + i].Type);
                    (waiting ??= []).Add(temporary);
                    value = new Sequence([.. Stale(temporary, argument.Span), new Assign(new LocalRef(temporary), value) { Span = argument.Span }],
                        new LocalRef(temporary)) { Span = argument.Span };
                }
            }
            else value = byRef(i) ? Target(argument)
                : borrowable?[i] is null ? Value(argument)
                : argument is LocalRef or ParamRef ? (held[i] && !CountSeen(argument) ? Held(argument) : Value(argument))
                : held[i] ? Value(argument) : ReadWhere(argument);
            if (i == waitFor && waiting is not null)
            {
                var result = Result(TypeOf(argument));
                value = new Sequence([new Assign(new LocalRef(result), value) { Span = argument.Span },
                    .. waiting.Select(t => (Stmt)new Assign(new LocalRef(t), new Default(_variables[t])) { Span = argument.Span })], new LocalRef(result)) { Span = argument.Span };
                // Null once the call has them: free for the statements after this one.
                Released(waiting);
            }
            lowered[i] = value;
        }
        return [.. lowered];
    }

    /// <summary>
    /// What a call may write itself, its arguments' evaluation aside: its callee's summary, anything where a finally block in its extent
    /// reads a parameter (Writes.Unwinds: a filter further up may run first), and through each place passed by reference that the callee
    /// writes through, what that place reaches; and what the platform runs besides (<paramref name="alsoRuns"/>), given none of them.
    /// </summary>
    Writes CallWrites(int node, ImmutableArray<Expr> arguments, Func<int, bool> byRef, int first, int? alsoRuns = null)
    {
        var writes = new Writes();
        var summary = module.Borrowing.Of(node);
        if (summary.Unwinds) writes.Everything();
        Reach[]? reaches = null;
        var walk = new WriteWalk(module.Borrowing, Scope, writes, null);
        for (int i = 0; i < arguments.Length; i++)
        {
            if (!byRef(i)) continue;
            if (first + i >= 64)
            {
                writes.Everything();
                if (walk.Root(arguments[i]) is { } passed) writes.Variable(passed);
                continue;
            }
            if (reaches is null)
            {
                reaches = new Reach[Math.Min(first + arguments.Length, 64)];
                Array.Fill(reaches, Reach.Nothing);
            }
            reaches[first + i] = walk.Reached(arguments[i]);
        }
        Borrowing.Merge(writes, summary, reaches, null);
        if (alsoRuns is int also)
        {
            var ran = module.Borrowing.Of(also);
            if (ran.Unwinds) writes.Everything();
            Borrowing.Merge(writes, ran, null, null);
        }
        return writes;
    }

    /// <summary>An assignment's target, with its object, or its array and index, read.</summary>
    Expr Target(Expr target) => target switch
    {
        FieldRef f when module.Structs.ContainsKey(f.Class) => f with { Instance = Target(f.Instance) },
        FieldRef f => f with { Instance = Value(f.Instance) },
        ArrayElement ae => ae with { Array = Value(ae.Array), Index = Value(ae.Index) },
        Sequence sq => sq with { Statements = InExpression(sq.Statements), Value = Target(sq.Value) },
        Deref d => d with { Pointer = Value(d.Pointer) },
        Call c => c with { Arguments = Arguments(module.Borrowing.FunctionNode(c.Function), c.Function, c.Arguments, 0) },
        StringChar sc => sc with { String = Value(sc.String), Index = Value(sc.Index) },
        _ => target,
    };

    (Expr, Ownership) Lower(Expr e)
    {
        var counted = module.IsCounted(TypeOf(e));
        switch (e)
        {
            case LocalRef l when counted && function.Locals.Any(q => q.Name == l.Name && q.ByRef):
                // A reference's place, which a call could change while the value is in use: retained, like a field.
                return (new Retain(e) { Span = e.Span }, Ownership.Owned);
            case Call c when module.Functions[c.Function].ReturnsByRef:
            {
                // What a returned reference holds is the place's: retained, as a field read is.
                var call = c with { Arguments = Arguments(module.Borrowing.FunctionNode(c.Function), c.Function, c.Arguments, 0) };
                return counted ? (new Retain(call) { Span = e.Span }, Ownership.Owned) : (call, Ownership.Borrowed);
            }
            case ParamRef p when counted && function.Parameters.Any(q => q.Name == p.Name && q.ByRef):
                // The caller's place, which a call could change while the value is in use: retained, like a field.
                return (new Retain(e) { Span = e.Span }, Ownership.Owned);
            case ResultPlace when counted:
                // The caller's storage of a given result (the lifetime draft's section 9.2), read as a by-reference parameter's place is.
                return (new Retain(e) { Span = e.Span }, Ownership.Owned);
            case GivenCall g:
                // A call given its storage (the lifetime draft's section 9.3): its arguments as a call's, and the storage a place it writes,
                // as a by-reference argument's; nothing owned, since the callee assigns its result into the storage, which its caller began
                // and ends (Borrowing's WriteWalk takes the storage as the callee's ResultPlace).
                return (g with { Call = GivenCallee(g.Call), Storage = Target(g.Storage) }, Ownership.Borrowed);
            case Const or LocalRef or ParamRef or LiveObjects or Default:
                return (e, Ownership.Borrowed);
            case FieldRef f:
                // A field or global read is retained: a call while it is in use could store another value and release it.
                // A struct in a place is read there; a copy would retain all of it for one field.
                var field = f with { Instance = module.Structs.ContainsKey(f.Class) && IsPlace(f.Instance) ? ReadPlace(f.Instance) : Value(f.Instance) };
                return counted ? (new Retain(field) { Span = e.Span }, Ownership.Owned) : (field, Ownership.Borrowed);
            case GlobalRef g:
                return counted ? (new Retain(g) { Span = e.Span }, Ownership.Owned) : (g, Ownership.Borrowed);
            case Atomic at:
            {
                // The place is worked on where it is (TO-DO "Async and Await"). A counted value stored is retained by the
                // operation and one it gives back is the caller's (the backend keeps those counts); a read is retained, as a
                // field read is.
                var atomic = at with { Place = at.Place is null ? null : Target(at.Place), Value = at.Value is null ? null : Value(at.Value), Comparand = at.Comparand is null ? null : Value(at.Comparand) };
                if (!counted) return (atomic, Ownership.Borrowed);
                return at.Op == AtomicOp.Read ? (new Retain(atomic) { Span = e.Span }, Ownership.Owned) : (atomic, Ownership.Owned);
            }
            case FunctionAddress:
            case FunctionCode:
                return (e, Ownership.Borrowed);
            case Call c:
                return (c with { Arguments = Arguments(module.Borrowing.FunctionNode(c.Function), c.Function, c.Arguments, 0) }, counted ? Ownership.Owned : Ownership.Borrowed);
            case VirtualCall vc:
                return (vc with { Arguments = Arguments(module.Borrowing.VirtualNode(vc.Function), vc.Function, vc.Arguments, 0) }, counted ? Ownership.Owned : Ownership.Borrowed);
            case New n:
                // A counted class's new object has a count of one, which is the caller's. Its arguments are in use while the platform
                // begins the object's fields too (Borrowing.FieldsBegunNode), and while the override its class's NewInstance slot holds
                // gives the object (Borrowing.MakingNode; the object model draft, section 6.5), but with InstanceOnly.
                return (n with { Arguments = Arguments(module.Borrowing.FunctionNode(n.Constructor), n.Constructor, n.Arguments, 1,
                    n.InstanceOnly ? module.Borrowing.FieldsBegunNode(n.Class, derived: false) : module.Borrowing.MakingNode(n.Class, through: false)) },
                    counted ? Ownership.Owned : Ownership.Borrowed);
            case CopyOf co:
                return (co with { Object = Value(co.Object) }, counted ? Ownership.Owned : Ownership.Borrowed);
            case NewThrough nt:
                // As New, its constructor called through the handle's class side (Documents/architecture/object-model-v1-draft.md,
                // section 4.4), the NewInstance slot's function giving the object under a root that names it (section 6.5); the handle
                // is no counted value.
                return (nt with { Handle = Value(nt.Handle), Arguments = Arguments(module.Borrowing.VirtualNode(nt.Constructor), nt.Constructor, nt.Arguments, 1,
                    TypeOf(nt.Handle) is ClassHandleType handle
                        ? nt.InstanceOnly ? module.Borrowing.FieldsBegunNode(handle.Class, derived: true) : module.Borrowing.MakingNode(handle.Class, through: true) : null) },
                    counted ? Ownership.Owned : Ownership.Borrowed);
            case BeginInstance bi:
                // The handle's class's allocator called, no constructor (the object model draft, section 6.5): its operands are no counted
                // values. A counted class's new object, made without Memory, has a count of one, which is the caller's.
                return (bi with { Handle = Value(bi.Handle), Memory = bi.Memory is null ? null : Value(bi.Memory) }, counted ? Ownership.Owned : Ownership.Borrowed);
            case ClassHandle:
                return (e, Ownership.Borrowed);
            case ClassOf cof:
                return (cof with { Instance = Value(cof.Instance) }, Ownership.Borrowed);
            case ClassHandleCall hc:
                // Its operands only read. A class's name is an immortal literal, borrowed; the references GetInterface and
                // FirstComInterface find go through their out pointers, which the backend retains and the old one released
                // (the draft's section 4.3).
                return (hc with { Arguments = [.. hc.Arguments.Select(a => Value(a))] }, Ownership.Borrowed);
            case Binary b:
                // A concatenation's result is new; comparisons and arithmetic yield plain values. An operand is in use while
                // the right one is evaluated and while the operation runs, which neither calls nor stores (Quiet), so where
                // that is quiet too it is read where it is (Indexed): `field == null`, Pascal's Length of a field's array or
                // string, retained and released at each test before (TO-DO-PAS "Native Pascal: System.RegularExpressions'
                // Backtracking Speed").
                return (b with { Left = Indexed(b.Left, b.Right), Right = Indexed(b.Right, null) }, counted ? Ownership.Owned : Ownership.Borrowed);
            case Unary u:
                return (u with { Operand = Value(u.Operand) }, Ownership.Borrowed);
            case Hnir.Convert cv when TypeOf(cv.Value) is StructType or PrimitiveType && cv.To is InterfaceType:
                // A struct or a primitive value into an interface is a new box, the caller's, which takes the struct's counted
                // fields, as Box does (TO-DO "Native C#: Interfaces of Strings and Enum Boxes": a primitive's box was left unreleased).
                return (cv with { Value = module.IsCounted(TypeOf(cv.Value)) ? Own(cv.Value) : Value(cv.Value) }, Ownership.Owned);
            case Hnir.Convert cv when module.IsQuery(TypeOf(cv.Value), cv.To):
                // QueryInterface's reference is new, the caller's; the source is only read (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal").
                return (cv with { Value = Value(cv.Value) }, Ownership.Owned);
            case Hnir.Convert cv when module.MovesComCount(TypeOf(cv.Value), cv.To):
                // A COM reference moved into a counted interface of the platform's takes its source over, retained where it is
                // borrowed, and gives its count to the reference it makes, the caller's (TO-DO-PAS "Platform: Atomic Exchange of a
                // COM Reference and a COM Reference Moved Into a Counted Interface").
                return (cv with { Value = Own(cv.Value) }, Ownership.Owned);
            case Hnir.Convert cv when cv.To is DelegateType && TypeOf(cv.Value) is PointerType:
                // A delegate of native code (TO-DO "Platform: Delegates of Native Code") is a new delegate, the caller's, as
                // MakeDelegate's is; the address is only read. Taken as the pointer's, borrowed, it was never released: a call
                // through a delegate* unmanaged left its delegate alive at each call (TO-DO "Platform: Debug Information Part 6,
                // Stack Traces With Names and Lines", whose core calls dbghelp so).
                return (cv with { Value = Value(cv.Value) }, Ownership.Owned);
            case Hnir.Convert cv when cv.To is ObjectType && module.CountsItself(TypeOf(cv.Value)):
                // A reference of an interface whose objects count themselves, as object (C# compares an interface with null so): held as
                // the interface's, retained and released through its table, the object borrowed from it. Owned as the object, it was
                // released by its header, which counts no class object, so the retain through the class's own AddRef stayed (TO-DO
                // "Platform: A Self-Counting Interface Compared With Null May Keep a Retain").
                return (cv with { Value = Value(cv.Value) }, Ownership.Borrowed);
            case Hnir.Convert cv when !counted && module.IsCounted(TypeOf(cv.Value)):
                // A counted value seen as a type that is not (a box as the class `object` that receives object's methods):
                // an owned one is held until the full expression ends, as a read is, since nothing would release it later.
                return (cv with { Value = Value(cv.Value) }, Ownership.Borrowed);
            case Hnir.Convert cv:
                var (converted, ownership) = Lower(cv.Value);
                return (cv with { Value = converted }, ownership);
            case IsInstance ii:
                return (ii with { Value = Value(ii.Value) }, Ownership.Borrowed);
            case Conditional cd when counted:
                // Each branch yields an owned value, so the result is owned whichever runs.
                return (Branches(cd, Own), Ownership.Owned);
            case Conditional cd:
                return (Branches(cd, Value), Ownership.Borrowed);
            case Sequence sq:
            {
                var statements = InExpression(sq.Statements);
                var (value, valueOwnership) = Lower(sq.Value);
                return (sq with { Statements = statements, Value = value }, valueOwnership);
            }
            case StringLength sl:
                return (sl with { String = Indexed(sl.String, null) }, Ownership.Borrowed);
            case TypeNameOf tn:
                // A class's name is an immortal literal: borrowed, like any literal.
                return (tn with { Instance = Value(tn.Instance) }, Ownership.Borrowed);
            case IdentityHash ih:
                return (ih with { Instance = Value(ih.Instance) }, Ownership.Borrowed);
            case BitCast bc:
                return (bc with { Value = Value(bc.Value) }, Ownership.Borrowed);
            case SquareRoot sr:
                return (sr with { Value = Value(sr.Value) }, Ownership.Borrowed);
            case FusedMultiplyAdd fma:
                return (fma with { X = Value(fma.X), Y = Value(fma.Y), Z = Value(fma.Z) }, Ownership.Borrowed);
            case MultiplyHigh mh:
                return (mh with { Left = Value(mh.Left), Right = Value(mh.Right) }, Ownership.Borrowed);
            case LeadingZeroCount lz:
                return (lz with { Value = Value(lz.Value) }, Ownership.Borrowed);
            case SystemValue { Kind: SystemValueKind.ModulePath }:
                // A new string, which the caller owns.
                return (e, Ownership.Owned);
            case SystemValue or ContainsReferences or IsValueType or SizeOf or FieldOffset:
                return (e, Ownership.Borrowed);
            case RegionCall rc:
                return (rc with { Arguments = [.. rc.Arguments.Select(a => Value(a))] }, Ownership.Borrowed);
            case ElementTypeCall et:
                // A new array of an element type is the caller's; the other operations give no counted value (TO-DO "Native C#: Array's Forms of System.Array").
                return (et with { Arguments = [.. et.Arguments.Select(a => Value(a))] }, et.Op == ElementTypeOp.NewArray ? Ownership.Owned : Ownership.Borrowed);
            case AddressOf ao:
                return (ao with { Place = Target(ao.Place) }, Ownership.Borrowed);
            case Deref d:
                return (d with { Pointer = Value(d.Pointer) }, Ownership.Borrowed);
            case StackAlloc sa:
                return (sa with { Count = Value(sa.Count) }, Ownership.Borrowed);
            case MakeVector mv:
                return (mv with { Elements = [.. mv.Elements.Select(Value)] }, Ownership.Borrowed);
            case VectorElement ve:
                return (ve with { Vector = Value(ve.Vector), Index = Value(ve.Index) }, Ownership.Borrowed);
            case MakeNullable mn when counted:
            {
                // A counted struct made nullable, or the value of a nullable one, is the same counted parts: owned as they are.
                var (wrapped, wrappedOwnership) = Lower(mn.Value);
                return (mn with { Value = wrapped }, wrappedOwnership);
            }
            case MakeNullable mn:
                return (mn with { Value = Value(mn.Value) }, Ownership.Borrowed);
            case HasValue hv:
                return (hv with { Nullable = Value(hv.Nullable) }, Ownership.Borrowed);
            case ValueOf vo when counted:
            {
                var (held, heldOwnership) = Lower(vo.Nullable);
                return (vo with { Nullable = held }, heldOwnership);
            }
            case ValueOf vo:
                return (vo with { Nullable = Value(vo.Nullable) }, Ownership.Borrowed);
            case ThrowExpression te:
                // It never yields its value, so nothing is owned.
                return (te with { Exception = Value(te.Exception) }, Ownership.Borrowed);
            case Box bx:
                // A struct's counted fields are the box's from then on: they are retained as it takes them.
                return (bx with { Value = module.IsCounted(TypeOf(bx.Value)) ? Own(bx.Value) : Value(bx.Value) }, Ownership.Owned);
            case MakeDelegate md:
                // A new delegate is owned; it does not retain its target (a native class object).
                return (md with { Target = md.Target is null ? null : Value(md.Target) }, Ownership.Owned);
            case Invoke iv:
                return (iv with
                {
                    Delegate = iv.Direct && iv.Delegate is NativeCompiler.Hnir.Convert { Value: var directFn } directConv
                        ? directConv with { Value = Value(directFn) }
                        : Value(iv.Delegate),
                    Arguments = CallArguments(0, iv.Arguments, ((DelegateType)TypeOf(iv.Delegate)).IsByRef, 0)
                }, counted ? Ownership.Owned : Ownership.Borrowed);
            case CombineDelegates cd:
                // Owned, as a call's result: a new delegate, or one of the operands retained.
                return (cd with { Left = Value(cd.Left), Right = Value(cd.Right) }, Ownership.Owned);
            case DelegatesEqual de:
                // Two delegates only read; a bool.
                return (de with { Left = Value(de.Left), Right = Value(de.Right) }, Ownership.Borrowed);
            case DelegateCode dc:
                // A delegate only read; a pointer.
                return (dc with { Delegate = Value(dc.Delegate) }, Ownership.Borrowed);
            case DelegateTarget dt:
                return (dt with { Delegate = Value(dt.Delegate) }, Ownership.Borrowed);
            case DelegateOf dof:
                // A new delegate is owned; it does not retain its target, a pointer.
                return (dof with { Code = Value(dof.Code), Target = Value(dof.Target) }, Ownership.Owned);
            case RemoveDelegate rd:
                return (rd with { Source = Value(rd.Source), Value = Value(rd.Value) }, Ownership.Owned);
            case Unbox ub:
                // A struct copied out of its box shares its counted fields: they are retained, as a field read is.
                return counted ? (new Retain(ub with { Object = Value(ub.Object) }) { Span = e.Span }, Ownership.Owned)
                    : (ub with { Object = Value(ub.Object) }, Ownership.Borrowed);
            case TypeTest tt:
                return (tt with { Value = Value(tt.Value) }, Ownership.Borrowed);
            case StringChar sc:
                return (sc with { String = Indexed(sc.String, sc.Index), Index = Value(sc.Index) }, Ownership.Borrowed);
            case StringOf so:
                // A new string, made of a source it only reads.
                return (so with { Source = Value(so.Source), Start = Value(so.Start), Length = Value(so.Length) }, Ownership.Owned);
            case UniqueString us:
                // The place's string is worked on where it is: the backend replaces and releases it as need be, and the
                // address it gives is no counted value.
                return (us with { Place = Target(us.Place), Length = us.Length is null ? null : Value(us.Length) }, Ownership.Borrowed);
            case Take tk:
                // A move out of a place (TO-DO-PAS "Platform: Telling a Native Pascal Interface From a COM One in a Template"): the
                // hand-over of a move at a last use (Moved), made whatever reads the place after: its value loaded with no retain,
                // the place left its type's zero with no release of what it held, the value owned, as a call's result is.
                return (Handed(tk), counted ? Ownership.Owned : Ownership.Borrowed);
            case ArrayElement ae:
                // Like a field: a counted element is retained, since a call could replace it while it is in use.
                var element = ae with { Array = Indexed(ae.Array, ae.Index), Index = Value(ae.Index) };
                return counted ? (new Retain(element) { Span = e.Span }, Ownership.Owned) : (element, Ownership.Borrowed);
            case ArrayLength al:
                return (al with { Array = Indexed(al.Array, null) }, Ownership.Borrowed);
            case NewArray na:
                return (na with { Length = Value(na.Length) }, Ownership.Owned);
            case ArrayIsUnique au:
                // The array in its place, read without a retain, which would make its count 2 (TO-DO "Platform: An Unshared Array Resized in Place").
                return (au with { Array = Target(au.Array) }, Ownership.Borrowed);
            case ResizeArray ra:
                // The place's array resized and stored back, its count unchanged; no value.
                return (ra with { Array = Target(ra.Array), Length = Value(ra.Length) }, Ownership.Borrowed);
            default:
                return (e, Ownership.Borrowed);
        }
    }

    /// <summary>The call of a GivenCall, its arguments lowered as Lower lowers a call's, its result not taken (it goes into the storage).</summary>
    Expr GivenCallee(Expr call) => call switch
    {
        Call c => c with { Arguments = Arguments(module.Borrowing.FunctionNode(c.Function), c.Function, c.Arguments, 0) },
        VirtualCall vc => vc with { Arguments = Arguments(module.Borrowing.VirtualNode(vc.Function), vc.Function, vc.Arguments, 0) },
        Invoke iv => iv with
        {
            Delegate = iv.Direct && iv.Delegate is NativeCompiler.Hnir.Convert { Value: var directFn } directConv
                ? directConv with { Value = Value(directFn) }
                : Value(iv.Delegate),
            Arguments = CallArguments(0, iv.Arguments, ((DelegateType)TypeOf(iv.Delegate)).IsByRef, 0)
        },
        _ => call,
    };

    HType TypeOf(Expr e) => Types.TypeOf(e);

    /// <summary>
    /// The variables a statement assigns, in the expressions' sequences too: a parameter stored into, or into a field of
    /// it as a struct, bound to a reference, passed by reference (a struct's receiver too), given to a call as its result's
    /// storage (GivenCall) or whose address is taken where something may write through the address (TO-DO "Self-Hosting:
    /// Stage 1": a callee's store through the reference releases what the parameter holds, which a parameter borrows from its
    /// caller unless it owns it; TO-DO "Platform: A Parameter's Address Taken Without Holding It").
    /// </summary>
    void Assigned(Stmt s, HashSet<string> names)
    {
        switch (s)
        {
            case Block b: foreach (var inner in b.Statements) Assigned(inner, names); break;
            case Assign a:
                if (ParameterOf(a.Target) is { } p) names.Add(p);
                Assigned(a.Target, names);
                Assigned(a.Value, names);
                break;
            case StoreUncounted su:
                Assigned(su.Pointer, names);
                Assigned(su.Value, names);
                break;
            case ExprStmt e: Assigned(e.Expression, names); break;
            case If i: Assigned(i.Condition, names); Assigned(i.Then, names); if (i.Else is not null) Assigned(i.Else, names); break;
            case While w: Assigned(w.Condition, names); Assigned(w.Body, names); if (w.Step is not null) Assigned(w.Step, names); break;
            case BreakableBlock bb: Assigned(bb.Body, names); break;
            case Return { Value: { } v }: Assigned(v, names); break;
            case BindRef b:
                // A reference to a parameter assigns it through the reference.
                if (ParameterOf(b.Place) is { } bound) names.Add(bound);
                Assigned(b.Place, names);
                break;
            case Try t:
                Assigned(t.Body, names);
                foreach (var c in t.Catches) { if (c.Filter is not null) Assigned(c.Filter, names); Assigned(c.Body, names); }
                if (t.Finally is not null) Assigned(t.Finally, names);
                break;
        }
    }

    void Assigned(Expr e, HashSet<string> names)
    {
        if (e is Sequence sq)
        {
            foreach (var s in sq.Statements) Assigned(s, names);
            Assigned(sq.Value, names);
            return;
        }
        // Passed by reference to a callee that may write a counted part of it through the reference or let the reference escape, or
        // that returns a reference, which may be to it; not to one that only reads it, as a struct's receiver mostly is (Borrowing;
        // TO-DO "Native C#: A Borrowed Reference Neither Retained Nor Released").
        void ByReference(int node, Function callee, ImmutableArray<Expr> arguments, int first)
        {
            var summary = module.Borrowing.Of(node);
            var through = callee.ReturnsByRef ? ulong.MaxValue : summary.Through | summary.Escapes;
            for (int i = 0; i < arguments.Length; i++)
                if (callee.Parameters[first + i].ByRef && (through & Writes.Bit(first + i)) != 0 && ParameterOf(arguments[i]) is { } passed) names.Add(passed);
        }
        switch (e)
        {
            case Call c: ByReference(module.Borrowing.FunctionNode(c.Function), module.Functions[c.Function], c.Arguments, 0); break;
            case VirtualCall vc: ByReference(module.Borrowing.VirtualNode(vc.Function), module.Functions[vc.Function], vc.Arguments, 0); break;
            case New n: ByReference(module.Borrowing.FunctionNode(n.Constructor), module.Functions[n.Constructor], n.Arguments, 1); break;
            case NewThrough nt: ByReference(module.Borrowing.VirtualNode(nt.Constructor), module.Functions[nt.Constructor], nt.Arguments, 1); break;
            case Invoke iv:
                for (int i = 0; i < iv.Arguments.Length; i++)
                    if (((DelegateType)TypeOf(iv.Delegate)).IsByRef(i) && ParameterOf(iv.Arguments[i]) is { } invoked) names.Add(invoked);
                break;
            case AddressOf ao when ParameterOf(ao.Place) is { } addressed && WrittenThrough(addressed): names.Add(addressed); break;
            // A parameter whose string is made its own is written: it is retained on entry, so that its count is the
            // caller's and this one's, and the caller's string is never written.
            case UniqueString us when ParameterOf(us.Place) is { } unique: names.Add(unique); break;
            case Atomic { Op: not AtomicOp.Read, Place: { } atomicPlace } when ParameterOf(atomicPlace) is { } written: names.Add(written); break;
            // A parameter taken is written, and what it gives is the taker's: it is retained on entry, so that the caller's count stays.
            case Take tk when ParameterOf(tk.Place) is { } taken: names.Add(taken); break;
            // A parameter by value given to a call as its result's storage (the lifetime draft's section 9.3) is written: the callee
            // assigns its result there, its old value's counted parts released, so it is retained on entry, as one stored into is.
            case GivenCall g when ParameterOf(g.Storage) is { } given: names.Add(given); break;
        }
        foreach (var child in Children(e)) Assigned(child, names);
    }

    /// <summary>
    /// Whether the function's addresses of a parameter may be written through (Addresses): where they are only read through, compared,
    /// or kept in pointer slots and given to callees that only read through them (a Pascal nested routine's frame that holds the address
    /// of its outer routine's const parameter and only reads it), the parameter stays borrowed. Asked only of a counted parameter by
    /// value, which alone is owned where assigned.
    /// </summary>
    bool WrittenThrough(string parameter)
    {
        foreach (var p in function.Parameters)
            if (p.Name == parameter) return p.ByRef || !module.IsCounted(p.Type) || module.Addresses.WrittenThrough(function.Name, parameter);
        return true;
    }

    /// <summary>The parameter a place is, or is a field of through struct fields; null for another place.</summary>
    string? ParameterOf(Expr place) => place switch
    {
        ParamRef p => p.Name,
        FieldRef f when TypeOf(f.Instance) is StructType => ParameterOf(f.Instance),
        _ => null,
    };

    static IEnumerable<Expr> Children(Expr e) => e switch
    {
        FieldRef f => [f.Instance],
        Call c => c.Arguments,
        VirtualCall vc => vc.Arguments,
        New n => n.Arguments,
        CopyOf co => [co.Object],
        Binary b => [b.Left, b.Right],
        Unary u => [u.Operand],
        Hnir.Convert cv => [cv.Value],
        IsInstance ii => [ii.Value],
        Conditional cd => [cd.Condition, cd.Then, cd.Else],
        StringLength sl => [sl.String],
        TypeNameOf tn => [tn.Instance],
        Box bx => [bx.Value],
        MakeDelegate md => md.Target is null ? [] : [md.Target],
        Invoke iv => [iv.Delegate, .. iv.Arguments],
        CombineDelegates cd => [cd.Left, cd.Right],
        DelegatesEqual de => [de.Left, de.Right],
        DelegateCode dc => [dc.Delegate],
        DelegateTarget dt => [dt.Delegate],
        DelegateOf dof => [dof.Code, dof.Target],
        RemoveDelegate rd => [rd.Source, rd.Value],
        ThrowExpression te => [te.Exception],
        MakeNullable mn => [mn.Value],
        HasValue hv => [hv.Nullable],
        ValueOf vo => [vo.Nullable],
        Unbox ub => [ub.Object],
        TypeTest tt => [tt.Value],
        IdentityHash ih => [ih.Instance],
        BitCast bc => [bc.Value],
        SquareRoot sr => [sr.Value],
        FusedMultiplyAdd fma => [fma.X, fma.Y, fma.Z],
        MultiplyHigh mh => [mh.Left, mh.Right],
        LeadingZeroCount lz => [lz.Value],
        SystemValue or ContainsReferences or IsValueType or SizeOf or FieldOffset or FunctionAddress or FunctionCode => [],
        Atomic at => new[] { at.Place, at.Value, at.Comparand }.OfType<Expr>(),
        AddressOf ao => [ao.Place],
        Deref d => [d.Pointer],
        StackAlloc sa => [sa.Count],
        MakeVector mv => mv.Elements,
        VectorElement ve => [ve.Vector, ve.Index],
        StringChar sc => [sc.String, sc.Index],
        StringOf so => [so.Source, so.Start, so.Length],
        UniqueString us => new[] { us.Place, us.Length }.OfType<Expr>(),
        Take tk => [tk.Place],
        GivenCall g => [g.Call, g.Storage],
        RegionCall rc => rc.Arguments,
        ElementTypeCall et => et.Arguments,
        ArrayElement ae => [ae.Array, ae.Index],
        ArrayLength al => [al.Array],
        NewArray na => [na.Length],
        ClassOf cof => [cof.Instance],
        NewThrough nt => [nt.Handle, .. nt.Arguments],
        BeginInstance bi => bi.Memory is null ? [bi.Handle] : [bi.Handle, bi.Memory],
        ClassHandleCall hc => hc.Arguments,
        _ => [],
    };
}
