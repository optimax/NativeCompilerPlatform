// The debug data of the program's variables (debug information's part 2: Documents/architecture/native-debug-info-v1-draft.md,
// sections 4.2, 4.6 and 9): what a debugger shows of each source local and parameter (VariableDebug), its source name (x for the
// local x$2), where it is declared, for its line, and the source range in which its name is visible, null for the whole function.
// A local takes C#'s scope of its name (VisibleIn), a parameter and `this` the whole function. The frontend's own temporaries have
// none. A variable of an enum, whose HNIR type is the enum's underlying integer, is shown as the enum (VariableDebug.Type, part 5),
// whose members the module lists (Module.Enums, from t_enums). Where the frontend keeps source variables elsewhere, the debugger
// shows them through what holds them: a captured variable under its own name, held in its field of the closure that the
// closure's local, or the closure a lambda or local function takes, refers to (VariableDebug.Held, part 5; the draft's sections
// 4.2 and 11), which shows the closure too; a parameter or a local the closure holds a copy of is described by the copy only
// (WithoutShadowed); an async method's and an iterator's locals and parameters are MoveNext's own locals, restored from the
// object as it is entered, so they are described as the method's are.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    /// <summary>The receiver's debug data: C#'s `this`, visible in the whole function, declared nowhere.</summary>
    static readonly VariableDebug ThisDebug = new(This, null, null);

    /// <summary>
    /// The enums the variables' debug types name (DebugTypeOf), by their names, while a tree is lowered (CSharpFrontend.LowerTree:
    /// its LoweredTrees' Enums), which its module lists (Module.Enums); null elsewhere, where none is listed and the backend shows
    /// such a variable as its integer.
    /// </summary>
    [ThreadStatic] internal static Dictionary<string, EnumDef>? t_enums;

    /// <summary>A C# local's debug data: its source name, its declarator's span, and the span its name is visible in (VisibleIn).</summary>
    static VariableDebug LocalDebug(ILocalSymbol local)
    {
        if (local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not { } declaration) return new(local.Name, null, null) { Type = DebugTypeOf(local.Type) };
        var tree = declaration.SyntaxTree;
        return new(local.Name, SpanIn(tree, Declarator(declaration)), VisibleIn(declaration) is { } scope ? SpanIn(tree, scope) : null) { Type = DebugTypeOf(local.Type) };
    }

    /// <summary>A C# parameter's debug data: its source name and its declaration's span (none for an implicit one, `value`, `args`), the whole function its scope; none for a discard.</summary>
    static VariableDebug? ParameterDebug(IParameterSymbol parameter) =>
        parameter.IsDiscard ? null : new(parameter.Name, Declared(parameter), null) { Type = DebugTypeOf(parameter.Type) };

    /// <summary>
    /// The debug data of a variable of the functions around a local function that it is given (its captured variables, by
    /// reference or by value): the variable's name and declaration, visible in the whole local function.
    /// </summary>
    static VariableDebug CapturedDebug(ISymbol variable) =>
        new(variable.Name, Declared(variable), null) { Type = DebugTypeOf(variable is ILocalSymbol local ? local.Type : (variable as IParameterSymbol)?.Type) };

    /// <summary>
    /// The debug data of a closure's local, or of the closure a lambda or a local function takes: its own name, visible in the
    /// closure's scope where the function makes it for a scope inside it, else in the whole function; holding the closure's
    /// variables (HeldBy).
    /// </summary>
    VariableDebug ClosureDebug(string name, SyntaxNode? scope, ImmutableArray<HeldVariable> held) =>
        new(name, null, scope is null || scope == _frame || scope is CompilationUnitSyntax or MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax ? null : At(scope))
            { Held = held };

    /// <summary>
    /// The variables a closure holds, which a debugger shows under their own names through what holds the closure (VariableDebug.Held;
    /// debug information's part 5, the draft's sections 4.2 and 11): each captured local and parameter in its field of the closure's
    /// one element, as its own debug data has it; in a function given the closure (a lambda, a local function), visible in the whole
    /// function, and the closure's `this` there as `this` where the function has no receiver of its own. The variables of the
    /// closures around it are not: CodeView reaches a variable through one pointer only, so they show through the closure's $outer.
    /// </summary>
    static ImmutableArray<HeldVariable> HeldBy(ScopeClosure closure, bool given, bool withThis)
    {
        var held = ImmutableArray.CreateBuilder<HeldVariable>();
        foreach (var (variable, field) in closure.Fields)
        {
            var debug = variable switch { ILocalSymbol local => LocalDebug(local), IParameterSymbol parameter => ParameterDebug(parameter), _ => null };
            if (debug is not null) held.Add(new HeldVariable(field, given ? debug with { Scope = null } : debug));
        }
        if (withThis && closure.HasThis) held.Add(new HeldVariable(ClosureThis, ThisDebug));
        return held.ToImmutable();
    }

    /// <summary>
    /// The type a debugger shows a variable of a C# type as, where its HNIR type lost an enum's identity (VariableDebug.Type; debug
    /// information's part 5): an enum's EnumType, of its runtime name and underlying integer, also as a nullable's value, the enum
    /// listed in t_enums with its members; null for any other type, which the variable's HNIR type describes.
    /// </summary>
    static HType? DebugTypeOf(ITypeSymbol? type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var value] })
            return DebugTypeOf(value) is { } shown ? new NullableType(shown) : null;
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlyingSymbol } enumType
            || NativeCore.ValueTypeOf(underlyingSymbol) is not PrimitiveType underlying) return null;
        var name = RuntimeName(enumType);
        if (t_enums is { } enums && !enums.ContainsKey(name))
        {
            var members = ImmutableArray.CreateBuilder<EnumMember>();
            foreach (var member in enumType.GetMembers())
                if (member is IFieldSymbol { HasConstantValue: true } field)
                    members.Add(new EnumMember(field.Name, field.ConstantValue switch
                    {
                        sbyte v => v, byte v => v, short v => v, ushort v => v, int v => v, uint v => v, long v => v, ulong v => unchecked((long)v), _ => 0,
                    }));
            enums[name] = new EnumDef(name, underlying, members.ToImmutable());
        }
        return new EnumType(name, underlying);
    }

    /// <summary>
    /// A function whose parameters and locals that a closure of its own holds a copy of (VariableDebug.Held: one of the same name and
    /// declaration) are not described themselves: the code uses the copy, which the debugger shows, and the variable kept its first value.
    /// The function itself where none is.
    /// </summary>
    internal static Function WithoutShadowed(Function f)
    {
        HashSet<(string, SourceSpan?)>? held = null;
        foreach (var l in f.Locals)
            if (l.Debug is { Held.IsDefaultOrEmpty: false } debug)
                foreach (var h in debug.Held) (held ??= []).Add((h.Debug.Name, h.Debug.Declared));
        if (held is null) return f;
        bool Shadowed(VariableDebug? d) => d is { Held.IsDefaultOrEmpty: true } && held.Contains((d.Name, d.Declared));
        if (!f.Parameters.Any(p => Shadowed(p.Debug)) && !f.Locals.Any(l => Shadowed(l.Debug))) return f;
        return f with
        {
            Parameters = [.. f.Parameters.Select(p => Shadowed(p.Debug) ? p with { Debug = null } : p)],
            Locals = [.. f.Locals.Select(l => Shadowed(l.Debug) ? l with { Debug = null } : l)],
        };
    }

    /// <summary>Where a variable is declared: its declaring node's span (a declarator, a designation, a parameter); null where the source declares none.</summary>
    static SourceSpan? Declared(ISymbol variable) =>
        variable.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is { } declaration ? SpanIn(declaration.SyntaxTree, Declarator(declaration)) : null;

    /// <summary>A variable's declarator: a foreach's from its type to its name, a catch clause's without its parentheses, else the declaring node.</summary>
    static TextSpan Declarator(SyntaxNode declaration) => declaration switch
    {
        ForEachStatementSyntax each => TextSpan.FromBounds(each.Type.SpanStart, each.Identifier.Span.End),
        CatchDeclarationSyntax caught => TextSpan.FromBounds(caught.Type.SpanStart, caught.Identifier.RawKind != 0 ? caught.Identifier.Span.End : caught.Type.Span.End),
        _ => declaration.Span,
    };

    /// <summary>A span of a tree as the module's spans give it (CSharpFrontend.Span: a place of a document rewritten for an extern alias is its source's).</summary>
    static SourceSpan? SpanIn(SyntaxTree tree, TextSpan span) => CSharpFrontend.Span(Location.Create(tree, span));

    /// <summary>
    /// The source range in which a local's name is visible, as C# scopes it: its block; a for, foreach, using, fixed, while,
    /// do or lock statement's variable (one of its declaration, condition, expression or iteration) that statement; an embedded
    /// statement's that statement; a catch clause's variable and its filter's, the clause; a case label's or its when clause's,
    /// the section, and one of a section's statements the switch's block; an expression body's (a lambda's, a member's), the
    /// body; a switch expression arm's, the arm; a query clause's, the clause; a field's, a property's or a parameter's
    /// initializer's, the initializer; a constructor initializer's, the constructor. A variable of an if's condition, of an
    /// expression or declaration statement, of a return or a throw is its enclosing block's, as C# has it. Null for the whole
    /// function: a top-level statement's.
    /// </summary>
    static TextSpan? VisibleIn(SyntaxNode declaration)
    {
        // A foreach's iteration variable, whose declaring node is the statement itself.
        if (declaration is CommonForEachStatementSyntax iterated) return iterated.Span;
        SyntaxNode child = declaration;
        for (var node = declaration.Parent; node is not null; child = node, node = node.Parent)
        {
            switch (node)
            {
                case BlockSyntax block:
                    return block.Span;
                case SwitchSectionSyntax section:
                    return child is SwitchLabelSyntax || section.Parent is not SwitchStatementSyntax switchStatement ? section.Span
                        : TextSpan.FromBounds(switchStatement.OpenBraceToken.SpanStart, switchStatement.CloseBraceToken.Span.End);
                case CatchClauseSyntax clause:
                    return clause.Span;
                case IfStatementSyntax conditional when child == conditional.Statement:
                    return child.Span;
                case ElseClauseSyntax otherwise when child == otherwise.Statement:
                    return child.Span;
                case ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax or UsingStatementSyntax or FixedStatementSyntax or LockStatementSyntax:
                    return child == EmbeddedStatement(node) ? child.Span : node.Span;
                case AnonymousFunctionExpressionSyntax lambda:
                    return lambda.Body.Span;
                case ArrowExpressionClauseSyntax or SwitchExpressionArmSyntax or QueryClauseSyntax or SelectOrGroupClauseSyntax or QueryContinuationSyntax:
                    return node.Span;
                case EqualsValueClauseSyntax when node.Parent is VariableDeclaratorSyntax { Parent.Parent: BaseFieldDeclarationSyntax } or PropertyDeclarationSyntax
                    or ParameterSyntax or EnumMemberDeclarationSyntax:
                    return node.Span;
                case ConstructorInitializerSyntax { Parent: { } constructor }:
                    return constructor.Span;
                case GlobalStatementSyntax or MemberDeclarationSyntax or CompilationUnitSyntax:
                    return null;
            }
        }
        return null;
    }

    /// <summary>A loop's, a using's, a fixed's or a lock's own statement.</summary>
    static StatementSyntax? EmbeddedStatement(SyntaxNode statement) => statement switch
    {
        ForStatementSyntax loop => loop.Statement,
        CommonForEachStatementSyntax each => each.Statement,
        WhileStatementSyntax loop => loop.Statement,
        DoStatementSyntax loop => loop.Statement,
        UsingStatementSyntax used => used.Statement,
        FixedStatementSyntax pinned => pinned.Statement,
        LockStatementSyntax locked => locked.Statement,
        _ => null,
    };
}
