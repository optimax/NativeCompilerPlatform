// [LibraryImport] natively (TO-DO "Self-Hosting: Native Library Imports"). .NET's source generator writes each
// declaration's implementation, its marshalling, and it does not run natively: the frontend gives each declaration
// without an implementation an extern one of its own (Implementations), so that C# compiles its calls as it would with
// the generator's, and lowers it (Lowering.LibraryImport) to a function of the library, imported by name as kernel32's
// are, which the linker's import library for the library supplies, and the declaration's function, which marshals
// around the call: a string as a copy in UTF-8 ending in a zero byte (StringMarshalling.Utf8), freed after the call; an
// array as its first element's address, null for null or an empty one, since nothing moves objects; an out parameter
// through a local whose address goes; an enum as its underlying type; integers, floating point numbers and pointers as
// they are. Windows finds the library as it finds any: beside the program, or on the path.
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

static class LibraryImports
{
    const string AttributeName = "System.Runtime.InteropServices.LibraryImportAttribute";

    /// <summary>
    /// For each tree that declares [LibraryImport] methods without an implementation, a tree with an extern one of each:
    /// the declaration as it is, `extern` before `partial`, its parameters without attributes or defaults, in its
    /// namespaces and partial types, under its file's usings.
    /// </summary>
    public static IEnumerable<SyntaxTree> Implementations(IEnumerable<SyntaxTree> trees, CSharpParseOptions options)
    {
        foreach (var tree in trees)
        {
            var root = (CompilationUnitSyntax)tree.GetRoot();
            var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
            // A declaration whose implementation the program has (the generator's output among its files) needs none.
            var implemented = methods.Where(m => m.Modifiers.Any(SyntaxKind.PartialKeyword) && (m.Body is not null || m.ExpressionBody is not null || m.Modifiers.Any(SyntaxKind.ExternKeyword)))
                .Select(Key).ToHashSet(StringComparer.Ordinal);
            var text = new StringBuilder();
            foreach (var method in methods)
            {
                if (!method.Modifiers.Any(SyntaxKind.PartialKeyword) || method.Body is not null || method.ExpressionBody is not null || method.Modifiers.Any(SyntaxKind.ExternKeyword)
                    || !method.AttributeLists.SelectMany(l => l.Attributes).Any(a => a.Name.ToString() is "LibraryImport" or "LibraryImportAttribute"
                        or "System.Runtime.InteropServices.LibraryImport" or "System.Runtime.InteropServices.LibraryImportAttribute")
                    || implemented.Contains(Key(method)))
                    continue;
                var closing = 0;
                foreach (var container in method.Ancestors().Reverse())
                {
                    if (container is BaseNamespaceDeclarationSyntax space)
                    {
                        text.Append("namespace ").Append(space.Name).Append(" {\n");
                        foreach (var u in space.Usings) text.Append(u.ToString()).Append('\n');
                    }
                    else if (container is TypeDeclarationSyntax type)
                        text.Append(type.Modifiers.ToString()).Append(' ').Append(type.Keyword.Text).Append(' ').Append(type.Identifier.Text).Append(type.TypeParameterList?.ToString()).Append(" {\n");
                    else continue;
                    closing++;
                }
                var modifiers = method.Modifiers.Select(m => m.IsKind(SyntaxKind.PartialKeyword) ? "extern partial" : m.Text);
                var parameters = method.ParameterList.Parameters.Select(p => string.Join(' ', p.Modifiers.Select(m => m.Text).Append(p.Type!.ToString()).Append(p.Identifier.Text)));
                text.Append(string.Join(' ', modifiers)).Append(' ').Append(method.ReturnType).Append(' ').Append(method.Identifier.Text).Append(method.TypeParameterList?.ToString())
                    .Append('(').Append(string.Join(", ", parameters)).Append(')').Append(method.ConstraintClauses.ToString()).Append(";\n");
                text.Append('}', closing).Append('\n');
            }
            if (text.Length == 0) continue;
            var usings = string.Concat(root.Externs.Select(e => e.ToString() + "\n")) + string.Concat(root.Usings.Select(u => u.ToString() + "\n"));
            yield return CSharpSyntaxTree.ParseText(usings + text, options, tree.FilePath + ".imports.cs");
        }
    }

