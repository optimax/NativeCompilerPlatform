// The lowering's interpolated strings (Lowering.cs): their parts and holes, builders, spans and formattables.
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
    /// <summary>$"..." with its holes written with a provider (null: the current culture's, as $"..." itself).</summary>
    Expr InterpolatedWith(InterpolatedStringExpressionSyntax interpolated, Expr? provider)
    {
        var outer = _holeProvider;
        _holeProvider = provider is null || model.Compilation.GetTypeByMetadataName("System.IFormatProvider") is not { } formatProvider ? null
            : new H.Convert(provider, Type(formatProvider, interpolated)) { Span = At(interpolated) };
        try
        {
            return Interpolated(interpolated);
        }
        finally
        {
            _holeProvider = outer;
        }
    }

    Expr Interpolated(InterpolatedStringExpressionSyntax interpolated)
    {
        var parts = InterpolatedParts(interpolated);
        if (parts is null) return new Const("", HType.String) { Span = At(interpolated) };
        // A lone string hole is still a string that is not null.
        if (parts.Count < 2) parts.Insert(0, new Const("", HType.String));
        var result = parts[0];
        foreach (var part in parts.Skip(1)) result = new Binary(BinaryOp.Add, result, part) { Span = At(interpolated) };
        return result;
    }

    /// <summary>
    /// The parts of $"..." in order, each a string: its text, and each hole as string.Format writes an argument; null where
    /// a hole is refused (the diagnostic reported). With integers, a hole of an integer type without an alignment, a format or
    /// a provider is its value instead, its type noted by the part's index (BuilderInterpolation).
    /// </summary>
    List<Expr>? InterpolatedParts(InterpolatedStringExpressionSyntax interpolated, Dictionary<int, ITypeSymbol>? integers = null)
    {
        // The provider this string's holes are written with, not those of an interpolated string inside a hole.
        var withProvider = _holeProvider;
        _holeProvider = null;
        try
        {
            return InterpolatedParts(interpolated, withProvider, integers);
        }
        finally
        {
            _holeProvider = withProvider;
        }
    }

    List<Expr>? InterpolatedParts(InterpolatedStringExpressionSyntax interpolated, Expr? withProvider, Dictionary<int, ITypeSymbol>? integers)
    {
        var parts = new List<Expr>();
        foreach (var content in interpolated.Contents)
        {
            if (content is InterpolatedStringTextSyntax text)
            {
                // The text as C# reads it: escapes and doubled braces resolved, a raw string's indentation removed.
                parts.Add(new Const(model.GetOperation(text) is IInterpolatedStringTextOperation { Text.ConstantValue: { HasValue: true, Value: string value } } ? value
                    : text.TextToken.ValueText, HType.String) { Span = At(text) });
                continue;
            }
            var hole = (InterpolationSyntax)content;
            var info = model.GetTypeInfo(hole.Expression);
            var type = info.ConvertedType ?? info.Type;
            var held = Expr(hole.Expression);
            var alignment = hole.AlignmentClause is { } clause && model.GetConstantValue(clause.Value) is { HasValue: true, Value: int width } ? width : 0;
            var format = hole.FormatClause?.FormatStringToken.ValueText;
            if (type is null) return Fail<List<Expr>?>(hole, "this value in an interpolated string", null);
            // With a provider (string.Create's, FormattableString.Invariant's), a hole that is not a string or an enum as
            // string.Format writes an argument with it (NativeCore.Formatting.HoleIn; TO-DO "Native C#: Cultures").
            if (withProvider is { } holeProvider && !IsString(type) && type.TypeKind != TypeKind.Enum)
            {
                parts.Add(CoreCall("NativeCore.Formatting", "HoleIn", hole, [], type.SpecialType == SpecialType.System_Object ? held : ToObject(held, type, hole),
                    new Const(alignment, HType.I32), format is null ? new Const(null, HType.Null) : new Const(format, HType.String), holeProvider));
                continue;
            }
            // One of the eight integer types (sbyte to ulong), its value for the builder's Append of its type, without a string.
            if (integers is not null && alignment == 0 && format is null && type.SpecialType is >= SpecialType.System_SByte and <= SpecialType.System_UInt64)
            {
                integers[parts.Count] = type;
                parts.Add(held);
                continue;
            }
            // A decimal's text in the general format (TO-DO "M6: Binder: Refusals V"), or in the hole's format, the core's
            // standard formats of decimals (TO-DO "Native C#: decimal's Standard Formats").
            if (type.SpecialType is SpecialType.System_Decimal)
            {
                held = format is null ? DecimalText(held, hole) : CoreCall(NativeCore.DecimalName, "Formatted", hole, [], held, new Const(format, HType.String) { Span = At(hole) });
                type = model.Compilation.GetSpecialType(SpecialType.System_String);
                format = null;
            }
            // A class object that is IFormattable writes itself with the format, as .NET's handler has it write; null, nothing.
            if (IsNativeClass(type) && type.AllInterfaces.FirstOrDefault(i => i.ToDisplayString() == "System.IFormattable") is { } formattable && IsNativeInterface(formattable)
                && model.Compilation.GetTypeByMetadataName("System.IFormatProvider") is { } provider)
            {
                var self = new LocalRef(Temporary(type, hole)) { Span = At(hole) };
                var toString = formattable.GetMembers("ToString").OfType<IMethodSymbol>().Single();
                var formatted = new VirtualCall(SlotName(formattable, toString), [new H.Convert(self, Type(formattable, hole)),
                    format is null ? new Const(null, HType.Null) : new Const(format, HType.String), new H.Convert(new Const(null, HType.Null), Type(provider, hole))]) { Span = At(hole) };
                held = new Sequence([new Assign(self, held) { Span = At(hole) }],
                    new Conditional(new Binary(BinaryOp.Eq, self, new Const(null, HType.Null)), new Const("", HType.String), formatted)) { Span = At(hole) };
                type = model.Compilation.GetSpecialType(SpecialType.System_String);
                format = null;
            }
            parts.Add(alignment == 0 && format is null ? TextOf(held, type, hole) : Hole(held, type, alignment, format, hole));
        }
        return parts;
    }

    /// <summary>The $"..." strings of a handler's argument, in order: one, parenthesized, or several joined by +; null for any other expression.</summary>
    static List<InterpolatedStringExpressionSyntax>? InterpolatedTexts(ExpressionSyntax expression)
    {
        switch (expression)
        {
            case InterpolatedStringExpressionSyntax text:
                return [text];
            case ParenthesizedExpressionSyntax parenthesized:
                return InterpolatedTexts(parenthesized.Expression);
            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } added
                when InterpolatedTexts(added.Left) is { } left && InterpolatedTexts(added.Right) is { } right:
                return [.. left, .. right];
            default:
                return null;
        }
    }

    /// <summary>
    /// StringBuilder's Append and AppendLine of $"..." (its AppendInterpolatedStringHandler), as .NET's handler appends
    /// it: the builder, then the provider, then each part in order, appended as it comes (a hole evaluated after the
    /// parts before it are appended), then AppendLine's line end; the call's value is the builder. A hole of an integer
    /// type without an alignment, a format or a provider is appended by the builder's Append of its type, which writes its
    /// digits into the builder without a string, as .NET's handler formats it into the builder.
    /// </summary>
    Expr? BuilderInterpolation(InvocationExpressionSyntax inv)
    {
        if (model.GetSymbolInfo(inv).Symbol is not IMethodSymbol { Name: "Append" or "AppendLine", IsStatic: false, Parameters: [.., { RefKind: RefKind.Ref } handler] } method
            || handler.Type.Name != "AppendInterpolatedStringHandler" || method.ContainingType.ToDisplayString() != "System.Text.StringBuilder")
            return null;
        // A handler the program made itself (ref handler) is passed as any argument is: it has appended its parts.
        if (inv.ArgumentList.Arguments is not { Count: > 0 } arguments || InterpolatedTexts(arguments[^1].Expression) is not { } texts) return null;
        if (inv.Expression is not MemberAccessExpressionSyntax access) return Fail<Expr>(inv, "this interpolated string handler", new Const(null, HType.Null));
        var builderType = method.ContainingType;
        var builder = new LocalRef(Temporary(builderType, access.Expression)) { Span = At(inv) };
        var statements = new List<Stmt> { new Assign(builder, Expr(access.Expression)) { Span = At(access.Expression) } };
        // The provider, evaluated first, which the holes are written with (a constant null: the current culture's, as without one;
        // TO-DO "Native C#: Cultures").
        Expr? provider = null;
        foreach (var argument in arguments.Take(arguments.Count - 1))
        {
            if (model.GetConstantValue(argument.Expression) is { HasValue: true }) continue;
            var temporary = new LocalRef(Temporary(model.GetTypeInfo(argument.Expression).ConvertedType, argument.Expression)) { Span = At(argument) };
            statements.Add(new Assign(temporary, Expr(argument.Expression)) { Span = At(argument) });
            provider = temporary;
        }
        var append = builderType.GetMembers("Append").OfType<IMethodSymbol>().Single(m => m.Parameters is [{ Type.SpecialType: SpecialType.System_String }]);
        var outer = _holeProvider;
        _holeProvider = provider is null || model.Compilation.GetTypeByMetadataName("System.IFormatProvider") is not { } formatProvider ? null
            : new H.Convert(provider, Type(formatProvider, inv)) { Span = At(inv) };
        try
        {
            foreach (var text in texts)
            {
                var integers = new Dictionary<int, ITypeSymbol>();
                if (InterpolatedParts(text, integers) is not { } parts) return new Const(null, HType.Null);
                for (int i = 0; i < parts.Count; i++)
                {
                    var appendPart = integers.TryGetValue(i, out var integer)
                        ? builderType.GetMembers("Append").OfType<IMethodSymbol>().Single(m => m.Parameters is [{ Type: var p }] && p.SpecialType == integer.SpecialType)
                        : append;
                    statements.Add(new ExprStmt(CallOn(appendPart, builder, false, [parts[i]], text)) { Span = At(text) });
                }
            }
        }
        finally
        {
            _holeProvider = outer;
        }
        if (method.Name == "AppendLine")
        {
            var appendLine = builderType.GetMembers("AppendLine").OfType<IMethodSymbol>().Single(m => m.Parameters.Length == 0);
            statements.Add(new ExprStmt(CallOn(appendLine, builder, false, [], inv)) { Span = At(inv) });
        }
        return new Sequence([.. statements], builder) { Span = At(inv) };
    }

    /// <summary>
    /// MemoryExtensions.TryWrite of $"..." into chars (its TryWriteInterpolatedStringHandler), as C# lowers it: the span,
    /// then the provider, then the core's handler made with the text's literal length and its holes' count, then each part
    /// appended in order while the handler takes them (no hole evaluated where the literal parts are longer than the span,
    /// none after a part that does not fit), then TryWrite with the handler, the out argument's place last.
    /// </summary>
    Expr? SpanInterpolation(InvocationExpressionSyntax inv)
    {
        // The core's TryWrite (its NativeCoreMemoryExtensions) takes .NET's handler, as MemoryExtensions' does.
        if (model.GetSymbolInfo(inv).Symbol is not IMethodSymbol { Name: "TryWrite" } called
            || (called.ReducedFrom ?? called) is not { IsStatic: true, Parameters: [.., { RefKind: RefKind.Ref } handler, { RefKind: RefKind.Out } charsWritten] } method
            || handler.Type is not INamedTypeSymbol handlerType || handlerType.ToDisplayString() != "System.MemoryExtensions.TryWriteInterpolatedStringHandler")
            return null;
        // A handler the program made itself (ref handler) is passed as any argument is: it has appended its parts.
        var written = inv.ArgumentList.Arguments;
        if (written.Count < 2 || written.Any(a => a.NameColon is not null) || InterpolatedTexts(written[^2].Expression) is not { } texts) return null;
        // C#'s own handler creation: its constructor, and the literal length and holes' count it passes.
        if (ArgumentOperations(inv.ArgumentList) is not { } operations
            || operations.Select(o => o.Value).OfType<IInterpolatedStringHandlerCreationOperation>().FirstOrDefault() is not
                { HandlerCreation: IObjectCreationOperation { Constructor: { } constructor, Arguments: [{ Value.ConstantValue: { HasValue: true, Value: int literalLength } }, { Value.ConstantValue: { HasValue: true, Value: int formattedCount } }, ..] } })
            return Fail<Expr>(inv, "this interpolated string handler", new Const(false, HType.Bool));
        // The span is the receiver of x.TryWrite(...) and the first argument of MemoryExtensions.TryWrite(x, ...).
        var reduced = called.ReducedFrom is not null;
        if (reduced && inv.Expression is not MemberAccessExpressionSyntax) return Fail<Expr>(inv, "this interpolated string handler", new Const(false, HType.Bool));
        var destination = reduced ? ((MemberAccessExpressionSyntax)inv.Expression).Expression : written[0].Expression;
        var provider = method.Parameters.Length == 4 ? written[^3] : null;
        var span = new LocalRef(Temporary(method.Parameters[0].Type, destination)) { Span = At(inv) };
        var statements = new List<Stmt> { new Assign(span, Expr(destination)) { Span = At(destination) } };
        LocalRef? providerValue = null;
        if (provider is not null)
        {
            providerValue = new LocalRef(Temporary(method.Parameters[1].Type, provider)) { Span = At(provider) };
            statements.Add(new Assign(providerValue, Expr(provider.Expression)) { Span = At(provider) });
        }
        var made = new LocalRef(Temporary(handlerType, inv)) { Span = At(inv) };
        var appending = new LocalRef(Temporary(model.Compilation.GetSpecialType(SpecialType.System_Boolean), inv)) { Span = At(inv) };
        statements.Add(new Assign(made, new Default(Type(handlerType, inv)) { Span = At(inv) }) { Span = At(inv) });
        statements.Add(new ExprStmt(new Call(CSharpFrontend.NameOf(constructor), [made, new Const(literalLength, HType.I32), new Const(formattedCount, HType.I32), span,
            .. providerValue is null ? Array.Empty<Expr>() : [providerValue], appending]) { Span = At(inv), TypeArguments = TypeArgumentsOf(handlerType, inv) }) { Span = At(inv) });
        // Each part, a hole's text as the handler's AppendFormatted writes it, with the provider (TO-DO "Native C#: Cultures"),
        // appended while the parts before it fit.
        var appendLiteral = handlerType.GetMembers("AppendLiteral").OfType<IMethodSymbol>().Single();
        var outer = _holeProvider;
        _holeProvider = providerValue is null || model.Compilation.GetTypeByMetadataName("System.IFormatProvider") is not { } formatProvider ? null
            : new H.Convert(providerValue, Type(formatProvider, inv)) { Span = At(inv) };
        try
        {
            foreach (var text in texts)
            {
                if (InterpolatedParts(text) is not { } parts) return new Const(false, HType.Bool);
                foreach (var part in parts)
                    statements.Add(new Assign(appending, new Conditional(appending, CallOn(appendLiteral, made, false, [part], text), new Const(false, HType.Bool)) { Span = At(text) }) { Span = At(text) });
            }
        }
        finally
        {
            _holeProvider = outer;
        }
        ImmutableArray<Expr> rest = [.. providerValue is null ? Array.Empty<Expr>() : [providerValue], made, Place(written[^1], charsWritten)];
        return new Sequence([.. statements], CallOn(method, null, false, [span, .. rest], inv)) { Span = At(inv) };
    }

    /// <summary>
    /// $"..." as a FormattableString or an IFormattable (TO-DO "M6: Binder: the Platform's Stages"), as C# makes one:
    /// FormattableStringFactory.Create of its composite format, its text's braces doubled and each hole {i[,alignment][:format]},
    /// and its holes' values, each as an object.
    /// </summary>
    Expr Formattable(InterpolatedStringExpressionSyntax interpolated, ITypeSymbol target, SyntaxNode at)
    {
        var format = new System.Text.StringBuilder();
        var values = new List<Expr>();
        foreach (var content in interpolated.Contents)
        {
            if (content is InterpolatedStringTextSyntax text)
            {
                var value = model.GetOperation(text) is IInterpolatedStringTextOperation { Text.ConstantValue: { HasValue: true, Value: string resolved } } ? resolved
                    : text.TextToken.ValueText;
                format.Append(value.Replace("{", "{{").Replace("}", "}}"));
                continue;
            }
            var hole = (InterpolationSyntax)content;
            format.Append('{').Append(values.Count);
            if (hole.AlignmentClause is { } clause && model.GetConstantValue(clause.Value) is { HasValue: true, Value: int width }) format.Append(',').Append(width);
            if (hole.FormatClause is { } formatClause) format.Append(':').Append(formatClause.FormatStringToken.ValueText);
            format.Append('}');
            // Each value as an object: as Roslyn converts it, or boxed here.
            var holeInfo = model.GetTypeInfo(hole.Expression);
            values.Add(holeInfo.ConvertedType?.SpecialType == SpecialType.System_Object ? Expr(hole.Expression)
                : holeInfo.Type is { } type ? ToObject(Expr(hole.Expression), type, hole)
                : Fail<Expr>(hole, "this value in a FormattableString", new Const(null, HType.Null)));
        }
        var array = $"$array{_temporaries++}";
        _locals.Add(new Local(array, new ArrayType(HType.Object)));
        _statementTemporaries.Add(_locals[^1]);
        var statements = new List<Stmt> { new Assign(new LocalRef(array), new NewArray(HType.Object, new Const(values.Count, HType.I32))) { Span = At(at) } };
        for (int i = 0; i < values.Count; i++)
            statements.Add(new Assign(new ArrayElement(new LocalRef(array), new Const(i, HType.I32)), values[i]) { Span = At(at) });
        Expr created = CoreCall("NativeCore.StaticFormattableStringFactoryMembers", "Create", at, [], new Const(format.ToString(), HType.String) { Span = At(at) }, new LocalRef(array));
        // The core's stand-in is FormattableString natively; an IFormattable is the interface it implements.
        if (target.ToDisplayString() == "System.IFormattable") created = new H.Convert(created, Type(target, at)) { Span = At(at) };
        return new Sequence([.. statements], created) { Span = At(at) };
    }

    /// <summary>
    /// The name of an enum's ToString value method; a .NET enum's is noted as one the core makes from its members, as it
    /// makes the program's enums' (NativeCore.For; TO-DO "M6: Binder: String Members").
    /// </summary>
    string EnumToString(ITypeSymbol type)
    {
        var name = NativeCore.EnumToStringName(type);
        // A .NET enum's, and one of a view generated from a library's declarations ("Across" slice 4), whose own module's code
        // has no names of it: made with the module's code (NativeCore.For).
        if (!type.Locations.Any(l => l.IsInSource) || CSharpFrontend.t_declaredNames is { } declared && declared.ContainsKey(type.OriginalDefinition)) core.Add(name);
        return name;
    }

    /// <summary>
    /// A value as text, as C# concatenates it and an interpolated string writes it without an alignment or a format: a
    /// string as it is, an enum's member name, a primitive's value method, any other value's ToString through object
    /// (Hole), and nothing for null.
    /// </summary>
    Expr TextOf(Expr held, ITypeSymbol type, SyntaxNode at)
    {
        if (IsString(type)) return held;
        if (type.TypeKind == TypeKind.Enum) return new Call(EnumToString(type), [held]) { Span = At(at) };
        // A view's distinct type: the text of its conversion to a primitive, True or False for Pascal's Booleans (the across draft's section 6.14).
        if (Distinct(type) is not null && DistinctTruth(type) is { } truth) return TextOf(new Call(CSharpFrontend.NameOf(truth), [held]) { Span = At(at) }, truth.ReturnType, at);
        var objectToString = model.Compilation.GetSpecialType(SpecialType.System_Object).GetMembers("ToString").OfType<IMethodSymbol>().First(NativeCore.IsObjectMethod);
        if (NativeCore.ValueTypeOf(type) is { } valueType && NativeCore.ValueMethodName(valueType, objectToString) is { } valueMethod)
        {
            core.Add(valueMethod);
            return new Call(valueMethod, [held]) { Span = At(at) };
        }
        return Hole(held, type, 0, null, at);
    }

    /// <summary>A decimal's text, the core's general format.</summary>
    Expr DecimalText(Expr value, SyntaxNode at) => CoreCall(NativeCore.DecimalName, "Text", at, [], value);

    /// <summary>A value as string.Format writes an argument, with an alignment and a format (NativeCore.Formatting.Hole): as an object, a value in a box.</summary>
    Expr Hole(Expr held, ITypeSymbol type, int alignment, string? format, SyntaxNode at) =>
        CoreCall("NativeCore.Formatting", "Hole", at, [], type.SpecialType == SpecialType.System_Object ? held : ToObject(held, type, at), new Const(alignment, HType.I32),
            format is null ? new Const(null, HType.Null) : new Const(format, HType.String));
}
