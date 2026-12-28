// A .nlib's declarations and symbols (Documents/architecture/nlib-v1-draft.md, sections 4 and 9): the module's public
// surface in the platform's terms, which any frontend reads, and the HNIR names its code defines. Types are HNIR's (HType),
// each declaration's HNIR name its link to the code. Written and read as HnirBinary values, in the .nlib format's layout
// (3.0: "Across" slice 2, Documents/architecture/pascal-csharp-across-draft.md, section 4, which added what each language
// needs to use another's declarations: a unit's free members, parameters' defaults and params, constructors' makers,
// properties read and written through fields or with an index, published and default properties, and the declarations only
// one language can use; 6.0: the distinct types, NlibTypeKind.Distinct, the across draft's section 6.14).
using System.Collections.Immutable;
using System.Text;
using NativeCompiler.Hnir;

namespace NativeCompiler.Modules;

/// <summary>
/// What a declared type is. A unit is a container's free members (a Pascal unit's routines, variables and constants),
/// which C# sees as the static class `Container.Unit` (the draft's rule 3); it has no HNIR type. A distinct type (format 6.0;
/// Documents/architecture/pascal-csharp-across-draft.md, section 6.14) is a type of its own whose values are its underlying
/// integer in the code (Underlying), HNIR's EnumType of its HNIR name, with no named values, used through its declared members:
/// Pascal's ByteBool, WordBool and LongBool, with their conversions to and from Boolean.
/// </summary>
public enum NlibTypeKind { Class, Struct, Interface, Enum, Delegate, Unit, Distinct }

/// <summary>What a declared member is: properties and events as a name and their accessors, operators as methods with a role.</summary>
public enum NlibMemberKind { Method, Constructor, Destructor, Operator, Conversion, Field, Constant, Property, Event }

/// <summary>A declaration's modifiers, as the platform needs them.</summary>
[Flags]
public enum NlibModifiers
{
    None = 0,
    Static = 1,
    Abstract = 2,
    Virtual = 4,
    Override = 8,
    Sealed = 16,
    /// <summary>Visible to the types derived from the declaring type only.</summary>
    Protected = 32,
    ReadOnly = 64,
    /// <summary>A member that run-time type information lists: Pascal's published properties.</summary>
    Published = 128,
    /// <summary>The indexed property that indexes its type's objects themselves: a C# indexer, Pascal's default array property.</summary>
    Default = 256,
    /// <summary>A reference-counted class, freed with its last reference rather than by Free (gui-framework-v1.md, Prereq P1).</summary>
    Counted = 512,
}

/// <summary>How a parameter is passed.</summary>
public enum NlibPassing { Value, Ref, Out, In }

/// <summary>
/// Which of a property's accessors are a field of its type, read or written directly, rather than a function (Pascal's
/// `read FCount`): the accessor names the field as `Type.Field`, its type's HNIR name and the field's, or a global by its name.
/// </summary>
[Flags]
public enum NlibFieldAccessors { None = 0, Get = 1, Set = 2 }

/// <summary>
/// A declaration only one language can use (the draft's section 4: a Pascal set or variant record in C#, a C# ref struct in
/// Pascal): the language's ID, and what the declaration is in it, for the other languages' diagnostics.
/// </summary>
public sealed record NlibLanguageOnly(string Language, string What);

/// <summary>A generic parameter and its constraints, as text: class, struct, unmanaged, new(), or a type's HNIR name.</summary>
public sealed record NlibTypeParameter(string Name, ImmutableArray<string> Constraints);

/// <summary>A parameter: its name, its HNIR type and how it is passed.</summary>
public sealed record NlibParameter(string Name, HType Type, NlibPassing Passing)
{
    /// <summary>Whether a call may leave it out (C#'s optional parameters, Pascal's default parameters).</summary>
    public bool HasDefault { get; init; }
    /// <summary>The value a call that leaves it out passes; null with HasDefault is the type's default (null, zero).</summary>
    public object? Default { get; init; }
    /// <summary>The last parameter, which takes the rest of a call's arguments: C#'s params.</summary>
    public bool Params { get; init; }
}

