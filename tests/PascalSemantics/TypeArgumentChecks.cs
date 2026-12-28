// Generic type arguments as HNIR's types (TO-DO-PAS "Native Pascal: Generic Type Arguments as HNIR's Types"; the generics draft,
// Documents/architecture/generics-v1-draft.md, sections 12.2 and 12.11, item 1), as the lowering gives them (Lowerer.TypeArgumentForms),
// which no module carries while the frontend specializes its generics: a type that is its HNIR type's own as that type (Integer
// and its alias i32, string, Boolean, Double, a record, a class, an interface, an instance of a generic class, its template's class at
// its type arguments where the template takes it (TBox<Integer> TBox<T>[i32]; TO-DO-PAS "Native Pascal: Generic Classes as Templates,
// Step 1: The Class, Its Methods, Makers and Wrappers, Its Type Information and Name"), NativeInt and its
// alias IntPtr nint and NativeUInt nuint, apart from Int64's i64: TO-DO-PAS "Native Pascal: C#'s int* and nint as One Type With
// Pascal's PInteger and NativeInt in Generics"), System's TArray<T>
// as HNIR's array of its argument, C#'s T[] (TArray<Integer> i32[], an alias of TArray<Byte> u8[], TArray<TColor> the
// enumeration's array, TArray<TArray<Integer>> i32[][], TArray<TCount> an array of TCount's DistinctType; TO-DO-PAS "Native
// Pascal: TArray<T> and a C# Array as One Type in Generics"), an enumeration and a wide Boolean as their EnumTypes, and every
// other type as a DistinctType of its name (TCount = type Integer, a subrange of an enumeration over its EnumType, AnsiChar,
// Extended, TDateTime, a named dynamic array, another generic type's dynamic array by its definition's name with its type
// arguments, an anonymous array of Integer inferred, a type of its own); instances' arguments as the binder makes them, as
// dcc64 37.0 does (Lowerer.InstanceArgumentForms; TO-DO-PAS "Native Pascal: An Anonymous array of X as TArray<X> in Generic
// Instances, as dcc64's"): TBox<array of Integer> and TBox<TMy<Integer>> TBox<TArray<Integer>>, an anonymous array's instance
// made first TArray's, its argument i32[], a second anonymous array's its own; each anonymous pointer type a type of its own,
// each one inference gives too, its own DistinctType over i32* (TO-DO-PAS "Native Pascal: Anonymous Pointer Types in Generic
// Instances, as dcc64's"); each anonymous static array of elements that are not managed that inference gives a type of its
// own, its own DistinctType over its struct, one of strings itself (TO-DO-PAS "Native Pascal: Anonymous Static Arrays in
// Generic Instances, as dcc64's"); the anonymous subranges a bracketed list's integer constants give a type parameter, one
// instance for each, a DistinctType each (TO-DO-PAS "Native Pascal: A Type Parameter Inferred From a Bracketed List"), an
// integer constant given to a type parameter itself its subrange too, nil System's Pointer (TO-DO-PAS "Native Pascal: A Type
// Parameter Inferred From an Integer Constant or nil"); each type parameter's constraints as its TypeParameterDef's, and a
// constraint made of a type parameter refused. Programs compiled from memory.
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class TypeArgumentChecks
{
    const string Program = """
        program TypeArguments;
        type
          TCount = type Integer;
          TMyInt = Integer;
          TColor = (Red, Green, Blue);
          TShade = Green..Blue;
          TPoint = record X, Y: Integer; end;
          TIntArray = array of Integer;
          TByteArray = TArray<Byte>;
          TMy<T> = array of T;
          TBase = class end;
          IShow = interface function Show: string; end;
          TBox<T> = class end;
          TObjects<T: class> = class end;
          TValues<T: record> = class end;
          TMade<T: constructor> = class end;
          TBases<T: TBase> = class end;
          TShows<T: IShow> = class end;
          TAll<T: TBase, IShow, constructor> = class end;
          TCell<T> = class end;
          TNat = type NativeInt;
        function Same<T>(const A: T): T; begin Result := A; end;
        procedure Change<T>(var X: T); begin end;
        procedure Elem<T>(const A: array of T); begin end;
        var
          BI: TBox<Integer>; BM: TBox<TMyInt>; BS: TBox<string>; BB: TBox<Boolean>; BD: TBox<Double>; BP: TBox<TPoint>;
          BO: TBox<TBase>; BF: TBox<IShow>; BN: TBox<TBox<Integer>>; BE: TBox<TColor>; BW: TBox<ByteBool>; BC: TBox<TCount>;
          BH: TBox<TShade>; BA: TBox<AnsiChar>; BX: TBox<Extended>; BT: TBox<TDateTime>; BIA: TBox<TIntArray>;
          BR: TBox<TArray<Integer>>; BRC: TBox<TArray<TCount>>; BRB: TBox<TByteArray>; BRE: TBox<TArray<TColor>>;
          BRR: TBox<TArray<TArray<Integer>>>; BMY: TBox<TMy<Integer>>; BAN: TBox<array of Integer>; M: TMy<Integer>;
          CA: TCell<array of Integer>; CR: TCell<TArray<Integer>>; CB: TCell<array of Integer>; CN: TCell<array of array of Integer>;
          BNI: TBox<NativeInt>; BNU: TBox<NativeUInt>; BIP: TBox<IntPtr>; BI64: TBox<Int64>; BNT: TBox<TNat>;
          BQ: TBox<^Integer>; BPI: TBox<PInteger>;
          A: array of Integer;
          E: array of Integer;
          Q: ^Integer;
          S: array[0..1] of Integer;
          SS: array[0..1] of string;
        begin
          A := Same(A);
          E := Same(E);
          Same(Q);
          Same(Q);
          Change(Q);
          Same(S);
          Same(S);
          Change(S);
          Same(SS);
          Same(SS);
          Elem([5, 6]);
          Elem([7]);
          Elem([300]);
          Same(5);
          Same(7);
          Same(nil);
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\TypeArguments.dpr"), new CompilationOptions());
        c.Check(compilation.Diagnostics.All(d => Checks.OfValueFlow(d.Id)), "TypeArguments.dpr: no diagnostics but the data flow's: " + string.Join("; ", compilation.Diagnostics));
        var main = compilation.MainUnit!;
        Symbol? Declared(string name, int arity = 0) =>
            (main.Implementation.Find(name) ?? main.Interface.Find(name) ?? []).FirstOrDefault(s => s is not TypeSymbol type || type.Arity == arity);
        TypeSymbol? TypeOf(string variable) => (Declared(variable) as VariableSymbol)?.Type;
        // A TBox variable's type argument; M's own type, TMy<Integer>.
        TypeSymbol? Argument(string variable) => variable == "M" ? TypeOf(variable) : TypeOf(variable)?.TypeArguments.FirstOrDefault();

        // Each variable's type argument, and what the lowering gives it.
        var unit = "TypeArguments.";
        var color = new EnumType(unit + "TColor", (PrimitiveType)HType.U8);
        var count = new DistinctType(unit + "TCount", HType.I32);
        (string Variable, HType Expected)[] cases =
        [
            ("BI", HType.I32), ("BM", HType.I32), ("BS", HType.String), ("BB", HType.Bool), ("BD", HType.F64),
            ("BP", new StructType(unit + "TPoint")), ("BO", new ClassType(unit + "TBase")), ("BF", new InterfaceType(unit + "IShow")),
            ("BN", new ClassType(unit + "TBox<T>") { TypeArguments = [HType.I32] }),
            ("BE", color), ("BW", new EnumType("System.ByteBool", (PrimitiveType)HType.I8)),
            ("BC", count), ("BH", new DistinctType(unit + "TShade", color)), ("BA", new DistinctType("System.AnsiChar", HType.U8)),
            ("BX", new DistinctType("System.Extended", HType.F64)), ("BT", new DistinctType("System.TDateTime", HType.F64)),
            ("BIA", new DistinctType(unit + "TIntArray", new ArrayType(HType.I32))),
            ("BR", new ArrayType(HType.I32)), ("BRC", new ArrayType(count)), ("BRB", new ArrayType(HType.U8)), ("BRE", new ArrayType(color)),
            ("BRR", new ArrayType(new ArrayType(HType.I32))),
            ("M", new DistinctType(unit + "TMy", new ArrayType(HType.I32)) { TypeArguments = [HType.I32] }),
            ("BNI", HType.Primitive(PrimitiveKind.NInt)), ("BNU", HType.Primitive(PrimitiveKind.NUInt)), ("BIP", HType.Primitive(PrimitiveKind.NInt)),
            ("BI64", HType.I64), ("BNT", new DistinctType(unit + "TNat", HType.Primitive(PrimitiveKind.NInt))),
        ];
        var arguments = cases.Select(item => Argument(item.Variable)).ToList();
        c.Check(arguments.All(argument => argument is not null), "each variable's type argument");

        // Same(A) is Same<T> of A's anonymous array of Integer, a type of its own: a DistinctType of its identity over i32[].
        var tree = compilation.Trees.First(t => t.Root == main.Syntax);
        var call = tree.Root.DescendantNodes<InvocationExpressionSyntax>().FirstOrDefault();
        var inferred = call is not null && compilation.GetSymbol(call.Expression) is RoutineSymbol { TypeArguments: [var anonymous] } ? anonymous : null;
        c.Check(inferred is { TypeKind: TypeKind.DynamicArray, Name.Length: 0 }, "Same(A)'s type argument is A's anonymous array of Integer");

        // Each generic type's parameter, its constraints as HNIR's.
        string[] generics = ["TBox", "TObjects", "TValues", "TMade", "TBases", "TShows", "TAll"];
        var parameters = generics.Select(name => (Declared(name, 1) as TypeSymbol)?.TypeParameters.FirstOrDefault()).ToList();
        c.Check(parameters.All(parameter => parameter is not null), "each generic type's type parameter");
        if (arguments.Any(argument => argument is null) || inferred is null || parameters.Any(parameter => parameter is null)) return;

        TypeSymbol[] given = [.. arguments.Select(argument => argument!), inferred];
        TypeSymbol[] typeParameters = [.. parameters.Select(parameter => parameter!)];
        var (lowered, defined, refusals) = NativePascal.Frontend.Lowering.Lowerer.TypeArgumentForms(compilation, given, typeParameters);
        c.Check(refusals.Count == 0, "the type arguments lowered without refusals: " + string.Join("; ", refusals.Select(r => r.Message)));
        for (int i = 0; i < cases.Length; i++)
            c.Check(cases[i].Expected.Equals(lowered[i]), $"{cases[i].Variable}'s type argument: expected [{Shown(cases[i].Expected)}], got [{Shown(lowered[i])}]");
        c.Check(lowered[cases.Length] is DistinctType { Name: var anonymousName, Underlying: ArrayType { Element: PrimitiveType { Kind: PrimitiveKind.I32 } }, TypeArguments.IsEmpty: true }
            && anonymousName.StartsWith(unit + "array of Integer@", StringComparison.Ordinal),
            $"Same(A)'s type argument: expected [distinct({unit}array of Integer@…: i32[])], got [{Shown(lowered[cases.Length])}]");
        c.Check(!lowered[0].Equals(lowered[11]) && lowered[0].Equals(lowered[1]), "TBox<TCount>'s argument is not TBox<Integer>'s, TBox<TMyInt>'s is");
        int Case(string variable) => Array.FindIndex(cases, item => item.Variable == variable);
        c.Check(new[] { "BIA", "M" }.All(other => !lowered[Case("BR")].Equals(lowered[Case(other)])) && !lowered[Case("BR")].Equals(lowered[cases.Length])
            && !lowered[Case("BR")].Equals(lowered[Case("BRC")]),
            "TArray<Integer> as a type argument is not a named array, another generic type's array, an anonymous array or TArray<TCount>");
        c.Check(!lowered[Case("BNI")].Equals(lowered[Case("BI64")]) && !lowered[Case("BNI")].Equals(lowered[Case("BNT")]),
            "TBox<NativeInt>'s argument is not TBox<Int64>'s nor TBox<TNat>'s, of TNat = type NativeInt");

        // As dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: An Anonymous array of X as TArray<X> in Generic Instances, as
        // dcc64's"), TBox<TMy<Integer>> and TBox<array of Integer> are TBox<TArray<Integer>>, made first; TCell<array of
        // Integer>, made first, is TCell<TArray<Integer>>, and its argument TArray<Integer>'s i32[]; a second TCell<array of
        // Integer> an instance of its own, its argument the array's own DistinctType; TCell<array of array of Integer> i32[][];
        // Same(A) is Same<TArray<Integer>>, its argument i32[], and Same(E) of a second anonymous array its own.
        void SharedInstances()
        {
            c.Check(TypeOf("BMY") == TypeOf("BR") && TypeOf("BAN") == TypeOf("BR"), "TBox<TMy<Integer>> and TBox<array of Integer> are TBox<TArray<Integer>>");
            c.Check(TypeOf("CR") == TypeOf("CA") && TypeOf("CB") != TypeOf("CA") && TypeOf("CN") is not null,
                "TCell<TArray<Integer>> is TCell<array of Integer> made first, a second TCell<array of Integer> is not");
            // Same(A) and Same(E), the first two calls.
            var calls = tree.Root.DescendantNodes<InvocationExpressionSyntax>().Select(node => compilation.GetSymbol(node.Expression)).OfType<RoutineSymbol>().Take(2).ToList();
            c.Check(calls.Count == 2 && calls[0] != calls[1] && calls.All(routine => routine.TypeArguments.Count == 1), "Same(A) and Same(E) are two instances");
            if (calls.Count != 2 || TypeOf("CA") is not { } cellA || TypeOf("CB") is not { } cellB || TypeOf("CN") is not { } cellN) return;
            var (forms, refused) = NativePascal.Frontend.Lowering.Lowerer.InstanceArgumentForms(compilation, [calls[0], calls[1], cellA, cellB, cellN]);
            c.Check(refused.Count == 0, "the instances' arguments lowered without refusals: " + string.Join("; ", refused.Select(r => r.Message)));
            c.Check(forms.All(instance => instance.Length == 1), "each instance's one type argument");
            if (!forms.All(instance => instance.Length == 1)) return;
            var ints = new ArrayType(HType.I32);
            bool OwnArray(HType form) => form is DistinctType { Name: var name, Underlying: ArrayType { Element: PrimitiveType { Kind: PrimitiveKind.I32 } } }
                && name.StartsWith(unit + "array of Integer@", StringComparison.Ordinal);
            c.Check(forms[0][0].Equals(ints) && OwnArray(forms[1][0]) && forms[2][0].Equals(ints) && OwnArray(forms[3][0]) && !forms[1][0].Equals(forms[3][0])
                && forms[4][0].Equals(new ArrayType(ints)),
                "Same(A)'s and TCell<array of Integer>'s argument TArray<Integer>'s i32[], Same(E)'s and the second TCell's their arrays' own, TCell<array"
                + " of array of Integer>'s i32[][]: got " + string.Join(", ", forms.Select(instance => "[" + Shown(instance[0]) + "]")));
        }
        SharedInstances();

        // As dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: Anonymous Pointer Types in Generic Instances, as dcc64's"), each
        // anonymous pointer type is a type of its own, and so is each one a call's argument gives a type parameter: Same(Q)
        // twice is two instances, each of a pointer type to Q's target that inference made, which Change(Q)'s var parameter
        // takes for Q's; TBox<^Integer> is another. Each argument is its own DistinctType over i32*, so that the specializer
        // merges none of them; TBox<PInteger>'s is PInteger's.
        void PointerInstances()
        {
            var calls = tree.Root.DescendantNodes<InvocationExpressionSyntax>()
                .Where(node => node.Arguments.Arguments is [{ Expression: IdentifierNameSyntax { Identifier.ValueText: "Q" } }])
                .Select(node => compilation.GetSymbol(node.Expression)).OfType<RoutineSymbol>().ToList();
            var pointer = TypeOf("Q");
            c.Check(calls.Count == 3 && calls[0] != calls[1] && pointer is not null
                && calls.All(routine => routine.TypeArguments is [{ TypeKind: TypeKind.Pointer, Name.Length: 0 } made] && made != pointer && made.ElementType == pointer.ElementType),
                "Same(Q) twice is two instances and Change(Q) a third, each of a pointer type of its own to Q's target");
            if (calls.Count != 3 || TypeOf("BQ") is not { } written || TypeOf("BPI") is not { } named) return;
            var (forms, refused) = NativePascal.Frontend.Lowering.Lowerer.InstanceArgumentForms(compilation, [calls[0], calls[1], calls[2], written, named]);
            c.Check(refused.Count == 0, "the pointer instances' arguments lowered without refusals: " + string.Join("; ", refused.Select(r => r.Message)));
            if (!forms.All(instance => instance.Length == 1)) return;
            bool OwnPointer(HType form) => form is DistinctType { Name: var name, Underlying: PointerType { Element: PrimitiveType { Kind: PrimitiveKind.I32 } } }
                && name.StartsWith(unit + "^Integer@", StringComparison.Ordinal);
            var own = forms.Take(4).Select(instance => instance[0]).ToList();
            c.Check(own.All(OwnPointer) && own.Distinct().Count() == 4 && forms[4][0].Equals(new DistinctType("System.PInteger", new PointerType(HType.I32))),
                "Same(Q)'s two, Change(Q)'s and TBox<^Integer>'s arguments each their own DistinctType over i32*, TBox<PInteger>'s PInteger's: got "
                + string.Join(", ", forms.Select(instance => "[" + Shown(instance[0]) + "]")));
        }
        PointerInstances();

        // As dcc64 37.0 makes them (TO-DO-PAS "Native Pascal: Anonymous Static Arrays in Generic Instances, as dcc64's"), each
        // anonymous static array of elements that are not managed that a call's argument gives a type parameter is a type of
        // its own: Same(S) twice is two instances and Change(S) a third, each of a static array type that inference made of S's,
        // which Change(S)'s var parameter takes for S's; each argument its own DistinctType over the struct of two i32s, so that
        // the specializer merges none of them. Same(SS) twice, of an array of strings, is one instance of SS's own type.
        void StaticArrayInstances()
        {
            List<RoutineSymbol> CallsOf(string variable) => [.. tree.Root.DescendantNodes<InvocationExpressionSyntax>()
                .Where(node => node.Arguments.Arguments is [{ Expression: IdentifierNameSyntax { Identifier.ValueText: var name } }] && name == variable)
                .Select(node => compilation.GetSymbol(node.Expression)).OfType<RoutineSymbol>()];
            var calls = CallsOf("S");
            var array = TypeOf("S");
            c.Check(calls.Count == 3 && calls.Distinct().Count() == 3 && array is not null
                && calls.All(routine => routine.TypeArguments is [{ TypeKind: TypeKind.Array, Name.Length: 0 } made] && made != array && made.InferredFrom == array),
                "Same(S) twice is two instances and Change(S) a third, each of a static array type of its own made of S's");
            var strings = CallsOf("SS");
            c.Check(strings.Count == 2 && strings[0] == strings[1] && strings[0].TypeArguments is [var own] && own == TypeOf("SS"),
                "Same(SS) twice, of an array of strings, is one instance of SS's type");
            if (calls.Count != 3) return;
            var (forms, refused) = NativePascal.Frontend.Lowering.Lowerer.InstanceArgumentForms(compilation, [.. calls]);
            c.Check(refused.Count == 0, "the static array instances' arguments lowered without refusals: " + string.Join("; ", refused.Select(r => r.Message)));
            if (!forms.All(instance => instance.Length == 1)) return;
            var made = forms.Select(instance => instance[0]).ToList();
            bool OwnArray(HType form) => form is DistinctType { Name: var name, Underlying: StructType structure }
                && name.StartsWith(unit + "Array@", StringComparison.Ordinal) && structure.Equals(((DistinctType)made[0]).Underlying);
            c.Check(made.All(OwnArray) && made.Distinct().Count() == 3,
                "Same(S)'s two and Change(S)'s arguments each their own DistinctType over one struct: got " + string.Join(", ", made.Select(form => "[" + Shown(form) + "]")));
        }
        StaticArrayInstances();

        // As dcc64 37.0 infers them (TO-DO-PAS "Native Pascal: A Type Parameter Inferred From a Bracketed List"), Elem([5, 6])
        // and Elem([7]) are one instance of the anonymous subrange 0..127 of one byte, Elem([300]) another of 0..32767 of two;
        // each argument a DistinctType of its own over u8 and u16, named by what it holds, the same in every module (TO-DO-PAS
        // "Native Pascal: Generic Instances of Like-Named Types Apart Between Modules").
        void ListInstances()
        {
            var calls = tree.Root.DescendantNodes<InvocationExpressionSyntax>()
                .Where(node => node.Arguments.Arguments is [{ Expression: SetConstructorSyntax }])
                .Select(node => compilation.GetSymbol(node.Expression)).OfType<RoutineSymbol>().ToList();
            c.Check(calls.Count == 3 && calls[0] == calls[1] && calls[0] != calls[2]
                && calls[0].TypeArguments is [{ TypeKind: TypeKind.Subrange, Name.Length: 0, Low: 0, High: 127, Size: 1 }]
                && calls[2].TypeArguments is [{ TypeKind: TypeKind.Subrange, Name.Length: 0, Low: 0, High: 32767, Size: 2 }],
                "Elem([5, 6]) and Elem([7]) one instance of 0..127, Elem([300]) one of 0..32767");
            if (calls.Count != 3) return;
            var (forms, refused) = NativePascal.Frontend.Lowering.Lowerer.InstanceArgumentForms(compilation, [calls[0], calls[2]]);
            c.Check(refused.Count == 0, "the list instances' arguments lowered without refusals: " + string.Join("; ", refused.Select(r => r.Message)));
            if (!forms.All(instance => instance.Length == 1)) return;
            c.Check(forms[0][0] is DistinctType { Name: "System.0..127 of System.Integer", Underlying: PrimitiveType { Kind: PrimitiveKind.U8 } }
                && forms[1][0] is DistinctType { Name: "System.0..32767 of System.Integer", Underlying: PrimitiveType { Kind: PrimitiveKind.U16 } },
                "Elem([5, 6])'s argument a DistinctType over u8, Elem([300])'s over u16, each named by what it holds: got "
                + string.Join(", ", forms.Select(instance => "[" + Shown(instance[0]) + "]")));
        }
        ListInstances();

        // As dcc64 37.0 infers them (TO-DO-PAS "Native Pascal: A Type Parameter Inferred From an Integer Constant or nil"),
        // Same(5) and Same(7) are one instance of the anonymous subrange 0..127 that Elem([5, 6])'s is, and Same(nil) one of
        // System's untyped Pointer.
        void ConstantInstances()
        {
            var calls = tree.Root.DescendantNodes<InvocationExpressionSyntax>()
                .Where(node => node.Arguments.Arguments is [{ Expression: LiteralExpressionSyntax }])
                .Select(node => compilation.GetSymbol(node.Expression)).OfType<RoutineSymbol>().ToList();
            var list = tree.Root.DescendantNodes<InvocationExpressionSyntax>().Where(node => node.Arguments.Arguments is [{ Expression: SetConstructorSyntax }])
                .Select(node => compilation.GetSymbol(node.Expression)).OfType<RoutineSymbol>().FirstOrDefault();
            c.Check(calls.Count == 3 && calls[0] == calls[1] && calls[0] != calls[2] && list is { TypeArguments: [var range] }
                && calls[0].TypeArguments is [var given] && given == range
                && calls[2].TypeArguments is [{ TypeKind: TypeKind.Pointer, Name: "Pointer", ElementType: null }],
                "Same(5) and Same(7) one instance of Elem([5, 6])'s 0..127, Same(nil) one of System's Pointer");
        }
        ConstantInstances();

        var baseClass = new ClassType(unit + "TBase");
        var show = new InterfaceType(unit + "IShow");
        (TypeParameterConstraints Constraints, HType? BaseClass, HType[] Interfaces)[] expected =
        [
            (TypeParameterConstraints.None, null, []),
            (TypeParameterConstraints.Class, null, []),
            (TypeParameterConstraints.Struct, null, []),
            (TypeParameterConstraints.New | TypeParameterConstraints.Class, null, []),
            (TypeParameterConstraints.None, baseClass, []),
            (TypeParameterConstraints.None, null, [show]),
            (TypeParameterConstraints.New | TypeParameterConstraints.Class, baseClass, [show]),
        ];
        for (int i = 0; i < generics.Length; i++)
        {
            var definition = defined[i];
            c.Equal("T", definition.Name, generics[i] + "'s type parameter's name");
            c.Equal(expected[i].Constraints, definition.Constraints, generics[i] + "'s type parameter's constraints");
            c.Check(Equals(expected[i].BaseClass, definition.BaseClass), $"{generics[i]}'s type parameter's base class: got [{definition.BaseClass}]");
            c.Check(definition.Interfaces.SequenceEqual(expected[i].Interfaces), $"{generics[i]}'s type parameter's interfaces: got [{string.Join(", ", definition.Interfaces)}]");
        }

        // A constraint made of a type parameter is refused (NP0001) until generics are lowered as templates.
        const string SelfConstrained = """
            program SelfConstrained;
            type
              IEq<T> = interface function Same(const Other: T): Boolean; end;
              TSorted<T: IEq<T>> = class end;
            begin
            end.
            """;
        var constrained = PascalCompilation.Create(SourceText.From(SelfConstrained, @"C:\PascalSemantics\SelfConstrained.dpr"), new CompilationOptions());
        c.Check(constrained.Diagnostics.Count == 0, "SelfConstrained.dpr: no diagnostics: " + string.Join("; ", constrained.Diagnostics));
        var sorted = (constrained.MainUnit!.Implementation.Find("TSorted") ?? constrained.MainUnit.Interface.Find("TSorted") ?? []).OfType<TypeSymbol>().FirstOrDefault();
        if (sorted is not { TypeParameters: [var selfConstrained] }) c.Check(false, "TSorted's type parameter");
        else
        {
            var (_, _, refused) = NativePascal.Frontend.Lowering.Lowerer.TypeArgumentForms(constrained, [], [selfConstrained]);
            c.Equal("NP0001", string.Join(" ", refused.Select(r => r.Id)), "T: IEq<T> refused: " + string.Join("; ", refused.Select(r => r.Message)));
        }
    }

    /// <summary>A type as HNIR's listing writes it, its kind before an enumeration's name and a struct's, a class's and an interface's.</summary>
    static string Shown(HType type) => type switch
    {
        DistinctType d => "distinct(" + d.Name + (d.TypeArguments.IsEmpty ? "" : "[" + string.Join(", ", d.TypeArguments.Select(Shown)) + "]") + ": " + Shown(d.Underlying) + ")",
        EnumType e => "enum " + e.Name + " : " + e.Underlying,
        StructType s => "struct " + s.Name,
        ClassType k => "class " + k.Name,
        InterfaceType f => "interface " + f.Name,
        ArrayType a => Shown(a.Element) + "[]",
        _ => type.ToString(),
    };
}
