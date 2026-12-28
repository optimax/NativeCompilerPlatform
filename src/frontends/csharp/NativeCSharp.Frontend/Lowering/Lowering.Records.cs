// The lowering's records (Lowering.cs): positional records and the members C# makes for a record.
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
    /// <summary>A record's positional property: one its primary constructor's parameter declares.</summary>
    static bool Positional(IPropertySymbol p) => p.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is ParameterSyntax;

    /// <summary>
    /// The members C# synthesizes for a record struct, which RecordMember lowers: Equals of the type and of object,
    /// GetHashCode, == and !=, ToString unless the struct declares it, PrintMembers, Deconstruct, and the accessors of its
    /// positional properties.
    /// </summary>
    public static IEnumerable<IMethodSymbol> RecordMembers(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
            if (member is IMethodSymbol { IsImplicitlyDeclared: true, MethodKind: MethodKind.Ordinary or MethodKind.UserDefinedOperator } method) yield return method;
            else if (member is IPropertySymbol property && Positional(property))
                foreach (var accessor in new[] { property.GetMethod, property.SetMethod })
                    if (accessor is not null) yield return accessor;
    }

    /// <summary>
    /// A member C# synthesizes for a record struct (TO-DO "M6: Binder: Record Structs"), with Roslyn's body: Equals of
    /// the type compares each instance field by EqualityComparer&lt;T&gt;.Default (the core's NativeCore.Records), Equals of
    /// an object is whether it is a box of the type with equal fields, GetHashCode combines the fields' hashes as
    /// hash * -1521134295 + next (0 without fields), == and != are Equals and its negation, ToString writes the type's
    /// name and what PrintMembers writes in braces, PrintMembers writes each public field and readable property as
    /// "Name = value", Deconstruct reads the positional members into its out parameters, and a positional property's
    /// accessors read and write its backing field.
    /// </summary>
    public Function? RecordMember(RecordDeclarationSyntax record, IMethodSymbol symbol)
    {
        var type = symbol.ContainingType;
        var self = Type(type, record);
        var typeArguments = TypeArgumentsOf(type, record);
        var records = model.Compilation.GetTypeByMetadataName("NativeCore.Records");
        if (records is null) return Fail<Function?>(record, "a record struct without the native core's Records", null);
        Expr Receiver() => new ParamRef(This) { Span = At(record) };
        Expr Parameter(int i) => new ParamRef(ParameterName(symbol.Parameters[i])) { Span = At(record) };
        Expr Helper(string name, ITypeSymbol? argument, params Expr[] arguments) =>
            new Call(CSharpFrontend.NameOf(records.GetMembers(name).OfType<IMethodSymbol>().Single()), [.. arguments])
                { Span = At(record), TypeArguments = argument is null ? [] : [Type(argument, record)] };
        Expr Own(IMethodSymbol method, params Expr[] arguments) =>
            new Call(CSharpFrontend.NameOf(method), [.. arguments]) { Span = At(record), TypeArguments = typeArguments };
        Expr FieldIn(Expr instance, IFieldSymbol f) => new FieldRef(instance, ClassName(type), FieldName(f)) { Span = At(record) };
        Expr Value(ISymbol member) => member is IFieldSymbol f ? FieldIn(Receiver(), f) : Own(((IPropertySymbol)member).GetMethod!, Receiver());
        H.Return Returning(Expr value) => new H.Return(value) { Span = At(record) };
        // The instance fields as Roslyn emits them, auto-property backing fields among them, in declaration order.
        var fields = type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic && !f.IsConst && (!f.IsImplicitlyDeclared || f.AssociatedSymbol is IPropertySymbol)).ToList();
        var typedEquals = type.GetMembers("Equals").OfType<IMethodSymbol>().FirstOrDefault(m => !m.IsStatic && m.Parameters is [{ } only] && SymbolEqualityComparer.Default.Equals(only.Type, type));
        List<Stmt> body = [];
        switch (symbol)
        {
            case { MethodKind: MethodKind.PropertyGet or MethodKind.PropertySet, AssociatedSymbol: IPropertySymbol property } when Backing(property) is { } backing:
                body.Add(symbol.MethodKind == MethodKind.PropertyGet ? Returning(FieldIn(Receiver(), backing))
                    : new Assign(FieldIn(Receiver(), backing), new ParamRef("value") { Span = At(record) }) { Span = At(record) });
                break;
            case { Name: "Equals", Parameters: [_] } when SymbolEqualityComparer.Default.Equals(symbol, typedEquals):
                body.Add(Returning(fields.Select(f => Helper("FieldEquals", f.Type, FieldIn(Receiver(), f), FieldIn(Parameter(0), f)))
                    .Aggregate((Expr?)null, (all, next) => all is null ? next : new Binary(BinaryOp.LogicalAnd, all, next) { Span = At(record) }) ?? new Const(true, HType.Bool)));
                break;
            case { Name: "Equals", Parameters: [{ Type.SpecialType: SpecialType.System_Object }] } when typedEquals is not null:
                body.Add(Returning(new Binary(BinaryOp.LogicalAnd, new TypeTest(Parameter(0), self) { Span = At(record) },
                    Own(typedEquals, Receiver(), new Unbox(Parameter(0), self) { Span = At(record) })) { Span = At(record) }));
                break;
            case { Name: "GetHashCode", Parameters: [] }:
                body.Add(Returning(fields.Select(f => Helper("FieldHash", f.Type, FieldIn(Receiver(), f)))
                    .Aggregate((Expr?)null, (hash, next) => hash is null ? next
                        : new Binary(BinaryOp.Add, new Binary(BinaryOp.Mul, hash, new Const(-1521134295, HType.I32)) { Span = At(record) }, next) { Span = At(record) })
                    ?? new Const(0, HType.I32)));
                break;
            case { MethodKind: MethodKind.UserDefinedOperator, Name: "op_Equality" or "op_Inequality" } when typedEquals is not null:
                var equal = Own(typedEquals, Parameter(0), Parameter(1));
                body.Add(Returning(symbol.Name == "op_Equality" ? equal : new Unary(UnaryOp.Not, equal) { Span = At(record) }));
                break;
            case { Name: "ToString", Parameters: [] } when type.GetMembers("PrintMembers").OfType<IMethodSymbol>().FirstOrDefault() is { } print:
                var builder = Temporary(print.Parameters[0].Type, record);
                body.Add(new Assign(new LocalRef(builder), Helper("Start", null, new Const(type.Name, HType.String))) { Span = At(record) });
                body.Add(Returning(Helper("End", null, new LocalRef(builder), Own(print, Receiver(), new LocalRef(builder)))));
                break;
            case { Name: "PrintMembers", Parameters: [_] }:
                // Roslyn's printable members: the public instance fields and properties with a getter that are neither
                // indexers nor overrides, in declaration order.
                var printed = type.GetMembers().Where(m => m.DeclaredAccessibility == Accessibility.Public && !m.IsStatic
                    && (m is IFieldSymbol { IsImplicitlyDeclared: false } || m is IPropertySymbol { IsIndexer: false, IsOverride: false, GetMethod: not null })).ToList();
                for (int i = 0; i < printed.Count; i++)
                    body.Add(new ExprStmt(Helper("Member", printed[i] is IFieldSymbol printedField ? printedField.Type : ((IPropertySymbol)printed[i]).Type, Parameter(0),
                        new Const((i > 0 ? ", " : "") + printed[i].Name + " = ", HType.String), Value(printed[i]))) { Span = At(record) });
                body.Add(Returning(new Const(printed.Count > 0, HType.Bool)));
                break;
            case { Name: "Deconstruct" }:
                // Each out parameter from the positional member of its name, a property or a field the record declares.
                for (int i = 0; i < symbol.Parameters.Length; i++)
                {
                    if (type.GetMembers(symbol.Parameters[i].Name).FirstOrDefault(m => m is IFieldSymbol or IPropertySymbol { GetMethod: not null }) is not { } member)
                        return Fail<Function?>(record, "this record's Deconstruct", null);
                    body.Add(new Assign(Parameter(i), Value(member)) { Span = At(record) });
                }
                break;
            default:
                return Fail<Function?>(record, $"the record member '{symbol.ToDisplayString()}'", null);
        }
        var function = new Function(CSharpFrontend.NameOf(symbol), symbol.IsStatic ? FunctionKind.Static : FunctionKind.Instance,
            symbol.IsStatic ? null : ClassName(type), Parameters(symbol, record), Type(symbol.ReturnType, record), [.. _locals], new H.Block([.. body]))
        {
            Span = At(record),
            TypeParameters = TypeParametersOf(StaticTypeParameters(symbol), record),
        };
        return _failed ? null : function;
    }

    /// <summary>
    /// The members C# synthesizes for a record class, which RecordClassMember lowers: its constructors (the copy
    /// constructor, and the one without parameters where it declares none), the clone method behind `with`, the
    /// EqualityContract getter, Equals of the type, of its base record and of object, GetHashCode, == and !=, ToString
    /// unless the record declares it, PrintMembers, Deconstruct, and the accessors of its positional properties.
    /// </summary>
    public static IEnumerable<IMethodSymbol> RecordClassMembers(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
            if (member is IMethodSymbol { IsImplicitlyDeclared: true, MethodKind: MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.Constructor } method) yield return method;
            else if (member is IPropertySymbol { IsImplicitlyDeclared: true, Name: "EqualityContract", GetMethod: { } contract }) yield return contract;
            else if (member is IPropertySymbol property && Positional(property))
                foreach (var accessor in new[] { property.GetMethod, property.SetMethod })
                    if (accessor is not null) yield return accessor;
    }

    /// <summary>
    /// A member C# synthesizes for a record class (TO-DO "Self-Hosting: Record Classes"), with Roslyn's body, virtual and
    /// overriding as its symbol is: the copy constructor copies the record's own fields after its base record's copy
    /// constructor; the clone method is a new record made by it (abstract in an abstract record; its overrides return
    /// what the first one does, the root record, which `with` casts back, since HNIR's overrides return what they
    /// override); EqualityContract is typeof of the record; Equals of the type is whether the other is the same object,
    /// or not null, of the same EqualityContract (in a derived record, equal by its base record's Equals) and with each of
    /// the record's own fields equal by EqualityComparer&lt;T&gt;.Default (the core's NativeCore.Records); Equals of an object is
    /// Equals of it as the type; a derived record's Equals of its base record is Equals of it as an object; GetHashCode
    /// starts from EqualityContract's hash (in a derived record, the base record's GetHashCode) and combines each own
    /// field's as hash * -1521134295 + next; == is whether both are the same object or the left is not null and Equals
    /// the right, != its negation; ToString writes the record's name and what PrintMembers writes in braces; PrintMembers
    /// writes each public field and readable property the record declares as "Name = value", after its base record's
    /// and a comma where that wrote something; Deconstruct and the positional properties' accessors as a record struct's.
    /// </summary>
    public Function? RecordClassMember(RecordDeclarationSyntax record, IMethodSymbol symbol)
    {
        var type = symbol.ContainingType;
        var self = Type(type, record);
        var typeArguments = TypeArgumentsOf(type, record);
        var records = model.Compilation.GetTypeByMetadataName("NativeCore.Records");
        if (records is null) return Fail<Function?>(record, "a record without the native core's Records", null);
        var baseRecord = type.BaseType is { IsRecord: true } b ? b : null;
        Expr Receiver() => new ParamRef(This) { Span = At(record) };
        Expr Parameter(int i) => new ParamRef(ParameterName(symbol.Parameters[i])) { Span = At(record) };
        Expr Helper(string name, ITypeSymbol? argument, params Expr[] arguments) =>
            new Call(CSharpFrontend.NameOf(records.GetMembers(name).OfType<IMethodSymbol>().Single()), [.. arguments])
                { Span = At(record), TypeArguments = argument is null ? [] : [Type(argument, record)] };
        Expr On(IMethodSymbol method, Expr? receiver, bool direct, params Expr[] arguments) => CallOn(method, receiver, direct, [.. arguments], record);
        Expr FieldIn(Expr instance, IFieldSymbol f) => new FieldRef(instance, ClassName(f.ContainingType), FieldName(f)) { Span = At(record) };
        Expr Value(ISymbol member) => member is IFieldSymbol f ? FieldIn(Receiver(), f) : On(((IPropertySymbol)member).GetMethod!, Receiver(), false);
        Expr AsObject(Expr e) => new H.Convert(e, HType.Object) { Span = At(record) };
        Expr Same(Expr left, Expr right) => new Binary(BinaryOp.Eq, AsObject(left), AsObject(right)) { Span = At(record) };
        Expr NotNull(Expr e) => new Binary(BinaryOp.Ne, AsObject(e), new Const(null, HType.Null)) { Span = At(record) };
        Expr And(Expr left, Expr right) => new Binary(BinaryOp.LogicalAnd, left, right) { Span = At(record) };
        Expr Or(Expr left, Expr right) => new Binary(BinaryOp.LogicalOr, left, right) { Span = At(record) };
        H.Return Returning(Expr value) => new H.Return(value) { Span = At(record) };
        IMethodSymbol? EqualsOf(INamedTypeSymbol owner, ITypeSymbol parameter) => owner.GetMembers("Equals").OfType<IMethodSymbol>()
            .FirstOrDefault(m => !m.IsStatic && m.Parameters is [{ } only] && SymbolEqualityComparer.Default.Equals(only.Type, parameter));
        IMethodSymbol? Contract(INamedTypeSymbol owner) => owner.GetMembers("EqualityContract").OfType<IPropertySymbol>().FirstOrDefault()?.GetMethod;
        // The record's own instance fields as Roslyn emits them, auto-property backing fields among them, in declaration order.
        var fields = type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic && !f.IsConst && (!f.IsImplicitlyDeclared || f.AssociatedSymbol is IPropertySymbol)).ToList();
        var typedEquals = EqualsOf(type, type);
        List<Stmt> body = [];
        switch (symbol)
        {
            case { MethodKind: MethodKind.Constructor, Parameters: [{ } original] } when SymbolEqualityComparer.Default.Equals(original.Type, type):
            {
                if (baseRecord is not null)
                {
                    if (baseRecord.InstanceConstructors.FirstOrDefault(k => k.Parameters is [{ } p] && SymbolEqualityComparer.Default.Equals(p.Type, baseRecord)) is not { } baseCopy)
                        return Fail<Function?>(record, "a record whose base record has no copy constructor", null);
                    body.Add(new ExprStmt(new Call(CSharpFrontend.NameOf(baseCopy), [Receiver(), new H.Convert(Parameter(0), Type(baseRecord, record)) { Span = At(record) }])
                        { Span = At(record), TypeArguments = TypeArgumentsOf(baseRecord, record) }) { Span = At(record) });
                }
                foreach (var f in fields) body.Add(new Assign(FieldIn(Receiver(), f), FieldIn(Parameter(0), f)) { Span = At(record) });
                return ConstructorFunction(symbol, Parameters(symbol, record), body, record);
            }
            case { MethodKind: MethodKind.Constructor, Parameters: [] }:
                return ConstructorFunction(symbol, Parameters(symbol, record), [.. Prologue(type, null, record)], record);
            case { MethodKind: MethodKind.PropertyGet or MethodKind.PropertySet, AssociatedSymbol: IPropertySymbol { Name: not "EqualityContract" } property } when Backing(property) is { } backing:
                body.Add(symbol.MethodKind == MethodKind.PropertyGet ? Returning(FieldIn(Receiver(), backing))
                    : new Assign(FieldIn(Receiver(), backing), new ParamRef("value") { Span = At(record) }) { Span = At(record) });
                break;
            case { MethodKind: MethodKind.PropertyGet, AssociatedSymbol: IPropertySymbol { Name: "EqualityContract" } }:
                body.Add(Returning(CoreCall("NativeCore.RuntimeType", "Of", record, [], new TypeName(TypeArgument(type, record)) { Span = At(record) })));
                break;
            case { Name: "<Clone>$", IsAbstract: true }:
                break;
            case { Name: "<Clone>$", Parameters: [] }:
            {
                if (type.InstanceConstructors.FirstOrDefault(k => k.Parameters is [{ } p] && SymbolEqualityComparer.Default.Equals(p.Type, type)) is not { } copy)
                    return Fail<Function?>(record, "a record without a copy constructor", null);
                body.Add(Returning(new H.Convert(new New(ClassName(type), CSharpFrontend.NameOf(copy), [Receiver()]) { Span = At(record), TypeArguments = typeArguments },
                    Type(CloneRoot(symbol).ReturnType, record)) { Span = At(record) }));
                break;
            }
            case { Name: "Equals", Parameters: [_] } when SymbolEqualityComparer.Default.Equals(symbol, typedEquals):
            {
                // Each own field equal, after the base record's Equals or, in a root record, the other not null and of the same EqualityContract.
                Expr equal;
                if (baseRecord is not null)
                {
                    if (EqualsOf(baseRecord, baseRecord) is not { } baseEquals) return Fail<Function?>(record, "a record whose base record has no Equals of its type", null);
                    equal = On(baseEquals, Receiver(), true, new H.Convert(Parameter(0), Type(baseRecord, record)) { Span = At(record) });
                }
                else
                {
                    if (Contract(type) is not { } contract) return Fail<Function?>(record, "a record without EqualityContract", null);
                    equal = And(NotNull(Parameter(0)), Helper("FieldEquals", contract.ReturnType, On(contract, Receiver(), false), On(contract, Parameter(0), false)));
                }
                foreach (var f in fields) equal = And(equal, Helper("FieldEquals", f.Type, FieldIn(Receiver(), f), FieldIn(Parameter(0), f)));
                body.Add(Returning(Or(Same(Receiver(), Parameter(0)), equal)));
                break;
            }
            case { Name: "Equals", Parameters: [{ Type.SpecialType: SpecialType.System_Object }] } when typedEquals is not null:
                // Equals(obj as R).
                body.Add(Returning(On(typedEquals, Receiver(), false, new Conditional(new TypeTest(Parameter(0), self) { Span = At(record) },
                    new H.Convert(Parameter(0), self) { Span = At(record) }, new Const(null, HType.Null)) { Span = At(record) })));
                break;
            case { Name: "Equals", Parameters: [_] } when EqualsOf(type, model.Compilation.GetSpecialType(SpecialType.System_Object)) is { } objectEquals:
                // A derived record's Equals of its base record: Equals((object)other).
                body.Add(Returning(On(objectEquals, Receiver(), false, AsObject(Parameter(0)))));
                break;
            case { Name: "GetHashCode", Parameters: [] }:
            {
                Expr hash;
                if (baseRecord is not null)
                {
                    if (baseRecord.GetMembers("GetHashCode").OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.IsEmpty) is not { } baseHash)
                        return Fail<Function?>(record, "a record whose base record has no GetHashCode", null);
                    hash = On(baseHash, Receiver(), true);
                }
                else if (Contract(type) is { } contract) hash = Helper("FieldHash", contract.ReturnType, On(contract, Receiver(), false));
                else return Fail<Function?>(record, "a record without EqualityContract", null);
                foreach (var f in fields)
                    hash = new Binary(BinaryOp.Add, new Binary(BinaryOp.Mul, hash, new Const(-1521134295, HType.I32)) { Span = At(record) },
                        Helper("FieldHash", f.Type, FieldIn(Receiver(), f))) { Span = At(record) };
                body.Add(Returning(hash));
                break;
            }
            case { MethodKind: MethodKind.UserDefinedOperator, Name: "op_Equality" } when typedEquals is not null:
                body.Add(Returning(Or(Same(Parameter(0), Parameter(1)), And(NotNull(Parameter(0)), On(typedEquals, Parameter(0), false, Parameter(1))))));
                break;
            case { MethodKind: MethodKind.UserDefinedOperator, Name: "op_Inequality" } when type.GetMembers("op_Equality").OfType<IMethodSymbol>().FirstOrDefault() is { } equality:
                body.Add(Returning(new Unary(UnaryOp.Not, On(equality, null, false, Parameter(0), Parameter(1))) { Span = At(record) }));
                break;
            case { Name: "ToString", Parameters: [] } when type.GetMembers("PrintMembers").OfType<IMethodSymbol>().FirstOrDefault() is { } print:
            {
                var builder = Temporary(print.Parameters[0].Type, record);
                body.Add(new Assign(new LocalRef(builder), Helper("Start", null, new Const(type.Name, HType.String))) { Span = At(record) });
                body.Add(Returning(Helper("End", null, new LocalRef(builder), On(print, Receiver(), false, new LocalRef(builder)))));
                break;
            }
            case { Name: "PrintMembers", Parameters: [_] }:
            {
                // Roslyn's printable members: the public instance fields and properties with a getter that are neither
                // indexers nor overrides, in declaration order; after the base record's, with a comma where it wrote something.
                var printed = type.GetMembers().Where(m => m.DeclaredAccessibility == Accessibility.Public && !m.IsStatic
                    && (m is IFieldSymbol { IsImplicitlyDeclared: false } || m is IPropertySymbol { IsIndexer: false, IsOverride: false, GetMethod: not null })).ToList();
                Expr? basePrinted = null;
                if (baseRecord is not null)
                {
                    if (baseRecord.GetMembers("PrintMembers").OfType<IMethodSymbol>().FirstOrDefault() is not { } basePrint)
                        return Fail<Function?>(record, "a record whose base record has no PrintMembers", null);
                    basePrinted = On(basePrint, Receiver(), true, Parameter(0));
                    if (printed.Count == 0)
                    {
                        body.Add(Returning(basePrinted));
                        break;
                    }
                    body.Add(new ExprStmt(Helper("Separator", null, Parameter(0), basePrinted)) { Span = At(record) });
                }
                for (int i = 0; i < printed.Count; i++)
                    body.Add(new ExprStmt(Helper("Member", printed[i] is IFieldSymbol printedField ? printedField.Type : ((IPropertySymbol)printed[i]).Type, Parameter(0),
                        new Const((i > 0 ? ", " : "") + printed[i].Name + " = ", HType.String), Value(printed[i]))) { Span = At(record) });
                body.Add(Returning(new Const(printed.Count > 0, HType.Bool)));
                break;
            }
            case { Name: "Deconstruct" }:
                // Each out parameter from the positional member of its name, a property or a field the record or a base record declares.
                for (int i = 0; i < symbol.Parameters.Length; i++)
                {
                    ISymbol? member = null;
                    for (var owner = type; owner is not null && member is null; owner = owner.BaseType)
                        member = owner.GetMembers(symbol.Parameters[i].Name).FirstOrDefault(m => m is IFieldSymbol or IPropertySymbol { GetMethod: not null });
                    if (member is null) return Fail<Function?>(record, "this record's Deconstruct", null);
                    body.Add(new Assign(Parameter(i), Value(member)) { Span = At(record) });
                }
                break;
            default:
                return Fail<Function?>(record, $"the record member '{symbol.ToDisplayString()}'", null);
        }
        var isVirtual = symbol.IsVirtual || symbol.IsAbstract || symbol.IsOverride;
        var returns = symbol.Name == "<Clone>$" ? CloneRoot(symbol).ReturnType : symbol.ReturnType;
        var function = new Function(CSharpFrontend.NameOf(symbol), symbol.IsStatic ? FunctionKind.Static : isVirtual ? FunctionKind.Virtual : FunctionKind.Instance,
            symbol.IsStatic ? null : ClassName(type), Parameters(symbol, record), Type(returns, record), [.. _locals], new H.Block([.. body]))
        {
            Span = At(record),
            Overrides = symbol.IsOverride && symbol.OverriddenMethod is { } overridden ? CSharpFrontend.NameOf(overridden) : null,
            IsAbstract = symbol.IsAbstract,
            TypeParameters = TypeParametersOf(StaticTypeParameters(symbol), record),
        };
        return _failed ? null : function;
    }

    /// <summary>The clone method a record's overrides, the first record's, whose return type theirs keep in HNIR.</summary>
    static IMethodSymbol CloneRoot(IMethodSymbol clone)
    {
        while (clone.OverriddenMethod is { } overridden) clone = overridden;
        return clone;
    }
}