/// <summary>A member of a declared type.</summary>
public sealed record NlibMember(NlibMemberKind Kind, string Name, string HnirName, NlibModifiers Modifiers, HType Type)
{
    /// <summary>A method's generic parameters.</summary>
    public ImmutableArray<NlibTypeParameter> TypeParameters { get; init; } = [];
    /// <summary>A method's, constructor's, operator's or indexer's parameters.</summary>
    public ImmutableArray<NlibParameter> Parameters { get; init; } = [];
    /// <summary>A property's accessors' HNIR names (get, set) or an event's (add, remove), "" for one it has not.</summary>
    public ImmutableArray<string> Accessors { get; init; } = [];
    /// <summary>Which of a property's accessors are fields (Pascal's `read FCount`).</summary>
    public NlibFieldAccessors FieldAccessors { get; init; }
    /// <summary>A property's index (Pascal's `index 2`): the integer its accessor functions take after its parameters, before the value.</summary>
    public int? Index { get; init; }
    /// <summary>A constant's value, which a client may fold (an enumeration's members are constants).</summary>
    public object? Value { get; init; }
    /// <summary>
    /// A constructor's maker: a static function of its parameters that returns a new object of the type, constructed (Native
    /// Pascal's, which runs AfterConstruction and destroys the object where the constructor raises); "" where a client makes
    /// the object and calls the constructor on it (Native C#'s).
    /// </summary>
    public string Maker { get; init; } = "";
    /// <summary>Where only one language can use the member (a routine of a Pascal set's parameter); null for every language.</summary>
    public NlibLanguageOnly? Only { get; init; }
}

/// <summary>A declared type: its container (a namespace or a unit, dotted), its name, its HNIR name and its members.</summary>
public sealed record NlibType(NlibTypeKind Kind, string Container, string Name, string HnirName, NlibModifiers Modifiers)
{
    public ImmutableArray<NlibTypeParameter> TypeParameters { get; init; } = [];
    /// <summary>A class's base class; null for one derived from object, and for the other kinds.</summary>
    public HType? Base { get; init; }
    public ImmutableArray<HType> Interfaces { get; init; } = [];
    /// <summary>
    /// An enumeration's or a distinct type's underlying integer; for a .NET type whose values are an HNIR type of their own, which
    /// the native core declares (String and the primitive types, Documents/architecture/pascal-csharp-across-draft.md, 8.10), that type.
    /// </summary>
    public HType? Underlying { get; init; }
    /// <summary>Where only one language can use the type (a Pascal set, a C# ref struct); null for every language.</summary>
    public NlibLanguageOnly? Only { get; init; }
    /// <summary>Its members; a field without a name is one no client names (a record's padding, a private field its layout needs).</summary>
    public ImmutableArray<NlibMember> Members { get; init; } = [];
    /// <summary>
    /// An interface's GUID, as the registry writes it ("00000000-0000-0000-C000-000000000046"), for one declared with it (Delphi's);
    /// null for none. C#'s view writes it as the interface's Guid attribute ("Across" slice 5, decision 3,
    /// Documents/architecture/pascal-csharp-across-draft.md, section 7.3).
    /// </summary>
    public string? Guid { get; init; }
}

/// <summary>What a name in the code section is.</summary>
public enum NlibSymbolKind { Class, Struct, Interface, Function, Global }

/// <summary>A name the code defines, and whether other modules may use it.</summary>
public sealed record NlibSymbol(string Name, NlibSymbolKind Kind, bool Exported);

