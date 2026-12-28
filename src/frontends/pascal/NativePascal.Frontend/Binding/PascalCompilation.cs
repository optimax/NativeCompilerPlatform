// A Native Pascal compilation (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): a program (or a unit, library or
// package) and the units it uses, found, parsed and bound in DCC's order. A unit named in a uses clause is compiled when
// the clause is read: its interface at once (and the interfaces it uses, a cycle of interfaces being F2047), its
// implementation before the code after the clause, so its diagnostics come first, as DCC's do. Implementations may use
// each other in a cycle: each needs only the others' interfaces. A fatal error (a unit not found, a circular reference,
// a file that does not parse) ends the compilation there, as it ends DCC's.
using NativeCompiler.FrontendContract;
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Lowering;
using NativePascal.Frontend.Symbols;
using NativePascal.Helpers;

namespace NativePascal.Frontend.Binding;

/// <summary>Where a compilation finds its units and include files, and what it defines.</summary>
public sealed class CompilationOptions
{
    /// <summary>Folders units are looked for in after the main source's own (npas's -U).</summary>
    public IReadOnlyList<string> UnitPaths { get; init; } = [];
    /// <summary>
    /// The prefixes a unit's name is tried with when it is not found as written (Delphi's unit scope names): with the
    /// default, <c>uses SysUtils</c> finds <c>System.SysUtils</c> and <c>uses ComObj</c> finds <c>System.Win.ComObj</c>, as
    /// in a new Delphi project.
    /// </summary>
    public IReadOnlyList<string> UnitScopeNames { get; init; } = ["System", "Winapi", "System.Win"];
    /// <summary>The run-time library's folder, searched last; by default <see cref="RuntimeLibrary.Folder"/>.</summary>
    public string? RuntimeLibraryFolder { get; init; }
    /// <summary>Conditional symbols besides Delphi 13's own.</summary>
    public IReadOnlyCollection<string> Defines { get; init; } = [];
    /// <summary>Folders include files are looked for in after the including file's own.</summary>
    public IReadOnlyList<string> IncludePaths { get; init; } = [];
    /// <summary>Reads a file by its full path, or gives null where there is none; by default the file system.</summary>
    public Func<string, SourceText?>? ReadFile { get; init; }
    /// <summary>
    /// Units given as .nlib files (npas's -l; TO-DO-PAS "Native Pascal: Units as .nlib"): a uses clause that names one binds
    /// its view, the unit's interface without bodies, and its source is not looked for.
    /// </summary>
    public IReadOnlyList<UnitLibrary> Libraries { get; init; } = [];
    /// <summary>
    /// Libraries of another language given as .nlib files, C# libraries and the native core, each read for its declarations
    /// alone (DeclaredLibrary; TO-DO-PAS "Native Pascal: A C# Library Bound by Its Declarations"), which the Pascal view of their
    /// namespaces is made from (ViewOf; Documents/architecture/pascal-csharp-across-draft.md, sections 8.2 and 8.3), each
    /// namespace a unit of the binder's lookup (NamespaceUnit; TO-DO-PAS "Native Pascal: C#'s Namespaces as Units").
    /// </summary>
    public IReadOnlyList<DeclaredLibrary> DeclaredLibraries { get; init; } = [];
    /// <summary>
    /// Whether the compilation links against NativeCore.dll (--shared-core): NativeCore is always reached and ordered
    /// even when the Pascal source does not name a C# namespace, so exceptions and TObject unify with NativeCore.dll.
    /// </summary>
    public bool SharedCore { get; init; }
    /// <summary>
    /// Whether the compilation builds a unit as a library DLL (--target library): orders and joins C# and Pascal
    /// dependencies for the library image as a program or DLL build does.
    /// </summary>
    public bool LibraryImage { get; init; }
    /// <summary>
    /// The native core's .nlib beside npas (NativeCore.nlib), taken where a uses clause names a namespace that no Pascal unit and
    /// no C# library given has and no core is given (PascalCompilation.LoadUnit; Documents/architecture/pascal-csharp-across-draft.md,
    /// section 8.4, question 5's answer (a)); null for none.
    /// </summary>
    public string? CoreBeside { get; init; }
    /// <summary>
    /// The native core's cache folder (npas's NativeCoreFolders.Cache: runtime\NativeCore.cache beside the core's source), looked
    /// in where CoreBeside has no core (PascalCompilation.CoreInCache; TO-DO-PAS "npas: The Core Looked For in the Core's Cache
    /// Too"); null for none.
    /// </summary>
    public string? CoreCache { get; init; }
    /// <summary>
    /// The correctly rounded math library's .nlib files given (npas's -l and --reference, or found by the platform as a library's
    /// dependency), and the folders it is looked for in after them, in their order (MathLibrary.Find; Documents/architecture/
    /// core-math-library-v1-draft.md, section 8.2): npas's library folders, the core's file's folder and the core's cache.
    /// </summary>
    public IReadOnlyList<string> MathLibraries { get; init; } = [];
    /// <inheritdoc cref="MathLibraries"/>
    public IReadOnlyList<string> MathFolders { get; init; } = [];
    /// <summary>
    /// Whether a run-time library unit is taken from its .nlib beside its source, where that is the source's (its lowering's
    /// Source hash), as a unit given as a .nlib is (TO-DO-PAS "Native Pascal: The Run-Time Library as .nlib Files").
    /// </summary>
    public bool RuntimeLibraryNlibs { get; init; }
    /// <summary>
    /// Whether a used unit with errors of its binding is followed by the compilation of the rest, its F2063 reported and the
    /// compilation failing, rather than ending it, as dcc64 37.0 does (npas's --past-unit-errors; PascalCompilation.StopAfterErrors;
    /// TO-DO-PAS "Native Pascal: A Switch to Compile On Past a Used Unit's Errors"). A used unit's syntax errors still end it.
    /// </summary>
    public bool PastUnitErrors { get; init; }
    /// <summary>The target platform being compiled for (default: Windows x64).</summary>
    public TargetDescription Target { get; init; } = TargetDescription.WindowsX64;
    /// <summary>Optional target-specific predefined conditional symbols (null defaults to Win64).</summary>
    public IReadOnlyList<string>? PlatformSymbols { get; init; }
    /// <summary>Additional source documents supplied on the command line (e.g., extra <c>partial unit</c> companion files).</summary>
    public IReadOnlyList<SourceText> AdditionalSources { get; init; } = [];
    /// <summary>Enumerates files matching a search pattern in a folder for partial-unit companion discovery; by default <see cref="Directory.EnumerateFiles(string, string)"/>.</summary>
    public Func<string, string, IEnumerable<string>>? EnumerateFiles { get; init; }
}

public sealed class PascalCompilation
{
    readonly CompilationOptions options;
    readonly ParseOptions parseOptions;
    readonly Dictionary<string, UnitSymbol> unitsByName = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// The names two units of the build have (TO-DO-PAS "Native Pascal: Units of One Name From Two Modules"): two .nlib files
    /// from two modules, or found by their files. A uses clause names such a unit with its module in front, or by its file;
    /// the name alone is NP0004.
    /// </summary>
    readonly HashSet<string> sharedNames = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The unit bound from each .nlib (a class compared by reference), so that each is bound once, whatever name finds it.</summary>
    readonly Dictionary<UnitLibrary, UnitSymbol> libraryUnits = [];
    /// <summary>The .nlib files uses clauses name by their files (in 'X.nlib'), by their full paths.</summary>
    readonly Dictionary<string, UnitLibrary> fileLibraries = new(StringComparer.OrdinalIgnoreCase);
    readonly List<UnitSymbol> units = [];
    readonly List<SyntaxTree> trees = [];
    readonly Queue<UnitSymbol> implementations = new();
    readonly List<AsterDiagnostic> diagnostics = [];
    // The main source's parser diagnostics (ParseMain), the next of them to report among the binding's (NextSyntaxError),
    // whether it has syntax errors or E2067, and whether it has syntax errors besides E2067.
    IReadOnlyList<AsterDiagnostic>? mainSyntaxErrors;
    int nextSyntaxError;
    bool mainBoundAfterErrors;
    bool mainHasSyntaxErrors;
    // A used unit's parser diagnostics that do not stop the compilation, by its source, and the next of them to report (Parse).
    readonly Dictionary<SourceText, (IReadOnlyList<AsterDiagnostic> Found, int Next)> unitParserDiagnostics = [];
    // The units compiled from their sources, each with the name in the uses clause that first named it and its file's name,
    // and those with errors (LoadUnit, MarkInError, StopAfterErrors).
    readonly Dictionary<UnitSymbol, (SyntaxNode At, string File)> usedAt = [];
    readonly HashSet<UnitSymbol> unitsInError = [];
    readonly Dictionary<SyntaxNode, Symbol> references = [];
    readonly Dictionary<SyntaxNode, ExpressionSyntax> withObjects = [];
    readonly Dictionary<LabelSymbol, LabeledStatementSyntax> labelStatements = [];
    readonly Dictionary<SyntaxNode, (TypeSymbol? Type, object? Value)> expressions = [];
    readonly Dictionary<SyntaxNode, RoutineSymbol> operators = [];
    readonly Dictionary<ForInStatementSyntax, ForInEnumerator> enumerators = [];
    /// <summary>The generic types' and routines' instances, one for each definition and list of type arguments (Binder.Generics.cs).</summary>
    internal readonly Dictionary<GenericKey, Symbol> Instances = [];
    /// <summary>
    /// The instances of each generic definition with an argument an anonymous dynamic array or a generic type's that each unit
    /// or program has made or named, in that order, with their arguments: those another such argument there may make again,
    /// as dcc64's do in the unit it compiles (Binder.SharedInstance; TO-DO-PAS "Native Pascal: Anonymous Array Instances Apart
    /// Between Units in a Build From Sources").
    /// </summary>
    internal readonly Dictionary<(UnitSymbol? Unit, Symbol Definition), List<(TypeSymbol[] Arguments, Symbol Instance)>> ArrayInstances = [];
    /// <summary>
    /// The unit or program that last made or named each instance (Binder.Taken), whose instances the lowering chooses among
    /// for those the instance's body names (Lowerer.Generics.cs), as dcc64's linker keeps the last unit's copy of its code.
    /// </summary>
    internal readonly Dictionary<Symbol, UnitSymbol?> InstanceUnits = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// The generic types' instances made with each instance, in the order made, while its parts were made (Binder.PopulateMaking:
    /// a field's, an ancestor's, a nested type's type; Binder.Instantiate: a generic routine's instance's parameter's or result's),
    /// as dcc64 37.0 makes them together, so that the lowering starts them where that one is named (Lowering/Lowerer.ClassConstructors.cs'
    /// PlaceInstances).
    /// </summary>
    internal readonly Dictionary<Symbol, List<Symbol>> InstancesMadeWith = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// Those of them that are System's TArray&lt;X&gt;'s instance, of TArray&lt;X&gt; in place of each such array, the first made in
    /// its unit (Binder.Made): their such arguments are TArray&lt;X&gt;'s HNIR type, X[] (Lowering/Lowerer.TypeArguments.cs).
    /// </summary>
    internal readonly HashSet<Symbol> SystemArrayInstances = new(ReferenceEqualityComparer.Instance);
    /// <summary>The binder, kept for the instances the lowering makes in generic bodies (Lowering/Lowerer.Generics.cs).</summary>
    internal Binder? Specializer { get; private set; }
    readonly string mainFolder;
    readonly string? libraryFolder;

    PascalCompilation(SourceText main, CompilationOptions options)
    {
        this.options = options;
        parseOptions = new ParseOptions { Defines = options.Defines, PlatformSymbols = options.PlatformSymbols, IncludePaths = options.IncludePaths, ReadFile = options.ReadFile };
        mainFolder = Path.GetDirectoryName(main.Path) is { Length: > 0 } folder ? folder : Path.GetFullPath(".");
        libraryFolder = options.RuntimeLibraryFolder ?? RuntimeLibrary.Folder;
        foreach (var group in options.Libraries.GroupBy(l => l.Name, StringComparer.OrdinalIgnoreCase))
            if (group.Count() > 1) sharedNames.Add(group.Key);
        declaredLibraries = DeclaredLibrary.Twins(options.DeclaredLibraries, options.Libraries);
        System = SystemUnit.Create(options.Target.PointerSize, out var types);
        Types = types;
    }

    /// <summary>The target platform being compiled for.</summary>
    public TargetDescription Target => options.Target;
    /// <summary>The target pointer size in bytes (4 on Win32, 8 on 64-bit).</summary>
    public int PointerSize => options.Target.PointerSize;

    /// <summary>The program, library, unit or package compiled; null where its file did not parse.</summary>
    public UnitSymbol? MainUnit { get; private set; }
    /// <summary>The System unit: its built-in symbols, and its source's from the run-time library.</summary>
    public UnitSymbol System { get; }
    /// <summary>The units bound, in the order they were found.</summary>
    public IReadOnlyList<UnitSymbol> Units => units;
    /// <summary>The trees parsed, the main source's first after System's.</summary>
    public IReadOnlyList<SyntaxTree> Trees => trees;
    /// <summary>
    /// The order the units' initialization sections run in: each after the units it uses, System first, the program last. In a
    /// program or library that reaches C# (ReachesCSharp), each C# library's place among them too, a unit of its own
    /// (UnitSymbol.CSharpLibrary; OrderInitialization): after the libraries and the Pascal units it was built against, before
    /// the first unit whose code names one of its namespaces (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a
    /// Pascal Build"; Documents/architecture/pascal-csharp-across-draft.md, section 8.5).
    /// </summary>
    public IReadOnlyList<UnitSymbol> InitializationOrder { get; private set; } = [];

    /// <summary>
    /// The build's C# libraries and the native core, each read for its declarations (DeclaredLibrary): those given, and the core
    /// beside npas or in the core's cache where a uses clause took it (CompilationOptions.CoreBeside and CoreCache).
    /// </summary>
    public IReadOnlyList<DeclaredLibrary> DeclaredLibraries => declaredLibraries;
    readonly List<DeclaredLibrary> declaredLibraries;

    /// <summary>
    /// Whether the build reaches the C# libraries' code: a source names what a C# namespace's view declares (ReachedView), or a
    /// unit given as a .nlib was built against one of the build's C# libraries (its manifest names it). A program or a library
    /// that does joins their code (PascalFrontend.Compile) and lists their initializers in its order (InitializationOrder).
    /// </summary>
    public bool ReachesCSharp { get; private set; }

    /// <summary>
    /// The units the compilation links without a uses clause naming them: System.Variants where the program uses variants
    /// (TO-DO-PAS "Native Pascal: Variants"), whose routines the compiler calls, as Delphi's compiler links its Variants unit.
    /// Their names are visible only where a uses clause names them; they are initialized before the program's units.
    /// </summary>
    public IReadOnlyList<UnitSymbol> ImplicitUnits => implicitUnits;
    readonly List<UnitSymbol> implicitUnits = [];

    /// <summary>The unit of the variants' conversions and operators, linked where a program uses variants.</summary>
    public const string VariantsUnitName = "System.Variants";
    /// <summary>The System unit's TFileRec, which a file type is laid out as (TypeSymbol.FileRecord); null before System.pas's interface is bound.</summary>
    internal TypeSymbol? FileRecord { get; private set; }
    /// <summary>The parser's and the binder's diagnostics, in the order they were found.</summary>
    public IReadOnlyList<AsterDiagnostic> Diagnostics => diagnostics;
    public bool HasErrors => diagnostics.Any(d => d.Severity >= DiagnosticSeverity.Error);

    /// <summary>Whether an error has been reported in a source so far (Binder.BindTypecast's TRI(O), which dcc64 37.0 reports only before any).</summary>
    internal bool HasErrorIn(SourceText source) => diagnostics.Any(d => d.Severity >= DiagnosticSeverity.Error && d.Source == source);

