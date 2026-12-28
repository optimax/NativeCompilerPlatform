// COM interfaces in C# (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal", the user's answer "(1), C# (b)"): an
// interface marked [ComImport, Guid("..."), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] is a COM interface natively
// (InterfaceDef.ComId). As .NET lays out such an interface's table, its methods follow IUnknown's three in declaration order, its C#
// base interfaces' methods not among them (a C# program redeclares those it calls through it with `new`), so the HNIR interface has
// no bases and a conversion to a C# base asks QueryInterface, as .NET's runtime-callable wrapper does. A method without [PreserveSig]
// is, natively, one that returns the HRESULT and takes the C# result by reference last; a call of it throws the HRESULT's exception
// (NativeCore.ComErrors), as .NET's does. Its references are counted by AddRef and Release where .NET's wrappers count them for the
// collector. A class that implements COM interfaces is handed to COM as its object's table for each (the backend's hidden fields);
// its AddRef and Release count nothing, since a class object is not counted, and its methods must keep their signatures
// ([PreserveSig]). Properties, events and default members of a COM interface, and IDispatch's interfaces, are refused.
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

sealed partial class Lowering
{
    const string ComImportAttribute = "System.Runtime.InteropServices.ComImportAttribute";
    const string GuidAttribute = "System.Runtime.InteropServices.GuidAttribute";
    const string InterfaceTypeAttribute = "System.Runtime.InteropServices.InterfaceTypeAttribute";
    const string PreserveSigAttribute = "System.Runtime.InteropServices.PreserveSigAttribute";

    static AttributeData? AttributeOf(ISymbol symbol, string name) => symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == name);

    /// <summary>A [ComImport] interface: a COM interface natively.</summary>
    internal static bool IsComInterface(ITypeSymbol? type) => type is INamedTypeSymbol { TypeKind: TypeKind.Interface } n && AttributeOf(n, ComImportAttribute) is not null;

    /// <summary>A COM interface's method that keeps its signature natively ([PreserveSig]); one without returns the HRESULT and takes its result by reference last.</summary>
    static bool PreservesSignature(IMethodSymbol method) => AttributeOf(method, PreserveSigAttribute) is not null;

    /// <summary>A [ComImport] interface's ID, from its [Guid]; null, with the refusal written, where it is not a COM interface natively.</summary>
    string? ComIdOf(INamedTypeSymbol i, SyntaxNode at)
    {
        if (i.IsGenericType) return Fail<string?>(at, "a generic COM interface", null);
        // InterfaceIsIUnknown is 1; without the attribute, .NET's default is a dual interface, whose table starts with IDispatch's.
        if (AttributeOf(i, InterfaceTypeAttribute) is not { ConstructorArguments: [{ Value: int and 1 or short and 1 }] })
            return Fail<string?>(at, "a COM interface that is not [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]", null);
        if (AttributeOf(i, GuidAttribute) is not { ConstructorArguments: [{ Value: string id }] } || !Guid.TryParseExact(id, "D", out var parsed))
            return Fail<string?>(at, "a COM interface without a [Guid] of the form 00000000-0000-0000-0000-000000000000", null);
        return parsed.ToString("D").ToUpperInvariant();
    }

    /// <summary>
    /// The GUID of an interface that is not a COM interface, declared with [Guid] ("Across" slice 6, Documents/architecture/
    /// pascal-csharp-across-draft.md, section 8.10; the object model draft's part 4): as the registry writes it, upper case, as
    /// HNIR's InterfaceDef.Guid and the declarations' NlibType.Guid carry it, so that a language that finds an interface by its
    /// GUID (Native Pascal's Supports) finds it in the classes that list it; null for none, and for a COM interface, whose [Guid]
    /// is its ComId (ComIdOf). C# reads it nowhere natively; C# refuses a [Guid] of another form (CS0591).
    /// </summary>
    internal static string? InterfaceGuidOf(INamedTypeSymbol i) =>
        i.TypeKind == TypeKind.Interface && !IsComInterface(i) && AttributeOf(i, GuidAttribute) is { ConstructorArguments: [{ Value: string id }] }
            && Guid.TryParseExact(id, "D", out var parsed) ? parsed.ToString("D").ToUpperInvariant() : null;

    /// <summary>
    /// A COM interface's method's slot: abstract and virtual, its receiver the interface; without [PreserveSig], returning the HRESULT
    /// and taking the C# result, if any, by reference last.
    /// </summary>
    Function ComSlot(IMethodSymbol method, SyntaxNode at, string owner, HType self)
    {
        var parameters = ImmutableArray.CreateBuilder<H.Parameter>();
        parameters.Add(new H.Parameter(This, self));
        foreach (var p in method.Parameters) parameters.Add(new H.Parameter(ParameterName(p), Type(p.Type, at)) { ByRef = p.RefKind != RefKind.None });
        var returned = Type(method.ReturnType, at);
        if (!PreservesSignature(method))
        {
            if (!method.ReturnsVoid) parameters.Add(new H.Parameter("$retval", returned) { ByRef = true });
            returned = HType.I32;
        }
        return new Function(CSharpFrontend.NameOf(method), FunctionKind.Virtual, owner, parameters.ToImmutable(), returned, [], H.Block.Of()) { Span = At(at), IsAbstract = true };
    }

    /// <summary>
    /// A call of a COM interface's method without [PreserveSig]: the call, its HRESULT checked (NativeCore.ComErrors.Check), and for a
    /// method with a result, the local the method stores it in.
    /// </summary>
    Expr ComChecked(IMethodSymbol target, ImmutableArray<Expr> all, SyntaxNode at)
    {
        if (target.ReturnsVoid) return CoreCall("NativeCore.ComErrors", "Check", at, [], new VirtualCall(CSharpFrontend.NameOf(target), all) { Span = At(at) });
        var result = new LocalRef(Temporary(target.ReturnType, at)) { Span = At(at) };
        var call = new VirtualCall(CSharpFrontend.NameOf(target), [.. all, result]) { Span = At(at) };
        return new Sequence([new ExprStmt(CoreCall("NativeCore.ComErrors", "Check", at, [], call)) { Span = At(at) }], result) { Span = At(at) };
    }
}
