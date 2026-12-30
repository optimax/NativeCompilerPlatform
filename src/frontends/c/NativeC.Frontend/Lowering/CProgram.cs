// The program that its translation units make together: the functions and static objects they share by name, and the module they
// become. Each unit is lowered by a Lowerer of its own.
using System.Collections.Immutable;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal sealed class CProgram(TargetLayout layout)
{
    public TargetLayout Layout { get; } = layout;
    public List<FrontendDiagnostic> Diagnostics { get; } = new();
    /// <summary>Every function and static object, in the order they were first declared.</summary>
    public List<Linked> Entities { get; } = new();
    readonly Dictionary<string, Linked> external = new(StringComparer.Ordinal);
    readonly Dictionary<(long Size, int Alignment), StructType> blocks = new();
    readonly List<StructDef> structs = new();
    int names;

    /// <summary>What begins every HNIR name of C's, so that no function of a program is taken for one of the kernel's or LLVM's (memcpy).</summary>
    public const string Prefix = "c.";
    const string DataInitializer = "$c.init", Entry = "$c.start";
    /// <summary>The library's function a program starts in, and the program's main as it calls it, with argc and argv whatever main takes.</summary>
    public const string LibraryStart = "__nc_start", LibraryMain = "__nc_main";

    /// <summary>The library's source that defines something the program uses and does not define; null where none does.</summary>
    public string? Missing(Dictionary<string, string> library)
    {
        for (int i = 0; i < Entities.Count; i++)
        {
            var entity = Entities[i];
            if (entity.IsExternal && entity.Used is not null && !entity.IsDefined && !entity.IsTentative && entity.Import is null && entity.MathName is null
                && library.TryGetValue(entity.Name, out var path)) return path;
        }
        return null;
    }

    public void Error(string id, string message, SourceSpan? span) => Diagnostics.Add(new FrontendDiagnostic(id, Severity.Error, message, span));

    /// <summary>The program's function or object of an external name.</summary>
    public Linked External(string name)
    {
        if (!external.TryGetValue(name, out var linked)) Entities.Add(external[name] = linked = new Linked(name, Prefix + name, true));
        return linked;
    }

    /// <summary>A function or an object that one unit or one block has: static, or a string literal's array.</summary>
    public Linked Internal(string name)
    {
        var linked = new Linked(name, $"{Prefix}{name}${++names}", false);
        Entities.Add(linked);
        return linked;
    }

    readonly Dictionary<string, Linked> strings = new(StringComparer.Ordinal);

    /// <summary>The array of a string literal, a zero after its bytes; equal ones are one (6.4.5, 7).</summary>
    public Linked String(byte[] text, CType array, int size)
    {
        var key = size + ":" + System.Convert.ToHexString(text);
        if (strings.TryGetValue(key, out var linked)) return linked;
        var data = new byte[text.Length + size];
        text.CopyTo(data, 0);
        linked = Internal("text");
        (linked.Type, linked.Data, linked.IsDefined, linked.IsReadOnly) = (array, data, true, true);
        return strings[key] = linked;
    }

    /// <summary>The HNIR struct of a block of memory: one buffer of its size, of elements as large as its alignment, up to 8 bytes.</summary>
    public StructType Block(long size, int alignment)
    {
        size = Math.Max(size, 1);
        if (blocks.TryGetValue((size, alignment), out var block)) return block;
        int element = Math.Min(alignment, 8);
        while (size % element != 0) element /= 2;
        var name = $"c.block.{size}.{alignment}";
        var type = element switch { 1 => HType.U8, 2 => HType.U16, 4 => HType.U32, _ => HType.U64 };
        structs.Add(new StructDef(name, [new Field("bytes", new FixedBufferType(type, checked((int)(size / element))))]) { Alignment = alignment == element ? 0 : alignment });
        return blocks[(size, alignment)] = new StructType(name);
    }

    /// <summary>The HNIR type objects of a type are kept in: a scalar's own, or a block.</summary>
    public HType Storage(CType type) => type.IsAggregate ? Block(Layout.SizeOf(type), Layout.AlignmentOf(type)) : Layout.Scalar(type);

    /// <summary>The module of the units lowered; null where the program is not whole.</summary>
    public Module? Finish(string name, bool library)
    {
        var functions = new List<Function>();
        var globals = new List<Global>();
        var setup = new List<Stmt>();
        if (!library) DefineLibraryMain();
        foreach (var entity in Entities)
        {
            if (entity.Type.Kind == CKind.Function)
            {
                if (entity.Function is { } function) functions.Add(function);
                else if (entity.MathName is { } mathName && entity.Used is not null) functions.Add(OfMathLibrary(entity, mathName));
                else if (entity.Import is { } import)
                {
                    var imported = Imported(entity, import);
                    functions.Add(imported);
                    if (entity.NeedsForwarder) functions.Add(Forwarder(entity, imported));
                }
                else if (entity.Used is not null) Error(DiagnosticIds.Undefined, $"the function '{entity.Name}' is used and not defined", entity.Used);
                continue;
            }
            if (!entity.IsDefined && !entity.IsTentative)
            {
                if (entity.Used is not null) Error(DiagnosticIds.Undefined, $"the object '{entity.Name}' is used and not defined", entity.Used);
                continue;
            }
            if (entity.Type is { Kind: CKind.Array, Length: null }) entity.Type = CType.Array(entity.Type.Element!, 1);
            globals.Add(GlobalOf(entity));
            foreach (var relocation in entity.Relocations) setup.Add(Relocated(entity, relocation));
        }
        var initializers = ImmutableArray<string>.Empty;
        if (setup.Count > 0)
        {
            setup.Add(new Return(null));
            functions.Add(new Function(DataInitializer, FunctionKind.Static, null, [], HType.Void, [], new Block([.. setup])));
            initializers = [DataInitializer];
        }
        if (!library)
        {
            if (!external.TryGetValue("main", out var main) || main.Function is null) Error(DiagnosticIds.Undefined, "the program has no 'main'", null);
            else functions.Add(Start(main));
        }
        foreach (var diagnostic in Diagnostics)
            if (diagnostic.Severity == Severity.Error) return null;
        return new Module(name, CFrontend.LanguageId, Verifier.PlatformContract, CFrontend.Requires, [], [.. structs], [], [.. functions])
        {
            EntryPoint = library ? null : Entry, DataInitializers = initializers, Globals = [.. globals], Languages = [new LanguageInfo(CFrontend.LanguageId, "C11")],
        };
    }

    Global GlobalOf(Linked entity)
    {
        var type = Storage(entity.Type);
        var global = new Global(entity.HnirName, type) { ThreadLocal = entity.IsThreadLocal };
        if (entity.Data is not { } data) return global;
        if (type is StructType) return global with { Data = [.. data], ReadOnly = entity.IsReadOnly };
        // A pointer's bytes are zeros: any other number is a relocation without a target (Lowerer.Initializers.cs).
        return type is PointerType ? global : global with { Initial = (Const)Constants.Node(Constants.Read(data, 0, entity.Type, Layout), entity.Type, Layout) };
    }

    // The address, or the number a pointer is given ((void *)-1), stored as the program starts: HNIR's data has no addresses.
    static Stmt Relocated(Linked entity, Relocation relocation)
    {
        Expr place = new GlobalRef(entity.HnirName);
        if (entity.Type.IsAggregate) place = Nodes.At(Nodes.Offset(Nodes.AddressOf(place), relocation.At), Nodes.VoidPointer);
        return new Assign(place, Constants.Address(relocation.Target, relocation.Distance));
    }

    Function Imported(Linked entity, (string Library, string Name) import)
    {
        var parameters = entity.Type.Parameters.Select((p, i) => new Parameter("p" + i, Storage(p))).ToImmutableArray();
        return new Function(entity.HnirName, FunctionKind.Static, null, parameters, Storage(entity.Type.Element!), [], new Block([])) { ImportLibrary = import.Library, ImportName = import.Name };
    }

    /// <summary>Where the math library is looked for, and what is joined of it: null where nothing of it is used.</summary>
    public IReadOnlyList<string> MathFolders { get; init; } = [];
    public MathLibrary? JoinedMath { get; private set; }

    // A function that calls the math library's of its name and signature.
    Function OfMathLibrary(Linked entity, string name)
    {
        var parameters = entity.Type.Parameters.Select((p, i) => new Parameter("p" + i, Storage(p))).ToImmutableArray();
        var result = Storage(entity.Type.Element!);
        JoinedMath ??= MathLibrary.Find(MathFolders);
        var called = JoinedMath?.Function(name, [.. parameters.Select(p => p.Type)], result);
        if (called is null)
            Error(DiagnosticIds.LibraryNotFound, JoinedMath is null ? $"'{entity.Name}' needs {MathLibrary.Name}.nlib, which is in none of: {string.Join(", ", MathFolders)}"
                : $"{MathLibrary.Name}.nlib has no '{name}' for '{entity.Name}'", entity.Used);
        return new Function(entity.HnirName, FunctionKind.Static, null, parameters, result, [],
            Statements([new Return(new Call(called ?? "", [.. parameters.Select(p => (Expr)new ParamRef(p.Name))]))]));
    }

    static Function Forwarder(Linked entity, Function imported)
    {
        var call = new Call(imported.Name, [.. imported.Parameters.Select(p => (Expr)new ParamRef(p.Name))]);
        return imported with
        {
            Name = entity.AddressName, ImportLibrary = null, ImportName = null, NullPointersFault = true,
            Body = Statements(imported.Return is VoidType ? [new ExprStmt(call), new Return(null)] : [new Return(call)]),
        };
    }

    static Block Statements(Stmt[] statements) => new([.. statements]);

    // main with the arguments it takes of the two the library's start has.
    void DefineLibraryMain()
    {
        if (!external.TryGetValue(LibraryMain, out var entity) || !external.TryGetValue("main", out var main) || main.Function is not { } defined) return;
        Parameter[] both = [new Parameter("argc", HType.I32), new Parameter("argv", Nodes.VoidPointer)];
        var call = new Call(main.HnirName, [.. both.Take(defined.Parameters.Length).Select(p => (Expr)new ParamRef(p.Name))]);
        entity.IsDefined = true;
        entity.Function = new Function(entity.HnirName, FunctionKind.Static, null, [.. both], HType.I32, [],
            Statements(defined.Return is VoidType ? [new ExprStmt(call), new Return(Nodes.Int(0))] : [new Return(call)]));
    }

    // The entry point: the C library's start, which calls main with its arguments and ends as exit does, or main itself.
    Function Start(Linked main)
    {
        Expr call;
        if (external.TryGetValue(LibraryStart, out var start) && start.Function is not null) call = new Call(start.HnirName, []);
        else
        {
            var arguments = main.Type.Parameters.Select((p, i) => i == 0 ? new Const(0, HType.I32) : (Expr)new Default(Layout.Scalar(p))).ToImmutableArray();
            call = new Call(main.HnirName, arguments);
        }
        return new Function(Entry, FunctionKind.Static, null, [], HType.I32, [], Statements(main.Type.Element!.Kind == CKind.Void
            ? [new ExprStmt(call), new Return(new Const(0, HType.I32))] : [new Return(call)]));
    }
}