    internal BuiltinTypes Types { get; }
    /// <summary>The helpers declared anywhere in the compilation, whose members a type's member lookup falls back on.</summary>
    internal List<TypeSymbol> Helpers { get; } = [];

    /// <summary>The symbol a name in the source was bound to (an identifier, a generic name, a member's name), or null.</summary>
    public Symbol? GetSymbol(SyntaxNode name) => references.TryGetValue(name, out var symbol) ? symbol : null;

    /// <summary>Every name in the sources bound to a symbol (GetSymbol), searched for a routine's names (Lowerer.InlineCalls.cs).</summary>
    internal IReadOnlyDictionary<SyntaxNode, Symbol> References => references;

    /// <summary>An expression's type as the binder gives it (TO-DO-PAS "Native Pascal: Expressions, Overloads and Conversions"); null where it is not known.</summary>
    public TypeSymbol? GetType(ExpressionSyntax expression) => expressions.TryGetValue(expression, out var bound) ? bound.Type : null;

    /// <summary>The class operator of a record a binary or unary operator applies (TO-DO-PAS "Native Pascal: Records and Managed Records"); null for a built-in operator.</summary>
    public RoutineSymbol? GetOperator(SyntaxNode node) => operators.TryGetValue(node, out var routine) ? routine : null;

    /// <summary>The enumerator a for-in loop over a class, record or interface uses (TO-DO-PAS "Native Pascal: Enumerators"); null for any other loop.</summary>
    public ForInEnumerator? GetEnumerator(ForInStatementSyntax forIn) => enumerators.TryGetValue(forIn, out var enumerator) ? enumerator : null;

    /// <summary>A constant expression's value (see <see cref="ConstantSymbol.Value"/>); null for any other expression.</summary>
    public object? GetConstantValue(ExpressionSyntax expression) => expressions.TryGetValue(expression, out var bound) ? bound.Value : null;

