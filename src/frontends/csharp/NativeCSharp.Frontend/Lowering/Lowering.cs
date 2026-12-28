// The C# frontend's lowering of a member to HNIR (CSharpFrontend.cs): its state and its failures. Its other concerns are
// the Lowering.*.cs files beside this one and the files at the project's root (Async.cs, Iterators.cs and others).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

/// <summary>Lowers one class, method or constructor; collects NC0001 for what it cannot lower.</summary>
sealed partial class Lowering(SemanticModel model, ImmutableArray<FrontendDiagnostic>.Builder diagnostics, HashSet<string> core)
{
    /// <summary>The receiver parameter of instance functions and constructors (no C# parameter can be named so).</summary>
    const string This = "this";

    readonly List<Local> _locals = [];
    readonly HashSet<string> _localNames = [];
    readonly Dictionary<ILocalSymbol, string> _localSymbols = new(SymbolEqualityComparer.Default);
    // The receivers of the ?. being lowered, innermost on top: what `.M` and `[i]` after `?.` stand on.
    readonly Stack<Expr> _receivers = new();
    // C#'s labels, renamed to be unique in the function (sibling blocks may reuse a name), and the switches that
    // goto case and goto default jump in: their case values' labels, and the default's.
    readonly Dictionary<ILabelSymbol, string> _labelNames = new(SymbolEqualityComparer.Default);
    readonly HashSet<string> _labelNamesUsed = new(StringComparer.Ordinal);
    readonly Stack<(Dictionary<object, string> Cases, string? Default, HType Type)> _switches = new();
    // In a lifted local function: the variables of the methods around it that it uses, and the by-reference
    // parameter each one is in it.
    readonly Dictionary<ISymbol, string> _captured = new(SymbolEqualityComparer.Default);
    // Closures (TO-DO "M7: Closures", "M6: Closures II"; Closure): the member's closures by the scope each is made for,
    // and each captured variable's closure, shared with the functions lifted from the member; the lambdas and local
    // functions that take a closure first; the node of the function lowered, the closure it takes (a lambda's or a
    // local function's: the closure around it), the member's own closure, and the locals of the closures it makes.
    Dictionary<SyntaxNode, ScopeClosure> _scopes = [];
    Dictionary<ISymbol, ScopeClosure> _closureOf = new(SymbolEqualityComparer.Default);
    HashSet<SyntaxNode> _takesClosure = [];
    SyntaxNode? _frame;
    ScopeClosure? _base;
    ScopeClosure? _memberClosure;
    readonly HashSet<string> _closureLocals = new(StringComparer.Ordinal);
    // The hidden locals of the enclosing catch clauses, innermost on top: what each caught, for its release and `throw;`.
    readonly Stack<string> _caught = new();
    // For bare `catch { }` clauses (which catch System.Object so non-Exception Pascal objects are caught and freed),
    // maps each bare catch's held local to its hidden bool tracking whether `throw;` ran.
    readonly Dictionary<string, string> _bareCatchRethrown = new(StringComparer.Ordinal);
    const string Lifetime = "NativeCore.ExceptionLifetime";
    const string ClosureName = "$closure", ClosureThis = "$this", ClosureOuter = "$outer";

    /// <summary>A closure (Closure): its scope, the local that holds it where it is made, its struct, the closure around it, and its variables' fields.</summary>
    sealed class ScopeClosure(SyntaxNode scope, string local, StructType type, ScopeClosure? outer)
    {
        public SyntaxNode Scope { get; } = scope;
        public string Local { get; } = local;
        public StructType Type { get; } = type;
        public ScopeClosure? Outer { get; } = outer;
        public Dictionary<ISymbol, string> Fields { get; } = new(SymbolEqualityComparer.Default);
        public bool HasThis { get; set; }
    }

    /// <summary>The local functions lifted out of the function lowered, nested ones included, each a function of its own.</summary>
    public List<Function> LiftedFunctions { get; } = [];
    /// <summary>The structs of the closures the function lowered makes.</summary>
    public List<StructDef> ClosureStructs { get; } = [];
    int _temporaries;
    bool _failed;
    // The temporaries made for the statements lowered that hold what an expression gives until its statement has used it,
    // which a declaration or an expression statement lets go of when it ends, and an if, a while, a do or a for as its
    // condition is decided, before the code it chooses runs (Decided, LettingGoOf): the arrays of ArrayOf and its kin, which
    // held to the function's end would release an array of class objects the next statements free after them, its release
    // reading each object's header to tell a counted one (TO-DO "M6: Binder: XML Tree"); and those of an object, an interface
    // or a type parameter that give an expression's value (StatementTemporary: a ??'s left, a ?.'s value, an assignment's
    // value, a discarded out argument), whose slot reads that header too (TO-DO "Native C#: The Other Temporaries Let Go
    // After Their Use").
    readonly List<Local> _statementTemporaries = [];

