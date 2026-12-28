using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Probes of .NET's public members (TO-DO "Native C#: The Core's Surface Against .NET's"): which members are probed, the
/// type arguments their generic types and methods get, and the C# of each probe, a method body that calls the member with
/// default arguments, its types written in full so that the probe means the same against .NET and against the core.
/// </summary>
sealed class Surface(Compilation compilation)
{
    /// <summary>How the report names types and members: as C# declares them, their parameters' types without their names.</summary>
    public static readonly SymbolDisplayFormat ShownFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        memberOptions: SymbolDisplayMemberOptions.IncludeParameters,
        parameterOptions: SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeParamsRefOut,
        propertyStyle: SymbolDisplayPropertyStyle.NameOnly,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

    // The operators as C# writes them: binary, unary, and those C# writes in a checked context.
    static readonly Dictionary<string, string> BinaryOperators = new()
    {
        ["op_Addition"] = "+", ["op_Subtraction"] = "-", ["op_Multiply"] = "*", ["op_Division"] = "/", ["op_Modulus"] = "%",
        ["op_BitwiseAnd"] = "&", ["op_BitwiseOr"] = "|", ["op_ExclusiveOr"] = "^", ["op_LeftShift"] = "<<", ["op_RightShift"] = ">>",
        ["op_UnsignedRightShift"] = ">>>", ["op_Equality"] = "==", ["op_Inequality"] = "!=", ["op_LessThan"] = "<", ["op_GreaterThan"] = ">",
        ["op_LessThanOrEqual"] = "<=", ["op_GreaterThanOrEqual"] = ">=",
        ["op_CheckedAddition"] = "+", ["op_CheckedSubtraction"] = "-", ["op_CheckedMultiply"] = "*", ["op_CheckedDivision"] = "/",
    };
    static readonly Dictionary<string, string> UnaryOperators = new()
    {
        ["op_UnaryPlus"] = "+", ["op_UnaryNegation"] = "-", ["op_OnesComplement"] = "~", ["op_LogicalNot"] = "!", ["op_CheckedUnaryNegation"] = "-",
    };
    static readonly Dictionary<string, string> StepOperators = new()
    {
        ["op_Increment"] = "++", ["op_Decrement"] = "--", ["op_CheckedIncrement"] = "++", ["op_CheckedDecrement"] = "--",
    };

    /// <summary>A type argument for a type parameter: int where its constraints allow, else a type they ask for.</summary>
    public ITypeSymbol ArgumentFor(ITypeParameterSymbol parameter)
    {
        // Enum's generic methods ask only for a struct, but mean an enum.
        if (parameter.Name == "TEnum") return compilation.GetTypeByMetadataName("System.DayOfWeek")!;
        foreach (var constraint in parameter.ConstraintTypes)
        {
            if (constraint.SpecialType == SpecialType.System_Enum) return compilation.GetTypeByMetadataName("System.DayOfWeek")!;
            if (constraint.SpecialType is SpecialType.System_Delegate or SpecialType.System_MulticastDelegate) return compilation.GetTypeByMetadataName("System.Action")!;
            if (constraint.TypeKind == TypeKind.Class) return constraint;
        }
        if (parameter.HasReferenceTypeConstraint)
            return compilation.GetSpecialType(parameter.HasConstructorConstraint ? SpecialType.System_Object : SpecialType.System_String);
        return compilation.GetSpecialType(SpecialType.System_Int32);
    }

    /// <summary>
    /// Whether a member is probed: public, neither obsolete, experimental nor hidden from IntelliSense, and with no pointer,
    /// function pointer or other type C# cannot write a default of; methods, constructors of types that can be made, operators,
    /// conversions, properties, indexers, fields and events. Nested types are not probed.
    /// </summary>
    public static bool Probed(ISymbol member)
    {
        if (member.DeclaredAccessibility != Accessibility.Public || Hidden(member) || Hidden(member.ContainingType)) return false;
        return member switch
        {
            IMethodSymbol method => method.MethodKind is MethodKind.Ordinary or MethodKind.Constructor or MethodKind.UserDefinedOperator or MethodKind.Conversion
                && !method.IsVararg && (method.ReturnsVoid || Usable(method.ReturnType)) && method.Parameters.All(p => Usable(p.Type))
                && !(method.MethodKind == MethodKind.Constructor && (method.ContainingType.IsAbstract || method.ContainingType.IsStatic))
                && (method.MethodKind != MethodKind.UserDefinedOperator || Operator(method.Name)),
            IPropertySymbol property => Usable(property.Type) && property.Parameters.All(p => Usable(p.Type)),
            IFieldSymbol field => Usable(field.Type),
            IEventSymbol e => Usable(e.Type),
            _ => false,
        };
    }