    /// <summary>A method's declaration by its types' and its own names and its parameters' count.</summary>
    static string Key(MethodDeclarationSyntax m) =>
        string.Join(".", m.Ancestors().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(t => t.Identifier.Text)) + "." + m.Identifier.Text + "/" + m.ParameterList.Parameters.Count;

    /// <summary>[DllImport] (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"): .NET's built-in marshalling, the only one that passes COM interfaces.</summary>
    public const string DllImportName = "System.Runtime.InteropServices.DllImportAttribute";

    /// <summary>A method's [LibraryImport], on its declaration or its implementation, or its [DllImport]; null for none.</summary>
    public static AttributeData? Attribute(IMethodSymbol method) =>
        method.GetAttributes().Concat(method.PartialDefinitionPart?.GetAttributes() ?? []).FirstOrDefault(a => a.AttributeClass?.ToDisplayString() is AttributeName or DllImportName);

    /// <summary>Maps an unmanaged calling convention type name (System.Runtime.CompilerServices.CallConv*) to HNIR CallConvention.</summary>
    public static CallConvention? CallConvFromTypeName(string? name) => name switch
    {
        "CallConvCdecl" => CallConvention.Cdecl,
        "CallConvStdcall" => CallConvention.StdCall,
        "CallConvThiscall" => CallConvention.ThisCall,
        "CallConvFastcall" => CallConvention.FastCall,
        _ => null,
    };

    /// <summary>Reads CallConvs from an attribute (UnmanagedCallConvAttribute or UnmanagedCallersOnlyAttribute); null if unspecified.</summary>
    static CallConvention? FromCallConvsArg(AttributeData attr)
    {
        foreach (var arg in attr.NamedArguments)
        {
            if (arg.Key == "CallConvs" && arg.Value.Kind == TypedConstantKind.Array)
                foreach (var elem in arg.Value.Values)
                    if (elem.Value is INamedTypeSymbol ts && CallConvFromTypeName(ts.Name) is { } cc)
                        return cc;
        }
        return null;
    }

    /// <summary>Calling convention for a [DllImport] or [LibraryImport] method (Win32 default: StdCall).</summary>
    public static CallConvention CallConventionOf(IMethodSymbol symbol, AttributeData import, bool isDllImport)
    {
        if (isDllImport)
        {
            foreach (var arg in import.NamedArguments)
                if (arg.Key == "CallingConvention" && arg.Value.Value is int cc)
                    return cc switch
                    {
                        2 => CallConvention.Cdecl,
                        4 => CallConvention.ThisCall,
                        5 => CallConvention.FastCall,
                        _ => CallConvention.StdCall,
                    };
        }
        foreach (var attr in symbol.GetAttributes().Concat(symbol.PartialDefinitionPart?.GetAttributes() ?? []))
            if (attr.AttributeClass?.Name == "UnmanagedCallConvAttribute" && FromCallConvsArg(attr) is { } cc)
                return cc;
        return CallConvention.StdCall;
    }

    /// <summary>Calling convention for a NativeCore system-library extern (cdecl for icu/libSystem, stdcall for Win32 DLLs).</summary>
    public static CallConvention SystemLibraryCallConvention(IMethodSymbol symbol, string library)
    {
        foreach (var attr in symbol.GetAttributes())
            if (attr.AttributeClass?.Name == "UnmanagedCallConvAttribute" && FromCallConvsArg(attr) is { } cc)
                return cc;
        return library is "icu" or "libSystem" ? CallConvention.Cdecl : CallConvention.StdCall;
    }

    /// <summary>Calling convention for an [UnmanagedCallersOnly] method (honors CallConvs; defaults to StdCall on Win32); Default if not attributed.</summary>
    public static CallConvention UnmanagedCallersOnlyConvention(IMethodSymbol symbol)
    {
        var attr = symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == "UnmanagedCallersOnlyAttribute");
        if (attr is null) return CallConvention.Default;
        return FromCallConvsArg(attr) ?? CallConvention.StdCall;
    }
}

