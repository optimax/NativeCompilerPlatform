// The C# frontend's HNIR names of methods and types (CSharpFrontend.cs, implementation.md's Conventions).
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
    /// The HNIR name of a method: its containing type, name and parameter types, unique across overloads. A generic
    /// method is named by its definition, with its type parameters (M() and M&lt;T&gt;() differ); a call names its type
    /// arguments beside the name.
    /// </summary>
    public static string NameOf(IMethodSymbol m)
    {
        var d = m.OriginalDefinition;
        // A method of a view generated from a library's declarations keeps the name they give its function (DeclaredViews).
        if (t_declaredNames is { } declared && declared.TryGetValue(d, out var given)) return given;
        if (t_names is not { } names) return MethodName(d);
        if (!names.TryGetValue(d, out var name)) names[d] = name = MethodName(d);
        return name;
    }

    /// <summary>
    /// NameOf's name of a method's definition; for a method of a C# library the build names the module of, as that library's code
    /// names it: each display the name is made of without the library's root namespace before its own types, and under its prefix
    /// by the platform's rule where it has one (NamedLibraries.Named); a local function's method's name is that already.
    /// </summary>
    static string MethodName(IMethodSymbol d)
    {
        var named = NamedLibraries.Of(d);
        string Display(string display) => named is { } library ? NamedLibraries.Named(display, library) : display;
        var typeParameters = d.IsGenericMethod ? "<" + string.Join(",", d.TypeParameters.Select(t => t.Name)) + ">" : "";
        // A local function is named under the method it is in, which two local functions of one name may share.
        var container = d.MethodKind == MethodKind.LocalFunction && d.ContainingSymbol is IMethodSymbol outer ? NameOf(outer) : Display(d.ContainingType.ToDisplayString(Names));
        // Conversion operators overload by their result too (BigInteger's explicit operators to long and to int), and a
        // core span's to .NET's span of its name by that span's assembly, which C# tells apart (TO-DO "Native C#: A Program's
        // Spans as .NET's Span Arguments"), as the core's Guid's to .NET's Guid is (TO-DO "Native C#: CompareInfo's Searches and Sort Keys").
        var dotNetSpan = d.ReturnType is INamedTypeSymbol { OriginalDefinition: { Name: "Span" or "ReadOnlySpan", Arity: 1 } or { Name: "Guid", Arity: 0 } } returned
            && returned.OriginalDefinition.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
            && !returned.OriginalDefinition.Locations.Any(l => l.IsInSource) ? "dotnet::" : "";
        var result = d.MethodKind == MethodKind.Conversion ? ":" + dotNetSpan + Display(d.ReturnType.ToDisplayString(Names)) : "";
        return $"{container}.{Display(d.Name)}{typeParameters}({string.Join(",", d.Parameters.Select(p => RefPrefix(p.RefKind) + Display(p.Type.ToDisplayString(Names))))}){result}";
    }

    /// <summary>How a parameter is passed, in a function's name: C# overloads M(int) and M(ref int) apart.</summary>
    static string RefPrefix(RefKind kind) => kind switch
    {
        RefKind.Ref => "ref ",
        RefKind.Out => "out ",
        RefKind.In => "in ",
        RefKind.RefReadOnlyParameter => "ref readonly ",
        _ => "",
    };
}
