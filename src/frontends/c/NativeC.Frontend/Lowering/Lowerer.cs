// A translation unit's lowering: its declarations' types and symbols, and its functions as HNIR, in one walk of Caesar's tree. An
// expression's side effects become statements as they are met, and its value a node without any (Operand), which is what C's
// sequence points allow; a function's statements become one list with labels and jumps, which all of C's control flow is made of.
// This file holds what the others share: scopes, the statements written, and messages.
using NativeC.Caesar.Syntax;
using NativeC.Caesar.Text;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    readonly CProgram program;
    readonly TargetLayout layout;

    sealed class Scope
    {
        public readonly Dictionary<string, Symbol> Names = new(StringComparer.Ordinal);
        public readonly Dictionary<string, (CType Type, SyntaxKind Keyword)> Tags = new(StringComparer.Ordinal);
    }

    readonly List<Scope> scopes = [new Scope()];

    // The function being lowered.
    List<Stmt> code = new();
    readonly List<Local> locals = new();
    readonly HashSet<string> localNames = new(StringComparer.Ordinal);
    Linked? function;
    int labels, temporaries;
    // Whether the next statement can run: not after a jump, until a label.
    bool reachable;

    // A source of the C library, whose definitions give way to the program's own of the same names.
    readonly bool isLibrary;

    public Lowerer(CProgram program, bool isLibrary = false)
    {
        this.isLibrary = isLibrary;
        this.program = program;
        layout = program.Layout;
        scopes[0].Names["__builtin_va_list"] = new Symbol("__builtin_va_list", SymbolKind.Typedef, CType.Pointer(CType.Char));
    }

    bool IsFileScope => scopes.Count == 1;

    public void Lower(TranslationUnitSyntax unit)
    {
        for (int i = 0; i < unit.Members.Count; i++)
            if (unit.Members[i] is FunctionDefinitionSyntax definition) LowerFunction(definition);
            else Declare(unit.Members[i]);
    }

    // Messages

    static SourceSpan? SpanOf(SyntaxNode? node) => node?.Location is { } place ? SpanOf(place) : null;
    static SourceSpan SpanOf((SourceText Source, TextSpan Span) place) => new(place.Source.Path, place.Span.Start, place.Span.Length);

    void Error(string id, string message, SyntaxNode? at) => program.Error(id, message, SpanOf(at));
    void Error(string id, string message, SyntaxToken at) => program.Error(id, message, SpanOf(at.Location));

    void Warning(string id, string message, SyntaxNode at) => program.Diagnostics.Add(new FrontendDiagnostic(id, Severity.Warning, message, SpanOf(at)));

    // Scopes

    void PushScope() => scopes.Add(new Scope());
    void PopScope() => scopes.RemoveAt(scopes.Count - 1);

    Symbol? Find(string name)
    {
        for (int i = scopes.Count - 1; i >= 0; i--)
            if (scopes[i].Names.TryGetValue(name, out var symbol)) return symbol;
        return null;
    }

    // Statements

    void Emit(Stmt statement, SyntaxNode? at = null)
    {
        if (reachable) code.Add(at is null ? statement : statement with { Span = SpanOf(at) });
    }

    string NewLabel() => "L" + ++labels;

    void Mark(string label)
    {
        code.Add(new Label(label));
        reachable = true;
    }

    void Jump(string label, SyntaxNode? at = null)
    {
        Emit(new Goto(label), at);
        reachable = false;
    }

    void JumpIf(Expr condition, string label, SyntaxNode? at = null) => Emit(new If(condition, Block.Of(new Goto(label)), null), at);
    void JumpUnless(Expr condition, string label, SyntaxNode? at = null) => JumpIf(Not(condition), label, at);

    static Expr Not(Expr condition) => condition is Unary { Op: UnaryOp.Not, Operand: var positive } ? positive : new Unary(UnaryOp.Not, condition);

    /// <summary>A new local of an HNIR type, by a name or one like it that no other has.</summary>
    LocalRef NewLocal(string name, HType type, VariableDebug? debug = null)
    {
        var unique = name;
        while (!localNames.Add(unique)) unique = $"{name}.{++temporaries}";
        locals.Add(new Local(unique, type) { Debug = debug });
        return new LocalRef(unique);
    }

    /// <summary>A value kept in a local, so that it is the same however often it is read and whatever is written meanwhile.</summary>
    Expr Kept(Expr value, HType type)
    {
        if (value is Const or Default) return value;
        var kept = NewLocal("$", type);
        Emit(new Assign(kept, value));
        return kept;
    }

    Operand Value(CType type, Expr node, Constant? constant = null) => new() { Type = type.Unqualified, Node = node, Constant = constant };
    Operand Number(long value, CType type) => ConstantOf(Constant.Of(Constants.Fit(value, type, layout)), type);
    Operand ConstantOf(Constant constant, CType type) => Value(type, Constants.Node(constant, type, layout), constant);

    /// <summary>What an expression with an error gives, so that no other error follows from it.</summary>
    static readonly CType unknown = CType.Struct(new StructTag("$error", false));
    static Operand Wrong => new() { Type = unknown };
    static bool IsWrong(Operand operand) => ReferenceEquals(operand.Type.Tag, unknown.Tag) && operand.Type.Tag is not null;
    static bool IsWrong(CType type) => type.Tag is not null && ReferenceEquals(type.Tag, unknown.Tag);
}
