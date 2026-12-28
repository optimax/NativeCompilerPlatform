// The escape warning for using (NC-002 amendment; TO-DO "Native C#: The Escape Warning for using"): NC0004 where a
// using variable whose resource the scope's end frees escapes the scope, so that what it leaves refers to a freed
// object. The amendment lists the escapes: returned, stored in a field or a collection, captured by a lambda that
// outlives the scope. The analysis follows the variable's uses in its scope, and those of the scope's locals it is
// copied to and of the lambdas and local functions that capture it. It cannot follow every alias, so it warns where an
// escape is plain and is silent where it cannot tell: a call that keeps its argument, an object made in the scope that
// holds it, a lambda passed to a call (a deferred query's, a task's), a tuple.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.FrontendContract;

namespace NativeCSharp.Frontend;

static class UsingEscapes
{
    public const string Id = "NC0004";

    /// <summary>The methods of a collection that keep their argument in it.</summary>
    static readonly HashSet<string> Adding = new(StringComparer.Ordinal) { "Add", "Insert", "Push", "Enqueue", "TryAdd", "AddFirst", "AddLast", "AddBefore", "AddAfter" };

    /// <summary>NC0004 at each use by which a using variable of the tree escapes its scope.</summary>
    public static void Find(SemanticModel model, ImmutableArray<FrontendDiagnostic>.Builder into)
    {
        foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
        {
            // A using statement's variables live in the statement; a using declaration's in the rest of its block, or
            // of the top-level statements.
            var (declaration, scope) = node switch
            {
                UsingStatementSyntax { Declaration: { } d } u => (d, (SyntaxNode)u),
                LocalDeclarationStatementSyntax { UsingKeyword.RawKind: (int)SyntaxKind.UsingKeyword } l => (l.Declaration, l.Parent is GlobalStatementSyntax g ? g.Parent! : l.Parent!),
                _ => (null, null),
            };
            if (declaration is null || scope is null) continue;
            foreach (var variable in declaration.Variables)
                if (model.GetDeclaredSymbol(variable) is ILocalSymbol local && Freed(local.Type))
                    foreach (var (at, fate) in new Analysis(model, scope).Fates(local))
                        into.Add(new FrontendDiagnostic(Id, Severity.Warning,
                            $"the using variable '{local.Name}' escapes its scope: it is {fate}, and the scope's end frees it", CSharpFrontend.Span(at.GetLocation())));
        }
    }

    /// <summary>
    /// Whether the scope's end frees the resource (Lowering.Using): a class object, or one held through an interface;
    /// not a struct, which is only disposed, nor a counted object (a task), which is left to its count.
    /// </summary>
    static bool Freed(ITypeSymbol? t) => t switch
    {
        { TypeKind: TypeKind.Interface } => true,
        { TypeKind: TypeKind.Class, SpecialType: SpecialType.None } => !Lowering.IsCountedClass(t),
        _ => false,
    };

    /// <summary>One using variable's scope, and what its uses there do with it.</summary>
    sealed class Analysis(SemanticModel model, SyntaxNode scope)
    {
        readonly HashSet<ISymbol> _followed = new(SymbolEqualityComparer.Default);
        readonly HashSet<SyntaxNode> _captors = [];

