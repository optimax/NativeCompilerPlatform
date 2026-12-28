// Generic instances' names as runtime name patterns (TO-DO-PAS "Native Pascal: Generic Instances' Names as Runtime Name Patterns";
// the generics draft, Documents/architecture/generics-v1-draft.md, sections 12.5 and 12.11, item 7), as the lowering gives them
// (Lowerer.NameForms): each generic definition's runtime name a pattern of RttiNameOf's form with {N:d}, numbered over its
// template's type parameters, an outer generic type's first (TBox<{0:d}>, TPair<{0:d},{1:d}>, TGen<{0:d}>.TNode,
// TOuter<{0:d}>.TInner<{1:d}>), an instance's its definition's; each type's entry's name QualifiedNameOf's (System.Integer,
// Names.TCount, the anonymous subrange of integer constants' Integer), a generic definition's its unit's name before its pattern
// (Names.TBox<{0:d}>, System.TArray<{0:d}>); and each instance's runtime name, as dcc64 37.0's ClassName and TypeInfo's name give
// it, the platform's RuntimeNames.Instance of its pattern with its type arguments' entries' names, as the specialization pass
// fills {N:d}. Programs compiled from memory.
using NativeCompiler.Hnir;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Lowering;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class RuntimeNameChecks
{
    const string Program = """
        program Names;
        type
          TCount = type Integer;
          TBox<T> = class end;
          TPair<K, V> = record Key: K; Value: V; end;
          IHolder<T> = interface end;
          TMy<T> = array of T;
          TGen<T> = class
          public type
            TNode = class end;
          end;
          TOuter<T> = class
          public type
            TInner<U> = class end;
          end;
          TPlain = class
          public type
            TDeep = class end;
          end;
        function Boxed<T>(const A: T): TBox<T>; begin Result := nil; end;
        var
          BI: TBox<Integer>; BC: TBox<TCount>; BR: TBox<TArray<Integer>>; PS: TPair<Integer, string>; HI: IHolder<Double>;
          BP: TBox<TPair<Integer, Char>>; GN: TGen<Byte>.TNode; OI: TOuter<string>.TInner<Byte>; D: TPlain.TDeep; M: TMy<Integer>;
          I: Integer; C: TCount;
        begin
          Boxed(5);
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Names.dpr"), new CompilationOptions());
        c.Check(compilation.Diagnostics.All(d => Checks.OfValueFlow(d.Id)), "Names.dpr: no diagnostics but the data flow's: " + string.Join("; ", compilation.Diagnostics));
        var main = compilation.MainUnit!;
        TypeSymbol? Declared(string name, int arity = 0) =>
            (main.Implementation.Find(name) ?? main.Interface.Find(name) ?? []).OfType<TypeSymbol>().FirstOrDefault(type => type.Arity == arity);
        TypeSymbol? TypeOf(string variable) => (main.Implementation.Find(variable) ?? main.Interface.Find(variable) ?? []).OfType<VariableSymbol>().FirstOrDefault()?.Type;
        TypeSymbol? Member(TypeSymbol? type, string name) => (type?.Members?.Find(name) ?? []).OfType<TypeSymbol>().FirstOrDefault();
        var box = Declared("TBox", 1);
        // Boxed(5)'s result, TBox<T> of the anonymous subrange 0..127 the constant gives T (Binder.ConstantTypeArgument).
        var ranged = compilation.Instances.Values.OfType<TypeSymbol>().FirstOrDefault(type => type.GenericDefinition == box && type.TypeArguments is [{ TypeKind: TypeKind.Subrange, Name.Length: 0 }]);
        var systemArray = TypeOf("BR")?.TypeArguments.FirstOrDefault()?.GenericDefinition;

        // Each type: its pattern, its entry's name and its runtime name.
        (string What, TypeSymbol? Type, string Pattern, string Entry, string Name)[] cases =
        [
            ("TBox<T>", box, "TBox<{0:d}>", "Names.TBox<{0:d}>", "TBox"),
            ("TBox<Integer>", TypeOf("BI"), "TBox<{0:d}>", "Names.TBox<System.Integer>", "TBox<System.Integer>"),
            ("TBox<TCount>", TypeOf("BC"), "TBox<{0:d}>", "Names.TBox<Names.TCount>", "TBox<Names.TCount>"),
            ("TBox<TArray<Integer>>", TypeOf("BR"), "TBox<{0:d}>", "Names.TBox<System.TArray<System.Integer>>", "TBox<System.TArray<System.Integer>>"),
            ("TPair<Integer, string>", TypeOf("PS"), "TPair<{0:d},{1:d}>", "Names.TPair<System.Integer,System.string>", "TPair<System.Integer,System.string>"),
            ("IHolder<Double>", TypeOf("HI"), "IHolder<{0:d}>", "Names.IHolder<System.Double>", "IHolder<System.Double>"),
            ("TBox<TPair<Integer, Char>>", TypeOf("BP"), "TBox<{0:d}>", "Names.TBox<Names.TPair<System.Integer,System.Char>>", "TBox<Names.TPair<System.Integer,System.Char>>"),
            ("TGen<Byte>.TNode", TypeOf("GN"), "TGen<{0:d}>.TNode", "Names.TGen<System.Byte>.TNode", "TGen<System.Byte>.TNode"),
            ("TGen<T>.TNode", Member(Declared("TGen", 1), "TNode"), "TGen<{0:d}>.TNode", "Names.TGen<{0:d}>.TNode", "TGen.TNode"),
            ("TOuter<string>.TInner<Byte>", TypeOf("OI"), "TOuter<{0:d}>.TInner<{1:d}>", "Names.TOuter<System.string>.TInner<System.Byte>", "TOuter<System.string>.TInner<System.Byte>"),
            ("TOuter<T>.TInner<U>", Member(Declared("TOuter", 1), "TInner"), "TOuter<{0:d}>.TInner<{1:d}>", "Names.TOuter<{0:d}>.TInner<{1:d}>", "TOuter.TInner"),
            ("TPlain.TDeep", TypeOf("D"), "TPlain.TDeep", "Names.TPlain.TDeep", "TPlain.TDeep"),
            ("TMy<Integer>", TypeOf("M"), "TMy<{0:d}>", "Names.TMy<System.Integer>", "TMy<System.Integer>"),
            ("TArray<T>", systemArray, "TArray<{0:d}>", "System.TArray<{0:d}>", "TArray"),
            ("Integer", TypeOf("I"), "Integer", "System.Integer", "Integer"),
            ("TCount", TypeOf("C"), "TCount", "Names.TCount", "TCount"),
            ("TBox<0..127>", ranged, "TBox<{0:d}>", "Names.TBox<Integer>", "TBox<Integer>"),
            ("0..127", ranged?.TypeArguments[0], "", "Integer", ":2"),
        ];
        c.Check(cases.All(item => item.Type is not null), "Names.dpr: every type found: " + string.Join(", ", cases.Where(item => item.Type is null).Select(item => item.What)));
        var found = cases.Where(item => item.Type is not null).ToList();
        var forms = Lowerer.NameForms(compilation, [.. found.Select(item => item.Type!)]);
        for (int i = 0; i < found.Count; i++)
        {
            var (what, type, pattern, entry, name) = found[i];
            // An anonymous type has no pattern: its runtime name is its display name, or a subrange of integer constants' ':2'.
            if (pattern.Length > 0) c.Equal(pattern, forms[i].Pattern, $"{what}'s runtime name pattern");
            c.Equal(entry, forms[i].Entry, $"{what}'s entry's name");
            c.Equal(name, forms[i].Name, $"{what}'s runtime name");
            // An instance's runtime name is its pattern filled with its arguments' entries' names, as the specialization pass fills {N:d}.
            if (forms[i].Arguments.Count == 0) continue;
            var described = Lowerer.NameForms(compilation, forms[i].Arguments).Select(form => form.Entry).ToList();
            c.Equal(name, RuntimeNames.Instance(forms[i].Pattern, described, described), $"{what}'s runtime name as the platform fills its pattern");
        }
    }
}