/// <summary>The declarations section and the symbols section as bytes and back, and the declarations as text.</summary>
public static class NlibDeclarations
{
    /// <summary>The declarations section's bytes.</summary>
    public static byte[] Write(ImmutableArray<NlibType> types)
    {
        var w = new HnirBinary.Writer();
        w.Int(types.Length);
        foreach (var type in types)
        {
            w.Int((int)type.Kind);
            w.String(type.Container);
            w.String(type.Name);
            w.String(type.HnirName);
            w.Int((int)type.Modifiers);
            TypeParameters(w, type.TypeParameters);
            Optional(w, type.Base);
            w.Int(type.Interfaces.Length);
            foreach (var i in type.Interfaces) w.Node(i);
            Optional(w, type.Underlying);
            Only(w, type.Only);
            w.String(type.Guid);
            w.Int(type.Members.Length);
            foreach (var m in type.Members)
            {
                w.Int((int)m.Kind);
                w.String(m.Name);
                w.String(m.HnirName);
                w.Int((int)m.Modifiers);
                w.Node(m.Type);
                TypeParameters(w, m.TypeParameters);
                w.Int(m.Parameters.Length);
                foreach (var p in m.Parameters)
                {
                    w.String(p.Name);
                    w.Node(p.Type);
                    w.Int((int)p.Passing);
                    w.Bool(p.Params);
                    w.Bool(p.HasDefault);
                    if (p.HasDefault) w.Boxed(p.Default!);
                }
                w.Int(m.Accessors.Length);
                foreach (var a in m.Accessors) w.String(a);
                w.Int((int)m.FieldAccessors);
                w.Bool(m.Index is not null);
                if (m.Index is { } index) w.Int(index);
                w.Boxed(m.Value!);
                w.String(m.Maker);
                Only(w, m.Only);
            }
        }
        return w.ToArray();
    }

    /// <summary>The declarations of a declarations section's bytes. Throws InvalidDataException for bytes Write did not make.</summary>
    public static ImmutableArray<NlibType> Read(byte[] bytes)
    {
        var r = new HnirBinary.Reader(bytes);
        try
        {
            var types = ImmutableArray.CreateBuilder<NlibType>();
            for (int i = Count(r, bytes); i > 0; i--)
            {
                var kind = (NlibTypeKind)Defined(r.Int(), (int)NlibTypeKind.Distinct, "kind of type");
                var container = Text(r);
                var name = Text(r);
                var hnirName = Text(r);
                var modifiers = Modifiers(r);
                var typeParameters = TypeParameters(r, bytes);
                var baseType = Optional(r);
                var interfaces = ImmutableArray.CreateBuilder<HType>();
                for (int k = Count(r, bytes); k > 0; k--) interfaces.Add((HType)r.Node());
                var underlying = Optional(r);
                var only = Only(r);
                var guid = r.String();
                var members = ImmutableArray.CreateBuilder<NlibMember>();
                for (int k = Count(r, bytes); k > 0; k--)
                {
                    var memberKind = (NlibMemberKind)Defined(r.Int(), (int)NlibMemberKind.Event, "kind of member");
                    var memberName = Text(r);
                    var memberHnir = Text(r);
                    var memberModifiers = Modifiers(r);
                    var type = (HType)r.Node();
                    var memberTypeParameters = TypeParameters(r, bytes);
                    var parameters = ImmutableArray.CreateBuilder<NlibParameter>();
                    for (int p = Count(r, bytes); p > 0; p--)
                    {
                        var parameterName = Text(r);
                        var parameterType = (HType)r.Node();
                        var passing = (NlibPassing)Defined(r.Int(), (int)NlibPassing.In, "passing");
                        var isParams = r.Bool();
                        var hasDefault = r.Bool();
                        parameters.Add(new NlibParameter(parameterName, parameterType, passing) { Params = isParams, HasDefault = hasDefault, Default = hasDefault ? r.Boxed() : null });
                    }
                    var accessors = ImmutableArray.CreateBuilder<string>();
                    for (int a = Count(r, bytes); a > 0; a--) accessors.Add(Text(r));
                    var fieldAccessors = (NlibFieldAccessors)Defined(r.Int(), (int)(NlibFieldAccessors.Get | NlibFieldAccessors.Set), "field accessors");
                    int? index = r.Bool() ? r.Int() : null;
                    var value = r.Boxed();
                    members.Add(new NlibMember(memberKind, memberName, memberHnir, memberModifiers, type)
                    {
                        TypeParameters = memberTypeParameters, Parameters = parameters.ToImmutable(), Accessors = accessors.ToImmutable(), FieldAccessors = fieldAccessors,
                        Index = index, Value = value, Maker = Text(r), Only = Only(r),
                    });
                }
                types.Add(new NlibType(kind, container, name, hnirName, modifiers)
                {
                    TypeParameters = typeParameters, Base = baseType, Interfaces = interfaces.ToImmutable(), Underlying = underlying, Only = only, Members = members.ToImmutable(),
                    Guid = guid,
                });
            }
            if (!r.AtEnd) throw new InvalidDataException("the declarations have bytes after their end");
            return types.ToImmutable();
        }
        catch (Exception e) when (e is InvalidCastException or IndexOutOfRangeException or ArgumentException or OverflowException or InvalidOperationException)
        {
            throw new InvalidDataException("the declarations cannot be read: " + e.Message);
        }
    }