        /// <summary>
        /// How a value held by <paramref name="symbol"/> (the using variable, a local of the scope it is copied to, or a
        /// local function that captures it) leaves the scope, at each use that makes it leave: "returned", "stored in the
        /// field 'F'", "copied to 'y', which is returned", "captured by a lambda that is stored in the field 'F'".
        /// </summary>
        public IEnumerable<(SyntaxNode At, string Fate)> Fates(ISymbol symbol)
        {
            if (!_followed.Add(symbol)) yield break;
            var own = symbol is IMethodSymbol ? symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() : null;
            foreach (var use in Uses(symbol))
            {
                // A use inside a lambda or a local function of the scope: it leaves with that function.
                if (Captor(use) is { } captor && captor != own)
                {
                    if (!_captors.Add(captor)) continue;
                    var fates = captor is LocalFunctionStatementSyntax f && model.GetDeclaredSymbol(f) is { } function
                        ? Fates(function).Select(e => $"captured by the local function '{function.Name}', which is {e.Fate}")
                        : ValueFates((ExpressionSyntax)captor).Select(e => $"captured by a lambda that is {e.Fate}");
                    foreach (var fate in fates) yield return (use, fate);
                    continue;
                }
                // A local function called is not a value that leaves.
                if (symbol is IMethodSymbol && use.Parent is InvocationExpressionSyntax call && call.Expression == use) continue;
                foreach (var fate in ValueFates(use)) yield return fate;
            }
        }

