// The lowering's classes and structs (Lowering.cs): their definitions, value types' equality, memberwise clones, counted
// classes, and structs' layouts.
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
    // ----- Declarations -----

    /// <summary>A native class: its own instance fields, in declaration order, and its base if the program declares it.</summary>
    public ClassDef? Class(TypeDeclarationSyntax c)
    {
        var symbol = model.GetDeclaredSymbol(c)!;
        if (symbol.IsStatic) return null;   // no instances: its static methods are functions
        if (!IsFirstPart(symbol, c)) return null;   // a partial class is defined once, by its first part
        // A .NET interface that is not native (IConvertible) is left out of the
        // native class, as a core type's are: its explicit implementations are not lowered, and a conversion to it is
        // refused where it is made (TO-DO "M7: Non-Generic Enumerators").
        // Every native class derives from the core's System.Object, whose VMT starts with its virtual methods.
        string? baseName = NativeCore.ObjectName;
        ImmutableArray<HType> baseArguments = [];
        if (symbol.BaseType is { SpecialType: not SpecialType.System_Object } b)
        {
            if (!IsNativeClass(b)) return Fail<ClassDef?>(c, $"a class deriving from '{b.ToDisplayString()}'", null);
            if ((HasNativeCounted(symbol) || MarkedCounted(symbol)) && !IsCountedClass(b))
                return Fail<ClassDef?>(c, $"a [NativeCounted] class '{symbol.ToDisplayString()}' deriving from the uncounted class '{b.ToDisplayString()}'", null);
            baseName = ClassName(b);
            baseArguments = TypeArgumentsOf(b, c);
        }
        // A field-like event's delegate is a field of its name (TO-DO "M6: Expressions II"); a primary constructor's parameter
        // its members use, a field it is captured in (TO-DO "M6: Binder: Refusals IV").
        var fields = symbol.GetMembers().OfType<IFieldSymbol>()
            .Where(f => !f.IsStatic && !f.IsConst && (!f.IsImplicitlyDeclared || f.AssociatedSymbol is IPropertySymbol))
            .Select(f => new Field(f.Name, Type(f.Type, c)))
            .Concat(symbol.GetMembers().OfType<IEventSymbol>().Where(ev => !ev.IsStatic && !ev.IsAbstract && IsFieldLike(ev)).Select(ev => new Field(ev.Name, Type(ev.Type, c))))
            .Concat(CapturedPrimaryParameters(symbol).Select(p => new Field(PrimaryField(p), Type(p.Type, c))))
            .ToImmutableArray();
        // Each method of each native interface the class implements, its bases' included, and the method that
        // implements it by C#'s rules (Roslyn's FindImplementationForInterfaceMember). Interfaces that only .NET's
        // view of a core class implements (ISerializable on Exception) are not part of the native class.
        var implementations = ImmutableArray.CreateBuilder<Implementation>();
        foreach (var i in symbol.AllInterfaces.Where(i => ImplementsNatively(symbol, i)))
            foreach (var method in InterfaceMethods(i))
            {
                if (symbol.FindImplementationForInterfaceMember(method) is not IMethodSymbol implementation || !InProgram(implementation))
                    return Fail<ClassDef?>(c, $"an implementation of '{method.ToDisplayString()}' outside the program", null);
                // One that a class of another language's unit implements, in a view generated from its declarations: its code's, which
                // the join gives the class ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.8).
                if (CSharpFrontend.InDeclaredView(implementation)) continue;
                // COM calls a class's COM method with the native signature, which only [PreserveSig] keeps (Com.cs).
                if (IsComInterface(i) && !PreservesSignature(method))
                    return Fail<ClassDef?>(c, $"a class's implementation of the COM method '{method.ToDisplayString()}' without [PreserveSig]", null);
                var function = implementation.ContainingType.TypeKind == TypeKind.Interface ? DefaultAdapter(symbol, i, method, implementation, c) : CSharpFrontend.NameOf(implementation);
                implementations.Add(new Implementation(SlotName(i, method), function) { InterfaceTypeArguments = TypeArgumentsOf(i, c) });
            }
        foreach (var i in symbol.AllInterfaces.Where(i => ImplementsNatively(symbol, i)))
            if (!GenericImplementations(symbol, i, implementations, c)) return null;
        foreach (var i in symbol.AllInterfaces.Where(i => ImplementsNatively(symbol, i))) StaticImplementations(symbol, i, implementations, c);
        // The COM interfaces it implements are each listed, its C# bases' too, which the HNIR interfaces do not extend (Com.cs); not
        // those its base class implements, whose objects' fields it has.
        var listed = symbol.Interfaces.Where(i => !i.IsGenericType && ImplementsNatively(symbol, i))
            .Concat(symbol.AllInterfaces.Where(i => IsComInterface(i) && !symbol.Interfaces.Contains(i, SymbolEqualityComparer.Default)
                && !(symbol.BaseType?.AllInterfaces.Contains(i, SymbolEqualityComparer.Default) ?? false)));
        return _failed ? null : new ClassDef(ClassName(symbol), baseName, fields, [.. listed.Select(i => ClassName(i))])
        {
            ConstructedInterfaces = [.. symbol.Interfaces.Where(i => i.IsGenericType && ImplementsNatively(symbol, i)).Select(i => (InterfaceType)Type(i, c))],
            RuntimeName = RuntimeName(symbol),
            Span = At(c),
            Implementations = implementations.ToImmutable(),
            TypeParameters = TypeParametersOf(AllTypeParameters(symbol), c),
            BaseTypeArguments = baseArguments,
            Counted = IsCountedClass(symbol),
            // A sealed class's type tests compare its descriptor once (TO-DO "Native C#: A Sealed Class's Type Test as One Comparison").
            Sealed = symbol.IsSealed,
            OwnConstructors = OwnConstructorsOf(symbol, c),
        };
    }

    /// <summary>
    /// The functions by which a class or a struct implements an interface's static abstract and virtual members (TO-DO
    /// "Native C#: Generic Math"), which a static constrained call on it calls: its own static methods, operators and
    /// accessors, by C#'s rules. A static virtual member it does not implement has none: the interface's own body is called.
    /// </summary>
    void StaticImplementations(INamedTypeSymbol symbol, INamedTypeSymbol i, ImmutableArray<Implementation>.Builder implementations, SyntaxNode at)
    {
        foreach (var member in i.GetMembers().OfType<IMethodSymbol>())
        {
            if (!member.IsStatic || !(member.IsAbstract || member.IsVirtual)) continue;
            // A .NET interface's static member that the module does not define (a protected one, TryConvertFromChecked, or one
            // whose signature has a type the core's statics lack) is called by nothing natively, so nothing implements it
            // (BigInteger's; TO-DO "Native C#: BigInteger's INumber<T> and .NET's Spans").
            if (!InProgram(member) && !NativeCore.DefinesStatic(member.OriginalDefinition)) continue;
            var implementation = symbol.FindImplementationForInterfaceMember(member) as IMethodSymbol;
            // A core struct's static method of the member's name whose signature is .NET's natively, the core's tuple where .NET's
            // has its own (BigInteger's DivRem), which C# does not take for the member (NativeCore.StaticValueMember).
            if (implementation is null or { ContainingType.TypeKind: TypeKind.Interface } && NativeCore.IsCore(symbol) && !InProgram(member)
                && NativeCore.StaticValueMember(symbol, member) is { } twin) implementation = twin;
            if (implementation is { ContainingType.TypeKind: TypeKind.Interface }) continue;
            if (implementation is null || !InProgram(implementation))
            {
                Fail<object?>(at, $"an implementation of '{member.ToDisplayString()}' outside the program", null);
                return;
            }
            implementations.Add(new Implementation(CSharpFrontend.NameOf(member), CSharpFrontend.NameOf(implementation)) { InterfaceTypeArguments = TypeArgumentsOf(i, at) });
        }
    }

    /// <summary>
    /// A struct of the program: its instance fields, auto-property backing fields among them, inline. A struct with
    /// counted fields (strings, arrays) is copied and released field by field, by the lifetime lowering's rules.
    /// </summary>
    public StructDef? Struct(TypeDeclarationSyntax s)
    {
        var symbol = model.GetDeclaredSymbol(s)!;
        if (!IsFirstPart(symbol, s)) return null;   // a partial struct is defined once, by its first part
        if (IsExplicitLayout(symbol) && Union(symbol) is null && InstanceFields(symbol).Count() > 1)
            return Fail<StructDef?>(s, "an explicit layout other than a union of primitive fields of one size at offset 0", null);
        // A layout's Pack below the struct's natural alignment, or Size above its natural size, which natively would be
        // ignored, changing its size and offsets (TO-DO "Native C#: What the Manuals Found"); one that changes nothing is as good as none.
        if (symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "System.Runtime.InteropServices.StructLayoutAttribute") is { } layout
            && NaturalLayout(symbol) is var (naturalSize, naturalAlignment)
            && layout.NamedArguments.Any(n => n.Key == "Pack" && n.Value.Value is int pack && pack > 0 && pack < naturalAlignment
                || n.Key == "Size" && n.Value.Value is int size && size > naturalSize))
            return Fail<StructDef?>(s, "a struct layout's Pack or Size that changes its layout", null);
        // A .NET interface that is not native is left out, as for a class; a union's fields after its first share its storage.
        var fields = InstanceFields(symbol).Where(f => UnionStorage(f) is null).Select(f => new Field(f.Name, FieldType(f, s))).ToImmutableArray();
        // The method that implements each method of each native interface the struct implements, and each of object's
        // virtual methods it overrides: a constrained call on the struct calls it on the struct's place.
        var implementations = ImmutableArray.CreateBuilder<Implementation>();
        // A COM object's table is in a class's object; a struct's box has none (Com.cs).
        if (symbol.AllInterfaces.FirstOrDefault(IsComInterface) is { } comInterface)
            return Fail<StructDef?>(s, $"a struct implementing the COM interface '{comInterface.ToDisplayString()}'", null);
        foreach (var i in symbol.AllInterfaces.Where(i => ImplementsNatively(symbol, i)))
            foreach (var method in InterfaceMethods(i))
            {
                if (symbol.FindImplementationForInterfaceMember(method) is not IMethodSymbol implementation || !InProgram(implementation))
                    return Fail<StructDef?>(s, $"an implementation of '{method.ToDisplayString()}' outside the program", null);
                // A default interface member works on a box of the struct, which C# makes for the call: not yet natively.
                if (implementation.ContainingType.TypeKind == TypeKind.Interface)
                    return Fail<StructDef?>(s, $"a struct without its own implementation of the default member '{method.ToDisplayString()}'", null);
                implementations.Add(new Implementation(SlotName(i, method), CSharpFrontend.NameOf(implementation)) { InterfaceTypeArguments = TypeArgumentsOf(i, s) });
            }
        foreach (var i in symbol.AllInterfaces.Where(i => ImplementsNatively(symbol, i)))
            if (!GenericImplementations(symbol, i, implementations, s)) return null;
        foreach (var i in symbol.AllInterfaces.Where(i => ImplementsNatively(symbol, i))) StaticImplementations(symbol, i, implementations, s);
        // An extern override (the core's, declared for binding) is left out, as its function is.
        foreach (var method in symbol.GetMembers().OfType<IMethodSymbol>())
            if (!method.IsExtern && NativeCore.ObjectMethodOf(method) is { } overridden)
                implementations.Add(new Implementation(CSharpFrontend.NameOf(overridden), CSharpFrontend.NameOf(method)));
        // Equals and GetHashCode as .NET's ValueType has them where the struct overrides neither and .NET compares more
        // than its bits: its boxes compare field by field (TO-DO "M6: Binder: Objects II"); and where .NET compares its bits
        // but they are more than a constrained call compares in place (BitFields), in memory, its bytes where it has no
        // padding (TO-DO "Native C#: The Equality of Structs of Thousands of Fields").
        if (!symbol.IsRefLikeType && !Overrides(symbol, "Equals") && !Overrides(symbol, "GetHashCode"))
        {
            if (!BitComparable(symbol)) implementations.AddRange(ValueTypeEquality(symbol, fields, bits: false, s));
            else if (BitFields(symbol) > LargeStructFields) implementations.AddRange(ValueTypeEquality(symbol, fields, bits: TightlyPacked(symbol), s));
        }
        // A rectangular array's struct carries its object, Self, which a type argument's value of it is wherever it becomes an object (TO-DO
        // "Native C#: Rectangular Arrays as Values of Type Parameters"), with FromObject and IsObject as its object's cast and test.
        var rectangular = NativeCore.IsRectangularStruct(symbol);
        string? ObjectFunction(string name) => rectangular ? CSharpFrontend.NameOf(symbol.GetMembers(name).OfType<IMethodSymbol>().Single()) : null;
        return _failed ? null : new StructDef(ClassName(symbol), fields)
        {
            Span = At(s),
            RuntimeName = RuntimeName(symbol),
            ObjectField = rectangular ? "Self" : null,
            ObjectCast = ObjectFunction("FromObject"),
            ObjectTest = ObjectFunction("IsObject"),
            TypeParameters = TypeParametersOf(AllTypeParameters(symbol), s),
            // All its native interfaces, its interfaces' bases among them, as its implementations are (IDisposable's Dispose
            // of a struct enumerator, which the core's IEnumerator<T> flattens rather than takes as a base).
            Interfaces = [.. symbol.AllInterfaces.Where(i => !i.IsGenericType && ImplementsNatively(symbol, i)).Select(i => ClassName(i))],
            ConstructedInterfaces = [.. symbol.AllInterfaces.Where(i => i.IsGenericType && ImplementsNatively(symbol, i)).Select(i => (InterfaceType)Type(i, s))],
            Implementations = implementations.ToImmutable(),
        };
    }

    /// <summary>The fields beyond which a struct's ValueType equality is a large struct's (ValueTypeEquality).</summary>
    const int LargeStructFields = 32;

    /// <summary>The fields of one type in a row that a large struct's Equals compares by a loop (ValueTypeEquality), as the backend counts them (FieldsLooped).</summary>
    const int FieldsLooped = 4;

    /// <summary>
    /// A struct's Equals and GetHashCode as .NET's ValueType gives them to a struct of more than bits (TO-DO "M6: Binder: Objects II"):
    /// an object equals it when it is a box of the struct whose fields equal its own, each by its own Equals
    /// (NativeCore.Equality.Same; a nullable field as Nullable&lt;T&gt;.Equals compares it); the hash is its first field's (.NET's
    /// mixes in more, which differs by run anyway). Its boxes' VMT calls them (StructBoxThunk). A struct of more than
    /// LargeStructFields fields (TO-DO "Native C#: The Equality of Structs of Thousands of Fields") compares them one statement
    /// after another, in their order, returning false at the first difference, and each group of fields whose types repeat at
    /// least FieldsLooped times in a row (Repeated: a run of fields of one type, or a pattern such as a string, an int and a
    /// double) by a loop over the groups, whose places lie a stride apart, as the backend counts a large struct's references in
    /// memory: thousands of comparisons in one expression kept LLVM's -O2 busy for minutes, and the code no longer grows with
    /// the fields. With <paramref name="bits"/>, for a large struct .NET compares by its bits (BitComparable and TightlyPacked),
    /// Equals compares its bytes, eight at a time, as .NET's does, and the hash mixes them all, as its boxes' hash did before
    /// it had one (the backend's StructBitwise).
    /// </summary>
    IEnumerable<Implementation> ValueTypeEquality(INamedTypeSymbol symbol, ImmutableArray<Field> fields, bool bits, SyntaxNode at)
    {
        var name = ClassName(symbol);
        var self = (StructType)Type(symbol, at);
        var receiver = new Parameter(This, self) { ByRef = true };
        var span = At(at);
        Expr Of(Expr instance, Field f) => new FieldRef(instance, name, f.Name) { Span = span };
        var root = model.Compilation.GetSpecialType(SpecialType.System_Object).GetMembers().OfType<IMethodSymbol>().Where(NativeCore.IsObjectMethod).ToList();
        var same = model.Compilation.GetTypeByMetadataName("NativeCore.Equality")!.GetMembers("Same").OfType<IMethodSymbol>().First();
        var hash = model.Compilation.GetTypeByMetadataName("NativeCore.Equality")!.GetMembers("Hash").OfType<IMethodSymbol>().First();
        var other = new LocalRef("$other") { Span = span };
        var obj = new ParamRef("obj") { Span = span };
        Expr Same(Expr x, Expr y, HType type) => new Call(CSharpFrontend.NameOf(same), [x, y]) { Span = span, TypeArguments = [type] };
        // Two values of a field's type compared: a nullable as Nullable<T>.Equals compares it, both without a value, or both with equal values.
        Expr FieldEqual(Func<Expr> mine, Func<Expr> theirs, HType type) => type is NullableType nullable
            ? new Conditional(new HasValue(mine()) { Span = span },
                new Binary(BinaryOp.LogicalAnd, new HasValue(theirs()) { Span = span },
                    Same(new ValueOf(mine(), false) { Span = span }, new ValueOf(theirs(), false) { Span = span }, nullable.Value)) { Span = span },
                new Unary(UnaryOp.Not, new HasValue(theirs()) { Span = span }) { Span = span }) { Span = span }
            : Same(mine(), theirs(), type);
        var equalsLocals = new List<Local> { new(other.Name, self) };
        var compared = new List<Stmt>
        {
            new If(new Unary(UnaryOp.Not, new TypeTest(obj, self) { Span = span }) { Span = span }, H.Block.Of(new H.Return(new Const(false, HType.Bool))), null) { Span = span },
            new Assign(other, new Unbox(obj, self) { Span = span }) { Span = span },
        };
        var hashLocals = new List<Local>();
        var hashing = new List<Stmt>();
        Expr hashed = fields.IsEmpty ? new Const(0, HType.I32)
            : fields[0].Type is NullableType first ? new Conditional(new HasValue(Of(new ParamRef(This), fields[0])) { Span = span },
                new Call(CSharpFrontend.NameOf(hash), [new ValueOf(Of(new ParamRef(This), fields[0]), false) { Span = span }]) { Span = span, TypeArguments = [first.Value] }, new Const(0, HType.I32)) { Span = span }
            : new Call(CSharpFrontend.NameOf(hash), [Of(new ParamRef(This), fields[0])]) { Span = span, TypeArguments = [fields[0].Type] };
        if (!bits && fields.Length <= LargeStructFields)
        {
            Expr equal = new Const(true, HType.Bool);
            foreach (var f in fields)
                equal = new Binary(BinaryOp.LogicalAnd, equal, FieldEqual(() => Of(new ParamRef(This), f), () => Of(other, f), f.Type)) { Span = span };
            compared.Add(new H.Return(equal) { Span = span });
        }
        else
        {
            // A large struct's: statements that return false at the first difference, loops through pointers to its places.
            var index = new LocalRef("$i") { Span = span };
            Stmt Unless(Expr equal) => new If(new Unary(UnaryOp.Not, equal) { Span = span }, H.Block.Of(new H.Return(new Const(false, HType.Bool)) { Span = span }), null) { Span = span };
            Stmt From(Expr start) => new Assign(index, start) { Span = span };
            Stmt Loop(Expr end, params Stmt[] body) => new While(new Binary(BinaryOp.Lt, index, end) { Span = span }, H.Block.Of(body))
                { Span = span, Step = H.Block.Of(new Assign(index, new Binary(BinaryOp.Add, index, new Const(1L, HType.I64)) { Span = span }) { Span = span }) };
            Expr Element(LocalRef pointer) => new Deref(new Binary(BinaryOp.Add, pointer, index) { Span = span }) { Span = span };
            LocalRef Pointer(List<Local> locals, List<Stmt> statements, string local, HType element, Expr place)
            {
                var pointer = new PointerType(element);
                locals.Add(new Local(local, pointer));
                statements.Add(new Assign(new LocalRef(local) { Span = span }, new H.Convert(new AddressOf(place) { Span = span }, pointer) { Span = span }) { Span = span });
                return new LocalRef(local) { Span = span };
            }
            equalsLocals.Add(new Local(index.Name, HType.I64));
            if (bits)
            {
                // Its bytes, eight at a time, then the rest one by one, as .NET compares a struct of bits.
                var size = new H.Convert(new SizeOf(self) { Span = span }, HType.I64) { Span = span };
                var words = new Binary(BinaryOp.Div, size, new Const(8L, HType.I64)) { Span = span };
                var (mine, theirs) = (Pointer(equalsLocals, compared, "$mine", HType.I64, new ParamRef(This) { Span = span }), Pointer(equalsLocals, compared, "$theirs", HType.I64, other));
                compared.Add(From(new Const(0L, HType.I64)));
                compared.Add(Loop(words, Unless(new Binary(BinaryOp.Eq, Element(mine), Element(theirs)) { Span = span })));
                var (mineBytes, theirBytes) = (Pointer(equalsLocals, compared, "$mineBytes", HType.U8, new ParamRef(This) { Span = span }), Pointer(equalsLocals, compared, "$theirBytes", HType.U8, other));
                compared.Add(From(new Binary(BinaryOp.Mul, words, new Const(8L, HType.I64)) { Span = span }));
                compared.Add(Loop(size, Unless(new Binary(BinaryOp.Eq, Element(mineBytes), Element(theirBytes)) { Span = span })));
                // The hash of every byte, h * 31 + b from 0.
                var mixed = new LocalRef("$hash") { Span = span };
                hashLocals.AddRange([new Local(index.Name, HType.I64), new Local(mixed.Name, HType.I32)]);
                var bytes = Pointer(hashLocals, hashing, "$bytes", HType.U8, new ParamRef(This) { Span = span });
                hashing.Add(new Assign(mixed, new Const(0, HType.I32)) { Span = span });
                hashing.Add(From(new Const(0L, HType.I64)));
                hashing.Add(Loop(size, new Assign(mixed, new Binary(BinaryOp.Add, new Binary(BinaryOp.Mul, mixed, new Const(31, HType.I32)) { Span = span },
                    new H.Convert(Element(bytes), HType.I32) { Span = span }) { Span = span }) { Span = span }));
                hashed = mixed;
            }
            else
            {
                // Each group of fields whose types repeat FieldsLooped times or more in a row (Repeated; a run of one type among
                // them) by a loop over the groups, whose places lie a stride apart; any other field by itself. Each is read where
                // it is: a counted field read as a value is retained until the function returns, and each return releases them all.
                var symbols = InstanceFields(symbol).Where(f => UnionStorage(f) is null).ToList();
                Expr Bytes(Expr place) => new H.Convert(new AddressOf(place) { Span = span }, new PointerType(HType.U8)) { Span = span };
                for (int k = 0; k < fields.Length;)
                {
                    var (period, times) = Repeated(fields, symbols, k);
                    if (times < FieldsLooped)
                    {
                        var f = fields[k++];
                        compared.Add(Unless(f.Type is FixedBufferType ? FieldEqual(() => Of(new ParamRef(This), f), () => Of(other, f), f.Type)
                            : FieldEqual(() => new Deref(new AddressOf(Of(new ParamRef(This), f)) { Span = span }) { Span = span },
                                () => new Deref(new AddressOf(Of(other, f)) { Span = span }) { Span = span }, f.Type)));
                        continue;
                    }
                    // The stride, from the group's first field to the next group's; each field of the i-th group that far times i from the first group's.
                    var stride = new LocalRef($"$stride{k}") { Span = span };
                    equalsLocals.Add(new Local(stride.Name, HType.I64));
                    compared.Add(new Assign(stride, new Binary(BinaryOp.Sub, Bytes(Of(new ParamRef(This), fields[k + period])), Bytes(Of(new ParamRef(This), fields[k]))) { Span = span }) { Span = span });
                    Expr Member(Expr instance, Field f) => new Deref(new H.Convert(new Binary(BinaryOp.Add, Bytes(Of(instance, f)),
                        new Binary(BinaryOp.Mul, index, stride) { Span = span }) { Span = span }, new PointerType(f.Type)) { Span = span }) { Span = span };
                    compared.Add(From(new Const(0L, HType.I64)));
                    compared.Add(Loop(new Const((long)times, HType.I64),
                        [.. fields.Skip(k).Take(period).Select(f => Unless(FieldEqual(() => Member(new ParamRef(This), f), () => Member(other, f), f.Type)))]));
                    k += period * times;
                }
            }
            compared.Add(new H.Return(new Const(true, HType.Bool)) { Span = span });
        }
        var equals = new Function($"{name}.$ValueTypeEquals(object)", FunctionKind.Instance, name, [receiver, new Parameter("obj", HType.Object)], HType.Bool,
            [.. equalsLocals], new H.Block([.. compared])) { Span = span };
        var hashCode = new Function($"{name}.$ValueTypeGetHashCode()", FunctionKind.Instance, name, [receiver], HType.I32, [.. hashLocals],
            new H.Block([.. hashing, new H.Return(hashed) { Span = span }])) { Span = span };
        LiftedFunctions.AddRange([equals, hashCode]);
        return [new Implementation(CSharpFrontend.NameOf(root.First(m => m.Name == "Equals")), equals.Name),
            new Implementation(CSharpFrontend.NameOf(root.First(m => m.Name == "GetHashCode")), hashCode.Name)];
    }

    HashSet<INamedTypeSymbol> CloneRoots() => s_cloneRoots.GetValue(model.Compilation, compilation =>
    {
        var roots = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var tree in compilation.SyntaxTrees)
        {
            if (!tree.GetText().ToString().Contains("MemberwiseClone", StringComparison.Ordinal)) continue;
            var treeModel = compilation.GetSemanticModel(tree);
            // Only an invocation that names MemberwiseClone is bound: binding each invocation of a tree that mentions it bound
            // the whole tree, a seventh of a module's lowering natively (TO-DO "Self-Hosting: The C# Frontend's Lowering and
            // the Core Natively at Speed").
            foreach (var invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
                if (NamesMemberwiseClone(invocation)
                    && treeModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol { Name: "MemberwiseClone", ContainingType.SpecialType: SpecialType.System_Object }
                    && treeModel.GetEnclosingSymbol(invocation.SpanStart)?.ContainingType is { TypeKind: TypeKind.Class } caller)
                    roots.Add(caller.OriginalDefinition);
        }
        return roots;
    });

    /// <summary>
    /// Whether an invocation may call MemberwiseClone: its method's name, which `M()`, `x.M()` and `x?.M()` write last, is
    /// MemberwiseClone; for another form of the invoked expression, whether its text has the name.
    /// </summary>
    static bool NamesMemberwiseClone(InvocationExpressionSyntax invocation) => invocation.Expression switch
    {
        SimpleNameSyntax name => name.Identifier.ValueText == "MemberwiseClone",
        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText == "MemberwiseClone",
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText == "MemberwiseClone",
        var other => other.ToString().Contains("MemberwiseClone", StringComparison.Ordinal),
    };

    /// <summary>The outermost class on a class's chain whose code calls MemberwiseClone; null for none.</summary>
    INamedTypeSymbol? CloneRootOf(INamedTypeSymbol type)
    {
        INamedTypeSymbol? root = null;
        for (var t = type; t is not null; t = t.BaseType)
            if (CloneRoots().Contains(t.OriginalDefinition)) root = t.OriginalDefinition;
        return root;
    }

    static string CopyName(INamedTypeSymbol type) => ClassName(type) + ".$MemberwiseClone()";

    /// <summary>
    /// A class's $MemberwiseClone, where it derives from a class that calls MemberwiseClone: a copy of its object as an
    /// object of itself (CopyOf), the virtual at the outermost such class and its override below it.
    /// </summary>
    public Function? MemberwiseCopy(ClassDeclarationSyntax c)
    {
        var symbol = model.GetDeclaredSymbol(c)!;
        if (!IsFirstPart(symbol, c) || CloneRootOf(symbol) is not { } root) return null;
        var self = (ClassType)Type(symbol, c);
        var copy = new CopyOf(new ParamRef(This) { Span = At(c) }, ClassName(symbol)) { Span = At(c), TypeArguments = self.TypeArguments };
        return new Function(CopyName(symbol), FunctionKind.Virtual, ClassName(symbol), [new Parameter(This, self)], HType.Object, [],
            H.Block.Of(new H.Return(new H.Convert(copy, HType.Object) { Span = At(c) }) { Span = At(c) }))
        {
            Span = At(c),
            Overrides = SymbolEqualityComparer.Default.Equals(root, symbol.OriginalDefinition) ? null : CopyName(root),
        };
    }

    /// <summary>The HNIR names of the counted interfaces of the compilation (CountedInterfaces).</summary>
    internal static HashSet<string> CountedInterfaceNames(Compilation compilation) =>
        new(CountedInterfaces(compilation).Select(i => ClassName((ITypeSymbol)i)), StringComparer.Ordinal);

    /// <summary>
    /// The method that implements a generic method of an interface, not generic itself, for every type of the program
    /// that implements the interface (TO-DO "Self-Hosting: The Gaps"): a virtual or abstract method of the one class, not
    /// generic, whose base does not implement the interface and from which every other implementing type derives
    /// without listing the interface again. Null where there is no such class, or a struct implements the interface.
    /// </summary>
    IMethodSymbol? InterfaceRoot(IMethodSymbol interfaceMethod)
    {
        var roots = s_interfaceRoots.GetValue(model.Compilation, _ => new(SymbolEqualityComparer.Default));
        lock (roots)
        {
            if (roots.TryGetValue(interfaceMethod, out var known)) return known;
            var owner = interfaceMethod.ContainingType;
            bool Implements(INamedTypeSymbol t) => t.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, owner));
            IMethodSymbol? found = null;
            var single = !owner.IsGenericType;
            foreach (var type in model.Compilation.GetSymbolsWithName(_ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>())
            {
                if (!single) break;
                if (type.TypeKind == TypeKind.Interface || !Implements(type)) continue;
                if (type.TypeKind != TypeKind.Class) single = false;
                else if (type.BaseType is { } baseType && Implements(baseType)) single = !type.Interfaces.Any(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, owner));
                else if (found is not null || type.IsGenericType) single = false;
                else
                {
                    var member = type.AllInterfaces.First(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, owner)).GetMembers(interfaceMethod.Name)
                        .OfType<IMethodSymbol>().First(m => SymbolEqualityComparer.Default.Equals(m.OriginalDefinition, interfaceMethod));
                    // An interface's default body is no class's method (TO-DO "Native C#: Default Bodies of Generic Interface Methods").
                    if (type.FindImplementationForInterfaceMember(member) is IMethodSymbol { MethodKind: MethodKind.Ordinary, ContainingType: { IsGenericType: false, TypeKind: not TypeKind.Interface } } implementation
                        && (implementation.IsVirtual || implementation.IsAbstract || implementation.IsOverride)) found = implementation;
                    else single = false;
                }
            }
            return roots[interfaceMethod] = single ? found : null;
        }
    }

    /// <summary>
    /// The interfaces the compilation's structs and counted classes implement, their own and their bases, as definitions:
    /// a reference to one may hold a struct's box or a counted class's object, which it retains.
    /// </summary>
    static HashSet<ISymbol> CountedInterfaces(Compilation compilation) => s_countedInterfaces.GetValue(compilation, c =>
        [.. c.GetSymbolsWithName(_ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>().Where(t => t.TypeKind == TypeKind.Struct || IsCountedClass(t))
            .SelectMany(t => t.AllInterfaces).Select(i => (ISymbol)i.OriginalDefinition).Distinct(SymbolEqualityComparer.Default)]);

    /// <summary>
    /// A counted class (TO-DO "Async and Await", the user's answer (b) to question 1): .NET's Task, which tasks derive from, and what derives from it. Its objects
    /// are counted as strings are, never freed by the program: a task is shared by its awaiters, continuations and threads. And a class of the core marked
    /// counted, and what derives from it (NativeCore.CountedAttribute; TO-DO "Native C#: LINQ's Other Stages Freed"): LINQ's stages, freed with their last reference.
    /// </summary>
    internal static bool IsCountedClass(ITypeSymbol? type)
    {
        for (var t = type as INamedTypeSymbol; t is { TypeKind: TypeKind.Class }; t = t.BaseType)
            if (t is { Name: "Task", Arity: 0, ContainingNamespace: { Name: "Tasks", ContainingNamespace: { Name: "Threading", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } } }
                || !t.IsStatic && (MarkedCounted(t.OriginalDefinition) || HasNativeCounted(t.OriginalDefinition)))
                return true;
        return false;
    }

    /// <summary>Whether a class carries the public [System.NativeCounted] attribute (gui-framework-v1.md, Prereq P1).</summary>
    static bool HasNativeCounted(INamedTypeSymbol symbol) =>
        symbol.GetAttributes().Any(a => a.AttributeClass is { Name: "NativeCountedAttribute", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } });

    /// <summary>
    /// Whether an iterator's class is counted (TO-DO "Native C#: LINQ's Other Stages Freed"): one of the core whose method, or the type that declares it, is marked
    /// counted (NativeCore.CountedAttribute on LINQ's static classes), or one of a counted class's. Its objects, the sequence and each enumerator its
    /// GetEnumerator makes, are then freed with their last reference, as a struct's box is.
    /// </summary>
    internal static bool IsCountedIterator(IMethodSymbol method) =>
        MarkedCounted(method.OriginalDefinition) || method.ContainingType is { } type && (MarkedCounted(type.OriginalDefinition) || IsCountedClass(type));

    /// <summary>Whether a type or a method of the core's source has the core's NativeCore.CountedAttribute, which a program's cannot use.</summary>
    static bool MarkedCounted(ISymbol symbol) =>
        NativeCore.IsCore(symbol) && symbol.GetAttributes().Any(a => a.AttributeClass is { Name: "CountedAttribute", ContainingNamespace: { Name: "NativeCore", ContainingNamespace.IsGlobalNamespace: true } });

    /// <summary>
    /// Whether a system library's function the core's source declares has the core's NativeCore.NeverCallsBackAttribute (TO-DO "Native C#:
    /// Imports That Never Call Back, for Borrowed Arguments"): it never calls the program back on the calling thread. A program's own
    /// declarations, its [DllImport] and [LibraryImport] ones, are never so marked, whatever attributes they carry.
    /// </summary>
    static bool MarkedNeverCallsBack(IMethodSymbol symbol) =>
        NativeCore.IsCore(symbol) && symbol.GetAttributes().Any(a => a.AttributeClass is { Name: "NeverCallsBackAttribute", ContainingNamespace: { Name: "NativeCore", ContainingNamespace.IsGlobalNamespace: true } });

    /// <summary>A struct's instance fields, auto-properties' backing fields among them, in declaration order.</summary>
    static IEnumerable<IFieldSymbol> InstanceFields(INamedTypeSymbol type) => type.GetMembers().OfType<IFieldSymbol>()
        .Where(f => !f.IsStatic && !f.IsConst && (!f.IsImplicitlyDeclared || f.AssociatedSymbol is IPropertySymbol));

    /// <summary>
    /// A struct's natural size and alignment, as C# lays it out (sequentially, or all at offset 0 for an explicit layout,
    /// a union's), where its fields are primitives, enums, pointers and such structs; null for another type.
    /// </summary>
    static (int Size, int Alignment)? NaturalLayout(ITypeSymbol type)
    {
        if (type is IPointerTypeSymbol) return (8, 8);
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying }) return NaturalLayout(underlying);
        if (Distinct(type) is { } distinct) return (IntegerBytes(distinct), IntegerBytes(distinct));
        var primitive = type.SpecialType switch
        {
            SpecialType.System_Boolean or SpecialType.System_Byte or SpecialType.System_SByte => 1,
            SpecialType.System_Char or SpecialType.System_Int16 or SpecialType.System_UInt16 => 2,
            SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Single => 4,
            SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Double or SpecialType.System_IntPtr or SpecialType.System_UIntPtr => 8,
            _ => 0,
        };
        if (primitive > 0) return (primitive, primitive);
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Struct } structType) return null;
        var union = IsExplicitLayout(structType);
        int size = 0, alignment = 1;
        foreach (var field in InstanceFields(structType))
        {
            if (NaturalLayout(field.Type) is not var (fieldSize, fieldAlignment)) return null;
            size = union ? Math.Max(size, fieldSize) : (size + fieldAlignment - 1) / fieldAlignment * fieldAlignment + fieldSize;
            alignment = Math.Max(alignment, fieldAlignment);
        }
        return (Math.Max(1, (size + alignment - 1) / alignment * alignment), alignment);
    }

    /// <summary>Whether a struct has [StructLayout(LayoutKind.Explicit)].</summary>
    static bool IsExplicitLayout(INamedTypeSymbol type) => type.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.Runtime.InteropServices.StructLayoutAttribute"
        && a.ConstructorArguments is [{ Value: 2 }]);

    /// <summary>
    /// The fields of a union (TO-DO "Self-Hosting: Stage 1": Roslyn's RealParser reinterprets a float's bits through one): a
    /// struct of explicit layout whose instance fields, two or more, are all at offset 0 and all primitives of 32 or 64 bits
    /// of one size, which HNIR's BitCast reinterprets, not generic; null for any other struct. The first holds the storage.
    /// </summary>
    static ImmutableArray<IFieldSymbol>? Union(INamedTypeSymbol type) =>
        type.TypeKind != TypeKind.Struct ? null
            : s_unions.GetValue(type.OriginalDefinition, t => new System.Runtime.CompilerServices.StrongBox<ImmutableArray<IFieldSymbol>?>(UnionOf(t))).Value;

    static ImmutableArray<IFieldSymbol>? UnionOf(INamedTypeSymbol type)
    {
        if (type.IsGenericType || !IsExplicitLayout(type)) return null;
        var fields = InstanceFields(type).ToImmutableArray();
        static int? Offset(IFieldSymbol f) => f.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "System.Runtime.InteropServices.FieldOffsetAttribute")
            ?.ConstructorArguments is [{ Value: int offset }] ? offset : null;
        static int? Bits(ITypeSymbol t) => t.SpecialType switch
        {
            SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Single => 32,
            SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Double => 64,
            _ => null,
        };
        return fields.Length > 1 && fields.All(f => Offset(f) == 0 && Bits(f.Type) is not null && Bits(f.Type) == Bits(fields[0].Type)) ? fields : null;
    }

    /// <summary>The field of a union whose storage a later one of its fields shares (Union); null for any other field.</summary>
    static IFieldSymbol? UnionStorage(IFieldSymbol f) =>
        !f.IsStatic && f.ContainingType is { TypeKind: TypeKind.Struct } type && Union(type) is [var storage, ..] && !SymbolEqualityComparer.Default.Equals(storage, f.OriginalDefinition) ? storage : null;

    /// <summary>A field's HNIR name; a tuple element's is its ValueTuple field's (Item1 for `offset` in (int offset, int width)).</summary>
    static string FieldName(IFieldSymbol f) => (f.CorrespondingTupleField ?? f).Name;
}
