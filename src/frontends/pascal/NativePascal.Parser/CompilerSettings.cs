// The compiler's switches and options where a token is (TO-DO-PAS "Aster: Conditional Compilation and Include Files"):
// Delphi's one-letter switches ({$R+}, {$Q-}, {$A8}) and their long names ({$RANGECHECKS ON}), and the named options the
// compiler reads ({$SCOPEDENUMS ON}, {$POINTERMATH ON}, {$TEXTBLOCK LF}, {$APPTYPE CONSOLE}). Every token carries the
// settings in force where it is; a directive that changes one makes a new settings object, which the tokens after it share.
namespace NativePascal.Aster;

public sealed class CompilerSettings
{
    readonly Dictionary<char, string> switches;
    readonly Dictionary<string, string> options;

    CompilerSettings(Dictionary<char, string> switches, Dictionary<string, string> options)
    {
        this.switches = switches;
        this.options = options;
    }

    /// <summary>Delphi 13's defaults for a Win64 build without project options.</summary>
    public static CompilerSettings Default { get; } = new(
        new Dictionary<char, string>
        {
            ['A'] = "8", ['B'] = "-", ['C'] = "+", ['D'] = "+", ['G'] = "+", ['H'] = "+", ['I'] = "+", ['J'] = "-",
            ['L'] = "+", ['M'] = "-", ['O'] = "+", ['P'] = "+", ['Q'] = "-", ['R'] = "-", ['T'] = "-", ['U'] = "-",
            ['V'] = "+", ['W'] = "-", ['X'] = "+", ['Y'] = "+", ['Z'] = "1",
        },
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["SCOPEDENUMS"] = "OFF", ["POINTERMATH"] = "OFF", ["ZEROBASEDSTRINGS"] = "OFF", ["TEXTBLOCK"] = "NATIVE",
            ["APPTYPE"] = "", ["HIGHCHARUNICODE"] = "OFF", ["LEGACYIFEND"] = "OFF", ["HINTS"] = "ON", ["WARNINGS"] = "ON",
            ["INLINE"] = "ON",
        });

    /// <summary>The long names of the one-letter switches.</summary>
    static readonly Dictionary<string, char> longNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ALIGN"] = 'A', ["BOOLEVAL"] = 'B', ["ASSERTIONS"] = 'C', ["DEBUGINFO"] = 'D', ["IMPORTEDDATA"] = 'G',
        ["LONGSTRINGS"] = 'H', ["IOCHECKS"] = 'I', ["WRITEABLECONST"] = 'J', ["LOCALSYMBOLS"] = 'L', ["TYPEINFO"] = 'M',
        ["OPTIMIZATION"] = 'O', ["OPENSTRINGS"] = 'P', ["OVERFLOWCHECKS"] = 'Q', ["RANGECHECKS"] = 'R', ["TYPEDADDRESS"] = 'T',
        ["SAFEDIVIDE"] = 'U', ["VARSTRINGCHECKS"] = 'V', ["STACKFRAMES"] = 'W', ["EXTENDEDSYNTAX"] = 'X', ["REFERENCEINFO"] = 'Y',
        ["MINENUMSIZE"] = 'Z',
    };

    /// <summary>The setting of a one-letter switch: "+", "-" or a number; "" for one Delphi does not have.</summary>
    public string Switch(char letter) => switches.TryGetValue(char.ToUpperInvariant(letter), out var s) ? s : "";

    public bool IsOn(char letter) => Switch(letter) == "+";

    /// <summary>A named option's value in upper case (<c>ON</c>, <c>OFF</c>, <c>CONSOLE</c>); null for one never set.</summary>
    public string? Option(string name) => options.TryGetValue(name, out var v) ? v : null;

    /// <summary>The settings with a switch changed; the same object where it is already so.</summary>
    public CompilerSettings WithSwitch(char letter, string setting)
    {
        letter = char.ToUpperInvariant(letter);
        if (switches.TryGetValue(letter, out var current) && current == setting) return this;
        var copy = new Dictionary<char, string>(switches) { [letter] = setting };
        return new CompilerSettings(copy, options);
    }

    /// <summary>The settings with a named option changed; the same object where it is already so.</summary>
    public CompilerSettings WithOption(string name, string value)
    {
        if (options.TryGetValue(name, out var current) && current == value) return this;
        var copy = new Dictionary<string, string>(options, StringComparer.OrdinalIgnoreCase) { [name] = value };
        return new CompilerSettings(switches, copy);
    }

    /// <summary>
    /// The settings after a directive that sets a switch by its long name (<c>{$RANGECHECKS ON}</c>, <c>{$ALIGN 8}</c>,
    /// <c>{$MINENUMSIZE 4}</c>) or one of the named options; null where the directive sets neither.
    /// </summary>
    internal CompilerSettings? Apply(string name, string argument)
    {
        var word = FirstWord(argument).ToUpperInvariant();
        if (longNames.TryGetValue(name, out var letter))
        {
            if (word is "ON" or "OFF")
                return WithSwitch(letter, word == "ON" ? (letter == 'A' ? "8" : letter == 'Z' ? "4" : "+") : (letter is 'A' or 'Z' ? "1" : "-"));
            if (word.Length > 0 && char.IsDigit(word[0])) return WithSwitch(letter, word);
            return null;
        }
        if (options.ContainsKey(name)) return word.Length == 0 ? null : WithOption(name, word);
        return null;
    }

    /// <summary>
    /// A warning's switch by its name ({$WARN BOUNDS_ERROR OFF}): ON, OFF, ERROR or DEFAULT, in upper case; null where no
    /// directive has set it, which is as DEFAULT.
    /// </summary>
    public string? Warn(string name) => Option("WARN:" + name);

    /// <summary>
    /// The names of the warnings dcc64 37.0's {$WARN} knows, in any case of letters, as its probes found them (TO-DO-PAS
    /// "Native Pascal: E1030 for a $WARN Name dcc64 Does Not Know"); what a name means is the binder's (Binder.cs'
    /// warningNames, those of the warnings npas reports).
    /// </summary>
    static readonly HashSet<string> warnNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "SYMBOL_DEPRECATED", "SYMBOL_LIBRARY", "SYMBOL_PLATFORM", "SYMBOL_EXPERIMENTAL", "UNIT_LIBRARY", "UNIT_PLATFORM",
        "UNIT_DEPRECATED", "UNIT_EXPERIMENTAL", "HRESULT_COMPAT", "HIDING_MEMBER", "HIDDEN_VIRTUAL", "GARBAGE", "BOUNDS_ERROR",
        "ZERO_NIL_COMPAT", "STRING_CONST_TRUNCED", "FOR_LOOP_VAR_VARPAR", "TYPED_CONST_VARPAR", "ASG_TO_TYPED_CONST",
        "CASE_LABEL_RANGE", "FOR_VARIABLE", "CONSTRUCTING_ABSTRACT", "COMPARISON_FALSE", "COMPARISON_TRUE",
        "COMPARING_SIGNED_UNSIGNED", "COMBINING_SIGNED_UNSIGNED", "UNSUPPORTED_CONSTRUCT", "FILE_OPEN", "FILE_OPEN_UNITSRC",
        "BAD_GLOBAL_SYMBOL", "DUPLICATE_CTOR_DTOR", "INVALID_DIRECTIVE", "PACKAGE_NO_LINK", "PACKAGED_THREADVAR",
        "IMPLICIT_IMPORT", "HPPEMIT_IGNORED", "NO_RETVAL", "USE_BEFORE_DEF", "FOR_LOOP_VAR_UNDEF", "UNIT_NAME_MISMATCH",
        "NO_CFG_FILE_FOUND", "IMPLICIT_VARIANTS", "UNICODE_TO_LOCALE", "LOCALE_TO_UNICODE", "IMAGEBASE_MULTIPLE",
        "SUSPICIOUS_TYPECAST", "PRIVATE_PROPACCESSOR", "UNSAFE_TYPE", "UNSAFE_CODE", "UNSAFE_CAST", "OPTION_TRUNCATED",
        "WIDECHAR_REDUCED", "DUPLICATES_IGNORED", "UNIT_INIT_SEQ", "LOCAL_PINVOKE", "MESSAGE_DIRECTIVE",
        "TYPEINFO_IMPLICITLY_ADDED", "RLINK_WARNING", "IMPLICIT_STRING_CAST", "IMPLICIT_STRING_CAST_LOSS",
        "EXPLICIT_STRING_CAST", "EXPLICIT_STRING_CAST_LOSS", "CVT_WCHAR_TO_ACHAR", "CVT_NARROWING_STRING_LOST",
        "CVT_ACHAR_TO_WCHAR", "CVT_WIDENING_STRING_LOST", "NON_PORTABLE_TYPECAST", "XML_WHITESPACE_NOT_ALLOWED",
        "XML_UNKNOWN_ENTITY", "XML_INVALID_NAME_START", "XML_INVALID_NAME", "XML_EXPECTED_CHARACTER", "XML_CREF_NO_RESOLVE",
        "XML_NO_PARM", "XML_NO_MATCHING_PARM", "IMMUTABLE_STRINGS", "COMBINING_SIGNED_UNSIGNED64", "UNKNOWN_CUSTOM_ATTRIBUTE",
        "LOST_EXTENDED_PRECISION", "IMPLICIT_INTEGER_CAST_LOSS", "IMPLICIT_CONVERSION_LOSS", "UNSAFE_VOID_POINTER",
    };

    /// <summary>
    /// The settings after {$WARN NAME ON|OFF|ERROR|DEFAULT}, read as dcc64 37.0 reads it: the name and the switch each a run
    /// of letters, digits and underscores after blanks, in any case of letters, anything after the switch ignored; null
    /// where it is not, with the text its E1030 names (<paramref name="invalid"/>): the name where dcc64 knows no warning of
    /// it (warnNames: 'BOGUS' as written, '1012' for a number, empty where none starts there), 'WARN' where the switch is not
    /// one of those (TO-DO-PAS "Native Pascal: E1030 for a $WARN Name dcc64 Does Not Know", its probes).
    /// </summary>
    internal CompilerSettings? WithWarn(string argument, out string invalid)
    {
        int i = 0;
        var name = WarnWord(argument, ref i);
        invalid = name;
        if (!warnNames.Contains(name)) return null;
        var state = WarnWord(argument, ref i).ToUpperInvariant();
        invalid = "WARN";
        if (state is not ("ON" or "OFF" or "ERROR" or "DEFAULT")) return null;
        return WithOption("WARN:" + name.ToUpperInvariant(), state);
    }

    /// <summary>A {$WARN} word (WithWarn): the blanks from <paramref name="i"/> skipped, then the letters, digits and underscores after them, <paramref name="i"/> moved past them.</summary>
    static string WarnWord(string text, ref int i)
    {
        while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
        int start = i;
        while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] == '_')) i++;
        return text.Substring(start, i - start);
    }

    /// <summary>The names of the RTTI options: which visibilities' methods, fields and properties System.Rtti describes.</summary>
    public const string RttiMethods = "RTTIMETHODS", RttiFields = "RTTIFIELDS", RttiProperties = "RTTIPROPERTIES", RttiExplicit = "RTTIEXPLICIT";

    /// <summary>
    /// Which visibilities' members of a kind ({$RTTI}'s METHODS, FIELDS or PROPERTIES) System.Rtti describes where the type
    /// is declared, private, protected, public and published in order; Delphi's defaults where no directive set them: all
    /// fields, public and published methods and properties.
    /// </summary>
    public bool[] RttiVisibilities(string kind) =>
        Option(kind) is { Length: 4 } mask ? [.. mask.Select(c => c == '1')] : kind == RttiFields ? [true, true, true, true] : [false, false, true, true];

    /// <summary>Whether {$RTTI EXPLICIT} is in force: a class's ancestors' settings not added to its own.</summary>
    public bool RttiIsExplicit => Option(RttiExplicit) == "ON";

    /// <summary>
    /// The settings after {$RTTI INHERIT|EXPLICIT [METHODS(set)] [FIELDS(set)] [PROPERTIES(set)]}, each set Delphi's: a set
    /// constructor of vcPrivate, vcProtected, vcPublic and vcPublished (with ranges), or DefaultMethodRttiVisibility,
    /// DefaultFieldRttiVisibility or DefaultPropertyRttiVisibility; a kind left out keeps its setting. Null where the
    /// argument is not one.
    /// </summary>
    internal CompilerSettings? WithRtti(string argument)
    {
        var tokens = new List<string>();
        for (int i = 0; i < argument.Length;)
        {
            char c = argument[i];
            if (char.IsWhiteSpace(c)) i++;
            else if (char.IsLetterOrDigit(c) || c == '_')
            {
                int start = i;
                while (i < argument.Length && (char.IsLetterOrDigit(argument[i]) || argument[i] == '_')) i++;
                tokens.Add(argument[start..i].ToUpperInvariant());
            }
            else if (c == '.' && i + 1 < argument.Length && argument[i + 1] == '.')
            {
                tokens.Add("..");
                i += 2;
            }
            else if (c is '(' or ')' or '[' or ']' or ',')
            {
                tokens.Add(c.ToString());
                i++;
            }
            else return null;
        }
        int at = 0;
        string? Next() => at < tokens.Count ? tokens[at++] : null;
        if (Next() is not ("INHERIT" or "EXPLICIT") || tokens[0] is not { } mode) return null;
        var settings = WithOption(RttiExplicit, mode == "EXPLICIT" ? "ON" : "OFF");
        string[] names = ["VCPRIVATE", "VCPROTECTED", "VCPUBLIC", "VCPUBLISHED"];
        while (at < tokens.Count)
        {
            var kind = Next() switch { "METHODS" => RttiMethods, "FIELDS" => RttiFields, "PROPERTIES" => RttiProperties, _ => null };
            if (kind is null || Next() != "(") return null;
            var mask = new char[] { '0', '0', '0', '0' };
            switch (Next())
            {
                case "DEFAULTMETHODRTTIVISIBILITY" or "DEFAULTPROPERTYRTTIVISIBILITY":
                    mask = ['0', '0', '1', '1'];
                    break;
                case "DEFAULTFIELDRTTIVISIBILITY":
                    mask = ['1', '1', '1', '1'];
                    break;
                case "[":
                    if (at < tokens.Count && tokens[at] == "]")
                    {
                        at++;
                        break;
                    }
                    while (true)
                    {
                        int low = Array.IndexOf(names, Next() ?? ""), high = low;
                        if (low < 0) return null;
                        if (at < tokens.Count && tokens[at] == "..")
                        {
                            at++;
                            high = Array.IndexOf(names, Next() ?? "");
                            if (high < low) return null;
                        }
                        for (int v = low; v <= high; v++) mask[v] = '1';
                        var separator = Next();
                        if (separator == "]") break;
                        if (separator != ",") return null;
                    }
                    break;
                default:
                    return null;
            }
            if (Next() != ")") return null;
            settings = settings.WithOption(kind, new string(mask));
        }
        return settings;
    }

    internal static string FirstWord(string text)
    {
        int i = 0;
        while (i < text.Length && !char.IsWhiteSpace(text[i])) i++;
        return text.Substring(0, i);
    }
}