    /// <summary>The symbols section's bytes.</summary>
    public static byte[] WriteSymbols(ImmutableArray<NlibSymbol> symbols)
    {
        var w = new HnirBinary.Writer();
        w.Int(symbols.Length);
        foreach (var s in symbols)
        {
            w.String(s.Name);
            w.Int((int)s.Kind);
            w.Bool(s.Exported);
        }
        return w.ToArray();
    }

    /// <summary>The symbols of a symbols section's bytes. Throws InvalidDataException for bytes WriteSymbols did not make.</summary>
    public static ImmutableArray<NlibSymbol> ReadSymbols(byte[] bytes)
    {
        var r = new HnirBinary.Reader(bytes);
        try
        {
            var symbols = ImmutableArray.CreateBuilder<NlibSymbol>();
            for (int i = Count(r, bytes); i > 0; i--)
            {
                var name = r.String();
                var kind = (NlibSymbolKind)r.Int();
                symbols.Add(new NlibSymbol(name, kind, r.Bool()));
            }
            if (!r.AtEnd) throw new InvalidDataException("the symbols have bytes after their end");
            return symbols.ToImmutable();
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentOutOfRangeException or OverflowException)
        {
            throw new InvalidDataException("the symbols cannot be read: " + e.Message);
        }
    }

    /// <summary>The declarations as text, a line each, members indented under their types, with their HNIR names.</summary>
    public static string Listing(ImmutableArray<NlibType> types)
    {
        var text = new StringBuilder();
        foreach (var t in types)
        {
            text.Append(Words(t.Modifiers)).Append(t.Kind.ToString().ToLowerInvariant()).Append(' ')
                .Append(t.Container.Length == 0 ? "" : t.Container + ".").Append(t.Name).Append(Generic(t.TypeParameters));
            var bases = new List<string>();
            if (t.Base is { } b) bases.Add(b.ToString());
            if (t.Underlying is { } u) bases.Add(u.ToString());
            bases.AddRange(t.Interfaces.Select(i => i.ToString()));
            if (bases.Count > 0) text.Append(" : ").Append(string.Join(", ", bases));
            if (t.Guid is { } guid) text.Append(" guid ").Append(guid);
            text.Append(OnlyText(t.Only)).Append("  [").Append(t.HnirName).Append("]\n");
            foreach (var m in t.Members)
            {
                text.Append("    ").Append(Words(m.Modifiers)).Append(m.Kind.ToString().ToLowerInvariant()).Append(' ').Append(m.Name.Length == 0 ? "(unnamed)" : m.Name)
                    .Append(Generic(m.TypeParameters));
                if (m.Kind is not (NlibMemberKind.Field or NlibMemberKind.Constant or NlibMemberKind.Property or NlibMemberKind.Event) || !m.Parameters.IsEmpty)
                    text.Append('(').Append(string.Join(", ", m.Parameters.Select(p => (p.Params ? "params " : "") + (p.Passing == NlibPassing.Value ? "" : p.Passing.ToString().ToLowerInvariant() + " ")
                        + p.Type.ToString() + " " + p.Name + (p.HasDefault ? " = " + (p.Default is null ? "default" : Constant(p.Default)) : "")))).Append(')');
                text.Append(": ").Append(m.Type.ToString());
                if (m.Index is { } index) text.Append(" index ").Append(index.ToString(System.Globalization.CultureInfo.InvariantCulture));
                if (m.Value is not null) text.Append(" = ").Append(Constant(m.Value));
                text.Append(OnlyText(m.Only)).Append("  [");
                if (m.Accessors.IsEmpty) text.Append(m.HnirName);
                var written = 0;
                for (int i = 0; i < m.Accessors.Length; i++)
                {
                    if (m.Accessors[i].Length == 0) continue;
                    text.Append(written++ == 0 ? "" : " | ").Append(((int)m.FieldAccessors & (1 << i)) != 0 ? "field " : "").Append(m.Accessors[i]);
                }
                if (m.Maker.Length > 0) text.Append("; maker ").Append(m.Maker);
                text.Append("]\n");
            }
        }
        return text.ToString();
    }

