// Attributes and TypeInfo (TO-DO-PAS "Native Pascal: Attributes and Run-Time Type Information"): an attribute's name is
// a reference to its class, NameAttribute's before Name's, unit-qualified or not, declared before the attribute, and the
// attribute itself a reference to the constructor its arguments choose; [Weak], [Unsafe] and [Ref] are System's. A name
// that is no attribute class's is W1074, a class declared after the attribute too, and a name in an argument declared
// after it E2003, as dcc64 37.0 binds an attribute where it is (TO-DO-PAS "Native Pascal: Attributes' Errors in Source
// Order"); an argument that is no constant E2026, arguments that no constructor takes E2250; TypeInfo of a value is
// E2133, of a file type or an enumeration with given values E2134 (System.Rtti's checks are RttiChecks.cs'). Programs
// compiled from memory, each as dcc64 37.0 compiles it but where the comments below say.
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class AttributeChecks
{
    const string Program = """
        program Attributed;
        type
          TableAttribute = class(TCustomAttribute)
            constructor Create(const Name: string); overload;
            constructor Create(const Name: string; Version: Integer); overload;
          end;
          Marker = class(TCustomAttribute) end;
          LaterAttribute = class(TCustomAttribute)
            constructor Create(AClass: TClass);
          end;
          [Table('people'), Marker]
          TPerson = class
            [Weak] FOther: TPerson;
            [Later(TPerson)] procedure Go(const [Ref] X: Integer);
            [Table('n', 2 + 3)] function Name: string;
          end;
          [Attributed.Marker] TColor = (Red, [Marker] Green);
        constructor TableAttribute.Create(const Name: string); begin end;
        constructor TableAttribute.Create(const Name: string; Version: Integer); begin end;
        constructor LaterAttribute.Create(AClass: TClass); begin end;
        procedure TPerson.Go(const [Ref] X: Integer); begin end;
        function TPerson.Name: string; begin Result := ''; end;
        var P: Pointer;
        begin
          P := TypeInfo(TColor);
          P := TypeInfo(string);
        end.
        """;

    const string Errors = """
        program Misattributed;
        var
          Global: string;
        type
          TPlain = class end;
          TColor = (Red = 1, Green);
          TableAttribute = class(TCustomAttribute)
            constructor Create(const Name: string);
          end;
          [Nowhere] [TPlain] [Table(1)] [Table('a', 'b')]
          TPerson = class
            [Table(Global)] FName: string;
            [Table(Missing)] FOther: string;
            [Later] FLater: Integer;
          end;
          LaterAttribute = class(TCustomAttribute) end;
        constructor TableAttribute.Create(const Name: string); begin end;
        var
          P: Pointer;
          F: TextFile;
        begin
          P := TypeInfo(Global);
          P := TypeInfo(TColor);
          P := TypeInfo(TextFile);
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Attributed.dpr"), new CompilationOptions());
        c.Check(compilation.Diagnostics.All(d => Checks.OfValueFlow(d.Id)), "Attributed.dpr: no diagnostics but the data flow's: " + string.Join("; ", compilation.Diagnostics));
        var tree = compilation.Trees.First(t => t.Root == compilation.MainUnit!.Syntax);
        var attributes = tree.Root.DescendantNodes<AttributeSyntax>().ToList();
        string ClassAt(int index) => index < attributes.Count && compilation.GetSymbol(attributes[index].Name) is TypeSymbol type ? type.Name : "-";
        string ConstructorAt(int index) =>
            index < attributes.Count && compilation.GetSymbol(attributes[index]) is RoutineSymbol { Container: TypeSymbol owner } routine
                ? owner.Name + "." + routine.Name + "/" + routine.Parameters.Count : "-";
        // [Table('people')], [Marker], [Weak], [Later(TPerson)], [Ref], [Table('n', 2 + 3)], [Attributed.Marker], [Marker], and
        // the method's body's [Ref].
        string[] classes = ["TableAttribute", "Marker", "WeakAttribute", "LaterAttribute", "RefAttribute", "TableAttribute", "Marker", "Marker", "RefAttribute"];
        string[] constructors = ["TableAttribute.Create/1", "TObject.Create/0", "TObject.Create/0", "LaterAttribute.Create/1", "TObject.Create/0", "TableAttribute.Create/2",
            "TObject.Create/0", "TObject.Create/0", "TObject.Create/0"];
        c.Equal(classes.Length, attributes.Count, "the attributes");
        for (int i = 0; i < classes.Length; i++)
        {
            c.Equal(classes[i], ClassAt(i), "attribute " + i + "'s class");
            c.Equal(constructors[i], ConstructorAt(i), "attribute " + i + "'s constructor");
        }

        var errors = PascalCompilation.Create(SourceText.From(Errors, @"C:\PascalSemantics\Misattributed.dpr"), new CompilationOptions());
        // In the source's order: [Nowhere], [TPlain]: no attribute classes (W1074; dcc64 37.0 reports [TPlain] E2010,
        // 'TPlain' and 'TCustomAttribute'); [Table(1)]: an Integer for a string (E2010); [Table('a', 'b')]: too many
        // arguments (E2034); [Table(Global)]: a variable (E2026); [Table(Missing)]: no name (E2003); [Later]: a class
        // declared after it (W1074); TypeInfo of a variable (E2133), of an enumeration with given values and of a file type
        // (E2134).
        c.Equal("W1074 W1074 E2010 E2034 E2026 E2003 W1074 E2133 E2134 E2134", string.Join(" ", errors.Diagnostics.Select(d => d.Id)),
            "the attributes' and TypeInfo's errors, in order: " + string.Join("; ", errors.Diagnostics));
    }
}