    /// <summary>
    /// Whether an integer constant has the type an untyped one takes (a literal's, a folded expression's: Integer, Cardinal,
    /// Int64 or UInt64) rather than one a typecast gave it, in the expression or in a constant's declaration; its symbol, or
    /// the one its name is bound to where it is null. The binder ranks such a constant by its value among overloads and
    /// among a record's Implicit operators, and the lowering chooses the operator by it as the binder did. + of a typed
    /// constant of 4 or 8 bytes and not of one of 8 bytes keep its type (F(+Integer(5)) an Integer, F(not Int64(5)) an
    /// Int64), + of a narrower one and not of a narrower one or of an untyped one rank by their values (F(+Byte(5)) and
    /// F(not (Int64(5) + 1)) a ShortInt), as - and the binary operators do, as dcc64 37.0 ranks them (TO-DO-PAS "Native
    /// Pascal: A Variant Given an 8-Byte Operation's Constant, as dcc64's").
    /// </summary>
    internal bool IsUntypedInteger(ExpressionSyntax syntax, TypeSymbol? type, Symbol? symbol)
    {
        bool integerType = type == Types.Integer || type == Types.Cardinal || type == Types.Int64 || type == Types.UInt64;
        for (int depth = 0; depth < 8; depth++)
        {
            var expression = syntax;
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (integerType && expression is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken or SyntaxKind.NotKeyword } unary
                && GetType(unary.Operand) is { } operandType && TypeRelations.Root(operandType) is { TypeKind: TypeKind.Integer } operandRoot)
            {
                if ((TypeLayout.Of(operandRoot).Size ?? 0) < (unary.OperatorToken.Kind == SyntaxKind.PlusToken ? 4 : 8)) return true;
                syntax = unary.Operand;
                symbol = null;
                continue;
            }
            // Ord of a constant ranks by its value whatever its type (Ord('A') a ShortInt 65, its type a Word), as dcc64 37.0
            // ranks it (TO-DO-PAS "Native Pascal: Ord's Result of Its Argument's Size").
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } ord
                && SymbolOf(ord.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Ord }) return true;
            // So do Low and High of an integer type or value, of an array and of a string (Low(B) of a Byte a ShortInt 0, Low(OA)
            // of an open array too, its type an Int64), as dcc64 37.0 ranks them (TO-DO-PAS "Native Pascal: Low and High
            // Typed and Checked as dcc64's").
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } bound && type is not null
                && TypeRelations.Root(type).TypeKind == TypeKind.Integer
                && SymbolOf(bound.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Low or Intrinsic.High }) return true;
            if (!integerType) return false;
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } invocation && SymbolOf(invocation.Expression) is TypeSymbol)
                return false;
            // A true constant each instance of a generic type gives, named through a closed instance (TBox<Integer>.RC, K =
            // TBox<Integer>.RC), keeps its Int64, as dcc64 37.0 ranks it, an operation of it ranking by its value (TO-DO-PAS
            // "Native Pascal: A Generic Body's SizeOf(T) Constant in a Typed Constant and Through a Closed Instance, as dcc64").
            if ((symbol ?? SymbolOf(expression)) is ConstantSymbol { IsByInstance: true }) return false;
            if ((symbol ?? SymbolOf(expression)) is not ConstantSymbol { IsTyped: false, ValueSyntax: { } declared }) return true;
            syntax = declared;
            symbol = null;
        }
        return true;

        Symbol? SymbolOf(ExpressionSyntax name) => GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name);
    }

    /// <summary>
    /// The type a case statement compares its selector and its labels as, as dcc64 37.0 compares them (TO-DO-PAS "Native
    /// Pascal: NativeInt and NativeUInt Typed as dcc64 Types Them"): an 8-byte integer's (Int64, UInt64, NativeInt,
    /// NativeUInt, a subrange of one) Integer, the selector cut to its 32 bits (the lowering's LowerCase) and each label
    /// beyond it W1012 and cut (the binder's BindCaseLabel), so that case I64 of 5000000000 matches 705032704; a Variant's
    /// Integer too, the selector converted as a variant given to an Integer (banker's rounding, EVariantTypeCastError,
    /// EVariantOverflowError) and its labels Integer constants (E2010 'Integer' and 'Char'; TO-DO-PAS "Native Pascal: A
    /// Variant Case Selector"); another type itself.
    /// </summary>
    internal TypeSymbol CaseSelectorType(TypeSymbol type) =>
        TypeRelations.Root(type).TypeKind == TypeKind.Variant
        || TypeRelations.Root(type).TypeKind == TypeKind.Integer && Conversions.IntegerSizeAndSign(type).Size == 8 ? Types.Integer : type;

    /// <summary>
    /// Whether a constant is a typecast's, T(X), in the expression or in the declaration of an untyped constant it names
    /// (CS = TSS(66)), which dcc64 37.0 gives the type whatever its value: TSS(66) and TColor(3) are taken where a subrange's
    /// or an enumeration's other constants beyond its bounds are not (TO-DO-PAS "Native Pascal: A Constant Pointer Cast to a
    /// Subrange").
    /// </summary>
    internal bool IsTypecastConstant(ExpressionSyntax syntax, Symbol? symbol)
    {
        for (int depth = 0; depth < 8; depth++)
        {
            var expression = syntax;
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } invocation && SymbolOf(invocation.Expression) is TypeSymbol)
                return true;
            if ((symbol ?? SymbolOf(expression)) is not ConstantSymbol { IsTyped: false, ValueSyntax: { } declared }) return false;
            syntax = declared;
            symbol = null;
        }
        return false;

        Symbol? SymbolOf(ExpressionSyntax name) => GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name);
    }

    /// <summary>An untyped integer constant's value (IsUntypedInteger), by which a record's Implicit operators are chosen (Conversions.Operator); null for another expression.</summary>
    internal decimal? UntypedIntegerValue(ExpressionSyntax expression, TypeSymbol? type, Symbol? symbol) =>
        GetConstantValue(expression) switch
        {
            long signed when IsUntypedInteger(expression, type, symbol) => signed,
            ulong unsigned when IsUntypedInteger(expression, type, symbol) => unsigned,
            _ => null,
        };

    /// <summary>
    /// Whether a constant is untyped as dcc64 37.0 takes it in an integer operation and for a variant's kind (TO-DO-PAS
    /// "Native Pascal: The Types of Integer Operations as dcc64's"): a literal, an operator's result (Integer(40) + 2 too),
    /// Succ or Pred of one, a constant declared as one; not a typecast's, a typed function's (Length, SizeOf, High, Ord,
    /// Abs) or a constant of System's without a declaration (MaxInt), which keep their types. Unlike IsUntypedInteger, by
    /// which overloads rank a constant, it does not take a typed function's value as untyped. An operation of 8 bytes
    /// keeps its type (Int64(5) + 1 a variant's varInt64, SizeOf 8; 5000000000 - 4999999999 an Int64 too), and so do + of
    /// any constant (+Byte(5) a varLongWord, +Integer(5) a varInteger) and not of a typed one of 8 bytes (not Int64(5) a
    /// varInt64; not Integer(5) and not -Int64(5) untyped), while - is untyped (-Int64(5) a varShortInt), as dcc64 37.0
    /// takes them (TO-DO-PAS "Native Pascal: A Variant Given an 8-Byte Operation's Constant, as dcc64's").
    /// </summary>
    internal bool IsUntypedConstant(ExpressionSyntax expression)
    {
        for (int depth = 0; depth <= 8; depth++)
        {
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (expression is BinaryExpressionSyntax)
                return GetType(expression) is not { } operation || TypeLayout.Of(TypeRelations.Root(operation)).Size is not 8;
            if (expression is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken }) return false;
            if (expression is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.NotKeyword } not)
                return IsUntypedConstant(not.Operand) || GetType(not.Operand) is not { } operand || TypeLayout.Of(TypeRelations.Root(operand)).Size is not 8;
            if (expression is LiteralExpressionSyntax or UnaryExpressionSyntax) return true;
            // Low and High of a short string are untyped (High(S5) of a string[5] a variant's varByte), as dcc64 37.0 takes them
            // (TO-DO-PAS "Native Pascal: A Dynamic Array's Length and High as NativeInt").
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } bound
                && SymbolOf(bound.Expression) is RoutineSymbol { Intrinsic: Intrinsic.High or Intrinsic.Low }
                && GetType(bound.Arguments.Arguments[0].Expression) is { } bounded && TypeRelations.IsShortString(TypeRelations.Root(bounded)))
                return true;
            // Succ or Pred of an integer constant narrower than 8 bytes is untyped whatever its argument (Succ(Cardinal(5)) a
            // variant's varByte), of an 8-byte one as its argument is (Succ(Int64(5)) a varInt64), as dcc64 37.0 takes them
            // (TO-DO-PAS "Native Pascal: Succ and Pred of Typed Constants Folded as dcc64").
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call
                && SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Succ or Intrinsic.Pred })
            {
                if (GetType(call.Arguments.Arguments[0].Expression) is { } argument && TypeRelations.Root(argument) is { TypeKind: TypeKind.Integer } integer
                    && TypeLayout.Of(integer).Size < 8 && GetConstantValue(call) is long or ulong) return true;
                expression = call.Arguments.Arguments[0].Expression;
            }
            // Sqr of an integer constant whose 64 bits are within an Integer's or a Cardinal's values is untyped (Sqr(Byte(200))
            // a variant's varWord); beyond them it is an Int64's (Binder.FoldIntrinsic), as dcc64 37.0 takes them (TO-DO-PAS
            // "Native Pascal: Abs and Sqr of Constants Folded Wrapped").
            else if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } square
                && SymbolOf(square.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Sqr })
                return GetConstantValue(square) is long or ulong && (GetType(square) == Types.Integer || GetType(square) == Types.Cardinal);
            else if (SymbolOf(expression) is ConstantSymbol { IsTyped: false, ValueSyntax: { } declared })
                expression = declared;
            else
                return false;
        }
        return false;

        Symbol? SymbolOf(ExpressionSyntax name) => GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name);
    }

    /// <summary>
    /// Whether SizeOf takes an integer constant by its value, as dcc64 37.0 does (TO-DO-PAS "Native Pascal: SizeOf of an
    /// Untyped Integer Constant as dcc64's"): an untyped one (IsUntypedConstant), or Ord of one (SizeOf(Ord(5)) 1,
    /// SizeOf(Ord(300)) 2), parenthesized or named by an untyped constant declared as one; not a typecast's or a typed
    /// function's (SizeOf(Byte(5)) 1, SizeOf(Integer(5)) and SizeOf(Abs(-5)) 4, SizeOf(Ord(Integer(5))) 4, SizeOf(Ord('A')) a
    /// Word's 2). Ord of an enumeration's value is of the least type that holds the enumeration's values, as dcc64 37.0
    /// sizes it (Binder.OrdResult: SizeOf(Ord(eC)) 1 of three values, SizeOf(Ord(b0)) 2 of 0..256).
    /// </summary>
    internal bool IsSizedByValue(ExpressionSyntax expression)
    {
        for (int depth = 0; depth <= 8; depth++)
        {
            if (IsUntypedConstant(expression)) return true;
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } ord && SymbolOf(ord.Expression) is RoutineSymbol { Intrinsic: Intrinsic.Ord })
            {
                var argument = ord.Arguments.Arguments[0].Expression;
                if (GetConstantValue(ord) is not (long or ulong) || GetType(argument) is not { } type) return false;
                if (TypeRelations.Root(type).TypeKind != TypeKind.Integer) return false;
                expression = argument;
            }
            else if (SymbolOf(expression) is ConstantSymbol { IsTyped: false, ValueSyntax: { } declared })
                expression = declared;
            else
                return false;
        }
        return false;

        Symbol? SymbolOf(ExpressionSyntax name) => GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name);
    }

    /// <summary>
    /// Whether an integer constant is + of an unsigned operand (an untyped constant from 0, one of an unsigned type, SizeOf's
    /// value, such a + again), parenthesized or named by an untyped constant declared as one, which dcc64 37.0 takes as an
    /// Integer of values from 0 (U + K of K = +5 not warned of; Binder.IntegerUnary's TakenUnsigned, which a constant's name
    /// does not keep; TO-DO-PAS "Native Pascal: A Variant Given an 8-Byte Operation's Constant, as dcc64's").
    /// </summary>
    internal bool IsTakenUnsignedConstant(ExpressionSyntax expression)
    {
        for (int depth = 0; depth <= 8; depth++)
        {
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (expression is UnaryExpressionSyntax { OperatorToken.Kind: SyntaxKind.PlusToken } plus)
            {
                var operand = plus.Operand;
                if (IsUntypedConstant(operand)) return GetConstantValue(operand) is ulong or long and >= 0;
                // Compared unlifted, as Stage 0 compiles no lifted decimal operator.
                return GetType(operand) is { } type && TypeRelations.Root(type).Low is { } low && low >= 0 || IsSizeOfConstant(operand) || IsTakenUnsignedConstant(operand);
            }
            if (GetSymbol(expression is MemberAccessExpressionSyntax access ? access.Name : expression)
                is not ConstantSymbol { IsTyped: false, Value: long or ulong, ValueSyntax: { } declared }) return false;
            expression = declared;
        }
        return false;
    }

    /// <summary>
    /// Whether an integer constant is SizeOf's value, parenthesized or named by an untyped constant declared as one, which
    /// dcc64 37.0 takes as an Integer of values from 0, an old-style object's too; not SizeOf of an Int64, which is no
    /// constant (SizeOf(T) in a generic body, a constant each instance gives of it), as dcc64 types it (TO-DO-PAS "Native
    /// Pascal: SizeOf(T) in a True Constant Inside a Generic Body, as dcc64": a Variant of it a varInt64).
    /// </summary>
    internal bool IsSizeOfConstant(ExpressionSyntax expression)
    {
        for (int depth = 0; depth <= 8; depth++)
        {
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (expression is InvocationExpressionSyntax { Arguments.Arguments.Count: 1 } call)
                return SymbolOf(call.Expression) is RoutineSymbol { Intrinsic: Intrinsic.SizeOf } && GetType(call) != Types.Int64;
            if (SymbolOf(expression) is not ConstantSymbol { IsTyped: false, ValueSyntax: { } declared }) return false;
            expression = declared;
        }
        return false;

        Symbol? SymbolOf(ExpressionSyntax name) => GetSymbol(name is MemberAccessExpressionSyntax access ? access.Name : name);
    }

    /// <summary>
    /// The compilation of a main source. Where its binding finds errors that dcc64 37.0's parser finds by the types (ForceError),
    /// the compilation again, its sources parsed with them, the main source and the used units, which reports them and reads
    /// on after them as dcc64 does (ParseOptions.ForcedErrors; TO-DO-PAS "Native Pascal: Ranges in an Open Array's Bracketed
    /// List", "Native Pascal: A Property Accessor's Dot in a Used Unit and After a class var Accessor, as dcc64"); and again,
    /// a few times at most, while a binding finds errors its parses were not given, which only the reading after those given
    /// reaches (a second accessor's end that the first parse's skip from an error passed over).
    /// </summary>
    public static PascalCompilation Create(SourceText main, CompilationOptions? options = null)
    {
        options ??= new CompilationOptions();
        var compilation = new PascalCompilation(main, options);
        compilation.Compile(main);
        for (int round = 0; round < 4 && compilation.ForcedErrorsNotGiven(); round++)
        {
            var given = new Dictionary<string, Dictionary<int, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var forced in new[] { compilation.forcedBefore, compilation.forcedErrors })
                foreach (var (path, errors) in forced ?? new Dictionary<string, Dictionary<int, string>>())
                {
                    if (!given.TryGetValue(path, out var into)) given[path] = into = [];
                    foreach (var (position, expected) in errors)
                        if (expected == ParseOptions.ReadOnAt) into[position] = expected;
                        else into.TryAdd(position, expected);
                }
            var again = new PascalCompilation(main, options) { forcedBefore = given };
            again.Compile(main);
            compilation = again;
        }
        return compilation;
    }

    /// <summary>
    /// Whether this compilation's binding found errors to force (ForceError) that its parses were not given, or a token where
    /// a forced comma's skip stops (ParseOptions.ReadOnAt) that they were given another error at.
    /// </summary>
    bool ForcedErrorsNotGiven() => forcedErrors.Any(pair => pair.Value.Any(error => !WasForcedAt(pair.Key, error.Key)
        || error.Value == ParseOptions.ReadOnAt && forcedBefore![pair.Key][error.Key] != ParseOptions.ReadOnAt));

    bool WasForcedAt(string path, int position) => forcedBefore?.TryGetValue(path, out var given) == true && given.ContainsKey(position);

    // Errors that dcc64 37.0's parser finds by the types, which the binder finds (ForceError): by their source's path, their
    // tokens' offsets and what E2029 says was expected there; those this compilation's parses were given; the main source.
    readonly Dictionary<string, Dictionary<int, string>> forcedErrors = new(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, Dictionary<int, string>>? forcedBefore;
    SourceText? mainSource;

    /// <summary>
    /// An error that dcc64 37.0's parser finds at a token by the types, where Aster's grammar has none (a range in a bracketed
    /// list given to an open array, WriteLn(), Include() and Exclude() without their arguments or with a third, class of
    /// TOuter.TInner, a property's accessor's end): kept for the second parse of its source, the main source's or a used
    /// unit's (Create), which reports it and skips from it as dcc64 does. True where the parser reports it (a missing token,
    /// the parser's skip made, none, the first compilation's), false where the binder is to (a token of a source of no path,
    /// of a .nlib's view, or one a later compilation's parse was not given, kept for the next).
    /// </summary>
    internal bool ForceError(SyntaxToken token, string expected) => token.IsMissing || ForceError(token.Source, token.Position, expected);

    /// <summary>
    /// ForceError at the token at a position of a source, one the parser skipped too (an assignment's := after a System
    /// routine's arguments read on past a semicolon taken as their comma; Binder.Cuts.cs' ForceCallClose).
    /// </summary>
    internal bool ForceError(SourceText source, int position, string expected)
    {
        if (source.Path is not { Length: > 0 } path || source != mainSource && !parsedUnitSources.Contains(source)) return false;
        if (!forcedErrors.TryGetValue(path, out var errors)) forcedErrors[path] = errors = [];
        // Where a forced comma's skip stops (the binder's CommaReadOn), the read on replaces an error forced there before the
        // comma was (an intrinsic's parenthesis missing at that semicolon: I := Abs(Length(S, 1);).
        if (expected == ParseOptions.ReadOnAt) errors[position] = expected;
        else errors.TryAdd(position, expected);
        return forcedBefore is null || WasForcedAt(path, position);
    }

    /// <summary>Whether this compilation's parse of a source was given an error at a token of it (ForceError).</summary>
    internal bool WasForced(SourceText? source, int position) => source?.Path is { Length: > 0 } path && WasForcedAt(path, position);

    /// <summary>What an error forced at a token of a source that this compilation's parse was given says was expected there (ForceError), empty for none of the parser's; null where none was forced.</summary>
    internal string? ForcedExpectation(SourceText? source, int position) =>
        source?.Path is { Length: > 0 } path && forcedBefore?.TryGetValue(path, out var given) == true && given.TryGetValue(position, out var expected) ? expected : null;

    /// <summary>The errors forced at a source's tokens that its parse is given (ForceError); null for none.</summary>
    IReadOnlyDictionary<int, string>? ForcedIn(SourceText source) =>
        source.Path is { Length: > 0 } path && forcedBefore?.TryGetValue(path, out var given) == true ? given : null;

    /// <summary>The parse options of a source: the build's, with the errors forced at its tokens (ForcedIn).</summary>
    ParseOptions ParseOptionsFor(SourceText source) => ForcedIn(source) is not { } forced ? parseOptions : new ParseOptions
    {
        Defines = parseOptions.Defines, PredefinedSymbols = parseOptions.PredefinedSymbols, PlatformSymbols = parseOptions.PlatformSymbols, IncludePaths = parseOptions.IncludePaths,
        ReadFile = parseOptions.ReadFile, Environment = parseOptions.Environment, ForcedErrors = forced,
    };

    void Compile(SourceText main)
    {
        var binder = new Binder(this);
        Specializer = binder;
        try
        {
            Register(System, "System");
            // The System unit compiled itself (npas --emit-nlib System.pas; TO-DO-PAS "Native Pascal: The Run-Time Library as
            // .nlib Files"): the main source is System, not a second unit of its name.
            bool mainIsSystem = string.Equals(Path.GetFileNameWithoutExtension(main.Path), "System", StringComparison.OrdinalIgnoreCase);
            var systemPath = libraryFolder is null ? null : Path.Combine(libraryFolder, "System.pas");
            var systemSource = mainIsSystem ? main : systemPath is null ? null : Read(systemPath);
            // System given as a .nlib (npas's -l), or its .nlib beside its source: its view.
            var systemLibrary = mainIsSystem ? null
                : options.Libraries.FirstOrDefault(l => string.Equals(l.Name, "System", StringComparison.OrdinalIgnoreCase))
                ?? (systemSource is null ? null : RuntimeNlib("System", systemSource));
            if (systemSource is not null || systemLibrary is not null)
            {
                var systemSyntax = systemLibrary is not null ? ParseView(systemLibrary) : Parse(systemSource!).Root as UnitSyntax;
                System.Library = systemLibrary;
                if (systemSyntax is not null)
                {
                    System.Syntax = systemSyntax;
                    binder.BindInterface(System);
                    // Text and file, the System unit's built-in file types, laid out as its TFileRec, as the file types bound
                    // after it are: the layout each was made with (no size) left for TFileRec's.
                    FileRecord = System.Interface.Find("TFileRec")?.OfType<TypeSymbol>().FirstOrDefault();
                    foreach (var symbol in (System.Interface.Find("Text") ?? []).Concat(System.Interface.Find("file") ?? []))
                        if (symbol is TypeSymbol { TypeKind: TypeKind.File } fileType && FileRecord is not null)
                        {
                            fileType.FileRecord = FileRecord;
                            fileType.Layout = null;
                        }
                    RunImplementations(binder);
                }
            }

            var tree = mainIsSystem && System.Syntax is { } bound ? null : ParseMain(main);
            switch (tree?.Root)
            {
                case null:
                    MainUnit = System;
                    break;
                case UnitSyntax unitSyntax:
                    MainUnit = new UnitSymbol(Binder.NameOf(unitSyntax.Name), UnitKind.Unit, unitSyntax) { PointerSize = PointerSize };
                    Register(MainUnit, MainUnit.Name);
                    DiscoverPartialParts(MainUnit, unitSyntax, main);
                    binder.BindInterface(MainUnit);
                    break;
                case ProgramSyntax programSyntax:
                    var kind = programSyntax.Keyword?.Kind == SyntaxKind.LibraryKeyword ? UnitKind.Library : UnitKind.Program;
                    var name = programSyntax.Name is null ? Path.GetFileNameWithoutExtension(main.Path) : Binder.NameOf(programSyntax.Name);
                    MainUnit = new UnitSymbol(name, kind, programSyntax) { PointerSize = PointerSize };
                    Register(MainUnit, name);
                    binder.BindProgram(MainUnit);
                    break;
                case PackageSyntax packageSyntax:
                    MainUnit = new UnitSymbol(Binder.NameOf(packageSyntax.Name), UnitKind.Package, packageSyntax) { PointerSize = PointerSize };
                    Register(MainUnit, MainUnit.Name);
                    binder.BindPackage(MainUnit);
                    break;
            }
            RunImplementations(binder);
            LinkVariants(binder);
            ReachesCSharp = declaredLibraries.Count > 0 && (options.SharedCore || ReachedView is not null
                || units.Any(u => u.Library is { } library && library.Manifest.Dependencies.Any(d => DeclaredNamed(d.Name) is not null)));
            LinkCSharpDependencies(binder);
        }
        catch (FatalErrorException fatal)
        {
            // The compilation ends there: the main source's syntax errors before it are reported, those after it not, but
            // where too many errors stop it among them first (E2226, Binder.Found).
            var stop = fatal.Diagnostic;
            try
            {
                binder.ReadTo(stop.Source, stop.Span.Start);
            }
            catch (FatalErrorException tooMany)
            {
                stop = tooMany.Diagnostic;
            }
            if (mainSyntaxErrors is not null) nextSyntaxError = mainSyntaxErrors.Count;
            diagnostics.Add(stop);
        }
        catch (StopCompilationException)
        {
        }
        // A tree with syntax errors is bound for its diagnostics alone: what its binding cannot take ends it there; a used unit's
        // F2063 then, its diagnostics reported.
        catch (Exception) when (mainBoundAfterErrors || unitsWithSyntaxErrors.Count > 0)
        {
            if (units.FirstOrDefault(u => u.Syntax?.Source is { } s && unitsWithSyntaxErrors.Contains(s)) is { } broken && broken.Syntax?.Source is { } brokenSource
                && usedAt.TryGetValue(broken, out var used))
            {
                binder.ReadTo(brokenSource, int.MaxValue);
                diagnostics.Add(BindingErrors.CouldNotCompileUnit(used.At.Source!, used.At.Span, used.File));
                if (mainSyntaxErrors is not null) nextSyntaxError = mainSyntaxErrors.Count;
                unitParserDiagnostics.Clear();
            }
        }
        try
        {
            binder.ReadToEnd();
        }
        catch (FatalErrorException tooMany)
        {
            diagnostics.Add(tooMany.Diagnostic);
        }
        PrefixSharedNames();
        if (MainUnit is not null) InitializationOrder = OrderInitialization([.. implicitUnits, MainUnit], CSharpOrdered() ? InitializedAfter : null);
    }

    // ----- C# libraries' parts and their order (TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their Order in a Pascal Build";
    // Documents/architecture/pascal-csharp-across-draft.md, sections 8.4 and 8.5) -----

    /// <summary>
    /// The build's C# library of a manifest's name, ignoring case; a dependency's Prefix::Name by its name, the twin of that prefix
    /// where the build has two of the name (DeclaredLibrary.Prefix); null where none is.
    /// </summary>
    internal DeclaredLibrary? DeclaredNamed(string name)
    {
        var separator = name.IndexOf("::", StringComparison.Ordinal);
        var prefix = separator >= 0 ? name[..separator] : null;
        if (separator >= 0) name = name[(separator + 2)..];
        var named = declaredLibraries.Where(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        return named.FirstOrDefault(l => prefix is not null && string.Equals(l.Prefix, prefix, StringComparison.OrdinalIgnoreCase)) ?? named.FirstOrDefault();
    }

    /// <summary>Whether a program's or a library's order has the C# libraries' places: one that reaches C#.</summary>
    bool CSharpOrdered() => ReachesCSharp && (MainUnit?.UnitKind is UnitKind.Program or UnitKind.Library || options.LibraryImage);

    /// <summary>The unit standing for each C# library in the order of initialization (UnitSymbol.CSharpLibrary), made when asked.</summary>
    readonly Dictionary<DeclaredLibrary, UnitSymbol> csharpUnits = [];
    /// <summary>The Pascal units each C# library was built against, as the build has them (LinkCSharpDependencies).</summary>
    readonly Dictionary<DeclaredLibrary, List<UnitSymbol>> csharpDependencies = [];
    /// <summary>The views of C#'s namespaces each unit's own sources name, by the unit's syntax (Reference).</summary>
    readonly Dictionary<SyntaxNode, List<NamespaceView>> reachedViews = [];

    UnitSymbol CSharpUnit(DeclaredLibrary library)
    {
        if (!csharpUnits.TryGetValue(library, out var unit))
            csharpUnits[library] = unit = new UnitSymbol(library.Name, UnitKind.Unit, null) { PointerSize = PointerSize, CSharpLibrary = library, InterfaceBound = true, ImplementationBound = true };
        return unit;
    }

    /// <summary>The build's C# libraries that declare a type in a view's namespace, in the build's order.</summary>
    internal IEnumerable<DeclaredLibrary> LibrariesOf(NamespaceView view) =>
        declaredLibraries.Where(l => view.Modules.Contains(l.Module.Length > 0 ? l.Module : l.Name, StringComparer.OrdinalIgnoreCase)
            && l.Declarations.Any(t => string.Equals(t.Container, view.Name, StringComparison.Ordinal)));

    /// <summary>
    /// The C# libraries a unit's code names, each once, in the order met: those of the namespaces its uses clauses name, where
    /// they name them, then those of the namespaces its sources reach otherwise (System.Console through Pascal's System), which a
    /// unit's .nlib records among its dependencies by their declarations' hash (PascalFrontend.EmitUnit).
    /// </summary>
    internal IReadOnlyList<DeclaredLibrary> CSharpLibrariesOf(UnitSymbol unit)
    {
        var found = new List<DeclaredLibrary>();
        foreach (var used in unit.InterfaceUses.Concat(unit.ImplementationUses))
            if (used.View is { } view)
                foreach (var library in LibrariesOf(view))
                    if (!found.Contains(library)) found.Add(library);
        foreach (var partSyntax in AllSyntaxesOf(unit))
            if (reachedViews.TryGetValue(partSyntax, out var views))
                foreach (var view in views)
                    foreach (var library in LibrariesOf(view))
                        if (!found.Contains(library)) found.Add(library);
        return found;
    }

    static List<SyntaxNode> AllSyntaxesOf(UnitSymbol unit)
    {
        var list = new List<SyntaxNode>();
        if (unit.Parts.Count > 0)
            foreach (var part in unit.Parts) list.Add(part.Syntax);
        else if (unit.Syntax is { } syntax)
            list.Add(syntax);
        return list;
    }

    /// <summary>
    /// The names a unit's .nlib starts after (Module.InitializeAfter; the across draft's section 8.5): its interface's and then
    /// its implementation's uses clauses, System first, each namespace's unit as the C# libraries that declare the namespace, by
    /// their manifests' names; then the C# libraries its sources reach otherwise; each once.
    /// </summary>
    internal IReadOnlyList<string> InitializeAfterNames(UnitSymbol unit)
    {
        var after = new List<string>();
        void Add(string name)
        {
            if (!after.Contains(name, StringComparer.OrdinalIgnoreCase)) after.Add(name);
        }
        foreach (var used in unit.InterfaceUses.Concat(unit.ImplementationUses))
            if (used == unit) continue;
            else if (used.View is { } view)
                foreach (var library in LibrariesOf(view)) Add(library.Name);
            else Add(used.Name);
        foreach (var library in CSharpLibrariesOf(unit)) Add(library.Name);
        return after;
    }

    /// <summary>
    /// What a unit starts after in a program or library that reaches C# (OrderInitialization): a Pascal unit, the units its
    /// interface and then its implementation use, then the C# libraries its code names otherwise (a .nlib's by its code's
    /// InitializeAfter, a source's by the namespaces it reaches), and the program every C# library of the build at its end; a C#
    /// namespace's unit, the C# libraries that declare it; a C# library, the libraries and Pascal units it was built against
    /// (its manifest's dependencies), the core's naming none (its dependencies are its compiler, references and source).
    /// </summary>
    IReadOnlyList<UnitSymbol> InitializedAfter(UnitSymbol unit)
    {
        if (unit.CSharpLibrary is { } csharp)
        {
            if (csharp.IsCore) return [];
            var after = new List<UnitSymbol>();
            foreach (var dependency in csharp.Manifest.Dependencies)
                if (DeclaredNamed(dependency.Name) is { } library) after.Add(CSharpUnit(library));
            if (csharpDependencies.TryGetValue(csharp, out var pascal)) after.AddRange(pascal);
            return after;
        }
        if (unit.View is { } view) return [.. LibrariesOf(view).Select(CSharpUnit)];
        var used = new List<UnitSymbol>(unit.InterfaceUses);
        used.AddRange(unit.ImplementationUses);
        if (unit.Library is { } nlib)
        {
            foreach (var name in nlib.Code.InitializeAfter)
                if (DeclaredNamed(name) is { } library) used.Add(CSharpUnit(library));
            // Each twin C# library its code reaches, which its InitializeAfter names by the name alone: by its manifest's
            // Prefix::Name (TO-DO-PAS "Native Pascal: A Twin C# Library's Namespace Named Alone, and a Unit's .nlib That
            // Reaches a Twin").
            foreach (var dependency in nlib.Manifest.Dependencies)
                if (dependency.Name.Contains("::", StringComparison.Ordinal) && DeclaredNamed(dependency.Name) is { Prefix: not null } twin)
                    used.Add(CSharpUnit(twin));
        }
        else used.AddRange(CSharpLibrariesOf(unit).Select(CSharpUnit));
        if (unit == MainUnit) used.AddRange(declaredLibraries.Select(CSharpUnit));
        return used;
    }

    /// <summary>
    /// The Pascal units the build's C# libraries were built against (their manifests' dependencies that name no C# library of
    /// the build), loaded and bound in a program or library that reaches C#, so that each is started before the C# library and
    /// its code joined, where no uses clause names it (the across draft's section 8.4): a unit's .nlib, as a uses clause takes it,
    /// before its source; a unit of the name the build has already. One not found is left to PascalFrontend, which refuses it
    /// (F2613), and one of another hash too (F2051). The core's dependencies name no library. A dependency `Prefix::Name`, one of
    /// two units of one name (the across draft's section 8.3, "Twins"), is the unit of that name and hash the build has bound.
    /// </summary>
    void LinkCSharpDependencies(Binder binder)
    {
        if (!CSharpOrdered() || MainUnit?.Syntax is not { } at) return;
        foreach (var library in declaredLibraries)
        {
            if (library.IsCore) continue;
            var pascal = new List<UnitSymbol>();
            foreach (var dependency in library.Manifest.Dependencies)
            {
                if (DeclaredNamed(dependency.Name) is not null || string.Equals(dependency.Name, MainUnit.Name, StringComparison.OrdinalIgnoreCase)) continue;
                if (dependency.Name.IndexOf("::", StringComparison.Ordinal) is var separator and >= 0)
                {
                    var name = dependency.Name[(separator + 2)..];
                    foreach (var twin in units.Where(u => u.Library is { } nlib && string.Equals(u.Name, name, StringComparison.OrdinalIgnoreCase)
                        && (nlib.Manifest.DeclarationsHash == dependency.Hash || nlib.Manifest.Source == dependency.Hash)))
                        if (!pascal.Contains(twin)) pascal.Add(twin);
                    continue;
                }
                try
                {
                    var unit = LoadUnit(dependency.Name, null, at);
                    if (unit.View is not null) continue;
                    if (!unit.InterfaceBound) binder.BindInterface(unit);
                    RunImplementations(binder);
                    if (!pascal.Contains(unit)) pascal.Add(unit);
                }
                catch (FatalErrorException fatal) when (fatal.Diagnostic.Id == "F2613")
                {
                }
            }
            csharpDependencies[library] = pascal;
        }
    }

    /// <summary>
    /// Each unit given as a .nlib whose name another unit of the build has: its HNIR names under its module's (CodePrefix, with
    /// a number where two of them are from modules of one name), its code renamed to match (UnitLibrary.OwnNames, the
    /// platform's rule NlibOwnNames, the build's other units' names kept; Renamed), and so is the code of each .nlib built with
    /// it (its manifest's dependency by its hash), with the names derived from the unit's (constructors, interface thunks,
    /// queries) that code made itself, so that it and the other unit are joined side by side. A unit compiled from its source
    /// keeps its names. A C# library built against such a unit (its manifest's dependency `Prefix::Name`, or `Name`, of the unit's
    /// hash) has its code renamed by the unit's rule as a client's (the across draft's section 8.3, "Twins"; section 8.11, item
    /// 8), as the C# frontend renames it (DeclaredViews.Codes): what the unit's code and its own define that the rule changes, but
    /// a constant's name (NlibOwnNames.Map); ncs names the unit's own names under its prefix already, which the rule leaves.
    /// </summary>
    void PrefixSharedNames()
    {
        var renamed = new List<(UnitLibrary Library, string Prefix)>();
        foreach (var group in units.Where(u => u.Library is not null).GroupBy(u => u.Name, StringComparer.OrdinalIgnoreCase))
        {
            var named = group.ToList();
            if (named.Count < 2 && !units.Any(u => u.Library is null && string.Equals(u.Name, group.Key, StringComparison.OrdinalIgnoreCase))) continue;
            for (int i = 0; i < named.Count; i++)
            {
                var unit = named[i];
                var module = unit.Library!.Module.Length > 0 ? unit.Library.Module : unit.Library.Name;
                var prefix = named.Count(u => string.Equals(u.Library!.Module, unit.Library.Module, StringComparison.OrdinalIgnoreCase)) > 1 ? module + "$" + (i + 1) : module;
                unit.CodePrefix = prefix;
                renamed.Add((unit.Library, prefix));
            }
        }
        if (renamed.Count == 0) return;
        var unitNames = units.Select(u => u.Name).Distinct(StringComparer.Ordinal).ToList();
        foreach (var unit in units)
            if (unit.Library is { } library)
            {
                var map = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var (original, prefix) in renamed)
                    if (original == library || library.Manifest.Dependencies.Any(d => string.Equals(d.Name, original.Name, StringComparison.OrdinalIgnoreCase)
                        && (d.Hash == original.Manifest.DeclarationsHash || d.Hash == original.Manifest.Source)))
                        foreach (var (name, prefixed) in original.OwnNames(prefix, original == library ? null : library.Code, unitNames)) map[name] = prefixed;
                if (map.Count == 0) continue;
                // A constant of its name would be renamed with it (HnirRenaming): refused rather than changed.
                var constants = NativeCompiler.Hnir.HnirRenaming.Constants(library.Code);
                if (map.Keys.FirstOrDefault(constants.Contains) is { } clash && unit.Syntax is UnitSyntax syntax)
                {
                    Report(BindingErrors.SharedNameConstant(syntax.Name.Source!, syntax.Name.Span, unit.Name, clash));
                    continue;
                }
                unit.Library = library.Renamed(map);
            }
        foreach (var csharp in declaredLibraries)
        {
            var against = renamed.Where(r => csharp.Manifest.Dependencies.Any(d => (d.Hash == r.Library.Manifest.DeclarationsHash || d.Hash == r.Library.Manifest.Source)
                && string.Equals(d.Name.IndexOf("::", StringComparison.Ordinal) is var at and >= 0 ? d.Name[(at + 2)..] : d.Name, r.Library.Name, StringComparison.OrdinalIgnoreCase))).ToList();
            if (csharp.IsCore || against.Count == 0 || csharp.Code is not { } code) continue;
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (original, prefix) in against)
            {
                var names = NativeCompiler.Modules.NlibOwnNames.Defined(original.Code).Concat(NativeCompiler.Modules.NlibOwnNames.Defined(code));
                foreach (var (name, prefixed) in NativeCompiler.Modules.NlibOwnNames.ForUnit(prefix, original.Name, unitNames).Map(code, names)) map[name] = prefixed;
            }
            csharp.RenameCode(map);
        }
    }

    /// <summary>
    /// System.Variants, loaded and bound where the program or a unit it uses names a variant type or makes a variant (an
    /// operator's on one), and the run-time library has the unit; nothing where it is the unit being compiled.
    /// </summary>
    void LinkVariants(Binder binder)
    {
        if (MainUnit is null || libraryFolder is null || string.Equals(MainUnit.Name, VariantsUnitName, StringComparison.OrdinalIgnoreCase)) return;
        static bool IsVariant(TypeSymbol? type) => type is not null && TypeRelations.Root(type).TypeKind == TypeKind.Variant;
        // System's own declarations (PVariant, TVarRec's VVariant) name the type without making one.
        var system = System.Syntax?.Source;
        if (!references.Any(pair => pair.Value is TypeSymbol type && IsVariant(type) && pair.Key.Source != system)
            && !expressions.Any(pair => IsVariant(pair.Value.Type) && pair.Key.Source != system)) return;
        var variants = LoadUnit(VariantsUnitName, null, MainUnit.Syntax!);
        if (!variants.InterfaceBound) binder.BindInterface(variants);
        RunImplementations(binder);
        if (!implicitUnits.Contains(variants)) implicitUnits.Add(variants);
    }

    /// <summary>The SysInit unit's name (the run-time library's Units\SysInit.pas).</summary>
    public const string SysInitUnitName = "SysInit";

    /// <summary>SysInit's name and the names its interface declares that System does not, which a source names to use it (SysInitFor).</summary>
    static readonly string[] SysInitNames = [SysInitUnitName, "ModuleIsLib", "ModuleIsPackage", "ModuleIsCpp"];

    /// <summary>
    /// SysInit, loaded (not bound) for a unit or a program whose tokens name it or a name it declares that System does not
    /// (SysInitNames), which Delphi's units use after System without naming it (TO-DO-PAS "Native Pascal: The SysInit Unit";
    /// Binder.UseSysInit): so a program that names none of them does not build it. Null for one that names none, for System
    /// and SysInit themselves, and where there is no run-time library.
    /// </summary>
    internal UnitSymbol? SysInitFor(UnitSymbol unit)
    {
        if (unit == System || libraryFolder is null || string.Equals(unit.Name, SysInitUnitName, StringComparison.OrdinalIgnoreCase)) return null;
        if (unit.Syntax is not { } primarySyntax) return null;
        foreach (var partSyntax in AllSyntaxesOf(unit))
        {
            if (partSyntax.FirstToken()?.Source is not { } source) continue;
            // The text first, which nearly every source passes: its tokens only where it holds one of the names, in a comment perhaps.
            if (!SysInitNames.Any(name => source.Text.Contains(name, StringComparison.OrdinalIgnoreCase))) continue;
            if (partSyntax.DescendantTokens().Exists(token => token.Kind == SyntaxKind.IdentifierToken
                && SysInitNames.Contains(token.ValueText, StringComparer.OrdinalIgnoreCase)))
                return LoadUnit(SysInitUnitName, null, primarySyntax, unit);
        }
        return null;
    }

    /// <summary>
    /// The correctly rounded math library that what the build joins records by its declarations' hash (Documents/architecture/
    /// core-math-library-v1-draft.md, section 8.2, item 1): the native core's, or a unit's .nlib's whose code calls it, found by
    /// PascalFrontend before the lowering, which joins it where nothing calls it; null where nothing records one or it is not found.
    /// </summary>
    public MathLibrary? RecordedMath { get; internal set; }
    MathLibrary? linkedMath, defaultMath;
    bool defaultMathFound;
    string? mathError;

    /// <summary>The folders the correctly rounded math library was looked for in (DefaultMath), each once, for F2613's text.</summary>
    internal List<string> MathSearched { get; } = [];

    /// <summary>The correctly rounded math library the lowering called (LinkCoreMath), which a unit's .nlib records; null for none.</summary>
    public MathLibrary? LinkedMath => linkedMath;

    /// <summary>The correctly rounded math library the build joins (Lowerer.LibraryParts): the one recorded, else the one called; null for none.</summary>
    public MathLibrary? JoinedMath => RecordedMath ?? linkedMath;

    /// <summary>
    /// The correctly rounded math library of no recorded hash (the draft's section 8.2, items 2 and 3), looked for once: among the
    /// files given, else in the folders, the first folder's newest (MathLibrary.Find); null where none is.
    /// </summary>
    internal MathLibrary? DefaultMath()
    {
        if (!defaultMathFound)
        {
            defaultMathFound = true;
            defaultMath = MathLibrary.Find(options.MathLibraries, options.MathFolders, null, MathSearched);
        }
        return defaultMath;
    }

    /// <summary>
    /// The correctly rounded math library, taken when the lowering first reaches a transcendental function (Lowerer.CoreMath.cs),
    /// as Delphi's compiler links its Variants unit, so that a program that uses none needs none: the one recorded (RecordedMath),
    /// else DefaultMath. Null with F2613's text where none is found.
    /// </summary>
    internal MathLibrary? LinkCoreMath(out string? error)
    {
        if (linkedMath is null && mathError is null)
        {
            linkedMath = RecordedMath ?? DefaultMath();
            if (linkedMath is null) mathError = MathLibrary.NotFound("Sin, Cos, ArcTan, Ln, Exp and System.Math's transcendental functions call", null, MathSearched);
        }
        error = mathError;
        return linkedMath;
    }

    /// <summary>Binds the implementations of the units whose interfaces are bound, until none is left.</summary>
    internal void RunImplementations(Binder binder)
    {
        while (implementations.Count > 0) binder.BindImplementation(implementations.Dequeue());
    }

    internal void QueueImplementation(UnitSymbol unit) => implementations.Enqueue(unit);

    internal void Report(AsterDiagnostic diagnostic) => diagnostics.Add(diagnostic);

    /// <summary>
    /// A name bound to a symbol; NP0007 where the symbol is one Pascal cannot use of a C# library's view and the name is in the
    /// program's own sources (a routine's where a call chooses it: Binder.CheckUsable).
    /// </summary>
    internal void Reference(SyntaxNode name, Symbol symbol)
    {
        references[name] = symbol;
        MarkUsed(name, symbol);
        if (viewsByText.Count == 0) return;
        if (symbol is not RoutineSymbol && NotUsableIn(name.Source, symbol) is { } notUsable) Specializer?.ReportNotUsable(name, notUsable);
        if (name.Source is not { } source || viewsByText.ContainsKey(source) || symbol.Unit?.View is not { } view) return;
        ReachedView ??= (name, symbol is UnitSymbol ? view.Name : view.DisplayName(symbol) ?? symbol.Name);
        // The views each unit's own sources name, by the unit's syntax, whose C# libraries its code names (CSharpLibrariesOf).
        SyntaxNode root = name;
        while (root.Parent is { } parent) root = parent;
        if (!reachedViews.TryGetValue(root, out var views)) reachedViews[root] = views = [];
        if (!views.Contains(view)) views.Add(view);
    }

    /// <summary>
    /// The first name of the program's own sources bound to what a C# namespace's view declares (the namespace's unit too), and
    /// that declaration as C#'s declarations name it; null where none is. A program or a library that has one joins the C#
    /// libraries' code (ReachesCSharp; TO-DO-PAS "Native Pascal: Lowering Against a C# Library's Code"), and a unit built as a
    /// .nlib records the C# libraries its code names (CSharpLibrariesOf; TO-DO-PAS "Native Pascal: C# Libraries' Parts and Their
    /// Order in a Pascal Build").
    /// </summary>
    internal (SyntaxNode Name, string Display)? ReachedView { get; private set; }

    // ----- The Pascal views of C#'s namespaces (TO-DO-PAS "Native Pascal: The Pascal View of a C# Library") -----

    /// <summary>The build's C# libraries' declarations by namespace, read when a view is first asked for.</summary>
    CSharpViews? csharpViews;
    /// <summary>The views generated, by their texts and by their namespaces' names.</summary>
    readonly Dictionary<SourceText, NamespaceView> viewsByText = [];
    readonly Dictionary<string, NamespaceView> viewsByName = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The scope the views name each other's units in (ViewUnitsScope).</summary>
    readonly ViewUnitsScope viewUnits = new();

    /// <summary>
    /// The Pascal view of a C# namespace (Documents/architecture/pascal-csharp-across-draft.md, section 8.2): its unit,
    /// generated from the build's C# libraries' declarations (CompilationOptions.DeclaredLibraries) and bound the first time
    /// it is asked for, with the views of the namespaces its declarations reach; null where no library declares a type in it.
    /// TO-DO-PAS "Native Pascal: C#'s Namespaces as Units" calls it where a source reaches a namespace.
    /// </summary>
    public NamespaceView? ViewOf(string name)
    {
        if (viewsByName.TryGetValue(name, out var known)) return known;
        csharpViews ??= new CSharpViews(declaredLibraries, PointerSize);
        if (csharpViews.Generate(name) is not { } generated) return null;
        var made = new List<NamespaceView>();
        var declarations = new List<List<TypeDeclarationSyntax>>();
        foreach (var (space, text, marks, modules, shared) in generated.Views)
        {
            var source = SourceText.From(text, space + " (C# view)");
            var tree = SyntaxTree.Parse(source, new ParseOptions());
            var syntax = tree.Root as UnitSyntax;
            var unit = new UnitSymbol(space, UnitKind.Unit, syntax) { PointerSize = PointerSize };
            var view = new NamespaceView(space, source, unit, marks, modules, shared);
            view.diagnostics.AddRange(tree.GetDiagnostics());
            unit.View = view;
            made.Add(view);
            viewsByText[source] = view;
            viewsByName[space] = view;
            foreach (var module in modules) viewUnits.Add(module + "." + space, unit);
            declarations.Add(syntax is null ? [] : [.. syntax.Interface.Declarations.OfType<TypeSectionSyntax>().SelectMany(section => section.Declarations)]);
        }
        foreach (var alias in generated.Aliases.Values) viewUnits.Add(alias, System);
        var order = new List<(UnitSymbol, TypeDeclarationSyntax)>();
        foreach (var (view, declaration) in generated.Order)
            if (declaration < declarations[view].Count) order.Add((made[view].Unit, declarations[view][declaration]));
        int before = diagnostics.Count;
        (Specializer ?? new Binder(this)).BindViews([.. made.Select(v => v.Unit)], order, viewUnits);
        // What binding a view reported is the view's (nothing, for a view generated as it should be), not the program's.
        for (int i = before; i < diagnostics.Count;)
            if (viewsByText.TryGetValue(diagnostics[i].Source, out var reported))
            {
                reported.diagnostics.Add(diagnostics[i]);
                diagnostics.RemoveAt(i);
            }
            else i++;
        // A C# struct is its library's code's, laid out by the platform, never by Pascal (the across draft's section 8.7):
        // SizeOf of one is NP0002 until the declarations give its size.
        foreach (var view in made) UnlaidOut(view.Unit.Interface);
        // A name two modules declare in a namespace is a stand-in where a source names it alone (NP0004, naming them).
        foreach (var view in made)
            if (view.Shared.Count > 0) view.Reached = Reaching(view, null);
        return viewsByName.GetValueOrDefault(name);
    }

    // ----- C#'s namespaces as units (TO-DO-PAS "Native Pascal: C#'s Namespaces as Units"; the across draft's section 8.3) -----

    /// <summary>The scope at the root of each source's chain whose units are C#'s namespaces (NamespacesScope).</summary>
    internal Scope Namespaces => namespaces ??= new NamespacesScope(this);
    Scope? namespaces;
    /// <summary>The units of a module's namespace (ModuleUnit), by the module's name and the namespace's.</summary>
    readonly Dictionary<string, UnitSymbol> moduleUnits = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Whether a Pascal unit of the build has a name (HasPascalUnit), by the name.</summary>
    readonly Dictionary<string, bool> pascalUnitNames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The unit a name reaches of the build's C# namespaces (the across draft's section 8.3), where no Pascal unit of the build
    /// has the name (<paramref name="pascalFirst"/>; a uses clause has looked for one already), since Pascal's own names win:
    /// a namespace of the build's C# libraries, its types across them (NamespaceView.Reached); or a module's name and a
    /// namespace of its libraries, that module's types alone (ModuleUnit). Null for any other name, and where the build has no
    /// C# library.
    /// </summary>
    internal UnitSymbol? NamespaceUnit(string name, bool pascalFirst = true)
    {
        if (declaredLibraries.Count == 0) return null;
        csharpViews ??= new CSharpViews(declaredLibraries, PointerSize);
        if (csharpViews.Declares(name)) return pascalFirst && HasPascalUnit(name) ? null : ViewOf(name)?.Reached;
        for (int dot = name.IndexOf('.'); dot > 0; dot = name.IndexOf('.', dot + 1))
            if (csharpViews.ModuleOf(name[..dot], name[(dot + 1)..]) is { } module && !(pascalFirst && HasPascalUnit(name)))
                return ModuleUnit(module, name[(dot + 1)..]);
        return pascalFirst && HasPascalUnit(name) ? null : TwinNamespace(name);
    }

    /// <summary>The units TwinNamespace made, by the namespace's name; null for a name no twins declare.</summary>
    readonly Dictionary<string, UnitSymbol?> twinNamespaces = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// A namespace that twin C# libraries declare, each under its module's name (UnitLibrary's DeclaredLibrary.Twins:
    /// VendorA.Awesome.Text, VendorB.Awesome.Text), named alone, where no library declares it as it is: a unit of a stand-in
    /// for each of their types, NP0004 where a source names it, naming the twins' modules ("'Awesome.Text' is in more than one
    /// module (VendorA, VendorB): name it with its module in front"); a uses clause that names it is NP0004 (LoadUnit). Null
    /// for any other name (TO-DO-PAS "Native Pascal: A Twin C# Library's Namespace Named Alone, and a Unit's .nlib That Reaches
    /// a Twin").
    /// </summary>
    UnitSymbol? TwinNamespace(string name)
    {
        if (twinNamespaces.TryGetValue(name, out var made)) return made;
        var modules = TwinModules(name);
        if (modules.Count == 0) return twinNamespaces[name] = null;
        var unit = new UnitSymbol(name, UnitKind.Unit, null) { PointerSize = PointerSize, InterfaceBound = true, ImplementationBound = true };
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var module in modules)
            if (ViewOf(module + "." + name) is { } view)
            {
                unit.View ??= view;
                foreach (var (typeName, symbol) in view.Unit.Interface.Named)
                    if (symbol is TypeSymbol && named.Add(typeName))
                        unit.Interface.Add(StandIn(view, typeName, new NotUsable(name, "", false) { Modules = string.Join(", ", modules) }));
            }
        return twinNamespaces[name] = unit;
    }

    /// <summary>
    /// The modules of the twin C# libraries that declare a namespace under their modules' names (TwinNamespace), in the
    /// build's order.
    /// </summary>
    List<string> TwinModules(string name) =>
        [.. declaredLibraries.Where(l => l.Prefix is { } prefix && l.Declarations.Any(t => t.Kind != NativeCompiler.Modules.NlibTypeKind.Unit
            && string.Equals(t.Container, prefix + "." + name, StringComparison.OrdinalIgnoreCase)))
            .Select(l => l.Prefix!).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>
    /// A module's namespace (NativeCore.System, VendorA.Shared): the namespace's unit where the module's libraries declare all
    /// its types; else a unit of the module's types alone, a name another module declares too and the view gives that one's
    /// type a stand-in, which NP0007 refuses yet where a source names it.
    /// </summary>
    UnitSymbol? ModuleUnit(string module, string name)
    {
        if (ViewOf(name) is not { } view) return null;
        if (view.Modules.Count == 1) return view.Unit;
        var key = module + "." + view.Name;
        if (!moduleUnits.TryGetValue(key, out var unit)) moduleUnits[key] = unit = Reaching(view, module);
        return unit;
    }

    /// <summary>
    /// A unit of a view's symbols that a source reaches: the namespace's, of every module's types (<paramref name="module"/>
    /// null), where a name two modules declare is a stand-in naming them (NP0004); or one module's, of its types alone, where a
    /// name another module's type has in the view is a stand-in (NP0007, yet) if this module declares it too. Each symbol keeps
    /// the name the view declares it by: a name of Pascal's own type (Int32 = Integer, CSharpViews.WriteAlias) is that type,
    /// of no mark, in each module's unit.
    /// </summary>
    UnitSymbol Reaching(NamespaceView view, string? module)
    {
        var unit = new UnitSymbol(view.Name, UnitKind.Unit, null) { PointerSize = PointerSize, View = view, InterfaceBound = true, ImplementationBound = true };
        var stood = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, symbol) in view.Unit.Interface.Named)
        {
            var shared = symbol is TypeSymbol { Arity: 0 } && view.Shared.TryGetValue(name, out var modules) ? modules : null;
            if (module is null)
            {
                if (shared is null) unit.Interface.Add(name, symbol);
                else if (stood.Add(name))
                    unit.Interface.Add(StandIn(view, name, new NotUsable($"{view.Name}.{name}", "", false) { Modules = string.Join(", ", shared) }));
                continue;
            }
            if (view.MarkOf(symbol)?.Module is not { } of || string.Equals(of, module, StringComparison.OrdinalIgnoreCase)) unit.Interface.Add(name, symbol);
            else if (shared is not null && shared.Contains(module, StringComparer.OrdinalIgnoreCase) && stood.Add(name))
                unit.Interface.Add(StandIn(view, name, new NotUsable($"{module}.{view.Name}.{name}",
                    $"a type that {of} declares in {view.Name} too, of one HNIR name, and the view declares {of}'s", true)));
        }
        return unit;
    }

    /// <summary>A stand-in for a name of a view, of no members, and what a source that names it is told (NamespaceView.standIns).</summary>
    static TypeSymbol StandIn(NamespaceView view, string name, NotUsable notUsable)
    {
        var standIn = new TypeSymbol(name, TypeKind.Record, null) { Container = view.Unit, Members = new SymbolTable(), Layout = (null, 8) };
        view.standIns[standIn] = new ViewMark(notUsable.Declaration, null, notUsable);
        return standIn;
    }

    /// <summary>
    /// Whether a Pascal unit of the build has a name, as written (Pascal's own names win over C#'s namespaces): one bound, one
    /// given as a .nlib (with its module's name in front too), or a source of the name in the main source's folder, the unit
    /// path's folders or the run-time library's.
    /// </summary>
    bool HasPascalUnit(string name)
    {
        if (pascalUnitNames.TryGetValue(name, out var known)) return known;
        bool found = unitsByName.ContainsKey(name) || sharedNames.Contains(name)
            || AllLibraries.Any(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)) || InModule(name) is not null;
        if (!found)
        {
            var folders = new List<string> { mainFolder };
            folders.AddRange(options.UnitPaths);
            if (libraryFolder is not null) folders.Add(libraryFolder);
            found = folders.Any(folder => Read(Path.GetFullPath(Path.Combine(folder, name + ".pas"))) is not null);
        }
        return pascalUnitNames[name] = found;
    }

    static void UnlaidOut(SymbolTable table)
    {
        foreach (var symbol in table.Symbols)
            if (symbol is TypeSymbol { TypeKind: TypeKind.Record or TypeKind.Class or TypeKind.Interface } type)
            {
                if (type.TypeKind == TypeKind.Record) type.Layout = (null, 8);
                if (type.Members is { } members) UnlaidOut(members);
            }
    }

    /// <summary>Whether a view has been generated, so that NP0007 may be due.</summary>
    internal bool HasViews => viewsByText.Count > 0;

    /// <summary>Why a symbol of a view is not usable where a source names it (NP0007): null in a view's own text, and for a usable symbol.</summary>
    internal NotUsable? NotUsableIn(SourceText? source, Symbol symbol)
    {
        if (viewsByText.Count == 0 || source is null || viewsByText.ContainsKey(source)) return null;
        foreach (var candidate in new[] { symbol, symbol.Original, (symbol as TypeSymbol)?.GenericDefinition })
            if (candidate?.Unit?.View is { } view && view.NotUsableOf(candidate) is { } notUsable) return notUsable;
        return null;
    }

    /// <summary>What a view knows of a symbol of it where a source names it; null in a view's own text, and for a symbol of no view.</summary>
    internal ViewMark? ViewMarkIn(SourceText? source, Symbol symbol) =>
        viewsByText.Count == 0 || source is null || viewsByText.ContainsKey(source) ? null : symbol.Unit?.View?.MarkOf(symbol);

    internal void ReferenceWith(SyntaxNode name, ExpressionSyntax with) => withObjects[name] = with;

    readonly Dictionary<SyntaxNode, IReadOnlyList<RoutineSymbol>> overloadGroups = [];

    /// <summary>
    /// The overloads a routine's name was found to have where they are more than one (the binder's candidates: those of
    /// ancestors, used units and helpers too, in the order found), which the lowering chooses among for the name's call
    /// without parentheses and its procedural value (TO-DO-PAS "Native Pascal: An Overloaded Routine Named Without
    /// Parentheses Where Its First Overload Takes Parameters"); null for any other name.
    /// </summary>
    public IReadOnlyList<RoutineSymbol>? GetOverloads(SyntaxNode name) => overloadGroups.TryGetValue(name, out var overloads) ? overloads : null;

    internal void ReferenceOverloads(SyntaxNode name, IReadOnlyList<RoutineSymbol> overloads) => overloadGroups[name] = overloads;

    /// <summary>The with statement's object a bare name was found among the members of (TO-DO-PAS "Native Pascal: with Statements"), or null.</summary>
    public ExpressionSyntax? GetWith(SyntaxNode name) => withObjects.TryGetValue(name, out var with) ? with : null;

    internal void SetLabelStatement(LabelSymbol label, LabeledStatementSyntax statement) => labelStatements[label] = statement;

    /// <summary>The statement a label is set at (TO-DO-PAS "Native Pascal: goto and Labels"), or null where it is set at none.</summary>
    public LabeledStatementSyntax? GetLabelStatement(LabelSymbol label) => labelStatements.TryGetValue(label, out var statement) ? statement : null;

    readonly Dictionary<SyntaxNode, TypeSymbol> implicitCalls = [];
    /// <summary>
    /// The procedural type of a function's procedural value that its context calls without parentheses, as Delphi calls it
    /// (TO-DO-PAS "Native Pascal: Parameterless Procedural Variables in Expressions"; Binder.Called): the expression's type is the call's result; null for any other expression.
    /// </summary>
    public TypeSymbol? GetImplicitCall(ExpressionSyntax expression) => implicitCalls.TryGetValue(expression, out var procedural) ? procedural : null;
    internal void MarkImplicitCall(ExpressionSyntax expression, TypeSymbol procedural) => implicitCalls[expression] = procedural;

    readonly Dictionary<SyntaxNode, decimal> booleanLabels = [];
    /// <summary>
    /// The ordinal dcc64 37.0 keeps for a Boolean selector's case label that is a typecast to Boolean of a constant
    /// (Binder.BooleanCastOrdinal: Boolean(5) 5, Boolean(256) 256), which the lowering matches by its low byte; null for
    /// any other label (TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant Keeping Its Value, as dcc64").
    /// </summary>
    public decimal? GetBooleanLabel(ExpressionSyntax label) => booleanLabels.TryGetValue(label, out var ordinal) ? ordinal : null;
    internal void RecordBooleanLabel(ExpressionSyntax label, decimal ordinal) => booleanLabels[label] = ordinal;

    readonly Dictionary<SyntaxNode, bool> keptConditions = [];
    /// <summary>
    /// Whether a condition of if, while or repeat that is a Boolean typecast's constant holds: where the ordinal dcc64 37.0
    /// keeps for it is not 0 (Binder.BindCondition: if Boolean(256) runs its statement, though its value is False), as dcc64
    /// tests it (TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant in Conditions, not, and, Succ and Integer Casts,
    /// as dcc64"); null for any other condition, which holds as its value is True.
    /// </summary>
    public bool? GetKeptCondition(ExpressionSyntax condition) => keptConditions.TryGetValue(condition, out var holds) ? holds : null;
    internal void RecordKeptCondition(ExpressionSyntax condition, bool holds) => keptConditions[condition] = holds;

    readonly Dictionary<SyntaxNode, TypeSymbol> recordTexts = [];
    /// <summary>
    /// The string type a record's value beside a long string in + or a comparison is converted to by the record's class
    /// operator Implicit (Binder.RecordAsText: S + R a string, A + R an AnsiString, W + R a WideString), which the lowering
    /// converts the operand to before it joins or compares it (Lowerer.Strings.cs' RecordText); null for any other operand.
    /// </summary>
    public TypeSymbol? GetRecordText(ExpressionSyntax operand) => recordTexts.TryGetValue(operand, out var text) ? text : null;
    internal void RecordText(ExpressionSyntax operand, TypeSymbol text) => recordTexts[operand] = text;

    /// <summary>A condition's constant truth: GetKeptCondition's, else its value's where it is a Boolean constant; null where it is no constant.</summary>
    internal bool? ConditionConstant(ExpressionSyntax condition) => GetKeptCondition(condition) ?? GetConstantValue(condition) as bool?;

    readonly HashSet<SyntaxNode> computedUnsigned = [];
    /// <summary>
    /// Whether an integer operation of a signed type is one dcc64 37.0 computes unsigned (TO-DO-PAS "Native Pascal: A UInt64
    /// Beside a Signed Operand as dcc64", "Native Pascal: An Unsigned Integer Operation Widened, Divided and Compared as
    /// dcc64"; Binder.IntegerOperation): + - * div mod of a UInt64 beside a signed operand, or of such an operation again,
    /// an Int64; + * div mod of two unsigned operands, an Integer; and one of them in parentheses. Its div and mod are
    /// unsigned, it compares unsigned beside an unsigned operand, and it widens unsigned, as dcc64's does, where Write and
    /// overloads take it as its signed type.
    /// </summary>
    public bool IsComputedUnsigned(ExpressionSyntax expression) => computedUnsigned.Contains(expression);
    internal void MarkComputedUnsigned(ExpressionSyntax expression) => computedUnsigned.Add(expression);

    readonly Dictionary<SyntaxNode, TypeSymbol> concatSteps = [];
    /// <summary>
    /// The type of Concat's join of its arguments up to one, at that argument (Binder.ConcatJoined): + of the join before
    /// it and it, as dcc64 37.0 types it, a character pointer moved on by an integer and a Variant's join too (Concat(PA,
    /// I, 'z') a PAnsiChar at I, an AnsiString at 'z'); null for the first argument and for a Concat it does not type so.
    /// The lowering joins each argument so (Lowerer.Intrinsics.cs' JoinedConcat).
    /// </summary>
    public TypeSymbol? GetConcatStep(ExpressionSyntax argument) => concatSteps.TryGetValue(argument, out var type) ? type : null;
    internal void RecordConcatStep(ExpressionSyntax argument, TypeSymbol type) => concatSteps[argument] = type;
    internal void ForgetConcatStep(ExpressionSyntax argument) => concatSteps.Remove(argument);

    /// <summary>
    /// Whether an expression is an operation dcc64 37.0 computes unsigned (IsComputedUnsigned), parenthesized or named by
    /// an untyped constant declared as one: a constant's fold of a UInt64 beside a signed operand, or of such a constant
    /// again (K = High(UInt64) + Int64(0), K + 0), an Int64 of its signed value that a variant holds as a varUInt64 and
    /// beside which a UInt64 is not warned of (TO-DO-PAS "Native Pascal: UInt64(9223372036854775808) * Int64(-1) as
    /// Low(Int64) With W1073").
    /// </summary>
    internal bool IsComputedUnsignedConstant(ExpressionSyntax expression)
    {
        for (int depth = 0; depth <= 8; depth++)
        {
            if (computedUnsigned.Contains(expression)) return true;
            while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
            if (computedUnsigned.Contains(expression)) return true;
            if (GetSymbol(expression is MemberAccessExpressionSyntax access ? access.Name : expression)
                is not ConstantSymbol { IsTyped: false, Value: long or ulong, ValueSyntax: { } declared }) return false;
            expression = declared;
        }
        return false;
    }

    /// <summary>
    /// An integer operand's size and sign as dcc64 37.0 takes them where a comparison's other operand is of 8 bytes (TO-DO-PAS
    /// "Native Pascal: A Constant Computed Unsigned Compared With a Typed Constant, as dcc64's"): an untyped constant's
    /// (IsUntypedConstant) by its value, of 8 bytes below an Integer's and beyond a Cardinal's values, unsigned beyond an
    /// Int64's (-Int64(1) as -1, -Int64(5000000000) of 8 bytes); another's by its type (Conversions.IntegerSizeAndSign).
    /// </summary>
    internal (int Size, bool Signed) ComparedShape(ExpressionSyntax expression, TypeSymbol type) =>
        IsUntypedConstant(expression) && GetConstantValue(expression) is long or ulong
            ? GetConstantValue(expression) switch
            {
                long value when value < int.MinValue || value > uint.MaxValue => (8, true),
                long value => (4, value <= int.MaxValue),
                ulong value when value > long.MaxValue => (8, false),
                ulong value when value > uint.MaxValue => (8, true),
                ulong value => (4, value <= int.MaxValue),
                _ => Conversions.IntegerSizeAndSign(type),
            }
            : Conversions.IntegerSizeAndSign(type);

    readonly HashSet<SyntaxNode> arrayCreations = [];
    /// <summary>Whether a call is a dynamic array type's Create, or a name its Create without a call: an array of the call's arguments, or an empty one.</summary>
    public bool IsArrayCreation(SyntaxNode node) => arrayCreations.Contains(node);
    internal void MarkArrayCreation(SyntaxNode node) => arrayCreations.Add(node);

    readonly HashSet<SyntaxNode> insertedElements = [];
    /// <summary>
    /// Whether Insert's source is one element of its dynamic array rather than an array of its elements: a value of the element
    /// type, an array of an array of arrays (Insert(Row, N, 0)) or a bracketed list of the element array's elements
    /// (Insert([5, 6], N, 0)), as dcc64 37.0 inserts it (Binder.Intrinsics.cs' Insert, InsertedList).
    /// </summary>
    public bool IsInsertedElement(SyntaxNode node) => insertedElements.Contains(node);
    internal void MarkInsertedElement(SyntaxNode node) => insertedElements.Add(node);

    internal void Operator(SyntaxNode node, RoutineSymbol routine)
    {
        operators[node] = routine;
        MarkUsed(node, routine);
    }

    // The private members a name or an operator of the code names, by their generic definitions' (MarkUsed), whose others are
    // H2219 at the end of their unit or routine (the binder's ReportPrivateNeverUsed).
    readonly HashSet<Symbol> usedPrivateMembers = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// A private or strict private field, method or property named (Reference) or an operator applied (Operator) where it is
    /// not declared or implemented, a use of it, as dcc64 37.0 counts one (TO-DO-PAS "Native Pascal: W1002 for external's index
    /// and delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It", its probes): a property's
    /// accessor named in its declaration is used whether the property is or not; an indexed default property used without its
    /// name is not.
    /// </summary>
    void MarkUsed(SyntaxNode name, Symbol symbol)
    {
        if (symbol is not (FieldSymbol or RoutineSymbol or PropertySymbol) || symbol.Visibility is not (Visibility.Private or Visibility.StrictPrivate))
            return;
        if (symbol.Declaration is { } declaration && declaration.Source == name.Source && declaration.Span.Contains(name.Span.Start)) return;
        if (symbol is RoutineSymbol { Implementation: { } implementation } && implementation.Source == name.Source && implementation.Heading.Span.Contains(name.Span.Start))
            return;
        UsePrivateMember(symbol);
    }

    /// <summary>A private or strict private member, its generic definition's, used (MarkUsed; a method a descendant's of its name hides, the binder's UseHiddenPrivateMethods).</summary>
    internal void UsePrivateMember(Symbol symbol) => usedPrivateMembers.Add(symbol.Original ?? symbol);

    /// <summary>Whether a private or strict private member, its generic definition's, is used (MarkUsed).</summary>
    internal bool IsUsedPrivateMember(Symbol symbol) => usedPrivateMembers.Contains(symbol);

    internal void Enumerator(ForInStatementSyntax forIn, ForInEnumerator enumerator) => enumerators[forIn] = enumerator;

    internal void Record(ExpressionSyntax expression, TypeSymbol? type, object? value) => expressions[expression] = (type, value);

    void Register(UnitSymbol unit, string name)
    {
        units.Add(unit);
        Name(unit, name);
    }

    /// <summary>A name the unit is found by again; none where another unit has it too (sharedNames).</summary>
    void Name(UnitSymbol unit, string name)
    {
        if (sharedNames.Contains(name)) return;
        if (unitsByName.TryGetValue(name, out var other) && other != unit)
        {
            unitsByName.Remove(name);
            sharedNames.Add(name);
            return;
        }
        unitsByName[name] = unit;
    }

    /// <summary>The .nlib files of the build: those given (npas's -l and --reference), then those uses clauses name by their files.</summary>
    IEnumerable<UnitLibrary> AllLibraries => options.Libraries.Concat(fileLibraries.Values.Where(l => !options.Libraries.Contains(l)));

    /// <summary>Whether a unit's name is the one a uses clause gives, as written or after a unit scope name.</summary>
    bool Names(string unitName, string name) =>
        string.Equals(unitName, name, StringComparison.OrdinalIgnoreCase)
        || options.UnitScopeNames.Any(scope => string.Equals(unitName, scope + "." + name, StringComparison.OrdinalIgnoreCase));

    /// <summary>NP0004: the modules or files the units of a name come from.</summary>
    FatalErrorException InModules(string name, SyntaxNode at, IEnumerable<string> modules, bool byFile = true) =>
        new(BindingErrors.UnitInModules(at.Source!, at.Span, name, string.Join(", ", modules.Distinct(StringComparer.OrdinalIgnoreCase)),
            byFile));

    /// <summary>
    /// A used unit's source parsed, with the errors forced at its tokens (ParseOptionsFor): its parser's diagnostics reported
    /// where the binding reaches them, as the main source's are (ParseMain, NextSyntaxError), in the source's order among its
    /// binding's, as dcc64 37.0 reports them. A unit with syntax errors is bound all the same, as dcc64 binds it, the
    /// parser having read on after them, its binding's errors reported among them (but those at a token the parser made up:
    /// LeftOutAfterSyntaxErrors), and then F2063 at the name that uses it (StopAfterErrors; TO-DO-PAS "Native Pascal: A Property Accessor's Dot in a Used Unit and After a class var Accessor, as dcc64").
    /// </summary>
    SyntaxTree Parse(SourceText source)
    {
        var tree = SyntaxTree.Parse(source, ParseOptionsFor(source));
        trees.Add(tree);
        parsedUnitSources.Add(source);
        var found = tree.GetDiagnostics();
        if (found.Any(StopsBinding)) unitsWithSyntaxErrors.Add(source);
        if (found.Count > 0) unitParserDiagnostics[source] = (found, 0);
        return tree;
    }

    // The used units' sources parsed (Parse), and those of them with syntax errors, bound all the same.
    readonly HashSet<SourceText> parsedUnitSources = [];
    readonly HashSet<SourceText> unitsWithSyntaxErrors = [];

    /// <summary>
    /// The main source parsed. Its parser's diagnostics wait while it is bound, each reported where the binding reaches it
    /// (NextSyntaxError, Binder.ReadTo), since dcc64 37.0, which binds as it parses, reports them in the source's order
    /// among the binding's: an invalid directive's E1030, a warning (W1011), and where it has syntax errors, the tree is
    /// bound all the same as the parser has read on after them, the binding's errors reported among its syntax errors, of
    /// the statements it reads on to too (TO-DO-PAS "Native Pascal: The Parser's Recovery as dcc64's", "Native Pascal:
    /// Binding Errors After a Syntax Error in the Same Routine", "Native Pascal: E1030 for a $WARN Name dcc64 Does Not
    /// Know"); nothing of the source is lowered, for it has errors. So do they where it has E2067, which does not stop the
    /// binding (TO-DO-PAS "Native Pascal: E2067 for a Value Parameter Without a Type"), the binding's diagnostics all kept
    /// (LeftOutAfterSyntaxErrors).
    /// </summary>
    SyntaxTree ParseMain(SourceText source)
    {
        mainSource = source;
        var tree = SyntaxTree.Parse(source, ParseOptionsFor(source));
        trees.Add(tree);
        var found = tree.GetDiagnostics();
        if (found.Count == 0) return tree;
        mainSyntaxErrors = found;
        mainBoundAfterErrors = found.Any(d => StopsBinding(d) || d.Id == "E2067");
        mainHasSyntaxErrors = found.Any(StopsBinding);
        return tree;
    }

    /// <summary>
    /// The next parser diagnostic not yet reported, the main source's (ParseMain) or a used unit's (Parse), in their order,
    /// where it starts in the source given at or before the position given, or for no source given at all, the main
    /// source's first; null where it does not (Binder.ReadTo).
    /// </summary>
    internal AsterDiagnostic? NextSyntaxError(SourceText? source, int through)
    {
        if (mainSyntaxErrors is not null && nextSyntaxError < mainSyntaxErrors.Count)
        {
            var next = mainSyntaxErrors[nextSyntaxError];
            if (source is null || next.Source == source && next.Span.Start <= through)
            {
                nextSyntaxError++;
                return next;
            }
            if (next.Source == source) return null;
        }
        foreach (var (unitSource, (found, index)) in unitParserDiagnostics)
        {
            if (index >= found.Count || source is not null && unitSource != source) continue;
            var next = found[index];
            if (source is not null && next.Span.Start > through) return null;
            unitParserDiagnostics[unitSource] = (found, index + 1);
            return next;
        }
        return null;
    }

    /// <summary>
    /// The places of the main source's syntax errors not yet reported (NextSyntaxError) on a line before a position, in their
    /// order (Binder.Flood).
    /// </summary>
    internal IEnumerable<int> UnreadSyntaxErrorsOnLine(SourceText source, int line, int before)
    {
        if (mainSyntaxErrors is null || source != mainSource) yield break;
        for (int i = nextSyntaxError; i < mainSyntaxErrors.Count; i++)
        {
            var error = mainSyntaxErrors[i];
            int start = error.Span.Start;
            if (error.Source != source || error.Severity < DiagnosticSeverity.Error || start >= before || start > source.Length) continue;
            if (source.GetLinePosition(start).Line == line) yield return start;
        }
    }

    /// <summary>Whether a source, the main source or a used unit's, has syntax errors besides E2067, its tree bound as the parser has read on after them (ParseMain, Parse).</summary>
    internal bool HasSyntaxErrors(SourceText? source) =>
        source is not null && (mainHasSyntaxErrors && source == mainSource || unitsWithSyntaxErrors.Contains(source));

    /// <summary>
    /// Whether a diagnostic of the binding's is one dcc64 37.0 does not give in a source with syntax errors besides E2067
    /// (ParseMain, Parse): one at a token the parser made up (an empty span).
    /// </summary>
    internal bool LeftOutAfterSyntaxErrors(AsterDiagnostic diagnostic) =>
        diagnostic.Span.Length == 0 && HasSyntaxErrors(diagnostic.Source);

    /// <summary>
    /// Whether a parser's diagnostic stops the compilation before binding: an error but E1030, a directive the preprocessor
    /// could not read and did nothing with, after which dcc64 37.0 goes on ({$WARN NAME} without a switch; TO-DO-PAS
    /// "Native Pascal: Named $WARN Switches"), and E2067, a value parameter without its type, after which dcc64 binds on
    /// (TO-DO-PAS "Native Pascal: E2067 for a Value Parameter Without a Type").
    /// </summary>
    static bool StopsBinding(AsterDiagnostic diagnostic) => diagnostic.Severity >= DiagnosticSeverity.Error
        && diagnostic.Id is not ("E1030" or "E2067");

    SourceText? Read(string path)
    {
        if (options.ReadFile is not null) return options.ReadFile(path);
        return File.Exists(path) ? SourceEncoding.Read(path) : null;
    }

    /// <summary>The units of Delphi's that Native Pascal does not give, and why: NP0003 where a program uses one it does not have.</summary>
    static readonly (string Unit, string Why)[] UnitsNotGiven = [];

    /// <summary>
    /// Whether a unit is the run-time library's, its file in the library's folder (or its target's .nlib subfolder):
    /// System.Rtti describes its types without their members (Lowerer.Rtti.cs).
    /// </summary>
    public bool IsLibraryUnit(UnitSymbol unit)
    {
        if (libraryFolder is null || unit.Syntax?.Source?.Path is not { } path) return false;
        var unitDir = Path.GetDirectoryName(Path.GetFullPath(path));
        var rtlDir = Path.GetDirectoryName(Path.GetFullPath(Path.Combine(libraryFolder, "System.pas")));
        if (string.Equals(unitDir, rtlDir, StringComparison.OrdinalIgnoreCase)) return true;
        var targetRtlDir = options.Target != TargetDescription.WindowsX64 && rtlDir is not null ? Path.Combine(rtlDir, options.Target.Platform) : null;
        return targetRtlDir is not null && string.Equals(unitDir, targetRtlDir, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The unit a uses clause names, found and parsed (its interface not yet bound): by its file (<c>in 'X.pas'</c>, from
    /// the main source's folder), else as named and with each unit scope name before it, in the main source's folder, the
    /// unit path's folders, and the run-time library's; then, as named, a C# namespace's view (NamespaceUnit), since Pascal's
    /// units come first. F2613 where none has it.
    /// </summary>
    internal UnitSymbol LoadUnit(string name, string? file, SyntaxNode at, UnitSymbol? from = null)
    {
        // A .nlib's view: the unit it was built with, by the hash its manifest names, among units of one name.
        if (from?.Library is { } client && BuiltWith(client, name) is { } built) return LoadLibrary(built, name, at);
        // A .nlib named by its file (Native Pascal's uses X in 'X.nlib').
        if (file is not null && file.EndsWith(".nlib", StringComparison.OrdinalIgnoreCase))
        {
            var named = NlibFile(file, at);
            if (!Names(named.Name, name)) throw new FatalErrorException(BindingErrors.UnitNameMismatch(at.Source!, at.Span, name));
            return LoadLibrary(named, name, at);
        }
        if (unitsByName.TryGetValue(name, out var loaded)) return loaded;
        foreach (var scope in options.UnitScopeNames)
            if (unitsByName.TryGetValue(scope + "." + name, out loaded)) return loaded;

        // A unit given as a .nlib: its view, the interface it was built with, under its own defines. Two of its name from
        // two modules are told apart by a module's name in front (InModule), or by their files.
        var libraries = AllLibraries.Where(l => Names(l.Name, name)).ToList();
        if (libraries.Count > 1 || (libraries.Count == 1 && sharedNames.Contains(libraries[0].Name))) throw InModules(name, at, libraries.Select(l => l.Module));
        if (libraries.Count == 1) return LoadLibrary(libraries[0], name, at);
        if (sharedNames.Contains(name)) throw InModules(name, at, units.Where(u => Names(u.Name, name)).Select(u => u.Library?.Module ?? u.Name));

        SourceText? source = null;
        string found = name;
        if (file is not null) source = Read(Path.GetFullPath(Path.Combine(mainFolder, file)));
        else
        {
            var folders = new List<string> { mainFolder };
            folders.AddRange(options.UnitPaths);
            if (libraryFolder is not null) folders.Add(libraryFolder);
            var names = new List<string> { name };
            foreach (var scope in options.UnitScopeNames) names.Add(scope + "." + name);
            foreach (var candidate in names)
            {
                foreach (var folder in folders)
                {
                    source = Read(Path.GetFullPath(Path.Combine(folder, candidate + ".pas")));
                    if (source is null) continue;
                    // A run-time library unit: its .nlib beside it, where that is its source's.
                    if (folder == libraryFolder && RuntimeNlib(candidate, source) is { } runtime) return LoadLibrary(runtime, name, at);
                    break;
                }
                if (source is not null)
                {
                    found = candidate;
                    break;
                }
            }
        }
        if (source is null && file is null && InModule(name) is { } inModule) return LoadLibrary(inModule, name, at);
        // A C# namespace that no Pascal unit has, or a module's with its name in front (NamespaceUnit; the across draft's section
        // 8.3); where no C# library given declares it, of the core beside npas or in the core's cache (TakeCoreBeside; the draft's
        // section 8.4, question 5).
        if (source is null && file is null && (NamespaceUnit(name, pascalFirst: false) ?? (TakeCoreBeside() ? NamespaceUnit(name, pascalFirst: false) : null)) is { } space)
        {
            // A namespace only twin C# libraries declare, each under its module's name: NP0004, naming the modules, as for two
            // units of one name (TwinNamespace).
            if (twinNamespaces.TryGetValue(name, out var twins) && twins == space) throw InModules(name, at, TwinModules(name), byFile: false);
            return space;
        }
        if (source is null)
        {
            // A unit of Delphi's that Native Pascal does not give (Documents\pascal\Native-Pascal-Dialect.md, section 2): NP0003.
            foreach (var (refused, why) in UnitsNotGiven)
                if (string.Equals(name, refused, StringComparison.OrdinalIgnoreCase) || options.UnitScopeNames.Any(scope => string.Equals(scope + "." + name, refused, StringComparison.OrdinalIgnoreCase)))
                    throw new FatalErrorException(BindingErrors.UnitNotGiven(at.Source!, at.Span, refused, why));
            throw new FatalErrorException(BindingErrors.UnitNotFound(at.Source!, at.Span, name));
        }

        var tree = Parse(source);
        if (tree.Root is not UnitSyntax && unitsWithSyntaxErrors.Contains(source))
        {
            // No unit's heading read: its syntax errors, then F2063 at the name that uses it, as dcc64 37.0 reports them.
            diagnostics.AddRange(tree.GetDiagnostics());
            unitParserDiagnostics.Remove(source);
            throw new FatalErrorException(BindingErrors.CouldNotCompileUnit(at.Source!, at.Span, Path.GetFileName(source.Path)));
        }
        if (tree.Root is not UnitSyntax syntax)
            throw new FatalErrorException(BindingErrors.UnitNameMismatch(at.Source!, at.Span, name));
        // An error of its parser's that binding goes on after (E1030) is an error of the unit's, as E1038 is (StopAfterErrors).
        bool inError = tree.GetDiagnostics().Any(d => d.Severity >= DiagnosticSeverity.Error);
        var declared = Binder.NameOf(syntax.Name);
        if (!string.Equals(declared, found, StringComparison.OrdinalIgnoreCase)
            && !(file is not null && string.Equals(declared, name, StringComparison.OrdinalIgnoreCase)))
        {
            Report(BindingErrors.UnitNameMismatch(syntax.Name.Source!, syntax.Name.Span, declared));
            inError = true;
        }
        var unit = new UnitSymbol(declared, UnitKind.Unit, syntax) { PointerSize = PointerSize };
        Register(unit, declared);
        if (!string.Equals(declared, name, StringComparison.OrdinalIgnoreCase)) Name(unit, name);
        usedAt[unit] = (at, Path.GetFileName(source.Path));
        if (inError) unitsInError.Add(unit);
        if (DiscoverPartialParts(unit, syntax, source)) unitsInError.Add(unit);
        return unit;
    }

    IEnumerable<string> EnumerateMatchingFiles(string folder, string pattern)
    {
        if (options.EnumerateFiles is not null) return options.EnumerateFiles(folder, pattern);
        if (!Directory.Exists(folder)) return [];
        try
        {
            return Directory.EnumerateFiles(folder, pattern);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    static string CanonicalPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        try { return Path.GetFullPath(path); }
        catch (Exception) { return path; }
    }

    /// <summary>
    /// Discovers companion files for a partial unit (or detects NP0010 mismatches when a regular unit shares its unit name
    /// with a <c>partial unit</c> companion file). Populates <see cref="UnitSymbol.Parts"/> in deterministic order:
    /// <c>&lt;UnitName&gt;.pas</c> first, then remaining files ordered by filename (ordinal ignore-case), tie-broken by full path.
    /// Returns true if any discovered part reported a parse or mismatch error.
    /// </summary>
    bool DiscoverPartialParts(UnitSymbol unit, UnitSyntax primarySyntax, SourceText primarySource)
    {
        bool primaryIsPartial = primarySyntax.PartialKeyword is not null;
        string unitName = unit.Name;
        string primaryCanonical = CanonicalPath(primarySource.Path);
        string? primaryFolder = primaryCanonical.Length > 0 ? Path.GetDirectoryName(primaryCanonical) : null;
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (primaryCanonical.Length > 0) seenPaths.Add(primaryCanonical);

        var candidateSources = new List<SourceText>();
        bool isRtlFolder = libraryFolder is not null && !string.IsNullOrEmpty(primaryFolder)
            && string.Equals(CanonicalPath(primaryFolder), CanonicalPath(libraryFolder), StringComparison.OrdinalIgnoreCase);
        if (!string.IsNullOrEmpty(primaryFolder) && (primaryIsPartial || !isRtlFolder))
        {
            // When compiling a companion file directly (e.g., MainForm.Designer.pas), also check for <UnitName>.pas in the same folder.
            if (primaryIsPartial)
            {
                var mainCandidatePath = CanonicalPath(Path.Combine(primaryFolder, unitName + ".pas"));
                if (seenPaths.Add(mainCandidatePath) && Read(mainCandidatePath) is { } mainCandidate)
                    candidateSources.Add(mainCandidate);
            }
            foreach (var filePath in EnumerateMatchingFiles(primaryFolder, unitName + ".*.pas"))
            {
                var canonical = CanonicalPath(filePath);
                if (!seenPaths.Add(canonical)) continue;
                if (Read(canonical) is { } companion) candidateSources.Add(companion);
            }
        }
        foreach (var extra in options.AdditionalSources)
        {
            var canonical = CanonicalPath(extra.Path);
            if (canonical.Length > 0 && !seenPaths.Add(canonical)) continue;
            candidateSources.Add(extra);
        }

        var parts = new List<(UnitSyntax Syntax, SourceText Source, string Canonical)>();
        if (primaryIsPartial) parts.Add((primarySyntax, primarySource, primaryCanonical));
        bool hadError = false;

        foreach (var candidate in candidateSources)
        {
            // Fast pre-filter: a non-partial primary unit only needs to detect a companion that declares `partial unit <unitName>`.
            // A partial primary unit inspects companions that contain the unit name (to detect both valid `partial unit` parts and mismatched `unit`).
            if (!primaryIsPartial && !candidate.Text.Contains("partial", StringComparison.OrdinalIgnoreCase)) continue;
            if (!candidate.Text.Contains(unitName, StringComparison.OrdinalIgnoreCase)) continue;

            var tree = SyntaxTree.Parse(candidate, ParseOptionsFor(candidate));
            if (tree.Root is not UnitSyntax candidateSyntax) continue;
            var candidateName = Binder.NameOf(candidateSyntax.Name);
            if (!string.Equals(candidateName, unitName, StringComparison.OrdinalIgnoreCase)) continue;

            bool candidateIsPartial = candidateSyntax.PartialKeyword is not null;
            if (primaryIsPartial != candidateIsPartial)
            {
                var at = candidateSyntax.PartialKeyword ?? candidateSyntax.UnitKeyword;
                Report(BindingErrors.PartialUnitMismatch(at.Source, at.Span, unitName));
                hadError = true;
                continue;
            }
            if (!primaryIsPartial) continue;

            trees.Add(tree);
            parsedUnitSources.Add(candidate);
            var found = tree.GetDiagnostics();
            if (found.Any(StopsBinding)) unitsWithSyntaxErrors.Add(candidate);
            if (found.Count > 0) unitParserDiagnostics[candidate] = (found, 0);
            if (found.Any(d => d.Severity >= DiagnosticSeverity.Error)) hadError = true;
            parts.Add((candidateSyntax, candidate, CanonicalPath(candidate.Path)));
        }

        if (!primaryIsPartial) return hadError;

        string primaryFileName = unitName + ".pas";
        parts.Sort((a, b) =>
        {
            string fa = Path.GetFileName(a.Source.Path);
            string fb = Path.GetFileName(b.Source.Path);
            bool aIsPrimary = string.Equals(fa, primaryFileName, StringComparison.OrdinalIgnoreCase);
            bool bIsPrimary = string.Equals(fb, primaryFileName, StringComparison.OrdinalIgnoreCase);
            if (aIsPrimary != bIsPrimary) return aIsPrimary ? -1 : 1;
            int cmp = StringComparer.OrdinalIgnoreCase.Compare(fa, fb);
            return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Canonical, b.Canonical);
        });

        unit.Syntax = parts[0].Syntax;
        unit.Parts.Clear();
        foreach (var (partSyntax, partSource, _) in parts)
            unit.Parts.Add(new UnitPart(partSyntax, partSource.Path));
        return hadError;
    }

    /// <summary>
    /// A unit compiled from its source with errors, its parser's or its binding's (MarkInError), once its implementation is
    /// bound: F2063 "Could not compile used unit 'X.pas'" at the name in the uses clause that first named it, its file's name,
    /// which ends the compilation, as dcc64 37.0, which compiles a unit whole where a uses clause first names it, stops after
    /// the unit's diagnostics (TO-DO-PAS "Native Pascal: F2063 After a Used Unit's Errors"). The main source is no used unit.
    /// With PastUnitErrors (npas's --past-unit-errors), F2063 is reported there and the compilation goes on, so that the units
    /// named after it and the main source report their diagnostics too (TO-DO-PAS "Native Pascal: A Switch to Compile On Past a
    /// Used Unit's Errors"); a unit with syntax errors, bound all the same (Parse), ends it with that switch too.
    /// </summary>
    internal void StopAfterErrors(UnitSymbol unit)
    {
        if (!unitsInError.Contains(unit) || !usedAt.TryGetValue(unit, out var used)) return;
        var couldNot = BindingErrors.CouldNotCompileUnit(used.At.Source!, used.At.Span, used.File);
        bool hasSyntaxErrors = unit.Parts.Count > 0
            ? unit.Parts.Exists(p => p.Syntax.Source is { } ps && unitsWithSyntaxErrors.Contains(ps))
            : unit.Syntax?.Source is { } source && unitsWithSyntaxErrors.Contains(source);
        if (!options.PastUnitErrors || hasSyntaxErrors) throw new FatalErrorException(couldNot);
        Report(couldNot);
    }

    /// <summary>An error reported while a unit is read (Binder.Pass): the unit has errors (StopAfterErrors).</summary>
    internal void MarkInError(UnitSymbol unit) => unitsInError.Add(unit);

    /// <summary>The unit a uses clause's name names where it is loaded already, by its name or with a unit scope name before it; null where it is not (Binder.BindImplementationNow).</summary>
    internal UnitSymbol? LoadedUnit(string name)
    {
        if (unitsByName.TryGetValue(name, out var loaded)) return loaded;
        foreach (var scope in options.UnitScopeNames)
            if (unitsByName.TryGetValue(scope + "." + name, out loaded)) return loaded;
        return null;
    }

    bool coreBesideTaken;

    /// <summary>
    /// The native core added to the build's C# libraries, the first time a uses clause names a unit that no Pascal unit and no C#
    /// library given has (LoadUnit), where the build has no core and no view is made yet (the across draft's section 8.4,
    /// question 5's answer (a)): the one beside npas (CompilationOptions.CoreBeside), else the one of the core's cache that
    /// CoreInCache chooses (TO-DO-PAS "npas: The Core Looked For in the Core's Cache Too"); true where it was added now.
    /// </summary>
    bool TakeCoreBeside()
    {
        if (coreBesideTaken || viewsByText.Count > 0 || declaredLibraries.Any(l => l.IsCore)) return false;
        coreBesideTaken = true;
        var core = options.CoreBeside is { } path && File.Exists(path) ? UnitLibrary.Read(path).Declared : null;
        if (core is not null && !MatchesTarget(core.Manifest)) core = null;
        if ((core ?? CoreInCache()) is not { } taken) return false;
        taken.Module = taken.Name;
        declaredLibraries.Add(taken);
        csharpViews = null;
        return true;
    }

    /// <summary>
    /// The core of the core's cache folder (CompilationOptions.CoreCache, runtime\NativeCore.cache), which holds the cores ncs
    /// made, one for each build of the C# compiler and set of C# symbols and references, the latest 16: of its .nlib files, the
    /// newest written that is the native core, made for no C# symbols, and that npas reads (of its format, HNIR and ABI versions,
    /// with declarations); null where none is. With no C# library given, no hash chooses among them, and npas has no C# compiler
    /// whose build it could match; the newest is the one the latest C# build beside that source made (ncs's, or the tests'), so
    /// the one most likely of the core's source as it is now; and a Pascal build gives the core no C# symbols, so a core made for
    /// some (ncs -d) is not the one it would be given.
    /// </summary>
    DeclaredLibrary? CoreInCache()
    {
        if (options.CoreCache is not { } folder) return null;
        FileInfo[] files;
        try
        {
            files = Directory.Exists(folder) ? new DirectoryInfo(folder).GetFiles("*.nlib") : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
        foreach (var file in files.OrderByDescending(f => f.LastWriteTimeUtc))
            if (UnitLibrary.Read(file.FullName).Declared is { IsCore: true, Manifest.Defines.IsEmpty: true } core && MatchesTarget(core.Manifest)) return core;
        return null;
    }

    bool MatchesTarget(NativeCompiler.Modules.NlibManifest manifest) =>
        (manifest.PointerSize == 0 || manifest.PointerSize == options.Target.PointerSize)
        && (manifest.Target.Length == 0 || string.Equals(manifest.Target, options.Target.Platform, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A unit named with its module's name in front (uses VendorA.Awesome.Text), where no unit has the whole name: the .nlib
    /// of the unit after the first dots whose module is the name before them; null where none is.
    /// </summary>
    UnitLibrary? InModule(string name)
    {
        for (int dot = name.IndexOf('.'); dot > 0; dot = name.IndexOf('.', dot + 1))
        {
            var (module, unitName) = (name[..dot], name[(dot + 1)..]);
            var found = AllLibraries.Where(l => string.Equals(l.Module, module, StringComparison.OrdinalIgnoreCase) && Names(l.Name, unitName)).ToList();
            if (found.Count == 1) return found[0];
        }
        return null;
    }

    /// <summary>
    /// The unit a .nlib's view names that the .nlib was built with, among the .nlib files of the build: the one of the name
    /// (as written, after a unit scope name, or after a module's name) whose declarations' or source's hash its manifest
    /// names; null where none or two are.
    /// </summary>
    UnitLibrary? BuiltWith(UnitLibrary client, string name)
    {
        foreach (var dependency in client.Manifest.Dependencies)
        {
            if (!Names(dependency.Name, name) && !name.EndsWith("." + dependency.Name, StringComparison.OrdinalIgnoreCase)) continue;
            var built = AllLibraries.Where(l => string.Equals(l.Name, dependency.Name, StringComparison.OrdinalIgnoreCase)
                && (l.Manifest.DeclarationsHash == dependency.Hash || l.Manifest.Source == dependency.Hash)).ToList();
            if (built.Count == 1) return built[0];
        }
        return null;
    }

    /// <summary>
    /// A .nlib a uses clause names by its file, from the main source's folder: one given with -l or --reference at that path,
    /// else read, its module its manifest's. F2613 where there is none, F2048 where it cannot be read or is a library of another
    /// language, which is no unit (DeclaredLibrary; its namespaces are, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 8.3).
    /// </summary>
    UnitLibrary NlibFile(string file, SyntaxNode at)
    {
        var path = Path.GetFullPath(Path.Combine(mainFolder, file));
        if (options.Libraries.FirstOrDefault(l => string.Equals(Path.GetFullPath(l.Path), path, StringComparison.OrdinalIgnoreCase)) is { } given) return given;
        if (fileLibraries.TryGetValue(path, out var known)) return known;
        if (!File.Exists(path)) throw new FatalErrorException(BindingErrors.UnitNotFound(at.Source!, at.Span, file));
        var (library, declared, refused) = UnitLibrary.Read(path);
        if (declared is not null) refused = $"'{path}' is a library of {declared.Manifest.LanguageId}, not a Pascal unit";
        if (library is null) throw new FatalErrorException(BindingErrors.BadUnitFormat(at.Source!, at.Span, refused ?? path));
        library.Module = library.Manifest.Name;
        return fileLibraries[path] = library;
    }

    /// <summary>
    /// A run-time library unit's .nlib beside its source (CompilationOptions.RuntimeLibraryNlibs), read once: null where there
    /// is none, it cannot be read, or it is not that source's (another text or included files: WrittenFrom), or where a unit of the library
    /// it was built with is not taken from the .nlib it was built with (a source edited since), so that the build takes
    /// the sources rather than refuse it (F2051); null too where its code calls a correctly rounded math library that is not the
    /// one the build finds (DefaultMath; Documents/architecture/core-math-library-v1-draft.md, section 10, item 4), or where it
    /// finds none, so that a program that calls no transcendental function still builds.
    /// </summary>
    UnitLibrary? RuntimeNlib(string name, SourceText source)
    {
        if (!options.RuntimeLibraryNlibs || libraryFolder is null) return null;
        if (runtimeNlibs.TryGetValue(name, out var known)) return known;
        var nlibFolder = options.Target != TargetDescription.WindowsX64 ? Path.Combine(libraryFolder, options.Target.Platform) : libraryFolder;
        var path = Path.Combine(nlibFolder, name + ".nlib");
        if (!File.Exists(path) || UnitLibrary.Read(path).Library is not { } read || !read.WrittenFrom(source)
            || !string.Equals(read.Name, name, StringComparison.OrdinalIgnoreCase))
            return runtimeNlibs[name] = null;
        // Taken while its dependencies are checked, since the library's units use each other in cycles.
        runtimeNlibs[name] = read;
        foreach (var dependency in read.Manifest.Dependencies)
        {
            if (string.Equals(dependency.Name, DeclaredLibrary.MathName, StringComparison.OrdinalIgnoreCase))
            {
                if (DefaultMath()?.Hash != dependency.Hash) return runtimeNlibs[name] = null;
                continue;
            }
            var dependencyPath = Path.Combine(libraryFolder, dependency.Name + ".pas");
            if (!File.Exists(dependencyPath)) continue;
            var used = RuntimeNlib(dependency.Name, SourceEncoding.Read(dependencyPath));
            if (used is null || (used.Manifest.DeclarationsHash != dependency.Hash && used.Manifest.Source != dependency.Hash))
                return runtimeNlibs[name] = null;
        }
        return read;
    }

    readonly Dictionary<string, UnitLibrary?> runtimeNlibs = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// A .nlib's view parsed under the defines it was built with; null where it is not the unit it names. A file its {$I}
    /// names is the .nlib's (UnitLibrary.Included; TO-DO-PAS "Native Pascal: Include Files in a Unit's .nlib"), else read.
    /// </summary>
    UnitSyntax? ParseView(UnitLibrary library) => ParseViewSource(library, library.View);

    UnitSyntax? ParseViewSource(UnitLibrary library, SourceText viewSource)
    {
        SourceText? Read(string path) => library.Included(path)
            ?? (options.ReadFile is { } read ? read(path) : File.Exists(path) ? SourceEncoding.Read(path) : null);
        var tree = SyntaxTree.Parse(viewSource, new ParseOptions { Defines = [.. library.Manifest.Defines], PlatformSymbols = options.PlatformSymbols, IncludePaths = options.IncludePaths, ReadFile = Read });
        trees.Add(tree);
        var found = tree.GetDiagnostics();
        diagnostics.AddRange(found);
        if (found.Any(StopsBinding)) throw new StopCompilationException();
        return tree.Root is UnitSyntax syntax && string.Equals(Binder.NameOf(syntax.Name), library.Name, StringComparison.OrdinalIgnoreCase) ? syntax : null;
    }

    /// <summary>
    /// A unit given as a .nlib, parsed from its view under the defines it was built with (UnitLibrary), where the build has the
    /// twin C# libraries it was built against (CheckTwinsGiven).
    /// </summary>
    UnitSymbol LoadLibrary(UnitLibrary library, string name, SyntaxNode at)
    {
        if (libraryUnits.TryGetValue(library, out var known))
        {
            Name(known, name);
            return known;
        }
        var syntax = ParseView(library) ?? throw new FatalErrorException(BindingErrors.UnitNameMismatch(at.Source!, at.Span, name));
        var partSyntaxes = new List<(UnitSyntax Syntax, string Path)> { (syntax, library.View.Path) };
        foreach (var extra in library.ExtraParts)
        {
            var extraSyntax = ParseViewSource(library, extra) ?? throw new FatalErrorException(BindingErrors.UnitNameMismatch(at.Source!, at.Span, name));
            partSyntaxes.Add((extraSyntax, extra.Path));
        }
        foreach (var (partSyntax, _) in partSyntaxes) CheckTwinsGiven(library, partSyntax, at);
        var unit = new UnitSymbol(library.Name, UnitKind.Unit, syntax) { PointerSize = PointerSize, Library = library };
        if (syntax.PartialKeyword is not null || partSyntaxes.Count > 1)
            foreach (var (partSyntax, partPath) in partSyntaxes)
                unit.Parts.Add(new UnitPart(partSyntax, partPath));
        libraryUnits[library] = unit;
        Register(unit, library.Name);
        if (!string.Equals(library.Name, name, StringComparison.OrdinalIgnoreCase)) Name(unit, name);
        return unit;
    }

    /// <summary>
    /// NP0008 for a unit's .nlib built against one of two C# libraries of one name from two modules (a twin: its manifest's
    /// dependency `Prefix::Name`, PascalFrontend.EmitUnit) where the build has no twin of that module and name (DeclaredLibrary.Twins):
    /// its code names the twin's own names under the prefix (`VendorA::Awesome.Text.Greeter`), which only a build that has that
    /// library under that module's name gives (beside its twin, or alone, as a library recording it so makes it one: TO-DO-PAS
    /// "Native Pascal: A Unit Built Against Both Twins, Given One Twin by Its Module's Name, Accepted as ncs Accepts It?"), so that
    /// the platform's join would find them not defined (NCP0004, NCP0007), and its view's uses clause may name a module the
    /// build has not (F2613): the library given by -l, only its twin given, or given under another module's name. Fatal at the
    /// name in its view's uses clause of a namespace under that module's name, where NP0004 is for a unit built against one of
    /// them and used where both are; else, where its code reached the twin by a qualified name alone, where the unit is named. A twin of another version is F2051 (PascalFrontend.CheckLibraries). (TO-DO-PAS "Native
    /// Pascal: A Unit Built Against Both Twin Libraries, Used Where Only One Is Named".)
    /// </summary>
    void CheckTwinsGiven(UnitLibrary library, UnitSyntax view, SyntaxNode at)
    {
        foreach (var dependency in library.Manifest.Dependencies)
        {
            var separator = dependency.Name.IndexOf("::", StringComparison.Ordinal);
            if (separator < 0) continue;
            var (module, name) = (dependency.Name[..separator], dependency.Name[(separator + 2)..]);
            if (declaredLibraries.Any(l => string.Equals(l.Prefix, module, StringComparison.OrdinalIgnoreCase)
                && string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)))
                continue;
            // A name under the module's, but a unit's with its module in front, which the manifest names by its own name.
            SyntaxNode? Named(UsesClauseSyntax? clause) => clause?.Units.Select(item => item.Name).FirstOrDefault(used =>
                Binder.NameOf(used) is var named && named.StartsWith(module + ".", StringComparison.OrdinalIgnoreCase)
                && !library.Manifest.Dependencies.Any(d => string.Equals(d.Name, named[(module.Length + 1)..], StringComparison.OrdinalIgnoreCase)));
            var place = Named(view.Interface.Uses) ?? Named(view.Implementation.Uses) ?? at;
            throw new FatalErrorException(BindingErrors.TwinNotGiven(place.Source!, place.Span, library.Name, module, name));
        }
    }

    /// <summary>
    /// Each unit after the units its interface and then its implementation use, depth first, each once; with after given (a
    /// program or library that reaches C#: InitializedAfter), after what it gives, the C# libraries' units among them.
    /// </summary>
    static List<UnitSymbol> OrderInitialization(IReadOnlyList<UnitSymbol> roots, Func<UnitSymbol, IReadOnlyList<UnitSymbol>>? after = null)
    {
        var order = new List<UnitSymbol>();
        var seen = new HashSet<UnitSymbol>();
        var stack = new Stack<(UnitSymbol Unit, int Next)>();
        var successors = new Dictionary<UnitSymbol, IReadOnlyList<UnitSymbol>>();
        IReadOnlyList<UnitSymbol> Successors(UnitSymbol unit)
        {
            if (!successors.TryGetValue(unit, out var known))
                successors[unit] = known = after is null ? [.. unit.InterfaceUses, .. unit.ImplementationUses] : after(unit);
            return known;
        }
        foreach (var root in roots)
        {
            if (!seen.Add(root)) continue;
            stack.Push((root, 0));
            Walk();
        }
        return order;

        void Walk()
        {
        while (stack.Count > 0)
        {
            var (unit, next) = stack.Pop();
            var uses = Successors(unit);
            if (next < uses.Count)
            {
                stack.Push((unit, next + 1));
                var used = uses[next];
                if (seen.Add(used)) stack.Push((used, 0));
            }
            else order.Add(unit);
        }
        }
    }
}

/// <summary>Ends a compilation after a file whose syntax errors are already reported.</summary>
internal sealed class StopCompilationException : Exception
{
}
