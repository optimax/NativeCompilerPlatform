// The C# frontend's helpers (CSharpFrontend.cs): diagnostics, spans and tests of symbols.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

public sealed partial class CSharpFrontend
{
    /// <summary>
    /// A C# error the frontend reports: not one of Native C#'s extensions, nor a forwarder of a type the core defines, nor the
    /// missing GetSubArray of an array's slice, which the frontend makes itself (IsArraySlice).
    /// </summary>
    static bool IsError(Diagnostic d, Compilation compilation) =>
        d.Severity == DiagnosticSeverity.Error && !IsNativeExtension(d, compilation) && !IsForwarderOfCore(d) && !IsArraySlice(d, compilation)
        && !IsStringSpan(d, compilation);

    /// <summary>A warning C# gives the program (not one it suppresses, nor a hidden or informational diagnostic).</summary>
    static bool IsWarning(Diagnostic d) => d.Severity == DiagnosticSeverity.Warning && !d.IsSuppressed;

    static FrontendDiagnostic Error(Diagnostic d) => new(d.Id, Severity.Error, d.GetMessage(), Span(d.Location));

    static FrontendDiagnostic Warning(Diagnostic d) => new(d.Id, Severity.Warning, d.GetMessage(), Span(d.Location));

    internal static SourceSpan? Span(Location location)
    {
        if (!location.IsInSource) return null;
        var tree = location.SourceTree!;
        var span = location.SourceSpan;
        if (t_aliasEdits is null || !t_aliasEdits.ContainsKey(tree)) return new SourceSpan(tree.FilePath, span.Start, span.Length);
        // A document rewritten for an extern alias of a named module (DeclaredViews.Aliased): the places its source has.
        int start = SourcePlace(tree, span.Start), end = SourcePlace(tree, span.End);
        return new SourceSpan(tree.FilePath, start, Math.Max(0, end - start));
    }

    /// <summary>
    /// CS1674 on a `using` whose resource is a native class: Native C# frees such a resource without IDisposable
    /// (Plan §4.7), an extension that Stage 0, and so Roslyn, rejects.
    /// </summary>
    static bool IsNativeExtension(Diagnostic d, Compilation compilation)
    {
        if (d.Id != "CS1674" || d.Location.SourceTree is not { } tree) return false;
        var model = compilation.GetSemanticModel(tree);
        var node = tree.GetRoot().FindNode(d.Location.SourceSpan);
        // A using declaration's (`using var x = …;`) is the statement's child, where Roslyn reports it (TO-DO "Native C#: What the Manuals Found").
        // A top-level statement has the span of the GlobalStatementSyntax around it, which FindNode gives.
        var statement = node is GlobalStatementSyntax global ? global.Statement : node;
        var declaration = node.AncestorsAndSelf().OfType<VariableDeclarationSyntax>().FirstOrDefault() ?? (statement as LocalDeclarationStatementSyntax)?.Declaration;
        var type = declaration is not null ? model.GetTypeInfo(declaration.Type).Type
            : node.AncestorsAndSelf().OfType<UsingStatementSyntax>().FirstOrDefault()?.Expression is { } e ? model.GetTypeInfo(e).Type : null;
        return Lowering.IsProgramClass(type);
    }

    /// <summary>
    /// CS0656 for RuntimeHelpers.GetSubArray at an array sliced by a range (TO-DO "Native C#: Slicing Arrays"): C# slices an
    /// array with .NET's, which takes .NET's Range, where the program's range is the core's. The frontend slices it by the
    /// core's NativeCore.Slicing.SubArray (ImplicitIndexer), so the core need not define RuntimeHelpers, which would hide
    /// .NET's other members from programs.
    /// </summary>
    static bool IsArraySlice(Diagnostic d, Compilation compilation)
    {
        if (d.Id != "CS0656" || !d.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("RuntimeHelpers.GetSubArray") || d.Location.SourceTree is not { } tree) return false;
        // Roslyn reports it at the range, the element access's argument.
        return tree.GetRoot().FindNode(d.Location.SourceSpan).AncestorsAndSelf().OfType<ElementAccessExpressionSyntax>().FirstOrDefault()
                is { ArgumentList.Arguments: [var argument] } element && argument.Span.Contains(d.Location.SourceSpan)
            && compilation.GetSemanticModel(tree) is var model && model.GetTypeInfo(element.Expression).Type is IArrayTypeSymbol { Rank: 1 }
            && SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(argument.Expression).Type, compilation.GetTypeByMetadataName("System.Range"));
    }

    /// <summary>
    /// CS0656 for MemoryExtensions.AsSpan at a string converted to .NET's ReadOnlySpan&lt;char&gt; (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments",
    /// found by SelfHost): against .NET's reference assemblies, which the compiler's own build references, C# takes .NET's
    /// ReadOnlySpan for a span too, now that the core's spans convert to .NET's, and finds no AsSpan(string) that gives it,
    /// where the core's gives the core's. Natively the two are one, and SpanConversion converts the string by the core's AsSpan.
    /// </summary>
    static bool IsStringSpan(Diagnostic d, Compilation compilation)
    {
        if (d.Id != "CS0656" || !d.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("System.MemoryExtensions.AsSpan") || d.Location.SourceTree is not { } tree) return false;
        var node = tree.GetRoot().FindNode(d.Location.SourceSpan, getInnermostNodeForTie: true);
        return (node as ExpressionSyntax ?? (node as ArgumentSyntax)?.Expression) is { } converted
            && compilation.GetSemanticModel(tree).GetTypeInfo(converted) is { Type.SpecialType: SpecialType.System_String, ConvertedType: INamedTypeSymbol to }
            && to.OriginalDefinition is { Name: "ReadOnlySpan", Arity: 1, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }
            && to.TypeArguments is [{ SpecialType: SpecialType.System_Char }] && !NativeCore.IsCore(to.OriginalDefinition);
    }

    /// <summary>
    /// CS0729, a type forwarder for a type the assembly defines: a polyfill's `[assembly: TypeForwardedTo(typeof(Index))]`
    /// beside the core's source of .NET's Index. A forwarder is assembly metadata, which a native module has none of.
    /// </summary>
    static bool IsForwarderOfCore(Diagnostic d) => d.Id == "CS0729";

    internal static FrontendDiagnostic Unsupported(SyntaxNode node, string what) =>
        new("NC0001", Severity.Error, $"{what} is not supported by this version of the Native C# frontend: {node.Kind()}", Span(node.GetLocation()));
}