    static string Constant(object value) => value switch
    {
        string s => "\"" + s + "\"",
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        var v => v.ToString() ?? "",
    };

    static string OnlyText(NlibLanguageOnly? only) => only is null ? "" : $" (only {only.Language}: {only.What})";

    static readonly NlibModifiers[] Flags = [NlibModifiers.Static, NlibModifiers.Abstract, NlibModifiers.Virtual, NlibModifiers.Override, NlibModifiers.Sealed,
        NlibModifiers.Protected, NlibModifiers.ReadOnly, NlibModifiers.Published, NlibModifiers.Default, NlibModifiers.Counted];

    /// <summary>Every modifier the format defines, a reader refusing others.</summary>
    const NlibModifiers AllModifiers = NlibModifiers.Static | NlibModifiers.Abstract | NlibModifiers.Virtual | NlibModifiers.Override | NlibModifiers.Sealed
        | NlibModifiers.Protected | NlibModifiers.ReadOnly | NlibModifiers.Published | NlibModifiers.Default | NlibModifiers.Counted;

    static string Words(NlibModifiers modifiers) => string.Concat(Flags.Where(m => (modifiers & m) != 0).Select(m => m.ToString().ToLowerInvariant() + " "));

    static string Generic(ImmutableArray<NlibTypeParameter> parameters) =>
        parameters.IsEmpty ? "" : "<" + string.Join(", ", parameters.Select(p => p.Name + (p.Constraints.IsEmpty ? "" : " : " + string.Join(" ", p.Constraints)))) + ">";

    static void TypeParameters(HnirBinary.Writer w, ImmutableArray<NlibTypeParameter> parameters)
    {
        w.Int(parameters.Length);
        foreach (var p in parameters)
        {
            w.String(p.Name);
            w.Int(p.Constraints.Length);
            foreach (var c in p.Constraints) w.String(c);
        }
    }

    static ImmutableArray<NlibTypeParameter> TypeParameters(HnirBinary.Reader r, byte[] bytes)
    {
        var parameters = ImmutableArray.CreateBuilder<NlibTypeParameter>();
        for (int i = Count(r, bytes); i > 0; i--)
        {
            var name = Text(r);
            var constraints = ImmutableArray.CreateBuilder<string>();
            for (int c = Count(r, bytes); c > 0; c--) constraints.Add(Text(r));
            parameters.Add(new NlibTypeParameter(name, constraints.ToImmutable()));
        }
        return parameters.ToImmutable();
    }

    static void Optional(HnirBinary.Writer w, HType? type)
    {
        w.Bool(type is not null);
        if (type is not null) w.Node(type);
    }

    static HType? Optional(HnirBinary.Reader r) => r.Bool() ? (HType)r.Node() : null;

    static void Only(HnirBinary.Writer w, NlibLanguageOnly? only)
    {
        w.Bool(only is not null);
        if (only is null) return;
        w.String(only.Language);
        w.String(only.What);
    }

    static NlibLanguageOnly? Only(HnirBinary.Reader r) => r.Bool() ? new NlibLanguageOnly(Text(r), Text(r)) : null;

    static string Text(HnirBinary.Reader r) => r.String() ?? throw new InvalidDataException("the declarations have a null text");

    static NlibModifiers Modifiers(HnirBinary.Reader r)
    {
        var modifiers = (NlibModifiers)r.Int();
        return (modifiers & ~AllModifiers) == 0 ? modifiers : throw new InvalidDataException("the declarations have modifiers this format does not define");
    }

    static int Defined(int value, int last, string what) =>
        value >= 0 && value <= last ? value : throw new InvalidDataException($"the declarations have a {what} this format does not define ({value})");

    static int Count(HnirBinary.Reader r, byte[] bytes)
    {
        var count = r.Int();
        if (count < 0 || count > bytes.Length) throw new InvalidDataException("a list longer than its bytes");
        return count;
    }
}
