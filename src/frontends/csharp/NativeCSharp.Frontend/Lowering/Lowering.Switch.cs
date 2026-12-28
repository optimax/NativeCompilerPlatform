// The lowering's labels and switch statements (Lowering.cs).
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
    /// <summary>A C# label's name in HNIR: its own, with a suffix when another label of the function has it.</summary>
    string LabelName(ILabelSymbol label)
    {
        if (_labelNames.TryGetValue(label, out var known)) return known;
        var name = label.Name;
        for (int n = 2; !_labelNamesUsed.Add(name); n++) name = $"{label.Name}${n}";
        return _labelNames[label] = name;
    }

    /// <summary>goto case and goto default: a goto to the label of that section of the switch around it.</summary>
    Stmt SwitchJump(GotoStatementSyntax g)
    {
        if (!_switches.TryPeek(out var around)) return Fail<Stmt>(g, "this goto", H.Block.Of());
        if (g.IsKind(SyntaxKind.GotoDefaultStatement))
            return around.Default is { } fallback ? new Goto(fallback) { Span = At(g) } : Fail<Stmt>(g, "goto default without a default", H.Block.Of());
        if (g.Expression is not { } value || model.GetConstantValue(value) is not { HasValue: true } constant
            || !around.Cases.TryGetValue(CaseKey(constant.Value, around.Type), out var section))
            return Fail<Stmt>(g, "this goto case", H.Block.Of());
        return new Goto(section) { Span = At(g) };
    }

    /// <summary>
    /// switch: the value in a temporary, then an if chain in a breakable block, so the break that ends each section
    /// leaves the switch. C# sections do not fall through, and default is the last else wherever it is written. A
    /// constant label of an integer switch compares the value with it; another label is the value matched against
    /// its pattern (Match: constants, strings among them, types, relations, var and properties), with its `when`
    /// clause after, in the order written. goto case and goto default need an integer switch.
    /// </summary>
    Stmt Switch(SwitchStatementSyntax sw)
    {
        var type = model.GetTypeInfo(sw.Expression).Type;
        var governing = type is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying } ? underlying : type;
        var integral = governing?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Char or SpecialType.System_SByte
            or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64;
        if (type is null) return Fail<Stmt>(sw.Expression, "a switch on this type", H.Block.Of());
        var valueType = Type(type, sw.Expression);
        int from = _locals.Count;
        var value = $"$switch{_temporaries++}";
        _locals.Add(new Local(value, valueType));
        // A switch that goto case or goto default jumps in is laid out flat: the dispatch, then each section after a
        // label, in the breakable block, so that those gotos are plain gotos to a label of a block around them. So is one
        // with a label among a section's statements, which a goto elsewhere in the switch may jump to (TO-DO "M6: Binder: the Platform's Stages").
        var jumps = sw.DescendantNodes().OfType<GotoStatementSyntax>().Any(g => g.Kind() is SyntaxKind.GotoCaseStatement or SyntaxKind.GotoDefaultStatement
            && g.Ancestors().OfType<SwitchStatementSyntax>().First() == sw);
        if (jumps || sw.Sections.Any(s => s.Statements.Any(st => st is LabeledStatementSyntax)))
            // A switch on another type compares as the if chain does: strings by their chars, others by value (TO-DO "M6: Binder: Refusals IV");
            // on a T?, its value if it has one (TO-DO "M6: Binder: Refusals V").
            return !jumps || integral || Comparable(type) || type.IsReferenceType || Comparable(NullableOf(type)) ? FlatSwitch(sw, value, valueType, type, integral)
                : Fail<Stmt>(sw.Expression, "goto case in a switch on this type", H.Block.Of());
        var cases = new List<(Expr Test, List<Stmt> Body, SyntaxNode At)>();
        (List<Stmt> Body, SyntaxNode At)? fallback = null;
        (Expr Test, List<Stmt> Body, SyntaxNode At)? catchAll = null;
        // The temporaries of the sections' statements, which the tests' letting go leaves.
        var ofBodies = new HashSet<string>();
        foreach (var section in sw.Sections)
        {
            Expr? test = null;
            var isDefault = false;
            var irrefutable = false;
            foreach (var label in section.Labels)
            {
                if (label is DefaultSwitchLabelSyntax) { isDefault = true; continue; }
                Expr? matches = label switch
                {
                    // On a T?, case null matches no value, and a constant the value, if there is one.
                    CaseSwitchLabelSyntax { Value: var nullCase } when NullableOf(type) is not null && IsNullLiteral(nullCase) =>
                        new Unary(UnaryOp.Not, new HasValue(new LocalRef(value))),
                    CaseSwitchLabelSyntax { Value: var liftedCase } when NullableOf(type) is { } lifted && Comparable(lifted) && !IsString(lifted)
                        && model.GetConstantValue(liftedCase) is { HasValue: true, Value: { } liftedConstant } && Type(lifted, liftedCase) is var liftedType =>
                        new Binary(BinaryOp.LogicalAnd, new HasValue(new LocalRef(value)),
                            new Binary(BinaryOp.Eq, new ValueOf(new LocalRef(value), false), new Const(ConstantOf(liftedConstant, liftedType), liftedType))),
                    CaseSwitchLabelSyntax { Value: var caseValue } when integral && model.GetConstantValue(caseValue) is { HasValue: true } constant =>
                        new Binary(BinaryOp.Eq, new LocalRef(value), new Const(ConstantOf(constant.Value!, valueType), valueType)),
                    CaseSwitchLabelSyntax { Value: var caseValue } when model.GetConstantValue(caseValue).HasValue && (Comparable(type) || type.IsReferenceType) =>
                        new Binary(BinaryOp.Eq, type.IsReferenceType && !IsString(type) ? NullComparable(new LocalRef(value), type) : new LocalRef(value), Expr(caseValue)),
                    // case null on a value of a type parameter: a comparison with null, which the specialization pass knows for a value type.
                    CaseSwitchLabelSyntax { Value: var parameterNull } when type is ITypeParameterSymbol && IsNullLiteral(parameterNull) =>
                        new Binary(BinaryOp.Eq, new LocalRef(value), new Const(null, HType.Null)),
                    // `case T:` with a type is C#'s type pattern.
                    CaseSwitchLabelSyntax { Value: var typeName } when model.GetSymbolInfo(typeName).Symbol is ITypeSymbol named
                        && TestOf(new LocalRef(value), type, named) is var (typeTest, _) => typeTest,
                    CasePatternSwitchLabelSyntax { Pattern: var pattern, WhenClause: var when } when Match(new LocalRef(value), type, pattern) is { } matched =>
                        when is null ? matched : new Binary(BinaryOp.LogicalAnd, matched, Expr(when.Condition)),
                    _ => null,
                };
                if (matches is null) return Fail<Stmt>(label, "this case label", H.Block.Of());
                test = test is null ? matches : new Binary(BinaryOp.LogicalOr, test, matches);
                // `case var x:` or `case _:` matches whatever reaches it, and C# allows no section after it: that
                // section is the last else, whose label still assigns its variable.
                if (label is CasePatternSwitchLabelSyntax { WhenClause: null, Pattern: VarPatternSyntax or DiscardPatternSyntax }) irrefutable = true;
            }
            int before = _locals.Count;
            var body = section.Statements.SelectMany(Statement).ToList();
            ofBodies.UnionWith(_locals.Skip(before).Select(l => l.Name));
            if (irrefutable) catchAll = (test!, body, section);
            else if (isDefault) fallback = (body, section);
            else cases.Add((test!, body, section));
        }
        var acquire = new Assign(new LocalRef(value), Expr(sw.Expression)) { Span = At(sw.Expression) };
        // Each section lets go first of what the temporaries of the tests hold, the value among them (LettingGo), and so
        // does the end of the chain where none matches.
        var tested = _locals.Skip(from).Where(l => !ofBodies.Contains(l.Name)).ToList();
        H.Block Section(List<Stmt> body, SyntaxNode at) => new H.Block([.. LettingGo(tested, at), .. body]);
        // A switch C# knows no value falls out of (its patterns are exhaustive, (bool, bool)'s four say) ends its chain
        // where none matches with a FailFast, which no value reaches, so that a path past it need not return.
        var chain = catchAll is { } all ? new H.Block([new ExprStmt(all.Test) { Span = At(all.At) }, .. Section(all.Body, all.At).Statements])
            : fallback is { } otherwise ? Section(otherwise.Body, otherwise.At)
            : Exhaustive(sw) ?? (LettingGo(tested, sw) is { Count: > 0 } unmatched ? new H.Block([.. unmatched]) : null);
        for (int i = cases.Count - 1; i >= 0; i--)
            chain = H.Block.Of(new If(cases[i].Test, Section(cases[i].Body, cases[i].At), chain) { Span = At(sw) });
        return new BreakableBlock(H.Block.Of(acquire, chain ?? H.Block.Of())) { Span = At(sw) };
    }

    /// <summary>Where none of a switch's sections matches and it has no default: a FailFast if C# finds that no value gets there, else nothing.</summary>
    H.Block? Exhaustive(SwitchStatementSyntax sw) =>
        model.AnalyzeControlFlow(sw) is { Succeeded: true, EndPointIsReachable: false } ? H.Block.Of(new FailFast(null) { Span = At(sw) }) : null;

    /// <summary>A case's constant as goto case finds its section: an integer switch's in its type, another's as it is, null as a key of its own.</summary>
    static object CaseKey(object? constant, HType type) => constant is null ? NullCase : type.IsInteger || type == HType.Char ? ConstantOf(constant, type) : constant;

    /// <summary>
    /// A switch with goto case or goto default: in its breakable block, the value in a temporary, an if per case that
    /// goes to its section's label (a pattern label's if tests its pattern), then a goto to the default's (or break),
    /// then each section after its label. On a T?, case null is the value's absence, and a constant its value.
    /// </summary>
    Stmt FlatSwitch(SwitchStatementSyntax sw, string value, HType valueType, ITypeSymbol type, bool integral)
    {
        var n = _temporaries++;
        var lifted = NullableOf(type) is { } liftedType && Comparable(liftedType) && !IsString(liftedType) ? Type(liftedType, sw.Expression) : null;
        var keyType = lifted ?? valueType;
        var dispatch = new List<Stmt> { new Assign(new LocalRef(value), Expr(sw.Expression)) { Span = At(sw) } };
        var cases = new Dictionary<object, string>();
        string? fallback = null;
        for (int i = 0; i < sw.Sections.Count; i++)
        {
            var label = $"$section{n}_{i}";
            foreach (var caseLabel in sw.Sections[i].Labels)
            {
                if (caseLabel is DefaultSwitchLabelSyntax) { fallback = label; continue; }
                // A pattern label tests its pattern and its `when` clause; goto case jumps only to constants.
                if (caseLabel is CasePatternSwitchLabelSyntax { Pattern: var pattern, WhenClause: var when } && Match(new LocalRef(value), type, pattern) is { } matched)
                {
                    var test = when is null ? matched : new Binary(BinaryOp.LogicalAnd, matched, Expr(when.Condition));
                    dispatch.Add(new If(test, H.Block.Of(new Goto(label)), null) { Span = At(caseLabel) });
                    continue;
                }
                if (caseLabel is not CaseSwitchLabelSyntax { Value: var caseValue } || model.GetConstantValue(caseValue) is not { HasValue: true } constant)
                    return Fail<Stmt>(caseLabel, "this case label", H.Block.Of());
                cases[CaseKey(constant.Value, keyType)] = label;
                Expr equal = lifted is not null
                    ? constant.Value is null ? new Unary(UnaryOp.Not, new HasValue(new LocalRef(value)))
                    : new Binary(BinaryOp.LogicalAnd, new HasValue(new LocalRef(value)),
                        new Binary(BinaryOp.Eq, new ValueOf(new LocalRef(value), false), new Const(ConstantOf(constant.Value, lifted), lifted)))
                    : integral ? new Binary(BinaryOp.Eq, new LocalRef(value), new Const(ConstantOf(constant.Value!, valueType), valueType))
                    : new Binary(BinaryOp.Eq, type.IsReferenceType && !IsString(type) ? NullComparable(new LocalRef(value), type) : new LocalRef(value), Expr(caseValue));
                dispatch.Add(new If(equal, H.Block.Of(new Goto(label)), null) { Span = At(caseLabel) });
            }
        }
        // What the temporaries of the dispatch hold, the value among them, let go of where no section matches and as each
        // section begins (LettingGo).
        var tested = _locals.Skip(_locals.FindIndex(l => l.Name == value)).ToList();
        var exhaustive = fallback is null ? Exhaustive(sw) : null;
        if (fallback is null && exhaustive is null) dispatch.AddRange(LettingGo(tested, sw));
        dispatch.Add(fallback is not null ? new Goto(fallback) : exhaustive is { } none ? (Stmt)none : new Break());
        _switches.Push((cases, fallback, keyType));
        try
        {
            for (int i = 0; i < sw.Sections.Count; i++)
            {
                dispatch.Add(new H.Label($"$section{n}_{i}") { Span = At(sw.Sections[i]) });
                dispatch.AddRange(LettingGo(tested, sw.Sections[i]));
                dispatch.AddRange(sw.Sections[i].Statements.SelectMany(Statement).ToList());
            }
        }
        finally { _switches.Pop(); }
        return new BreakableBlock(new H.Block([.. dispatch])) { Span = At(sw) };
    }
}