sealed partial class Lowering
{
    /// <summary>
    /// A [LibraryImport] declaration's extern implementation (LibraryImports): the library's function, imported by its
    /// entry point's name, among the lifted functions, and the declaration's function, which marshals around the call.
    /// </summary>
    public Function? LibraryImport(MethodDeclarationSyntax m, IMethodSymbol symbol, AttributeData import)
    {
        if (import.ConstructorArguments is not [{ Value: string library }]) return Fail<Function?>(m, "a library import without a library's name", null);
        var entryPoint = import.NamedArguments.FirstOrDefault(a => a.Key == "EntryPoint").Value.Value as string ?? symbol.Name;
        var utf8 = import.NamedArguments.FirstOrDefault(a => a.Key == "StringMarshalling").Value.Value is 1;   // StringMarshalling.Utf8
        if (symbol.IsGenericMethod || !symbol.IsStatic) return Fail<Function?>(m, "a generic or instance library import", null);
        // [DllImport] (TO-DO "Platform: COM Interface Pointers and Imports by Ordinal"): what it passes as it is, COM interfaces' references,
        // and by reference those and structs of unmanaged fields; its call keeps its signature, without the last error kept, in Windows x64's
        // one convention.
        var dll = import.AttributeClass?.ToDisplayString() == LibraryImports.DllImportName;
        if (dll && (import.NamedArguments.Any(a => a.Key == "PreserveSig" && a.Value.Value is false || a.Key == "SetLastError" && a.Value.Value is true
            || a.Key == "CallingConvention" && a.Value.Value is 5 or 6)))
            return Fail<Function?>(m, "a [DllImport] with PreserveSig = false, SetLastError = true or the ThisCall or FastCall convention", null);
        var pointer = model.Compilation.GetSpecialType(SpecialType.System_IntPtr);
        // A type the call passes as it is, or an enum as its underlying type; null for one it does not pass.
        HType? Native(ITypeSymbol t) => t switch
        {
            INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying } => Type(underlying, m),
            IPointerTypeSymbol or IFunctionPointerTypeSymbol => Type(t, m),
            { SpecialType: SpecialType.System_IntPtr or SpecialType.System_UIntPtr or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16
                or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
                or SpecialType.System_Single or SpecialType.System_Double } => Type(t, m),
            _ => null,
        };
        static bool IsAutoLayout(INamedTypeSymbol s) => s.GetAttributes().Any(a =>
            a.AttributeClass?.ToDisplayString() == "System.Runtime.InteropServices.StructLayoutAttribute"
            && a.ConstructorArguments is [{ Value: 3 }]);
        // A non-generic unmanaged blittable sequential/explicit struct whose fields the call passes as they are, or such structs.
        bool Unmanaged(ITypeSymbol t) => t is INamedTypeSymbol { TypeKind: TypeKind.Struct, SpecialType: SpecialType.None, IsGenericType: false } s
            && !IsAutoLayout(s)
            && s.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic).All(f => Native(f.Type) is not null || Unmanaged(f.Type));
        var imported = new List<H.Parameter>();
        var arguments = new List<Expr>();
        var before = new List<Stmt>();
        var after = new List<Stmt>();
        foreach (var p in symbol.Parameters)
        {
            Expr value = new ParamRef(ParameterName(p)) { Span = At(m) };
            if (p.RefKind == RefKind.None && p.Type.SpecialType == SpecialType.System_String && utf8)
            {
                var copy = new LocalRef(Temporary(pointer, m)) { Span = At(m) };
                before.Add(new Assign(copy, CoreCall("NativeCore.ImportMarshalling", "Utf8", m, [], value)) { Span = At(m) });
                after.Add(new ExprStmt(CoreCall("NativeCore.ImportMarshalling", "Release", m, [], copy)) { Span = At(m) });
                imported.Add(new H.Parameter(p.Name, new PointerType(HType.U8)));
                arguments.Add(new H.Convert(copy, new PointerType(HType.U8)) { Span = At(m) });
            }
            else if (p.RefKind == RefKind.None && p.Type is IArrayTypeSymbol { Rank: 1, ElementType: var element } && Native(element) is { } elementType)
            {
                imported.Add(new H.Parameter(p.Name, new PointerType(elementType)));
                arguments.Add(new H.Convert(CoreCall("NativeCore.ImportMarshalling", "Address", m, [Type(element, m)], value), new PointerType(elementType)) { Span = At(m) });
            }
            else if (p.RefKind == RefKind.Out && Native(p.Type) is { } outType && p.Type.TypeKind != TypeKind.Enum)
            {
                var local = new LocalRef(Temporary(p.Type, m)) { Span = At(m) };
                imported.Add(new H.Parameter(p.Name, new PointerType(outType)));
                arguments.Add(new AddressOf(local) { Span = At(m) });
                after.Insert(0, new Assign(value, local) { Span = At(m) });
            }
            else if (dll && p.RefKind == RefKind.None && IsComInterface(p.Type))
            {
                imported.Add(new H.Parameter(p.Name, Type(p.Type, m)));
                arguments.Add(value);
            }
            // By reference, the place itself: a COM reference only out, which the callee stores a new one in; a struct of unmanaged fields.
            else if (p.RefKind != RefKind.None && (dll && IsComInterface(p.Type) ? p.RefKind == RefKind.Out
                : !IsComInterface(p.Type) && (dll && Native(p.Type) is not null || Unmanaged(p.Type))))
            {
                imported.Add(new H.Parameter(p.Name, Type(p.Type, m)) { ByRef = true });
                arguments.Add(value);
            }
            else if (p.RefKind == RefKind.None && Native(p.Type) is { } nativeType)
            {
                imported.Add(new H.Parameter(p.Name, nativeType));
                arguments.Add(p.Type.TypeKind == TypeKind.Enum ? new H.Convert(value, nativeType) { Span = At(m) } : value);
            }
            else if (p.RefKind == RefKind.None && Unmanaged(p.Type))
            {
                imported.Add(new H.Parameter(p.Name, Type(p.Type, m)));
                arguments.Add(value);
            }
            else return Fail<Function?>(m, $"a library import's parameter of type '{p.Type.ToDisplayString()}'{(p.RefKind == RefKind.None ? "" : " passed by reference")}", null);
        }
        HType returned = symbol.ReturnsVoid ? HType.Void
            : Native(symbol.ReturnType) is { } nativeReturn ? nativeReturn
            : Unmanaged(symbol.ReturnType) ? Type(symbol.ReturnType, m)
            : dll && IsComInterface(symbol.ReturnType) ? Type(symbol.ReturnType, m)
            : Fail<HType>(m, $"a library import's return of type '{symbol.ReturnType.ToDisplayString()}'", HType.Void);
        if (_failed) return null;
        var function = new Function(CSharpFrontend.NameOf(symbol) + "$import", FunctionKind.Static, null, [.. imported], returned, [], H.Block.Of())
            { Span = At(m), ImportLibrary = library, ImportName = entryPoint, CallingConvention = LibraryImports.CallConventionOf(symbol, import, dll) };
        LiftedFunctions.Add(function);
        Expr call = new Call(function.Name, [.. arguments]) { Span = At(m) };
        var body = new List<Stmt>(before);
        if (symbol.ReturnsVoid)
        {
            body.Add(new ExprStmt(call) { Span = At(m) });
            body.AddRange(after);
        }
        else
        {
            var result = new LocalRef(Temporary(symbol.ReturnType, m)) { Span = At(m) };
            body.Add(new Assign(result, symbol.ReturnType.TypeKind == TypeKind.Enum ? new H.Convert(call, Type(symbol.ReturnType, m)) { Span = At(m) } : call) { Span = At(m) });
            body.AddRange(after);
            body.Add(new H.Return(result) { Span = At(m) });
        }
        var f = new Function(CSharpFrontend.NameOf(symbol), FunctionKind.Static, null, Parameters(symbol, m), Type(symbol.ReturnType, m), [.. _locals], new H.Block([.. body]))
            { Span = At(m) };
        return _failed ? null : f;
    }
}