    T Fail<T>(SyntaxNode node, string what, T placeholder)
    {
        _failed = true;
        diagnostics.Add(CSharpFrontend.Unsupported(node, what));
        return placeholder;
    }

    static SourceSpan? At(SyntaxNode node) => CSharpFrontend.Span(node.GetLocation());

    /// <summary>Whether a member explicitly implements a member of a .NET interface that is not native.</summary>
    internal static bool ExplicitOutsideNative(ISymbol member) => member switch
    {
        // IEnumerator.MoveNext is a slot of the native IEnumerator<T> too, which flattens it (InterfaceMethods).
        IMethodSymbol m => m.ExplicitInterfaceImplementations.Any(x => !IsNativeInterfaceType(x.ContainingType)
            && !(x is { Name: "MoveNext", ContainingType.SpecialType: SpecialType.System_Collections_IEnumerator }
                && m.ContainingType.AllInterfaces.Any(i => i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerator_T))),
        IPropertySymbol p => p.ExplicitInterfaceImplementations.Any(x => !IsNativeInterfaceType(x.ContainingType)),
        _ => false,
    };

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Compilation, HashSet<ISymbol>> s_countedInterfaces = new();

    /// <summary>
    /// The classes whose code calls object.MemberwiseClone (TO-DO "M6: Binder: MemberwiseClone"), each of whose objects is then copied
    /// as its runtime class's: the outermost of them on a class's chain introduces a virtual, $MemberwiseClone, that
    /// each class from it down overrides with a copy of its own (CopyOf).
    /// </summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Compilation, HashSet<INamedTypeSymbol>> s_cloneRoots = new();

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Compilation, Dictionary<IMethodSymbol, IMethodSymbol?>> s_interfaceRoots = new();

    /// <summary>
    /// A file's active #define and #undef directives in order, each a symbol and whether it defines it, found once per file:
    /// a walk of the file's directives for each conditional call (Debug.Assert's) went through its tokens each time (TO-DO
    /// "Self-Hosting: The C# Frontend's Lowering and the Core Natively at Speed").
    /// </summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<SyntaxTree, List<(string Symbol, bool Defines)>> s_definitions = new();

    /// <summary>
    /// What the closure analysis found with each semantic model while Compile lowers a build's program, and null at other
    /// times, so that none outlives the build's region: the variables each function's body reads or writes (ReadOrWritten),
    /// those each local function captures (Captures), and each function's captures (FunctionCaptures). The lowering asks
    /// for each many times, at a member's closures, at each lambda and query clause, and at each call of a local function,
    /// and Roslyn's data flow of a body analyzes its whole member twice, which natively took a third of the lowering (TO-DO
    /// "Self-Hosting: The C# Frontend's Lowering and the Core Natively at Speed"). By model, since a local's symbol is
    /// the model's: another model of the same tree (InTree) has symbols of its own for the same locals.
    /// </summary>
    [ThreadStatic] internal static Dictionary<SemanticModel, ClosureAnalyses>? t_closures;

    Expr CoreCall(string type, string method, SyntaxNode at, ImmutableArray<HType> typeArguments, params Expr[] arguments)
    {
        var symbol = model.Compilation.GetTypeByMetadataName(type)!.GetMembers(method).OfType<IMethodSymbol>().First();
        return new Call(CSharpFrontend.NameOf(symbol), [.. arguments]) { Span = At(at), TypeArguments = typeArguments };
    }

    static readonly object NullCase = new();

    /// <summary>C#'s decimal: the core's struct (TO-DO "M3: Decimal").</summary>
    static readonly StructType DecimalType = new(NativeCore.DecimalName);

    /// <summary>Whether a catch clause's filter is being lowered: it runs as a function of its own, where a cleanup is not lowered (Building).</summary>
    bool _inFilter;

    /// <summary>
    /// $"..." as a string (a FormattableString or a handler is refused where the string is converted): its text and
    /// holes concatenated, each hole as string.Format writes an argument (NativeCore.Formatting.Hole). A string, an
    /// integer, a char, a bool or an enum without an alignment or a format is its text itself.
    /// </summary>
    /// <summary>
    /// The provider the holes of the interpolated string being lowered are written with (string.Create's, FormattableString.Invariant's
    /// invariant culture), as an IFormatProvider; null for the current culture, as $"..." writes them (TO-DO "Native C#: Cultures").
    /// </summary>
    Expr? _holeProvider;

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<INamedTypeSymbol, System.Runtime.CompilerServices.StrongBox<ImmutableArray<IFieldSymbol>?>> s_unions = new();
}
