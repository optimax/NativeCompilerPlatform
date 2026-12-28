// The lowering's conditional calls and debug checks (Lowering.cs; implementation.md's "Conditional Calls and Debug Checks").
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    /// <summary>
    /// Whether C# removes a call of this method, with its arguments: a partial method without an implementation, or a
    /// [Conditional] method none of whose symbols is defined where it is called.
    /// </summary>
    static bool Omitted(IMethodSymbol method, SyntaxNode call)
    {
        if (method is { IsPartialDefinition: true, PartialImplementationPart: null }) return true;
        var symbols = method.OriginalDefinition.GetAttributes()
            .Where(a => a.AttributeClass?.ToDisplayString() == "System.Diagnostics.ConditionalAttribute" && a.ConstructorArguments is [{ Value: string }])
            .Select(a => (string)a.ConstructorArguments[0].Value!).ToList();
        return symbols.Count > 0 && !symbols.Any(s => IsDefined(s, call.SyntaxTree));
    }

    /// <summary>Whether a conditional-compilation symbol is defined in a file: by the compilation, then by the file's #define and #undef, which come before its code.</summary>
    static bool IsDefined(string symbol, SyntaxTree tree)
    {
        var defined = tree.Options.PreprocessorSymbolNames.Contains(symbol);
        foreach (var (name, define) in s_definitions.GetValue(tree, Definitions))
            if (name == symbol) defined = define;
        return defined;
    }

    static List<(string Symbol, bool Defines)> Definitions(SyntaxTree tree)
    {
        var definitions = new List<(string Symbol, bool Defines)>();
        for (var directive = tree.GetCompilationUnitRoot().GetFirstDirective(d => d.IsActive); directive is not null; directive = directive.GetNextDirective(d => d.IsActive))
            if (directive is DefineDirectiveTriviaSyntax define) definitions.Add((define.Name.ValueText, true));
            else if (directive is UndefDirectiveTriviaSyntax undefine) definitions.Add((undefine.Name.ValueText, false));
        return definitions;
    }

    /// <summary>System.Diagnostics.Debug's Assert and Fail.</summary>
    static bool IsDebugCheck(IMethodSymbol m) => m is { Name: "Assert" or "Fail", ContainingType: var t } && t.ToDisplayString() == "System.Diagnostics.Debug";

    /// <summary>
    /// Debug.Assert(condition[, message[, detail]]), where DEBUG keeps it: its arguments evaluated, as for any call, then
    /// AssertionFailed when the condition is false, as .NET ends a process whose assertion fails; Debug.Fail(message[, detail])
    /// is AssertionFailed. The message and the detail go with it. An interpolated message or detail
    /// (Debug.AssertInterpolatedStringHandler) is the string, made only when the assertion fails, as the handler makes it (TO-DO
    /// "M6: Binder: Regular Expressions"); a formatted message is refused.
    /// </summary>
    Stmt DebugCheck(InvocationExpressionSyntax inv, IMethodSymbol method)
    {
        static bool IsHandler(IParameterSymbol p) => p.Type is { Name: "AssertInterpolatedStringHandler", ContainingType: { } debug } && debug.ToDisplayString() == "System.Diagnostics.Debug";
        if (method.Parameters.Any(p => p.Type.SpecialType != SpecialType.System_Boolean && !IsString(p.Type) && !IsHandler(p)))
            return Fail<Stmt>(inv, $"this Debug.{method.Name} overload", H.Block.Of());
        if (method.Parameters.Any(IsHandler))
        {
            // The condition, then the message's text and holes, and the detail's, only when it is false.
            var given = inv.ArgumentList.Arguments;
            if (given is not [{ NameColon: null } condition, { NameColon: null, Expression: InterpolatedStringExpressionSyntax message }, ..]
                || given.Count > 3 || given.Count == 3 && given[2] is not { NameColon: null, Expression: InterpolatedStringExpressionSyntax })
                return Fail<Stmt>(inv, $"this Debug.{method.Name} overload", H.Block.Of());
            var detail = given.Count == 3 ? Interpolated((InterpolatedStringExpressionSyntax)given[2].Expression) : null;
            return new If(new Unary(UnaryOp.Not, Expr(condition.Expression)) { Span = At(condition) },
                H.Block.Of(AssertionFailed(Interpolated(message), detail, inv)), null) { Span = At(inv) };
        }
        var arguments = Arguments(inv.ArgumentList, method);
        var statements = new List<Stmt>();
        var values = new List<Expr>();
        // Each argument evaluated in order; a lone one, or a constant, needs no temporary.
        for (int i = 0; i < arguments.Length; i++)
        {
            if (arguments.Length == 1 || arguments[i] is Const) { values.Add(arguments[i]); continue; }
            var held = Temporary(method.Parameters[i].Type, inv);
            statements.Add(new Assign(new LocalRef(held), arguments[i]) { Span = At(inv) });
            values.Add(new LocalRef(held));
        }
        var assert = method.Name == "Assert";
        var fail = AssertionFailed(values.ElementAtOrDefault(assert ? 1 : 0), values.ElementAtOrDefault(assert ? 2 : 1), inv);
        if (assert) fail = new If(new Unary(UnaryOp.Not, values[0]), H.Block.Of(fail), null) { Span = At(inv) };
        statements.Add(fail);
        return new H.Block([.. statements]) { Span = At(inv) };
    }

    /// <summary>
    /// A failed Debug.Assert or Debug.Fail (DebugCheck): the core's Assertions.Failed(message, detail), which writes what .NET
    /// writes and ends the process as Environment.FailFast does, no filter, catch or finally running (TO-DO "Native C#: Debug.Fail
    /// and Debug.Assert Run finally Blocks Natively"); in a compilation without the core, a FailFast with the message.
    /// </summary>
    Stmt AssertionFailed(Expr? message, Expr? detail, SyntaxNode at)
    {
        if (model.Compilation.GetTypeByMetadataName("NativeCore.Assertions")?.GetMembers("Failed").OfType<IMethodSymbol>().FirstOrDefault() is not { } failed)
            return new FailFast(message) { Span = At(at) };
        Expr Text(Expr? text) => text ?? new Const(null, HType.Null) { Span = At(at) };
        return new ExprStmt(new Call(CSharpFrontend.NameOf(failed), [Text(message), Text(detail)]) { Span = At(at) }) { Span = At(at) };
    }
}
