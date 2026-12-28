// The function being lowered and the places its names refer to (TO-DO-PAS "Native Pascal: The First Programs"): its
// parameters, its locals (each made when first named, a name used twice made unique), its Result, the globals, and the
// labels its loops continue at. The program's main block is the entry point, $main, which ends with Halt(ExitCode), as
// Delphi's does; the units' initialization and finalization sections are functions of their own, which the program's
// initializers and finalizers run ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7).
using System.Collections.Immutable;
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    sealed class FunctionContext(RoutineSymbol? routine)
    {
        /// <summary>The routine; null for the main block and the units' initialization and finalization sections.</summary>
        public RoutineSymbol? Routine { get; } = routine;
        /// <summary>
        /// Whether Exit goes to the end of the function's statements (ExitLabel, EndLabel): a unit's section's, whose function
        /// runs what follows them, and a program's main block's, which ends with Halt(ExitCode).
        /// </summary>
        public bool ExitsToEnd { get; init; }
        /// <summary>Whether its source variables are described for a debugger: not under {$L-} or {$D-} (Lowerer.DebugData.cs).</summary>
        public bool Described { get; init; }
        public List<Local> Locals { get; } = [];
        public string? ResultLocal { get; set; }
        /// <summary>
        /// Whether the function's Result is HNIR's ResultPlace, the storage of its result (Documents/architecture/strings-and-
        /// lifetime-v1-draft.md, section 9.2): a managed record's, which its caller gives, begun, and ends, and a template's of a
        /// type parameter of values, given at each instance whose argument is one (Lowerer.Declarations.cs' LowerBody); its
        /// ResultLocal then names no local.
        /// </summary>
        public bool ResultGiven { get; set; }
        /// <summary>A method's Self parameter, the record it was called on (by reference); null outside a method.</summary>
        public string? SelfName { get; set; }
        /// <summary>Whether Self is a class reference: a class method's (Lowerer.ClassReferences.cs).</summary>
        public bool SelfIsClass { get; set; }
        /// <summary>For each loop around the statement, innermost last: the label its Continue goes to, null for HNIR's Continue.</summary>
        public List<string?> ContinueLabels { get; } = [];
        /// <summary>
        /// For each loop around the statement, innermost last: how many case statements were around it, and the label after it
        /// that Break goes to from a case statement in it, made where one does, since HNIR's Break leaves the case's breakable
        /// block (Lowerer.Loops.cs' LowerCase, EnterLoop, LeaveLoop, BreakOut).
        /// </summary>
        public List<(int Cases, string? Label)> LoopBreaks { get; } = [];
        /// <summary>How many case statements, each a breakable block, are around the statement (Lowerer.Loops.cs' LowerCase).</summary>
        public int Cases { get; set; }
        /// <summary>How many try statements are around the statement (Lowerer.Exceptions.cs).</summary>
        public int TryDepth { get; set; }
        /// <summary>In a finally: how many loops were around the try, which Break and Continue may not leave; null outside one.</summary>
        public int? FinallyLoops { get; set; }
        /// <summary>The locals and types of the exception handlers around the statement, innermost last, which raise; raises again.</summary>
        public List<(string Local, TypeSymbol Type)> Handlers { get; } = [];
        /// <summary>The label at the function's end that Exit in a try goes to, so that a finally runs before Result is returned.</summary>
        public string? ExitLabel { get; set; }
        /// <summary>
        /// In a template whose Result is of a type parameter of values: the flag set where the function returns, without which its
        /// end finalizes a Result that a struct's finalizer ends, as the closed function's catch does where its body raises
        /// (Lowerer.Templates.cs' TemplateResultRaised); null elsewhere.
        /// </summary>
        public string? ReturnedFlag { get; set; }
        /// <summary>Whether it calls System's ReturnAddress, whose frame skips its own: it is never inlined (Lowerer.Declarations.cs).</summary>
        public bool TakesReturnAddress { get; set; }
        /// <summary>The anonymous methods of the function and its anonymous methods, and what they capture (Lowerer.Closures.cs).</summary>
        public Closures? Closures { get; set; }
        /// <summary>The routine or anonymous method this function is, among Closures' owners.</summary>
        public ClosureOwner? Owner { get; set; }
        /// <summary>The local holding the function's frame, where it has one; the global holding it, where FrameIsGlobal.</summary>
        public string? FrameLocal { get; set; }
        /// <summary>
        /// Whether FrameLocal names a global: the frame of a program's block or of a unit's initialization section that holds its
        /// inline variables, which its unit releases after its other globals (Lowerer.Closures.cs' MakeFrame).
        /// </summary>
        public bool FrameIsGlobal { get; set; }
        /// <summary>The unit whose globals hold the frame of a program's block or of a unit's initialization section (FrameIsGlobal); null elsewhere.</summary>
        public UnitSymbol? FrameUnit { get; init; }
        /// <summary>An anonymous method's parameter that takes the frame around it, where it is given one.</summary>
        public string? GivenName { get; set; }
        /// <summary>
        /// The statements that make its frame where the frame holds a managed record an anonymous method captures, which run after
        /// its value parameters are copied and its managed locals initialized (Lowerer.Closures.cs' MakeFrame, Lowerer.Declarations.cs'
        /// LowerBody); null otherwise.
        /// </summary>
        public ImmutableArray<Stmt>.Builder? DeferredFrame { get; set; }
        /// <summary>Each value open array parameter's copy of its elements, made on entry, and its type (Lowerer.OpenArrays.cs' CopyOpenArray).</summary>
        public Dictionary<Symbol, (string Copy, HType Type)> OpenArrayCopies { get; } = [];
        /// <summary>
        /// The managed records the statement being lowered made (calls' results), each with its flag, which the statement
        /// finalizes when it ends; null outside a statement (Lowerer.ManagedRecords.cs).
        /// </summary>
        public List<(string Temporary, string Live, TypeSymbol Type)>? ManagedTemporaries { get; set; }
        /// <summary>
        /// The function's kept results that their statements finalize too, by the hidden local's name, with their flags and types
        /// (Lowerer.DiscardedResults.cs' KeptResult, KeepResult).
        /// </summary>
        public Dictionary<string, (string Live, TypeSymbol Type)> StatementResults { get; } = new(StringComparer.Ordinal);
        /// <summary>
        /// What begins the managed records the statement being lowered makes itself (a record constructor's called on the type,
        /// Default(T)'s), which runs when the statement starts, as dcc64 37.0 begins them; null outside a statement
        /// (Lowerer.ManagedRecords.cs, NewManagedRecord).
        /// </summary>
        public ImmutableArray<Stmt>.Builder? ManagedBeginnings { get; set; }
        /// <summary>
        /// A record constructor's call on its type that works on an inline variable it gives its value, and that variable, as
        /// dcc64 37.0 makes it; null otherwise (Lowerer.Statements.cs' LowerStatements, Lowerer.Methods.cs' CallWith).
        /// </summary>
        public (SyntaxNode Call, Expr Place)? ConstructedIn { get; set; }
        /// <summary>
        /// The counted temporaries the statement being lowered made for its calls (open arrays' lists, an Insert's element,
        /// calls evaluated first), which it releases when it ends; null outside a statement (Lowerer.ManagedRecords.cs,
        /// LowerWithTemporaries).
        /// </summary>
        public List<(string Name, HType Type)>? StatementTemporaries { get; set; }
        /// <summary>
        /// The hidden locals that keep an inline routine's arguments in the statement being lowered (a variant made for a
        /// Variant parameter, a call's record or variant result, a call's interface result given to a value parameter),
        /// which the statement, or the condition of an if, while or repeat statement, releases when it ends, as dcc64 37.0
        /// ends an inline routine's parameters where it expands the routine; null outside a statement
        /// (Lowerer.DiscardedResults.cs' InlineParameter).
        /// </summary>
        public List<(string Local, TypeSymbol Type)>? InlineTemporaries { get; set; }
        /// <summary>The hidden locals keeping discarded calls' results, in the order they were made, which the routine's end releases (Lowerer.DiscardedResults.cs).</summary>
        public List<(string Local, TypeSymbol Type)> Discarded { get; } = [];
        /// <summary>The statement lists being lowered, innermost last: the loops around each, and the discarded results it keeps (Lowerer.DiscardedResults.cs).</summary>
        public List<(int Loops, List<(string Local, TypeSymbol Type)> Kept)> DiscardScopes { get; } = [];
        /// <summary>
        /// The statement lists whose managed record's finally is being lowered around their statements after it, each with the
        /// first of what it keeps that finally releases (Lowerer.Statements.cs' LowerStatements); Break and Continue leave
        /// what such a list keeps to those finallys (Lowerer.DiscardedResults.cs' ReleaseLeftBlocks).
        /// </summary>
        public Dictionary<List<(string Local, TypeSymbol Type)>, int> ManagedFloors { get; } = new(ReferenceEqualityComparer.Instance);
        /// <summary>
        /// The hidden locals keeping the results of calls made in expressions, in the order they were made, which the routine's
        /// (a section's, the program's block's) end releases after its discarded results; null where none is kept (Lowerer.DiscardedResults.cs).
        /// </summary>
        public List<(string Local, TypeSymbol Type)>? Results { get; set; }
        /// <summary>
        /// The copies of the dynamic arrays for-in loops go over and their inline variables, in the order they were made, which
        /// each loop's end releases and the routine's end too, after its kept results, for Exit, raise and goto; null outside a
        /// routine's body (Lowerer.ForIn.cs).
        /// </summary>
        public List<(string Local, TypeSymbol Type)>? ForIns { get; set; }
        /// <summary>
        /// The value whose conversion from a variant to an interface its assignment's target takes as it is, in no hidden local
        /// (any place but a property's writer method, an inline variable; Lowerer.Variants.cs' FromVariant).
        /// </summary>
        public ExpressionSyntax? DirectConversion { get; set; }
        /// <summary>The call whose result its assignment's target takes as it is, in no hidden local (a local variable's, a value parameter's, Result's; Lowerer.DiscardedResults.cs).</summary>
        public ExpressionSyntax? DirectResult { get; set; }
        /// <summary>The calls the expressions being lowered evaluate first, by their syntax, with their values (Lowerer.Order.cs).</summary>
        public Dictionary<ExpressionSyntax, Evaluated> Evaluated { get; } = [];
        /// <summary>How many calls whose result the platform gives were evaluated first so far, which a statement's InOrder asks (Lowerer.Order.cs).</summary>
        public int GivenEvaluated { get; set; }
        /// <summary>How many calls whose result the platform gives were lowered so far (Lowerer.ManagedRecords.cs' Made), which Write asks (Lowerer.Write.cs).</summary>
        public int GivenCalls { get; set; }
        /// <summary>
        /// The type parameters of values of the template's calls lowered so far whose result the platform gives at an instance
        /// whose argument has value hooks (Lowerer.Templates.cs' TemplateMade), which Write asks (Lowerer.Write.cs).
        /// </summary>
        public List<HType> GivenTemplates { get; } = [];
        /// <summary>The out arguments the expressions being lowered cleared among their calls, by their syntax, with their places (Lowerer.OutParameters.cs).</summary>
        public Dictionary<ExpressionSyntax, Evaluated> Cleared { get; } = [];
        /// <summary>The nodes of the expressions whose order is being decided, which no expression of their own orders (Lowerer.Order.cs).</summary>
        public HashSet<SyntaxNode> Ordered { get; } = [];
        /// <summary>The locals and parameters whose storage the routine exposes to writes of other types, found when first asked (Lowerer.BooleanBytes.cs).</summary>
        public HashSet<Symbol>? ExposedStorage { get; set; }
        readonly Dictionary<Symbol, string> names = [];
        readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);
        int labels;

        public string Declare(Symbol symbol, string name) => names[symbol] = Unique(name);
        public bool TryGetName(Symbol symbol, out string name) => names.TryGetValue(symbol, out name!);
        public void Bind(Symbol symbol, string name) => names[symbol] = name;
        /// <summary>An open array parameter's High, a parameter of its own.</summary>
        public string DeclareHigh(Symbol symbol, string name) => highs[symbol] = Unique(name + "$high");
        public bool TryGetHigh(Symbol symbol, out string name) => highs.TryGetValue(symbol, out name!);
        readonly Dictionary<Symbol, string> highs = [];

        /// <summary>A new local of a name not used yet in the function, with what a debugger shows of it, if anything (Lowerer.DebugData.cs).</summary>
        public string AddLocal(string name, HType type, VariableDebug? debug = null)
        {
            var unique = Unique(name);
            Locals.Add(new Local(unique, type) { Debug = debug });
            return unique;
        }

        public string NewLabel(string kind) => kind + "$" + ++labels;

        /// <summary>A name of its own for a parameter no symbol declares (a method's Self).</summary>
        public string NewName(string name) => Unique(name);

        string Unique(string name)
        {
            var unique = name;
            for (int i = 2; !used.Add(unique); i++) unique = name + "$" + i;
            return unique;
        }
    }

    FunctionContext current = new(null);

    /// <summary>A variable as a place: a global, or a local of the function being lowered.</summary>
    Expr Variable(VariableSymbol variable, SyntaxNode at)
    {
        // A variable declared absolute: what it overlays, seen as its type (Overlay).
        if (variable.Overlays is { } overlaid) return Overlay(variable, overlaid, at);
        // A variable an anonymous method captures: its frame's field (Lowerer.Closures.cs); a managed record only nested routines
        // use, in its own routine, its own place (a local, Result's ResultPlace), so that a call is given it itself, as dcc64 37.0
        // gives it (OwnManaged).
        if (CapturedOwner(variable) is { } owner) return OwnManaged(variable, at) ?? CapturedPlace(variable, owner, at);
        switch (variable.VariableKind)
        {
            case VariableKind.Global:
                return new GlobalRef(GlobalOf(variable, variable.Type, InitialValue(variable), at));
            case VariableKind.ThreadVar:
                // A thread variable: a global each thread has its own of, the type's zero on each thread at first (TO-DO-PAS
                // "Native Pascal: The Reference's Smaller Gaps").
                return new GlobalRef(GlobalOf(variable, variable.Type, null, at, threadLocal: true));
            case VariableKind.Result when current.ResultLocal is { } result && variable.Container == current.Routine:
                return current.ResultGiven ? new ResultPlace { Span = SpanOf(at) } : new LocalRef(result);
            case VariableKind.Local when variable.Container == current.Routine:
                if (!current.TryGetName(variable, out var name))
                {
                    name = current.AddLocal(variable.Name, SlotType(variable, variable.Type, at), LocalDebug(variable));
                    current.Bind(variable, name);
                    // A local variable of a record type: a use of the type, which runs its class constructor (Lowerer.ClassConstructors.cs).
                    UseRecordType(variable.Type);
                }
                return new LocalRef(name);
            case VariableKind.Local or VariableKind.Result:
                return Refused(at, "a nested routine's use of its outer routine's variables");
            case VariableKind.Self when variable.Container == current.Routine?.BodyRoutine || variable.Container == current.Routine || current.SelfName is null:
                // In an anonymous method, the Self of the method around it, captured (Lowerer.Closures.cs).
                return SelfRef(at) ?? Refused(at, "Self");
            default:
                return Refused(at, "Self");
        }
    }

    Expr ParameterRef(ParameterSymbol parameter, SyntaxNode at) =>
        parameter.Type is null ? Refused(at, "an untyped parameter used as anything but an argument or an address")
        : CapturedOwner(parameter) is { } owner ? OwnManaged(parameter, at) ?? CapturedPlace(parameter, owner, at)
        : parameter.Container == current.Routine && current.TryGetName(parameter, out var name)
            ? new ParamRef(name)
            : Refused(at, "a nested routine's use of its outer routine's parameters");

    /// <summary>The global of a global variable or a typed constant, made when first named.</summary>
    string GlobalOf(Symbol symbol, TypeSymbol? type, object? initial, SyntaxNode? at, bool threadLocal = false)
    {
        // A global declared absolute over another of its type: that one's (VariableSymbol.AbsoluteOf; SysInit's HInstance).
        if (symbol is VariableSymbol { AbsoluteOf: { } target }) return GlobalOf(target, target.Type, InitialValue(target), at);
        // A class variable: a use of its type; a global variable or a typed constant of a class or a record type: of the type,
        // by the global's unit. Either runs the type's class constructor (Lowerer.ClassConstructors.cs).
        if (symbol.Container is TypeSymbol owner) UseType(owner);
        else UseType(type, symbol.Unit);
        if (globalNames.TryGetValue(symbol, out var name)) return name;
        // A C# static field: its global in its library's code (Lowerer.CSharp.cs).
        if (IsCSharp(symbol) && CSharpName(symbol) is { } csharp) return globalNames[symbol] = csharp;
        name = ModuleName(symbol);
        globalNames[symbol] = name;
        // A global of a unit given as a .nlib: the unit's, which its code initializes and finalizes (Lowerer.Libraries.cs).
        if (FromLibrary(symbol) && LibraryGlobal(symbol, name))
        {
            // System's IsLibrary from System's .nlib, False there: set by a library's $init (Lowerer.Exports.cs).
            if (SystemGlobal(symbol, name, HType.Bool) is { } set)
            {
                initContext ??= new FunctionContext(null);
                initStatements.Add(new Assign(new GlobalRef(name), set));
            }
            return name;
        }
        var lowered = SlotType(symbol, type, at);
        // A static array of numbers, Booleans or characters, each element a constant: its bytes the global's data, in the image,
        // writable as dcc64 37.0 places a typed constant, so that nothing copies them at the start (ArrayData).
        if (ArrayData(symbol, type, lowered) is { } data)
        {
            globals.Add(new Global(name, lowered) { Span = SpanOf(symbol.Declaration), Data = data });
            OtherUnitsGlobal(symbol);
            return name;
        }
        Const? value = null;
        // An array's initial value is set by $init, element by element; an instance's typed constant's with the instance's
        // substitution (Lowerer.GenericTypedConstants.cs).
        if (lowered is StructType or ArrayType)
        {
            // A resource string's TResStringRec is set otherwise (Lowerer.ResourceStrings.cs).
            if (type is not null && symbol is not ConstantSymbol { IsResourceString: true } && InitialSyntax(symbol) is { } syntax)
                initializers.Add((name, type, syntax, InstanceOfConstant(symbol)));
        }
        // A typed constant of a generic body whose value each instance gives (TC: Integer = SizeOf(T)): the instance's, which $init
        // sets, lowered with the instance's substitution (Lowerer.GenericTypedConstants.cs).
        else if (type is not null && symbol is ConstantSymbol { ValuedByInstance: true } && InitialSyntax(symbol) is { } byInstance)
            initializers.Add((name, type, byInstance, InstanceOfConstant(symbol)));
        // A typed constant's or an initialized variable's address of a variable, a typed constant or a routine (const P: PInteger =
        // @TC), which $init sets, an instance's typed constant's its own instance's (TO-DO-PAS "Native Pascal: A Generic Body's
        // Typed Constants Per Instance, as dcc64", its probes: P^ 5 and P = @TC True in each instance).
        else if (type is not null && lowered is PointerType && InitialSyntax(symbol) is { } addressed && WithoutParentheses(addressed) is AddressOfExpressionSyntax)
            initializers.Add((name, type, addressed, InstanceOfConstant(symbol)));
        // A typed constant's or an initialized variable's set, of a set type held in an integer (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps").
        else if (initial is SetValue set && type is not null && ShapeOf(type) is { } shape) value = SetConstant(set, shape, at) as Const;
        else if (initial is string or char && lowered is PointerType)
        {
            // A string constant as a PChar or a PAnsiChar (const P: PAnsiChar = 'Text'): its characters' address, which $init
            // sets (Lowerer.AnsiStrings.cs, LiteralChars; TO-DO-PAS "Native Pascal: System.Contnrs and System.AnsiStrings").
            var address = ConstantValue(initial, lowered, at);
            initContext ??= new FunctionContext(null);
            initStatements.Add(new Assign(new GlobalRef(name), address));
        }
        else if (initial is not null) value = ConstantOf(initial, type, lowered, at) as Const;
        // A typed constant's or an initialized variable's class (const K: TBaseClass = TChild): its class reference, which $init
        // sets (TO-DO-PAS "Native Pascal: A Class Reference of a Descendant's Class Reference Type").
        else if (type is not null && TypeRelations.Root(type).TypeKind == TypeKind.ClassReference && InitialSyntax(symbol) is { } reference)
            initializers.Add((name, type, reference, InstanceOfConstant(symbol)));
        // A typed constant's or an initialized variable's routine (var F: TF = Def), of a procedural type or a method pointer
        // (const N: TNotify = TFoo.ClassClick): its delegate, which $init sets before any unit's initialization, as dcc64 37.0's
        // static data holds it (TO-DO-PAS "Native Pascal: A Procedural Global or Typed Constant Initialized With a Routine").
        else if (type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Procedural && InitialSyntax(symbol) is { } routine)
            initializers.Add((name, type, routine, InstanceOfConstant(symbol)));
        // System's HInstance, set by $init, and IsLibrary, true in a library (Lowerer.Exports.cs).
        value = SystemGlobal(symbol, name, lowered) ?? value;
        globals.Add(new Global(name, lowered) { Span = SpanOf(symbol.Declaration), Initial = value, ThreadLocal = threadLocal });
        OtherUnitsGlobal(symbol);
        // A managed record's global: initialized and finalized in its unit's place (Lowerer.ManagedRecords.cs), one given a value
        // initialized over its value (InitializeGlobals). A class variable: in its type's class step (Lowerer.ClassConstructors.cs).
        // In a unit lowered for its .nlib, another unit's global is the program's to initialize, finalize and release. A typed
        // constant, an initialized variable and a thread variable of a custom managed record are the binder's E2635, E2632 and
        // E2653, as dcc64 37.0's (Binder.ManagedInDeclaration), so what reaches here of them is what dcc64 compiles: an old-style
        // object type's holding one, whose typed constant and thread variable dcc64 neither initializes nor finalizes, and a
        // thread variable of a record of Assign alone (TO-DO-PAS "Native Pascal: What dcc64 Compiles of a Custom Managed Record's
        // Declarations, Compiled", its probes).
        if (type is not null && IsManaged(type) && !OtherUnitsGlobal(symbol) && !threadLocal && symbol is not (ConstantSymbol or FieldSymbol { IsClassVar: true }))
            managedGlobals.Add((name, type, symbol));
        return name;
    }

    /// <summary>A global variable's initial value (<c>var X: Integer = 1;</c>); null for none.</summary>
    object? InitialValue(VariableSymbol variable) =>
        variable.Declaration is VarDeclarationSyntax { InitializerToken.Text: "=", Initializer: { } initializer } ? compilation.GetConstantValue(initializer) : null;

    /// <summary>
    /// $main, the program's entry ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section 5.7, item
    /// 2): its block, ended as Delphi's is, with Halt(ExitCode), which runs the program's finalizers and ends the process with
    /// ExitCode as a finalization section leaves it; Exit in the block goes to its end. A library's block, which it may not
    /// have (<c>library L; exports F; end.</c>), the same way, but returning ExitCode, as $library (Lowerer.Exports.cs). The
    /// initialization and finalization sections of the units compiled from their source are functions of their own, lowered
    /// first (LowerUnitSection); the program's initializers and finalizers run them (Lowerer.ClassConstructors.cs, PlaceUnitParts).
    /// </summary>
    void LowerMain(CompoundStatementSyntax? body, SyntaxNode program)
    {
        foreach (var unit in compilation.InitializationOrder)
            if (unit != compilation.MainUnit && unit.Library is null && unit.Syntax is UnitSyntax)
            {
                LowerUnitSections(unit, unit.CodeName + InitializationName, isFinalization: false);
                LowerUnitSections(unit, unit.CodeName + FinalizationName, isFinalization: true);
            }
        current = new FunctionContext(null) { ExitsToEnd = !libraryMode, Described = DescribesVariables(body ?? program), FrameUnit = compilation.MainUnit };
        var statements = ImmutableArray.CreateBuilder<Stmt>();
        SyntaxNode at = body ?? program;
        // A program that joins no C# code holds its output, written out as dcc64 37.0's programs write it (System's _HoldOutput;
        // TO-DO-PAS "Native Pascal: A Text File's Buffer at Its End and Output's Buffer for Write Without a File"), on its
        // block's begin for a debugger, where Delphi's stops first.
        if (!libraryMode && !compilation.ReachesCSharp)
            statements.Add(new ExprStmt(new H.Call(SystemFunction("_HoldOutput"), [])) { Span = body is not null ? TokenSpan(body.BeginKeyword) : null });
        // Where the program's part starts: its class constructors and its globals' Initialize (Lowerer.ClassConstructors.cs).
        mainStart = statements.Count;
        // The anonymous methods of the block (Lowerer.Closures.cs), its frame made after the program's part, as dcc64 37.0 makes it.
        if (body is not null) FindClosures([body], EntryName, null, statements, at);
        sectionUnit = compilation.MainUnit;
        // The program's block, which keeps its calls' results until it ends (Lowerer.DiscardedResults.cs).
        if (body is not null) KeepingResults(body, kept => { LowerStatement(body, kept); EndLabel(kept); }, statements);
        sectionUnit = null;
        // Its end, Halt and the return, on its block's end for a debugger (Lowerer.Statements.cs' Spanned).
        H.SourceSpan? end = body is not null ? TokenSpan(body.EndKeyword) : null;
        if (libraryMode) statements.Add(new ExprStmt(new H.Call(SystemFunction("_WriteFlush"), [])) { Span = end });
        else statements.Add(new ExprStmt(new H.Call(SystemFunction("_Halt"), [ExitCodeValue(at)])) { Span = end });
        statements.Add(new Return(ExitCodeValue(at)) { Span = end });
        mainLength = statements.Count;
        functions.Add(new Function(EntryName, FunctionKind.Static, null, [], HType.I32, [.. current.Locals], new H.Block(statements.ToImmutable()))
            { Span = SpanOf(at) });
    }

    /// <summary>The label Exit goes to (Leave) at the end of a unit's section's or the main block's statements, where an Exit went to it.</summary>
    void EndLabel(ImmutableArray<Stmt>.Builder into)
    {
        if (current.ExitsToEnd && current.ExitLabel is { } exit) into.Add(new H.Label(exit));
    }
}
