// Types from their specifiers and declarators (6.7.2 to 6.7.7).
using NativeC.Caesar;
using NativeC.Caesar.Syntax;

namespace NativeC.Frontend;

internal sealed partial class Lowerer
{
    enum Storage { None, Typedef, Extern, Static, Auto, Register }

    /// <summary>What a declaration's specifiers say.</summary>
    sealed class Specified
    {
        public CType Type = CType.Int;
        public Storage Storage;
        public bool ThreadLocal, Inline;
        public int Alignment;
        /// <summary>The system library [[nc::import("library", "name")]] names, and the function's name in it where it is another.</summary>
        public (string Library, string? Name)? Import;
        /// <summary>The math library's function that [[nc::math("cr_sin")]] names.</summary>
        public string? Math;
        public bool Exported;
    }

    /// <summary>What specifiers say; alone where nothing is declared after them, which `struct S;` makes a new tag of its scope by.</summary>
    Specified Specifiers(SyntaxList<SpecifierSyntax> specifiers, bool alone = false)
    {
        var said = new Specified();
        var qualifiers = Qualifiers.None;
        int chars = 0, shorts = 0, ints = 0, longs = 0, signed = 0, unsigned = 0, others = 0;
        CType? other = null;
        bool refused = false;
        for (int i = 0; i < specifiers.Count; i++)
        {
            var specifier = specifiers[i];
            switch (specifier)
            {
                case StructSpecifierSyntax s: other = StructType(s, alone && specifiers.Count == 1); others++; break;
                case EnumSpecifierSyntax e: other = EnumType(e); others++; break;
                case TypeNameSpecifierSyntax n:
                    others++;
                    if (Find(n.Identifier.ValueText) is { Kind: SymbolKind.Typedef } name) other = name.Type;
                    // Caesar has reported a name that is no type's.
                    else other = unknown;
                    break;
                case AtomicSpecifierSyntax a: other = TypeOf(a.Type).With(Qualifiers.Atomic); others++; break;
                case AlignasSpecifierSyntax a: said.Alignment = Math.Max(said.Alignment, Alignas(a)); break;
                case AttributeSpecifierSyntax a: Attribute(a, said); break;
                case KeywordSpecifierSyntax k:
                    switch (k.Keyword.Kind)
                    {
                        case SyntaxKind.TypedefKeyword: Stored(Storage.Typedef); break;
                        case SyntaxKind.ExternKeyword: Stored(Storage.Extern); break;
                        case SyntaxKind.StaticKeyword: Stored(Storage.Static); break;
                        case SyntaxKind.AutoKeyword: Stored(Storage.Auto); break;
                        case SyntaxKind.RegisterKeyword: Stored(Storage.Register); break;
                        case SyntaxKind.ThreadLocalKeyword: said.ThreadLocal = true; break;
                        case SyntaxKind.InlineKeyword: said.Inline = true; break;
                        case SyntaxKind.ConstKeyword: qualifiers |= Qualifiers.Const; break;
                        case SyntaxKind.VolatileKeyword: qualifiers |= Qualifiers.Volatile; break;
                        case SyntaxKind.RestrictKeyword: qualifiers |= Qualifiers.Restrict; break;
                        case SyntaxKind.AtomicKeyword: qualifiers |= Qualifiers.Atomic; break;
                        case SyntaxKind.CharKeyword: chars++; break;
                        case SyntaxKind.ShortKeyword: shorts++; break;
                        case SyntaxKind.IntKeyword: ints++; break;
                        case SyntaxKind.LongKeyword: longs++; break;
                        case SyntaxKind.SignedKeyword: signed++; break;
                        case SyntaxKind.UnsignedKeyword: unsigned++; break;
                        case SyntaxKind.VoidKeyword: other = CType.Void; others++; break;
                        case SyntaxKind.BoolKeyword: other = CType.Bool; others++; break;
                        case SyntaxKind.FloatKeyword: other = CType.Float; others++; break;
                        case SyntaxKind.DoubleKeyword: other = CType.Double; others++; break;
                        case SyntaxKind.ComplexKeyword or SyntaxKind.ImaginaryKeyword:
                            Error(DiagnosticIds.NotSupported, "complex numbers are not supported (__STDC_NO_COMPLEX__)", k);
                            refused = true;
                            break;
                    }
                    break;
            }
            void Stored(Storage storage)
            {
                if (said.Storage != Storage.None) Error(DiagnosticIds.BadType, "a declaration has one storage class", specifier);
                said.Storage = storage;
            }
        }
        // What was reported already makes no second message.
        if (refused) { said.Type = unknown; return said; }
        int integers = chars + shorts + ints + longs + signed + unsigned;
        bool wrong = others > 1 || other is not null && integers > 0 && !(other.Kind == CKind.Double && longs == 1 && integers == 1)
            || chars > 1 || shorts > 1 || ints > 1 || longs > 2 || signed > 1 || unsigned > 1 || signed + unsigned > 1 || chars > 0 && shorts + ints + longs > 0 || shorts > 0 && longs > 0;
        if (wrong && other is not null && IsWrong(other)) said.Type = other;
        else if (wrong) Error(DiagnosticIds.BadType, "these words make no type", specifiers);
        else if (other is not null) said.Type = other.Kind == CKind.Double && longs == 1 ? CType.LongDouble : other;
        else if (chars > 0) said.Type = unsigned > 0 ? CType.UnsignedChar : signed > 0 ? CType.SignedChar : CType.Char;
        else if (shorts > 0) said.Type = unsigned > 0 ? CType.UnsignedShort : CType.Short;
        else if (longs == 1) said.Type = unsigned > 0 ? CType.UnsignedLong : CType.Long;
        else if (longs == 2) said.Type = unsigned > 0 ? CType.UnsignedLongLong : CType.LongLong;
        else said.Type = unsigned > 0 ? CType.UnsignedInt : CType.Int;
        said.Type = said.Type.With(qualifiers);
        return said;
    }