        /// <summary>The identifiers of the scope that name <paramref name="symbol"/>.</summary>
        IEnumerable<IdentifierNameSyntax> Uses(ISymbol symbol) =>
            scope.DescendantNodes().OfType<IdentifierNameSyntax>().Where(id => id.Identifier.ValueText == symbol.Name
                && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id).Symbol?.OriginalDefinition, symbol.OriginalDefinition));

        /// <summary>The outermost lambda, anonymous method or local function of the scope around a use; null where there is none.</summary>
        SyntaxNode? Captor(SyntaxNode use)
        {
            SyntaxNode? captor = null;
            for (var node = use.Parent; node is not null && node != scope; node = node.Parent)
                if (node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) captor = node;
            return captor;
        }

        /// <summary>Where the value of an expression goes, when it leaves the scope by it.</summary>
        IEnumerable<(SyntaxNode At, string Fate)> ValueFates(ExpressionSyntax expression)
        {
            var value = ValueOf(expression);
            switch (value.Parent)
            {
                case ReturnStatementSyntax:
                    yield return (expression, "returned");
                    break;
                case AssignmentExpressionSyntax a when a.Right == value && a.IsKind(SyntaxKind.AddAssignmentExpression):
                    // A lambda subscribed to an event or added to a delegate that outlives the scope.
                    if (model.GetTypeInfo(a.Left).Type is { TypeKind: TypeKind.Delegate } && !RootInScope(a.Left))
                        yield return (expression, $"subscribed to '{a.Left}'");
                    break;
                case AssignmentExpressionSyntax a when a.Right == value && (a.IsKind(SyntaxKind.SimpleAssignmentExpression) || a.IsKind(SyntaxKind.CoalesceAssignmentExpression)):
                    // A member of an object made in the scope (an object initializer's) holds it as the object does.
                    if (a.Parent is InitializerExpressionSyntax) break;
                    foreach (var fate in Stored(a.Left, expression)) yield return fate;
                    break;
                case EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax declarator }
                    when declarator.Parent?.Parent is LocalDeclarationStatementSyntax { UsingKeyword.RawKind: 0 } && model.GetDeclaredSymbol(declarator) is ILocalSymbol copy:
                    foreach (var (at, fate) in Fates(copy)) yield return (at, $"copied to '{copy.Name}', which is {fate}");
                    break;
                case ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } } argument when argument.Expression == value:
                    // Added to a collection that outlives the scope.
                    if (model.GetSymbolInfo(call).Symbol is IMethodSymbol { Name: var name } method && Adding.Contains(name) && IsCollection(method.ReceiverType ?? method.ContainingType))
                    {
                        var receiver = (call.Expression as MemberAccessExpressionSyntax)?.Expression;
                        if (receiver is null || !RootInScope(receiver)) yield return (expression, $"added to the collection '{receiver?.ToString() ?? "this"}'");
                    }
                    break;
            }
        }

        /// <summary>Where a value assigned to <paramref name="target"/> goes: kept beyond the scope, or into a local of the scope (followed).</summary>
        IEnumerable<(SyntaxNode At, string Fate)> Stored(ExpressionSyntax target, ExpressionSyntax expression)
        {
            if (target is ElementAccessExpressionSyntax element)
            {
                if (!RootInScope(element.Expression)) yield return (expression, $"stored in an element of '{element.Expression}'");
                yield break;
            }
            switch (model.GetSymbolInfo(target).Symbol)
            {
                case ILocalSymbol local when InScope(local):
                    foreach (var (at, fate) in Fates(local)) yield return (at, $"copied to '{local.Name}', which is {fate}");
                    break;
                case ILocalSymbol local:
                    yield return (expression, $"stored in '{local.Name}', a variable declared outside the scope");
                    break;
                case IParameterSymbol { RefKind: RefKind.Out or RefKind.Ref } parameter:
                    yield return (expression, $"returned through the parameter '{parameter.Name}'");
                    break;
                case IParameterSymbol parameter:
                    yield return (expression, $"stored in '{parameter.Name}', a variable declared outside the scope");
                    break;
                case IFieldSymbol { IsStatic: true } field:
                    yield return (expression, $"stored in the static field '{field.Name}'");
                    break;
                case IPropertySymbol { IsStatic: true } property:
                    yield return (expression, $"stored in the static property '{property.Name}'");
                    break;
                case IFieldSymbol field when !RootInScope(target):
                    yield return (expression, $"stored in the field '{field.Name}'");
                    break;
                case IPropertySymbol property when !RootInScope(target):
                    yield return (expression, $"stored in the property '{property.Name}'");
                    break;
            }
        }

        /// <summary>
        /// Whether an expression reaches its object through a local of the scope (`h.F`, `items[i]`), which the scope's
        /// end leaves behind: the analysis does not follow the objects a scope makes.
        /// </summary>
        bool RootInScope(ExpressionSyntax expression)
        {
            var root = expression;
            while (true)
            {
                switch (root)
                {
                    case MemberAccessExpressionSyntax m: root = m.Expression; continue;
                    case ElementAccessExpressionSyntax e: root = e.Expression; continue;
                    case ConditionalAccessExpressionSyntax c: root = c.Expression; continue;
                    case ParenthesizedExpressionSyntax p: root = p.Expression; continue;
                    case PostfixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.SuppressNullableWarningExpression): root = u.Operand; continue;
                }
                break;
            }
            return root is IdentifierNameSyntax && model.GetSymbolInfo(root).Symbol is ILocalSymbol local && InScope(local);
        }

        /// <summary>Whether a local is declared in the scope, so that it ends no later than the scope does.</summary>
        bool InScope(ILocalSymbol local) =>
            local.DeclaringSyntaxReferences.FirstOrDefault() is { } declared && declared.SyntaxTree == scope.SyntaxTree && scope.Span.Contains(declared.Span);

        /// <summary>A collection: a type that is enumerable, but not a string.</summary>
        bool IsCollection(ITypeSymbol? type) =>
            type is { SpecialType: not SpecialType.System_String }
            && type.AllInterfaces.Any(i => i.SpecialType == SpecialType.System_Collections_IEnumerable || i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
    }

    /// <summary>The expression whose value an expression is: through parentheses, casts, `as`, `!`, `??`, `?:` and switch arms.</summary>
    static ExpressionSyntax ValueOf(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression.Parent)
            {
                case ParenthesizedExpressionSyntax p: expression = p; continue;
                case CastExpressionSyntax c when c.Expression == expression: expression = c; continue;
                case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.AsExpression) && b.Left == expression || b.IsKind(SyntaxKind.CoalesceExpression): expression = b; continue;
                case PostfixUnaryExpressionSyntax u when u.IsKind(SyntaxKind.SuppressNullableWarningExpression): expression = u; continue;
                case ConditionalExpressionSyntax c when c.Condition != expression: expression = c; continue;
                case SwitchExpressionArmSyntax { Parent: SwitchExpressionSyntax s } arm when arm.Expression == expression: expression = s; continue;
            }
            return expression;
        }
    }
}