    /// <summary>
    /// The probes of a member of a type (constructed with ArgumentFor's arguments): what each probes, as the report names it,
    /// and its body. A property or an indexer has a probe for its getter and one for its setter, a mutable field one for
    /// reading it and one for writing it.
    /// </summary>
    public IEnumerable<(string What, string Body)> Bodies(INamedTypeSymbol type, ISymbol member)
    {
        var shown = member.OriginalDefinition.ToDisplayString(ShownFormat);
        var receiver = member.IsStatic ? Code(type) : "r";
        // An instance member of System.Enum is called on an enum, as programs call it.
        var receiverType = type.SpecialType == SpecialType.System_Enum ? compilation.GetTypeByMetadataName("System.DayOfWeek")! : type;
        List<string> Start() => member.IsStatic || member is IMethodSymbol { MethodKind: MethodKind.Constructor } ? [] : [$"{Code(receiverType)} r = default!;"];
        switch (member)
        {
            case IMethodSymbol { MethodKind: MethodKind.Ordinary } method:
            {
                var lines = Start();
                var called = method.IsGenericMethod ? method.Construct([.. method.TypeParameters.Select(ArgumentFor)]) : method;
                var typeArguments = method.IsGenericMethod ? "<" + string.Join(", ", called.TypeArguments.Select(Code)) + ">" : "";
                string call;
                if (method.IsExtensionMethod)
                {
                    // An extension method called as programs call one, on its first argument, which the core may answer
                    // with an extension method of its own (NativeCoreCollectionLinq's ToList).
                    var first = called.Parameters[0];
                    var target = first.RefKind == RefKind.None ? $"(default({Code(first.Type)})!)" : Local(first.Type, lines);
                    call = $"{target}.{Name(method)}{typeArguments}({Arguments(called.Parameters.RemoveAt(0), lines)})";
                }
                else call = $"{receiver}.{Name(method)}{typeArguments}({Arguments(called.Parameters, lines)})";
                lines.Add(called.ReturnsVoid ? call + ";" : $"_ = {call};");
                yield return (shown, Body(lines));
                break;
            }
            case IMethodSymbol { MethodKind: MethodKind.Constructor } constructor:
            {
                var lines = Start();
                lines.Add($"_ = new {Code(type)}({Arguments(constructor.Parameters, lines)});");
                yield return (shown, Body(lines));
                break;
            }
            case IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } op:
            {
                var lines = Start();
                var operands = op.Parameters.Select(p => $"(default({Code(p.Type)})!)").ToArray();
                var isChecked = op.Name.StartsWith("op_Checked", StringComparison.Ordinal);
                string expression;
                if (BinaryOperators.TryGetValue(op.Name, out var binary) && operands.Length == 2) expression = $"{operands[0]} {binary} {operands[1]}";
                else if (UnaryOperators.TryGetValue(op.Name, out var unary) && operands.Length == 1) expression = unary + operands[0];
                else if (StepOperators.TryGetValue(op.Name, out var step) && operands.Length == 1)
                {
                    lines.Add($"{Code(op.Parameters[0].Type)} a = default!;");
                    expression = "a" + step;
                }
                else expression = $"{operands[0]} ? 1 : 0";
                lines.Add($"_ = {(isChecked ? $"checked({expression})" : expression)};");
                yield return (shown, Body(lines));
                break;
            }
            case IMethodSymbol { MethodKind: MethodKind.Conversion } conversion:
            {
                var cast = $"({Code(conversion.ReturnType)})(default({Code(conversion.Parameters[0].Type)})!)";
                yield return (shown, Body([conversion.Name == "op_CheckedExplicit" ? $"_ = checked({cast});" : $"_ = {cast};"]));
                break;
            }
            case IPropertySymbol property:
            {
                if (property.GetMethod is { DeclaredAccessibility: Accessibility.Public })
                {
                    var lines = Start();
                    lines.Add($"_ = {Accessed(property, receiver, lines)};");
                    yield return (shown + " get", Body(lines));
                }
                if (property.SetMethod is { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false })
                {
                    var lines = Start();
                    lines.Add($"{Accessed(property, receiver, lines)} = default({Code(property.Type)})!;");
                    yield return (shown + " set", Body(lines));
                }
                break;
            }
            case IFieldSymbol field:
            {
                var read = Start();
                read.Add($"_ = {receiver}.{Name(field)};");
                yield return (shown + " get", Body(read));
                if (!field.IsReadOnly && !field.IsConst)
                {
                    var written = Start();
                    written.Add($"{receiver}.{Name(field)} = default({Code(field.Type)})!;");
                    yield return (shown + " set", Body(written));
                }
                break;
            }
            case IEventSymbol e:
            {
                var lines = Start();
                lines.Add($"{receiver}.{Name(e)} += default({Code(e.Type)})!;");
                yield return (shown + " add", Body(lines));
                break;
            }
        }
    }

    static bool Operator(string name) => BinaryOperators.ContainsKey(name) || UnaryOperators.ContainsKey(name) || StepOperators.ContainsKey(name) || name == "op_True";

    // A property's access: its name, or an indexer's arguments in brackets.
    static string Accessed(IPropertySymbol property, string receiver, List<string> lines) =>
        property.IsIndexer ? $"{receiver}[{Arguments(property.Parameters, lines)}]" : $"{receiver}.{Name(property)}";

    // The arguments of a call, each the default of its parameter's type; a ref, in or ref readonly one through a local declared
    // before the call, an out one a typed discard.
    static string Arguments(ImmutableArray<IParameterSymbol> parameters, List<string> lines)
    {
        var arguments = new List<string>();
        foreach (var p in parameters)
        {
            var type = Code(p.Type);
            switch (p.RefKind)
            {
                case RefKind.Out:
                    arguments.Add($"out {type} _");
                    break;
                case RefKind.Ref or RefKind.In or RefKind.RefReadOnlyParameter:
                    arguments.Add((p.RefKind == RefKind.Ref ? "ref " : "in ") + Local(p.Type, lines));
                    break;
                default:
                    // An Enum argument is an enum's value, as programs pass one (HasFlag); the Type of Enum's static members an enum's
                    // typeof, as programs pass one and as the core needs it (TO-DO "Native C#: Enum's Members by Type and Format").
                    arguments.Add(p.Type.SpecialType == SpecialType.System_Enum ? "default(global::System.DayOfWeek)"
                        : p.ContainingSymbol.ContainingType?.SpecialType == SpecialType.System_Enum && p.Type.ToDisplayString() == "System.Type" ? "typeof(global::System.DayOfWeek)"
                        : $"default({type})!");
                    break;
            }
        }
        return string.Join(", ", arguments);
    }

    // A local holding the default of a type, declared before the call, for an argument passed by reference.
    static string Local(ITypeSymbol type, List<string> lines)
    {
        var local = "a" + lines.Count;
        lines.Add($"{Code(type)} {local} = default!;");
        return local;
    }

    static string Body(List<string> lines) => string.Concat(lines.Select(line => "        " + line + Environment.NewLine));

    static string Code(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    static string Name(ISymbol member) => SyntaxFacts.GetKeywordKind(member.Name) != SyntaxKind.None ? "@" + member.Name : member.Name;

    // Obsolete, experimental (which C# reports as an error where it is used) or hidden from IntelliSense.
    static bool Hidden(ISymbol? symbol) => symbol is not null && symbol.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() switch
    {
        "System.ObsoleteAttribute" or "System.Diagnostics.CodeAnalysis.ExperimentalAttribute" => true,
        "System.ComponentModel.EditorBrowsableAttribute" => a.ConstructorArguments is [{ Value: 1 }],
        _ => false,
    });

    // A type whose default C# can write in a safe context.
    static bool Usable(ITypeSymbol type) => type switch
    {
        IPointerTypeSymbol or IFunctionPointerTypeSymbol => false,
        IArrayTypeSymbol array => Usable(array.ElementType),
        INamedTypeSymbol named => named.SpecialType is not (SpecialType.System_TypedReference or SpecialType.System_ArgIterator or SpecialType.System_RuntimeArgumentHandle)
            && named.TypeArguments.All(Usable),
        _ => true,
    };
}