    int Alignas(AlignasSpecifierSyntax syntax)
    {
        if (syntax.Type is not null) return layout.AlignmentOf(TypeOf(syntax.Type));
        if (IntegerConstant(syntax.Expression!, "an alignment") is not { } value) return 0;
        if (value is 0 or 1 or 2 or 4 or 8 or 16) return (int)value;
        Error(value > 16 && (value & value - 1) == 0 ? DiagnosticIds.NotSupported : DiagnosticIds.BadType,
            value > 16 && (value & value - 1) == 0 ? $"an alignment of {value} is not supported: 16 is the most" : $"an alignment is a power of two, not {value}", syntax);
        return 0;
    }

    // The attributes that mean something here: an import from a system library, a function of the math library, and an export.
    void Attribute(AttributeSpecifierSyntax syntax, Specified said)
    {
        var tokens = syntax.Tokens;
        for (int i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].ValueText == "dllexport") said.Exported = true;
            if (tokens[i].ValueText != "nc" || i + 4 >= tokens.Count || tokens[i + 1].Kind != SyntaxKind.ColonColonToken || tokens[i + 4].Value is not LiteralText library) continue;
            if (tokens[i + 2].ValueText == "math") said.Math = Text(library);
            if (tokens[i + 2].ValueText != "import") continue;
            var name = i + 6 < tokens.Count ? tokens[i + 6].Value as LiteralText : null;
            said.Import = (Text(library), name is null ? null : Text(name));
        }
        static string Text(LiteralText literal) => string.Concat(literal.Characters.Select(c => (char)c.Code));
    }

    CType StructType(StructSpecifierSyntax syntax, bool alone)
    {
        bool isUnion = syntax.Keyword.Kind == SyntaxKind.UnionKeyword;
        var type = Tagged(syntax.Identifier, syntax.Keyword.Kind, defines: syntax.OpenBrace is not null || alone,
            () => CType.Struct(new StructTag(syntax.Identifier?.ValueText, isUnion, unit: this)));
        if (syntax.OpenBrace is null || type.Tag is not { } tag) return type;
        if (tag.IsComplete) { Error(DiagnosticIds.Redefined, $"'{type}' is defined twice", syntax); return type; }
        var members = new List<TargetLayout.Declared>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < syntax.Members.Count; i++)
        {
            if (syntax.Members[i] is StaticAssertSyntax assertion) { Assert(assertion); continue; }
            if (syntax.Members[i] is not FieldDeclarationSyntax field) continue;
            var said = Specifiers(field.Specifiers);
            if (field.Declarators.Count == 0)
            {
                // A struct or a union without a name or a tag, whose members are this one's (6.7.2.1, 13).
                if (said.Type.Kind != CKind.Struct || said.Type.Tag!.Name is not null) { Error(DiagnosticIds.BadType, "a member needs a name", field); continue; }
                foreach (var inner in Names(said.Type.Tag)) if (!names.Add(inner)) Error(DiagnosticIds.Redefined, $"the member '{inner}' is declared twice", field);
                members.Add(new(null, said.Type, null, said.Alignment));
                continue;
            }
            for (int k = 0; k < field.Declarators.Count; k++)
            {
                var declarator = field.Declarators[k];
                var (name, declared) = Declared(declarator.Declarator, said.Type);
                if (IsWrong(declared)) continue;
                if (name is not null && !names.Add(name.ValueText)) { Error(DiagnosticIds.Redefined, $"the member '{name.ValueText}' is declared twice", name); continue; }
                if (declarator.Width is not null)
                {
                    if (BitWidth(declarator, name, declared) is { } width) members.Add(new(name?.ValueText, declared, width, said.Alignment));
                    continue;
                }
                bool flexible = declared.Kind == CKind.Array && declared.Length is null && declared.Element!.IsComplete && !isUnion && names.Count > 1
                    && i == syntax.Members.Count - 1 && k == field.Declarators.Count - 1;
                if (!declared.IsComplete && !flexible) { Error(DiagnosticIds.Incomplete, $"the member '{name?.ValueText}' has the incomplete type '{declared}'", declarator); continue; }
                members.Add(new(name?.ValueText, declared, null, said.Alignment));
            }
        }
        if (syntax.Members.Count == 0) Error(DiagnosticIds.BadType, $"'{type}' has no members", syntax);
        int alignment = 0;
        for (int i = 0; i < syntax.Attributes.Count; i++) if (syntax.Attributes[i] is AlignasSpecifierSyntax a) alignment = Math.Max(alignment, Alignas(a));
        layout.Lay(tag, members, syntax.CloseBrace?.Pack ?? 0, alignment);
        return type;
    }

    static IEnumerable<string> Names(StructTag tag)
    {
        foreach (var member in tag.Members)
            if (member.Name is not null) yield return member.Name;
            else if (member.Type.Tag is { } inner) foreach (var name in Names(inner)) yield return name;
    }

    int? BitWidth(FieldDeclaratorSyntax syntax, SyntaxToken? name, CType type)
    {
        if (!type.IsInteger) { Error(DiagnosticIds.BadType, $"a bit-field is of an integer type, not '{type}'", syntax); return null; }
        if (IntegerConstant(syntax.Width!, "a bit-field's width") is not { } width) return null;
        long most = type.Kind == CKind.Bool ? 1 : layout.SizeOf(type) * 8;
        if (width < 0 || width > most || width == 0 && name is not null) { Error(DiagnosticIds.BadType, $"a bit-field of '{type}' has 1 to {most} bits, not {width}", syntax); return null; }
        return (int)width;
    }

    CType EnumType(EnumSpecifierSyntax syntax)
    {
        var type = Tagged(syntax.Identifier, SyntaxKind.EnumKeyword, defines: syntax.OpenBrace is not null, () => CType.Enum(new EnumTag(syntax.Identifier?.ValueText)));
        if (syntax.OpenBrace is null || type.EnumTag is not { } tag) return type;
        if (tag.IsComplete) { Error(DiagnosticIds.Redefined, $"'{type}' is defined twice", syntax); return type; }
        long next = 0;
        for (int i = 0; i < syntax.Enumerators.Count; i++)
        {
            var enumerator = syntax.Enumerators[i];
            if (enumerator.Value is not null) next = IntegerConstant(enumerator.Value, "an enumeration's constant") ?? next;
            if (next is < int.MinValue or > int.MaxValue) { Error(DiagnosticIds.BadType, $"the constant '{enumerator.Identifier.ValueText}' does not fit an int: {next}", enumerator); next = 0; }
            Enter(enumerator.Identifier, new Symbol(enumerator.Identifier.ValueText, SymbolKind.EnumConstant, CType.Int) { Value = next });
            next++;
        }
        tag.IsComplete = true;
        return type;
    }

    // The type of a tag: the one in scope, or a new one, which a definition and `struct S;` make in the innermost scope (6.7.2.3).
    CType Tagged(SyntaxToken? name, SyntaxKind keyword, bool defines, Func<CType> make)
    {
        if (name is null) return make();
        for (int i = scopes.Count - 1; i >= (defines ? scopes.Count - 1 : 0); i--)
            if (scopes[i].Tags.TryGetValue(name.ValueText, out var known))
            {
                if (known.Keyword == keyword) return known.Type;
                Error(DiagnosticIds.Redefined, $"'{name.ValueText}' is the tag of '{known.Type}'", name);
                return unknown;
            }
        var type = make();
        scopes[^1].Tags[name.ValueText] = (type, keyword);
        return type;
    }

    CType TypeOf(TypeNameSyntax syntax) => Declared(syntax.Declarator, Specifiers(syntax.Specifiers).Type).Type;

    // The parameters' names of the function a declarator declares, the ones nearest its name.
    List<(SyntaxToken? Name, CType Type)>? parameters;

    /// <summary>The name a declarator declares, null for none, and its type, read from the outside in.</summary>
    (SyntaxToken? Name, CType Type) Declared(DeclaratorSyntax? declarator, CType type)
    {
        while (true)
            switch (declarator)
            {
                case null: return (null, type);
                case NameDeclaratorSyntax name: return (name.Identifier, type);
                case ParenthesizedDeclaratorSyntax parenthesized: declarator = parenthesized.Declarator; break;
                case AttributedDeclaratorSyntax attributed: declarator = attributed.Declarator; break;
                case PointerDeclaratorSyntax pointer:
                    type = CType.Pointer(type);
                    for (int i = 0; i < pointer.Qualifiers.Count; i++)
                        type = type.With(((KeywordSpecifierSyntax)pointer.Qualifiers[i]).Keyword.Kind switch
                        {
                            SyntaxKind.ConstKeyword => Qualifiers.Const, SyntaxKind.VolatileKeyword => Qualifiers.Volatile,
                            SyntaxKind.RestrictKeyword => Qualifiers.Restrict, SyntaxKind.AtomicKeyword => Qualifiers.Atomic, _ => Qualifiers.None,
                        });
                    declarator = pointer.Declarator;
                    break;
                case ArrayDeclaratorSyntax array: type = ArrayType(array, type); declarator = array.Declarator; break;
                case FunctionDeclaratorSyntax f: type = FunctionType(f, type); declarator = f.Declarator; break;
                default: return (null, unknown);
            }
    }

    CType ArrayType(ArrayDeclaratorSyntax syntax, CType element)
    {
        if (IsWrong(element)) return element;
        if (!element.IsComplete) { Error(DiagnosticIds.Incomplete, $"an array holds objects, not '{element}'", syntax); return unknown; }
        if (syntax.Asterisk is not null) return CType.Array(element, null);
        if (syntax.Size is null) return CType.Array(element, null);
        var size = Constantly(syntax.Size);
        if (IsWrong(size)) return unknown;
        if (size.Constant is not { Target: null } constant || !size.Type.IsInteger)
        {
            Error(size.Type.IsInteger ? DiagnosticIds.NotSupported : DiagnosticIds.BadType,
                size.Type.IsInteger ? "an array whose length is not constant is not supported (__STDC_NO_VLA__)" : $"an array's length is an integer, not '{size.Type}'", syntax.Size);
            return unknown;
        }
        if (constant.Bits <= 0 && !(size.Type.IsUnsigned && constant.Bits < 0)) { Error(DiagnosticIds.BadType, $"an array's length is 1 or more, not {constant.Bits}", syntax.Size); return unknown; }
        if (constant.Bits < 0 || constant.Bits > int.MaxValue / layout.SizeOf(element)) { Error(DiagnosticIds.NotSupported, "the array is too large: 2 GB is the most", syntax.Size); return unknown; }
        return CType.Array(element, constant.Bits);
    }

    CType FunctionType(FunctionDeclaratorSyntax syntax, CType returns)
    {
        if (IsWrong(returns)) return returns;
        if (returns.Kind is CKind.Function or CKind.Array) { Error(DiagnosticIds.BadType, $"a function cannot return '{returns}'", syntax); return unknown; }
        var named = new List<(SyntaxToken? Name, CType Type)>();
        bool prototype = syntax.Parameters.Count > 0 && syntax.Parameters[0] is ParameterSyntax || syntax.Ellipsis is not null;
        // The parameters' own scope, for a tag or a name one of them declares and another uses.
        PushScope();
        for (int i = 0; i < syntax.Parameters.Count; i++)
        {
            if (syntax.Parameters[i] is IdentifierParameterSyntax old) { named.Add((old.Identifier, CType.Int)); continue; }
            var parameter = (ParameterSyntax)syntax.Parameters[i];
            var (name, type) = Declared(parameter.Declarator, Specifiers(parameter.Specifiers).Type);
            // (void) is no parameters.
            if (type.Kind == CKind.Void && type.Qualifiers == Qualifiers.None && name is null && syntax.Parameters.Count == 1 && syntax.Ellipsis is null) break;
            if (type.Kind == CKind.Void) { Error(DiagnosticIds.BadType, "a parameter cannot be void", parameter); type = unknown; }
            named.Add((name, Adjusted(type)));
        }
        PopScope();
        parameters = named;
        return CType.Function(returns.Unqualified, named.Select(p => p.Type).ToArray(), syntax.Ellipsis is not null, prototype);
    }

    // A parameter of an array's or a function's type is a pointer (6.7.6.3, 7 and 8).
    static CType Adjusted(CType type) => type.Kind == CKind.Array ? CType.Pointer(type.Element!) : type.Kind == CKind.Function ? CType.Pointer(type) : type;

    void Assert(StaticAssertSyntax syntax)
    {
        if (IntegerConstant(syntax.Condition, "a static assertion") is not 0) return;
        var message = syntax.Message is StringExpressionSyntax text ? string.Concat(text.Literals.SelectMany(l => ((LiteralText)l.Value!).Characters).Select(c => char.ConvertFromUtf32((int)c.Code))) : null;
        Error(DiagnosticIds.AssertionFailed, "static assertion failed" + (message is null ? "" : ": " + message), syntax);
    }
}
