// The lowering's arrays (Lowering.cs): rectangular arrays, arrays as interfaces, and arrays made from other values.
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
    /// An array with its elements given (new T[] { … }, new[] { … }, { … } in a declaration, [ … ]): a new array in a
    /// temporary, each element stored in order, then the temporary, as one HNIR sequence.
    /// </summary>
    Expr ArrayOf(IArrayTypeSymbol type, IReadOnlyList<ExpressionSyntax> elements, SyntaxNode at)
    {
        var element = TypeArgument(type.ElementType, at);
        var temporary = $"$array{_temporaries++}";
        _locals.Add(new Local(temporary, new ArrayType(element)));
        _statementTemporaries.Add(_locals[^1]);
        var statements = new List<Stmt> { new Assign(new LocalRef(temporary), new NewArray(element, new Const(elements.Count, HType.I32))) { Span = At(at) } };
        for (int i = 0; i < elements.Count; i++)
            statements.Add(new Assign(new ArrayElement(new LocalRef(temporary), new Const(i, HType.I32)), Expr(elements[i])) { Span = At(elements[i]) });
        return new Sequence([.. statements], new LocalRef(temporary)) { Span = At(at) };
    }

    /// <summary>
    /// Enum.GetValues&lt;TEnum&gt;() of an enum (TO-DO "Self-Hosting: .NET Members II"): a new array of its members' values, an
    /// alias's too, in the order of their bits read as unsigned, as .NET's gives them; an array as ArrayOf makes one.
    /// </summary>
    Expr EnumValues(INamedTypeSymbol enumType, SyntaxNode at)
    {
        static ulong Bits(object value) => value switch
        {
            ulong u => u, long l => unchecked((ulong)l), uint u => u, int n => unchecked((ulong)n),
            ushort u => u, short n => unchecked((ulong)n), byte b => b, sbyte n => unchecked((ulong)n), _ => 0,
        };
        var element = TypeArgument(enumType, at);
        var value = new ArrayType(element).Value;
        var values = enumType.GetMembers().OfType<IFieldSymbol>().Where(f => f.HasConstantValue).Select(f => f.ConstantValue!).OrderBy(Bits).ToList();
        var temporary = $"$array{_temporaries++}";
        _locals.Add(new Local(temporary, new ArrayType(element)));
        _statementTemporaries.Add(_locals[^1]);
        var statements = new List<Stmt> { new Assign(new LocalRef(temporary), new NewArray(element, new Const(values.Count, HType.I32))) { Span = At(at) } };
        for (int i = 0; i < values.Count; i++)
            statements.Add(new Assign(new ArrayElement(new LocalRef(temporary), new Const(i, HType.I32)), new Const(ConstantOf(values[i], value), value)) { Span = At(at) });
        return new Sequence([.. statements], new LocalRef(temporary)) { Span = At(at) };
    }

    /// <summary>
    /// typeof(X).GetFields(flags) for an X the program defines (TO-DO "M9: Reflection and Attributes", the user's answer
    /// (a)): the fields the flags select (public or not; static, constants among them, or instance) in declaration order,
    /// each the core's RuntimeFieldInfo of its name, type, whether it is a constant or static, and a constant's value.
    /// </summary>
    Expr FieldsOf(ITypeSymbol? described, InvocationExpressionSyntax call)
    {
        const int Instance = 4, Static = 8, Public = 16, NonPublic = 32;
        int flags = Instance | Static | Public;
        if (call.ArgumentList.Arguments is [var given])
        {
            if (model.GetConstantValue(given.Expression) is not { HasValue: true, Value: int constant }) return Fail(call, "GetFields with flags known only at run time", new Const(null, HType.Null));
            flags = constant;
        }
        else if (call.ArgumentList.Arguments.Count > 0) return Fail(call, "this GetFields", new Const(null, HType.Null));
        if (described is not INamedTypeSymbol type || !InProgram(type)) return Fail(call, "GetFields of a type the program does not define", new Const(null, HType.Null));
        var fieldInfo = model.Compilation.GetTypeByMetadataName("NativeCore.RuntimeFieldInfo")!;
        IsNativeClass(fieldInfo);
        var element = new ClassType(ClassName(fieldInfo));
        var fields = type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsImplicitlyDeclared
            && ((f.DeclaredAccessibility == Accessibility.Public ? Public : NonPublic) & flags) != 0
            && ((f.IsStatic || f.IsConst ? Static : Instance) & flags) != 0).ToList();
        var array = $"$fields{_temporaries++}";
        _locals.Add(new Local(array, new ArrayType(element)));
        var statements = new List<Stmt> { new Assign(new LocalRef(array), new NewArray(element, new Const(fields.Count, HType.I32))) { Span = At(call) } };
        for (int i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            Expr value = !f.IsConst || f.ConstantValue is null ? new Const(null, HType.Null)
                : f.ConstantValue is string text ? new H.Convert(new Const(text, HType.String), HType.Object)
                : ToObject(new Const(ConstantOf(f.ConstantValue, Type(f.Type, call)), Type(f.Type, call)), f.Type, call);
            var fieldType = CoreCall("NativeCore.RuntimeType", "Of", call, [], new TypeName(TypeArgument(f.Type, call)) { Span = At(call) });
            var made = new New(ClassName(fieldInfo), CSharpFrontend.NameOf(fieldInfo.InstanceConstructors.Single()),
                [new Const(f.Name, HType.String), fieldType, new Const(f.IsConst, HType.Bool), new Const(f.IsStatic || f.IsConst, HType.Bool), value]) { Span = At(call) };
            statements.Add(new Assign(new ArrayElement(new LocalRef(array), new Const(i, HType.I32)), made) { Span = At(call) });
        }
        return new Sequence([.. statements], new LocalRef(array)) { Span = At(call) };
    }

    // ----- Rectangular arrays (TO-DO "M6: Multidimensional Arrays"; TO-DO "Native C#: Arrays of Rank 3 and More") -----

    /// <summary>
    /// The core struct a rectangular array is: a T[,], Array2D, its elements row by row in one array and its two lengths; one of
    /// rank 3 or more, ArrayND, its elements in .NET's order (the last index varying fastest) in one array and its lengths in another.
    /// </summary>
    INamedTypeSymbol RectangularOf(IArrayTypeSymbol rectangular) => rectangular.Rank == 2
        ? model.Compilation.GetTypeByMetadataName("NativeCore.Array2D`1")!.Construct(rectangular.ElementType)
        : model.Compilation.GetTypeByMetadataName("NativeCore.ArrayND`2")!.Construct(rectangular.ElementType, RankOf(rectangular));

    /// <summary>
    /// A rectangular array's rank as the core's type of it, ArrayND's second type argument (Rank3 for a T[,,]), so that a value of a type
    /// parameter that is the array knows its rank (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters").
    /// </summary>
    INamedTypeSymbol RankOf(IArrayTypeSymbol rectangular) => model.Compilation.GetTypeByMetadataName("NativeCore.Rank" + rectangular.Rank)!;

    /// <summary>A rectangular array that is a variable or a field: a place, which reading twice cannot change; else null.</summary>
    Expr? RectangularPlace(ExpressionSyntax e) => e switch
    {
        ParenthesizedExpressionSyntax p => RectangularPlace(p.Expression),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed => RectangularPlace(suppressed.Operand),
        IdentifierNameSyntax when model.GetSymbolInfo(e).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol => Expr(e),
        MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or IdentifierNameSyntax } m when model.GetSymbolInfo(m).Symbol is IFieldSymbol
            && (m.Expression is ThisExpressionSyntax || model.GetSymbolInfo(m.Expression).Symbol is ILocalSymbol or IParameterSymbol or INamedTypeSymbol) => Expr(e),
        _ => null,
    };

    /// <summary>
    /// a[i, j]: the element of a's items at the index Array2D.IndexOf checks, a place; null for other accesses. a[i, j, k] and
    /// more: at the index ArrayND.IndexOf gives dimension by dimension, every index evaluated before any is checked, as .NET's
    /// are, each that is not a constant or a variable held in a temporary first. An array that is not a variable or a field
    /// (an element of a jagged array of them) is copied once, the copy sharing its items, and the element is reached through
    /// its address, so that it is still a place (TO-DO "M6: Binder: Refusals V").
    /// </summary>
    Expr? RectangularElement(ExpressionSyntax e)
    {
        if (e is not ElementAccessExpressionSyntax { ArgumentList.Arguments: { Count: > 1 } arguments } access
            || arguments.Any(a => a.NameColon is not null || a.RefKindKeyword.RawKind != 0)
            || model.GetTypeInfo(access.Expression).Type is not IArrayTypeSymbol { Rank: > 1 } rectangular || rectangular.Rank != arguments.Count) return null;
        var structure = RectangularOf(rectangular);
        var items = structure.GetMembers("Items").OfType<IFieldSymbol>().Single();
        var indexOf = structure.GetMembers("IndexOf").OfType<IMethodSymbol>().Single();
        Expr Element(Expr place)
        {
            if (rectangular.Rank == 2)
                return new ArrayElement(new FieldRef(place, ClassName(items.ContainingType), FieldName(items)) { Span = At(e) },
                    CallOn(indexOf, place, false, [Expr(arguments[0].Expression), Expr(arguments[1].Expression)], e)) { Span = At(e) };
            var held = new List<Stmt>();
            var indices = new List<Expr>();
            foreach (var argument in arguments)
            {
                var value = Expr(argument.Expression);
                if (value is Const or LocalRef or ParamRef)
                {
                    indices.Add(value);
                    continue;
                }
                var temporary = new LocalRef(Temporary(model.Compilation.GetSpecialType(SpecialType.System_Int32), argument)) { Span = At(argument) };
                held.Add(new Assign(temporary, value) { Span = At(argument) });
                indices.Add(temporary);
            }
            Expr index = new Const(0, HType.I32);
            for (int d = 0; d < indices.Count; d++) index = CallOn(indexOf, place, false, [index, indices[d], new Const(d, HType.I32)], e);
            if (held.Count > 0) index = new Sequence([.. held], index) { Span = At(e) };
            return new ArrayElement(new FieldRef(place, ClassName(items.ContainingType), FieldName(items)) { Span = At(e) }, index) { Span = At(e) };
        }
        if (RectangularPlace(access.Expression) is { } place) return Element(place);
        var copy = new LocalRef(Temporary(rectangular, access.Expression)) { Span = At(e) };
        return new Deref(new Sequence([new Assign(copy, Expr(access.Expression)) { Span = At(e) }], new AddressOf(Element(copy)) { Span = At(e) }) { Span = At(e) }) { Span = At(e) };
    }

    /// <summary>A rectangular array's Length, Rank, GetLength and bounds: Array2D's or ArrayND's, on its place or on a copy.</summary>
    Expr RectangularMember(ExpressionSyntax owner, IArrayTypeSymbol rectangular, string name, ImmutableArray<Expr> arguments, SyntaxNode at)
    {
        var array2D = RectangularOf(rectangular);
        var member = array2D.GetMembers(name).OfType<IMethodSymbol>().Single();
        if (RectangularPlace(owner) is { } place) return CallOn(member, place, false, arguments, at);
        var copy = Temporary(array2D, at);
        return new Sequence([new Assign(new LocalRef(copy), Expr(owner)) { Span = At(at) }], CallOn(member, new LocalRef(copy), false, arguments, at)) { Span = At(at) };
    }

    /// <summary>
    /// new T[a, b], zeroed (Array2D.New), and an initializer's rows, their elements in one array (Array2D.Of); new T[a, b, c] and
    /// more (ArrayND.New), and an initializer's nested lists, their elements in one array in .NET's order (ArrayND.Of), the
    /// lengths in an array of their own (Lengths).
    /// </summary>
    Expr RectangularCreation(IArrayTypeSymbol rectangular, InitializerExpressionSyntax? initializer, ArrayRankSpecifierSyntax? sizes, SyntaxNode at)
    {
        var array2D = RectangularOf(rectangular);
        if (initializer is not null)
        {
            // Each dimension's length is its lists' count, which C# requires equal at each depth; an empty list's inner ones are 0.
            var elements = new List<ExpressionSyntax>();
            var lengths = new int[rectangular.Rank];
            bool Flatten(InitializerExpressionSyntax list, int depth)
            {
                lengths[depth] = list.Expressions.Count;
                if (depth == rectangular.Rank - 1)
                {
                    elements.AddRange(list.Expressions);
                    return true;
                }
                return list.Expressions.All(nested => nested is InitializerExpressionSyntax inner && Flatten(inner, depth + 1));
            }
            if (!Flatten(initializer, 0)) return Fail(at, "this rectangular array's initializer", new Const(null, HType.Null));
            var items = ArrayOf(model.Compilation.CreateArrayTypeSymbol(rectangular.ElementType), elements, at);
            var of = array2D.GetMembers("Of").OfType<IMethodSymbol>().Single();
            return rectangular.Rank == 2 ? CallOn(of, null, false, [items, new Const(lengths[0], HType.I32), new Const(lengths[1], HType.I32)], at)
                : CallOn(of, null, false, [items, Lengths([.. lengths.Select(n => (Expr)new Const(n, HType.I32))], at)], at);
        }
        if (sizes is { Sizes: var given } && given.Count == rectangular.Rank && !given.Any(s => s is OmittedArraySizeExpressionSyntax))
        {
            var make = array2D.GetMembers("New").OfType<IMethodSymbol>().Single();
            return rectangular.Rank == 2 ? CallOn(make, null, false, [Expr(given[0]), Expr(given[1])], at)
                : CallOn(make, null, false, [Lengths([.. given.Select(size => Expr(size))], at)], at);
        }
        return Fail(at, "this rectangular array creation", new Const(null, HType.Null));
    }

    /// <summary>A rectangular array's lengths as ArrayND takes them: an int[] of them, made as ArrayOf makes an array, in their order.</summary>
    Expr Lengths(IReadOnlyList<Expr> lengths, SyntaxNode at)
    {
        var temporary = $"$array{_temporaries++}";
        _locals.Add(new Local(temporary, new ArrayType(HType.I32)));
        _statementTemporaries.Add(_locals[^1]);
        var statements = new List<Stmt> { new Assign(new LocalRef(temporary), new NewArray(HType.I32, new Const(lengths.Count, HType.I32))) { Span = At(at) } };
        for (int i = 0; i < lengths.Count; i++) statements.Add(new Assign(new ArrayElement(new LocalRef(temporary), new Const(i, HType.I32)), lengths[i]) { Span = At(at) });
        return new Sequence([.. statements], new LocalRef(temporary)) { Span = At(at) };
    }

    /// <summary>
    /// A rectangular array as an object (TO-DO "Native C#: Rectangular Arrays as Objects"): Array2D's or ArrayND's Self, the one box of
    /// its elements and lengths that it made with them (NativeCore.RectangularArray), so that it is one object however often it is
    /// converted; read from its place, or from a copy of a value that is none. C#'s null array's is null.
    /// </summary>
    Expr RectangularObject(Expr value, IArrayTypeSymbol rectangular, SyntaxNode at)
    {
        var structure = ClassName(RectangularOf(rectangular));
        if (value is LocalRef or ParamRef or FieldRef) return new FieldRef(value, structure, "Self") { Span = At(at) };
        var copy = new LocalRef(Temporary(rectangular, at)) { Span = At(at) };
        return new Sequence([new Assign(copy, value) { Span = At(at) }], new FieldRef(copy, structure, "Self") { Span = At(at) }) { Span = At(at) };
    }

    /// <summary>
    /// An array as an interface arrays implement natively, as C#'s implicit conversion makes it: IEnumerable&lt;T&gt; or a collection
    /// interface of its element type, or of one identical to it but for its tuples' names (a (string, int)[] as an
    /// IEnumerable&lt;(TKey Key, TValue Value)&gt;; TO-DO "Native C#: LINQ's Other Operators"), the array itself with the table of arrays
    /// (enumerables draft, section 4); one of those of a base of its element type, the same array as an array of the base (C#'s
    /// covariance), then that array's interface (TO-DO "M6: The Binder Natively": a PortableExecutableReference[] as an
    /// IEnumerable&lt;MetadataReference&gt;); the non-generic IEnumerable (TO-DO "M6: Binder: Non-Generic Interfaces"), ICollection or IList
    /// (TO-DO "M6: Non-Generic Collections in the Core") or ICloneable (TO-DO "Native C#: Arrays' Last Gaps"), the array with the arrays'
    /// table of its element type; one of those of a type its elements convert to only with a change of representation (a Cat[] as an
    /// IEnumerable&lt;IAnimal&gt;, an IShape[][] as an IEnumerable&lt;object[]&gt;), through object, the same array, whose table for it the
    /// platform adapts (TO-DO "Native C#: Variance in Type Tests"), but not an array of rectangular arrays, natively the core's structs
    /// (TO-DO "Native C#: An Array Whose Elements Change Their Representation Converted as the Same Array"). Null for another interface.
    /// </summary>
    Expr? ArrayAsInterface(Expr value, IArrayTypeSymbol array, INamedTypeSymbol face, SyntaxNode at)
    {
        var sequence = face is { TypeArguments: [var element] } && NativeCore.IsArrayInterface(face) && IsNativeInterface(face) ? element : null;
        if (sequence is not null && model.Compilation.ClassifyCommonConversion(array.ElementType, sequence).IsIdentity)
            return new H.Convert(value, Type(face, at)) { Span = At(at) };
        if (sequence is not null && Covariant(array.ElementType, sequence))
            return new H.Convert(new H.Convert(value, Type(model.Compilation.CreateArrayTypeSymbol(sequence), at)) { Span = At(at) }, Type(face, at)) { Span = At(at) };
        if ((face.SpecialType == SpecialType.System_Collections_IEnumerable || face.ToDisplayString() is "System.Collections.ICollection" or "System.Collections.IList" or "System.ICloneable")
            && IsNativeInterface(face))
            return new H.Convert(value, Type(face, at)) { Span = At(at) };
        if (sequence is not null && array.ElementType.IsReferenceType && sequence.IsReferenceType
            && array.ElementType is not IArrayTypeSymbol { Rank: > 1 } && sequence is not IArrayTypeSymbol { Rank: > 1 }
            && model.Compilation.ClassifyConversion(array.ElementType, sequence) is { IsImplicit: true, IsReference: true })
            return new H.Convert(new H.Convert(value, HType.Object) { Span = At(at) }, Type(face, at)) { Span = At(at) };
        return null;
    }

    /// <summary>
    /// A value converted to a type that C# converts its type to implicitly by reference (or, a tuple's element, numerically), as Expr
    /// converts an expression, where the frontend converts it itself: an adapter's (VariantGroup's, ExtensionGroup's, VariantDelegate's:
    /// a delegate's argument as the method's parameter, the method's result as the delegate's), an extension method's receiver, a tuple's
    /// element. The value itself for the same type; a rectangular array as RectangularAs makes it (its object read from the value, a
    /// place or a temporary of the function being lowered); a one-dimensional array as an interface as ArrayAsInterface makes it; an
    /// array as another type only where it is that type's as it is (SameReference); another reference by Convert. Null where natively
    /// it would be another array, which C# shares (an array of a class's references as one of an interface's, an IShape[] as an
    /// object[], at any depth; TO-DO "Native C#: An Array Whose Elements Change Their Representation Converted as the Same Array"),
    /// and an array as an interface arrays do not implement natively: the caller refuses it.
    /// </summary>
    Expr? Adapted(Expr value, ITypeSymbol from, ITypeSymbol to, SyntaxNode at) =>
        Identical(from, to) ? value
        : from is IArrayTypeSymbol { Rank: > 1 } rectangular ? RectangularAs(value, rectangular, to, at)
        : from is IArrayTypeSymbol { Rank: 1 } array && to is INamedTypeSymbol { TypeKind: TypeKind.Interface } face ? ArrayAsInterface(value, array, face, at)
        : (from is IArrayTypeSymbol || to is IArrayTypeSymbol) && !SameReference(from, to) ? null
        : new H.Convert(value, Type(to, at)) { Span = At(at) };

    /// <summary>
    /// The type an adapter of a method converted to a delegate type (VariantGroup, ExtensionGroup, VariantDelegate) cannot give a value
    /// as natively (Adapted): a delegate's argument as the parameter of the method's after its first <paramref name="skip"/> (an
    /// extension method's receiver), or the method's result as the delegate's; null where it converts each.
    /// </summary>
    ITypeSymbol? Unadapted(IMethodSymbol invoke, IMethodSymbol method, SyntaxNode at, int skip = 0)
    {
        var place = new LocalRef("$value") { Span = At(at) };
        for (int i = 0; i < invoke.Parameters.Length; i++)
            if (invoke.Parameters[i].RefKind == RefKind.None && Adapted(place, invoke.Parameters[i].Type, method.Parameters[i + skip].Type, at) is null)
                return method.Parameters[i + skip].Type;
        return !invoke.ReturnsVoid && Adapted(place, method.ReturnType, invoke.ReturnType, at) is null ? invoke.ReturnType : null;
    }

    /// <summary>
    /// An adapter's body (VariantGroup's, ExtensionGroup's, VariantDelegate's) and its locals: the call, or its result returned as
    /// the delegate's type (Adapted), a rectangular array's held in the adapter's own local first, so that its object is read from a
    /// place of the adapter's. An adapter whose values Unadapted refuses is not made.
    /// </summary>
    (Stmt Body, ImmutableArray<Local> Locals) AdapterBody(Expr called, ITypeSymbol? result, ITypeSymbol? returned, SyntaxNode at)
    {
        if (result is null || returned is null) return (new ExprStmt(called) { Span = At(at) }, []);
        if (result is not IArrayTypeSymbol { Rank: > 1 } || Identical(result, returned)) return (new H.Return(Adapted(called, result, returned, at)!) { Span = At(at) }, []);
        var held = new LocalRef("$result") { Span = At(at) };
        return (H.Block.Of(new Assign(held, called) { Span = At(at) }, new H.Return(Adapted(held, result, returned, at)!) { Span = At(at) }),
            [new Local("$result", Type(result, at))]);
    }

    /// <summary>
    /// A rectangular array converted to object or System.Array (its object), to the non-generic IEnumerable, ICollection or IList (its
    /// object with the interface's table of its box), or to a rectangular array of the same rank of a base of its element type (C#'s
    /// covariance: the same object, as that array); null for another type.
    /// </summary>
    Expr? RectangularAs(Expr value, IArrayTypeSymbol rectangular, ITypeSymbol target, SyntaxNode at)
    {
        if (ObjectOrArray(target)) return RectangularObject(value, rectangular, at);
        // ICloneable as its object's too (TO-DO "Native C#: Arrays' Last Gaps").
        if ((target.SpecialType == SpecialType.System_Collections_IEnumerable || target.ToDisplayString() is "System.Collections.ICollection" or "System.Collections.IList" or "System.ICloneable")
            && IsNativeInterface(target))
            return new H.Convert(RectangularObject(value, rectangular, at), Type(target, at)) { Span = At(at) };
        // To a rectangular array of the rank whose element type converts to or from its own by reference, up (covariance) or down (a cast,
        // InvalidCastException for an array of another type at run time; TO-DO "Native C#: Arrays' Last Gaps"): its object cast back.
        if (target is IArrayTypeSymbol { Rank: > 1 } covariantTarget && covariantTarget.Rank == rectangular.Rank
            && (Covariant(rectangular.ElementType, covariantTarget.ElementType) || Covariant(covariantTarget.ElementType, rectangular.ElementType)))
            return RectangularFrom(RectangularObject(value, rectangular, at), model.Compilation.ObjectType, covariantTarget, "As", at);
        return null;
    }

    /// <summary>
    /// An object, an interface reference or a type parameter's value tested for System.Array (how "IsArray"), cast to it ("AsArray",
    /// InvalidCastException for another object) or converted by `as` ("AsArrayOrNull"): the core's ArrayObjects, whether it is an array
    /// of any rank (TO-DO "Native C#: Arrays' Last Gaps"); null for a value of another type.
    /// </summary>
    Expr? ArrayFrom(Expr value, ITypeSymbol? source, string how, SyntaxNode at)
    {
        if (!ArraySource(source)) return null;
        var asObject = source!.SpecialType == SpecialType.System_Object ? value : new H.Convert(value, HType.Object) { Span = At(at) };
        return CoreCall("NativeCore.ArrayObjects", how, at, [], asObject);
    }

    /// <summary>What ArrayFrom tests and casts for System.Array: an object, a type parameter's value, or a native interface's reference (not COM's).</summary>
    bool ArraySource(ITypeSymbol? source) =>
        source?.SpecialType == SpecialType.System_Object || source is ITypeParameterSymbol
        || source is INamedTypeSymbol { TypeKind: TypeKind.Interface } && IsNativeInterface(source) && !IsComInterface(source);

    /// <summary>
    /// An object, a System.Array or an interface reference tested for a rectangular array (how "Is"), cast to one (how "As",
    /// InvalidCastException for another object) or converted by `as` (how "AsOrDefault", C#'s null array for another object): the core's
    /// RectangularArray's of the element type and the rank, which give back the array with the same object; null for a value of another type.
    /// </summary>
    Expr? RectangularFrom(Expr value, ITypeSymbol? source, IArrayTypeSymbol rectangular, string how, SyntaxNode at)
    {
        // Of another rectangular array (`animals is Dog[,]` of an Animal[,]; TO-DO "Native C#: Arrays' Last Gaps"): its object's.
        if (source is IArrayTypeSymbol { Rank: > 1 } rectangularSource && !SymbolEqualityComparer.Default.Equals(rectangularSource, rectangular))
            return RectangularFrom(RectangularObject(value, rectangularSource, at), model.Compilation.ObjectType, rectangular, how, at);
        if (!ObjectOrArray(source) && source is not INamedTypeSymbol { TypeKind: TypeKind.Interface }) return null;
        var asObject = source is INamedTypeSymbol { TypeKind: TypeKind.Interface } ? new H.Convert(value, HType.Object) { Span = At(at) } : value;
        return rectangular.Rank == 2
            ? CoreCall("NativeCore.RectangularArray", how + "2D", at, [TypeArgument(rectangular.ElementType, at)], asObject)
            : CoreCall("NativeCore.RectangularArray", how + "ND", at, [TypeArgument(rectangular.ElementType, at), TypeArgument(RankOf(rectangular), at)], asObject);
    }

    /// <summary>object or System.Array: what an array is tested and cast from, by its descriptor.</summary>
    static bool ObjectOrArray(ITypeSymbol? t) => t?.SpecialType is SpecialType.System_Object or SpecialType.System_Array;
}
