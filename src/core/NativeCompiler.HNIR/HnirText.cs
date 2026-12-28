// A module as text (TO-DO "Tooling: HNIR and LNIR as Text"): a structured pseudo-source of HNIR's tree, deterministic,
// for reading, searching and diffing what the frontend, the specializer and the lifetime lowering produce. The grammar is
// in this project's implementation.md: declarations one header line each with their flags in brackets, statements
// indented and nested, expressions inline, names quoted where they hold what would end them. A module after the lifetime
// lowering (LifetimesExplicit) is LNIR: the same text with its retains and releases.
//
// The writer puts each piece of a line straight into a buffer of its own (Text), which it hands on in chunks: as UTF-8
// to a stream, to a text writer, or into a string (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at
// Speed"). It makes no string of a line, an expression or a type, and reads its buffers through locals: natively a
// string built of parts, a StringBuilder, a TextWriter and an array read through a field each cost many times the CLR's.
using System.Globalization;
using System.Text;

namespace NativeCompiler.Hnir;

/// <summary>How a listing is written: with each span as a trailing comment (`; file:line`), which Locate turns into a line.</summary>
public sealed record HnirTextOptions
{
    /// <summary>Whether declarations and statements carry their source spans as comments; off, listings compare across edits of the source.</summary>
    public bool Spans { get; init; } = true;
    /// <summary>A span's place as the comment shows it (`file:line`); by default the document and the offset, `file@offset`.</summary>
    public Func<SourceSpan, string>? Locate { get; init; }
}

public static class HnirText
{
    /// <summary>The module's listing.</summary>
    public static string Write(Module module, HnirTextOptions? options = null)
    {
        var text = new Text(null, null);
        new Writer(text, options ?? new HnirTextOptions()).Module(module);
        return text.ToText();
    }

    /// <summary>Writes the module's listing, line by line, \n-terminated, which a large module needs.</summary>
    public static void Write(Module module, TextWriter output, HnirTextOptions? options = null)
    {
        var text = new Text(output, null);
        new Writer(text, options ?? new HnirTextOptions()).Module(module);
        text.Finish();
    }

    /// <summary>Writes the module's listing to a stream as UTF-8 without a preamble, as a StreamWriter of UTF8Encoding(false) would.</summary>
    public static void Write(Module module, Stream output, HnirTextOptions? options = null)
    {
        var text = new Text(null, output);
        new Writer(text, options ?? new HnirTextOptions()).Module(module);
        text.Finish();
    }

    /// <summary>A name as the listing writes it: as it is, or quoted where it holds what would end it (a space, a parenthesis, a comma).</summary>
    public static string Name(string name) => IsPlain(name) ? name : Quoted(name);

    /// <summary>Whether a name is written as it is: letters, digits and the punctuation of names, not starting as a number or an operator would.</summary>
    static bool IsPlain(string name)
    {
        if (name.Length == 0) return false;
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            // ASCII's letters and digits are its only ones; char.IsLetterOrDigit decides the rest.
            if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '.' or '$' or '<' or '>' or '`' or '+' or '[' or ']' or '!' or '@' or '#' or '-' or '~' or '&' or '*' or '?') continue;
            if (c < 128 || !char.IsLetterOrDigit(c)) return false;
        }
        var first = name[0];
        return !(first is >= '0' and <= '9' || first >= 128 && char.IsDigit(first)) && first is not ('-' or '&' or '*' or '~' or '!');
    }

    /// <summary>A string as a C# string literal: in double quotes, with C#'s escapes.</summary>
    public static string Quoted(string text)
    {
        var t = new Text(null, null);
        t.Quoted(text);
        return t.ToText();
    }

    /// <summary>
    /// The listing's characters, gathered in an array and handed on 64K at a time: to a text writer, as UTF-8 bytes to a
    /// stream, or kept for a string. Each method reads the arrays into locals once.
    /// </summary>
    sealed class Text(TextWriter? writer, Stream? stream)
    {
        const int Chunk = 1 << 16;
        char[] _chars = new char[Chunk];
        int _length;
        // UTF-8 takes three bytes a char at most (a surrogate pair four for its two).
        readonly byte[]? _bytes = stream is null ? null : new byte[3 * Chunk + 4];
        static readonly string[] s_hex = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "a", "b", "c", "d", "e", "f"];

        public void Put(string s)
        {
            var n = s.Length;
            var at = _length;
            var chars = _chars;
            if (n > chars.Length - at)
            {
                if (writer is null && stream is null) chars = Grow(n);
                else
                {
                    Spill(false);
                    at = _length;
                    chars = _chars;
                    if (n > chars.Length - at)
                    {
                        // Longer than a chunk: in pieces.
                        for (var start = 0; start < n;)
                        {
                            var piece = Math.Min(n - start, chars.Length - _length);
                            at = _length;
                            for (var i = 0; i < piece; i++) chars[at + i] = s[start + i];
                            _length = at + piece;
                            start += piece;
                            if (_length == chars.Length) Spill(false);
                        }
                        return;
                    }
                }
            }
            for (var i = 0; i < n; i++) chars[at + i] = s[i];
            _length = at + n;
        }

        public void Put(char c)
        {
            var chars = _chars;
            var at = _length;
            if (at == chars.Length)
            {
                if (writer is null && stream is null) chars = Grow(1);
                else
                {
                    Spill(false);
                    chars = _chars;
                    at = _length;
                }
            }
            chars[at] = c;
            _length = at + 1;
        }

        /// <summary>Part of a string: count characters from start.</summary>
        public void Put(string s, int start, int count)
        {
            var at = _length;
            var chars = _chars;
            if (count > chars.Length - at)
            {
                Put(s.Substring(start, count));
                return;
            }
            for (var i = 0; i < count; i++) chars[at + i] = s[start + i];
            _length = at + count;
        }

        static readonly string s_spaces = new(' ', 256);

        public void Spaces(int count)
        {
            var spaces = s_spaces;
            for (; count > spaces.Length; count -= spaces.Length) Put(spaces);
            Put(spaces, 0, count);
        }

        /// <summary>An integer as long.ToString(CultureInfo.InvariantCulture) writes it.</summary>
        public void Int(long value)
        {
            if (value < 0)
            {
                if (value == long.MinValue)
                {
                    Put("-9223372036854775808");
                    return;
                }
                Put('-');
                value = -value;
            }
            long divisor = 1;
            while (value / divisor >= 10) divisor *= 10;
            for (; divisor > 0; divisor /= 10) Put((char)('0' + (int)(value / divisor % 10)));
        }

        /// <summary>A name: as it is, or quoted.</summary>
        public void Name(string name)
        {
            if (IsPlain(name)) Put(name);
            else Quoted(name);
        }

        /// <summary>
        /// A string as a C# string literal. The characters between escapes are put as runs: a specialized module's names are
        /// quoted, and natively putting each character on its own was nearly half the listing (TO-DO "Self-Hosting:
        /// Specialization and HNIR's Forms Natively at Speed").
        /// </summary>
        public void Quoted(string text)
        {
            Put('"');
            var run = 0;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                var escape = c switch
                {
                    '"' => "\\\"",
                    '\\' => "\\\\",
                    '\n' => "\\n",
                    '\r' => "\\r",
                    '\t' => "\\t",
                    '\0' => "\\0",
                    _ => null,
                };
                if (escape is null && !Escaped(c)) continue;
                if (i > run) Put(text, run, i - run);
                if (escape is not null) Put(escape);
                else Unit(c);
                run = i + 1;
            }
            if (text.Length > run) Put(text, run, text.Length - run);
            Put('"');
        }

        /// <summary>
        /// Whether a char is written as its unit: a control char (Unicode's Cc, U+0000 to U+001F and U+007F to U+009F, which
        /// is `char.IsControl`) or a surrogate. Tested by its ranges: natively `char.IsControl` searches the Unicode table.
        /// </summary>
        public static bool Escaped(char c) => c < ' ' || c >= '\u007f' && c <= '\u009f' || c >= '\ud800' && c <= '\udfff';

        /// <summary>A UTF-16 unit as \u and four lowercase hexadecimal digits.</summary>
        public void Unit(char c)
        {
            Put("\\u");
            Put(s_hex[(c >> 12) & 0xF]);
            Put(s_hex[(c >> 8) & 0xF]);
            Put(s_hex[(c >> 4) & 0xF]);
            Put(s_hex[c & 0xF]);
        }

        char[] Grow(int needed)
        {
            var chars = _chars;
            var size = chars.Length * 2;
            while (size - _length < needed) size *= 2;
            var larger = new char[size];
            var n = _length;
            for (var i = 0; i < n; i++) larger[i] = chars[i];
            _chars = larger;
            return larger;
        }

        /// <summary>Hands the characters on; a high surrogate at the end waits for its pair unless this is the end.</summary>
        void Spill(bool end)
        {
            var chars = _chars;
            var n = _length;
            if (writer is not null)
            {
                writer.Write(chars, 0, n);
                _length = 0;
                return;
            }
            var bytes = _bytes!;
            var b = 0;
            var i = 0;
            var held = false;
            while (i < n)
            {
                int c = chars[i];
                if (c < 0x80)
                {
                    bytes[b++] = (byte)c;
                    i++;
                }
                else if (c < 0x800)
                {
                    bytes[b++] = (byte)(0xC0 | (c >> 6));
                    bytes[b++] = (byte)(0x80 | (c & 0x3F));
                    i++;
                }
                else if (c is >= 0xD800 and <= 0xDBFF && i + 1 < n && chars[i + 1] is >= (char)0xDC00 and <= (char)0xDFFF)
                {
                    var code = 0x10000 + ((c - 0xD800) << 10) + (chars[i + 1] - 0xDC00);
                    bytes[b++] = (byte)(0xF0 | (code >> 18));
                    bytes[b++] = (byte)(0x80 | ((code >> 12) & 0x3F));
                    bytes[b++] = (byte)(0x80 | ((code >> 6) & 0x3F));
                    bytes[b++] = (byte)(0x80 | (code & 0x3F));
                    i += 2;
                }
                else if (c is >= 0xD800 and <= 0xDBFF && i + 1 == n && !end)
                {
                    held = true;
                    break;
                }
                else
                {
                    // A lone surrogate is U+FFFD, as UTF8Encoding's replacement makes it.
                    if (c is >= 0xD800 and <= 0xDFFF) c = 0xFFFD;
                    bytes[b++] = (byte)(0xE0 | (c >> 12));
                    bytes[b++] = (byte)(0x80 | ((c >> 6) & 0x3F));
                    bytes[b++] = (byte)(0x80 | (c & 0x3F));
                    i++;
                }
            }
            stream!.Write(bytes, 0, b);
            if (held)
            {
                chars[0] = chars[n - 1];
                _length = 1;
            }
            else _length = 0;
        }

        /// <summary>Hands on what is left.</summary>
        public void Finish()
        {
            Spill(true);
            if (writer is not null) writer.Flush();
            else stream!.Flush();
        }

        public string ToText() => new(_chars, 0, _length);
    }

    sealed class Writer(Text t, HnirTextOptions options)
    {
        int _indent;

        /// <summary>A line's start: its indentation.</summary>
        void Begin() => t.Spaces(2 * _indent);

        /// <summary>A line's end: its span as a comment, where spans are written, and the newline.</summary>
        void End(SourceSpan? span = null)
        {
            if (options.Spans && span is { } s)
            {
                t.Put("  ; ");
                if (options.Locate is { } locate) t.Put(locate(s));
                else
                {
                    t.Put(s.Document);
                    t.Put('@');
                    t.Int(s.Start);
                }
            }
            t.Put('\n');
        }

        void Line(string text, SourceSpan? span = null)
        {
            Begin();
            t.Put(text);
            End(span);
        }

        /// <summary>Flags in brackets, those not null, after a space; nothing where all are null.</summary>
        void Flags(params string?[] flags)
        {
            var first = true;
            foreach (var f in flags)
            {
                if (f is null) continue;
                t.Put(first ? " [" : ", ");
                t.Put(f);
                first = false;
            }
            if (!first) t.Put(']');
        }

        /// <summary>Type arguments in angle brackets; nothing for none.</summary>
        void Arguments(IEnumerable<HType> types)
        {
            var first = true;
            foreach (var type in types)
            {
                t.Put(first ? "<" : ", ");
                Type(type);
                first = false;
            }
            if (!first) t.Put('>');
        }

        void Arguments(System.Collections.Immutable.ImmutableArray<HType> types)
        {
            if (types.IsDefaultOrEmpty) return;
            var items = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(types)!;
            for (var i = 0; i < items.Length; i++)
            {
                t.Put(i == 0 ? "<" : ", ");
                Type(items[i]);
            }
            t.Put('>');
        }

        static readonly string[] s_primitives = [.. Enum.GetValues<PrimitiveKind>().Select(k => k.ToString().ToLowerInvariant())];

        /// <summary>A type as its ToString writes it.</summary>
        void Type(HType type)
        {
            switch (type)
            {
                case PrimitiveType p:
                    var kind = (int)p.Kind;
                    var names = s_primitives;
                    if (kind >= 0 && kind < names.Length) t.Put(names[kind]);
                    else t.Put(p.ToString());
                    break;
                case ClassType c: t.Put(c.Name); Display(c.TypeArguments); break;
                case ClassHandleType h: t.Put("class("); t.Put(h.Class); Display(h.TypeArguments); t.Put(')'); break;
                case StructType s: t.Put(s.Name); Display(s.TypeArguments); break;
                case InterfaceType i: t.Put(i.Name); Display(i.TypeArguments); break;
                case ArrayType a: Type(a.Element); t.Put("[]"); break;
                case StringType: t.Put("string"); break;
                case ObjectType: t.Put("object"); break;
                case VoidType: t.Put("void"); break;
                case NullType: t.Put("null"); break;
                case EnumType e: t.Put(e.Name); break;
                // A type argument of a language's own type over another's HNIR type (generics' section 12.2): distinct(Unit.TCount: i32).
                case DistinctType d: t.Put("distinct("); t.Put(d.Name); Display(d.TypeArguments); t.Put(": "); Type(d.Underlying); t.Put(')'); break;
                case TypeParameterType p: t.Put(p.Name); break;
                case NullableType n: Type(n.Value); t.Put('?'); break;
                case PointerType p: Type(p.Element); t.Put('*'); break;
                case DelegateType d:
                    t.Put("delegate");
                    if (d.CallingConvention != CallConvention.Default) { t.Put('['); t.Put(d.CallingConvention.ToString().ToLowerInvariant()); t.Put(']'); }
                    t.Put('(');
                    for (var i = 0; i < d.Parameters.Length; i++)
                    {
                        if (i > 0) t.Put(", ");
                        if (d.IsByRef(i)) t.Put("ref ");
                        if (d.IsInPlace(i)) t.Put("in-place-where-in-memory ");
                        Type(d.Parameters[i]);
                    }
                    t.Put(") -> ");
                    Type(d.Return);
                    break;
                default: t.Put(type.ToString()); break;
            }
        }

        /// <summary>Generic.Display: type arguments in square brackets; nothing for none.</summary>
        void Display(System.Collections.Immutable.ImmutableArray<HType> arguments)
        {
            if (arguments.IsEmpty) return;
            var items = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(arguments)!;
            t.Put('[');
            for (var i = 0; i < items.Length; i++)
            {
                if (i > 0) t.Put(", ");
                Type(items[i]);
            }
            t.Put(']');
        }

        // ----- Declarations -----

        public void Module(Module m)
        {
            Begin();
            t.Put("module ");
            t.Name(m.Name);
            Flags(m.LifetimesExplicit ? "lifetimes-explicit" : null, m.InitializeOnFirstUse ? "initialize-on-first-use" : null, m.ResultsGiven ? "results-given" : null);
            End();
            _indent++;
            Begin(); t.Put("language "); t.Name(m.SourceLanguage); End();
            Line("contract " + m.Contract);
            Line("capabilities " + string.Join(", ", m.Capabilities.OrderBy(c => c, StringComparer.Ordinal)));
            if (m.RootClass is { } root) { Begin(); t.Put("root "); t.Name(root); End(); }
            if (m.ValuesRoot) Line("values-root");
            foreach (var r in m.RootMethods) { Begin(); t.Put("root-method "); t.Name(r.Class); t.Put(' '); t.Name(r.Role); t.Put(' '); t.Name(r.Function); End(); }
            if (m.ExceptionModel is { } em)
            {
                Begin(); t.Put("exception-model "); t.Name(em.Class);
                if (em.MessageField is { } mf) { t.Put(" message-field "); t.Name(mf); }
                if (em.MessageGetter is { } mg) { t.Put(" message-getter "); t.Name(mg); }
                if (em.InnerField is { } inf) { t.Put(" inner-field "); t.Name(inf); }
                if (em.ToStringMethod is { } ts) { t.Put(" to-string "); t.Name(ts); }
                if (em.GetBaseExceptionMethod is { } gbe) { t.Put(" get-base "); t.Name(gbe); }
                if (em.StackTraceGetter is { } stg) { t.Put(" stack-trace "); t.Name(stg); }
                End();
                foreach (var sc in em.SharedClasses) { Begin(); t.Put("shared-exception "); t.Name(sc.Role); t.Put(' '); t.Name(sc.Class); End(); }
            }
            if (m.ExceptionHooks is { } eh)
            {
                Begin(); t.Put("exception-hooks");
                if (eh.Thrown is { } thrownHook) { t.Put(" thrown "); t.Name(thrownHook); }
                if (eh.Caught is { } caughtHook) { t.Put(" caught "); t.Name(caughtHook); }
                if (eh.Released is { } releasedHook) { t.Put(" released "); t.Name(releasedHook); }
                if (eh.Acquired is { } acquiredHook) { t.Put(" acquired "); t.Name(acquiredHook); }
                if (eh.Unacquired is { } unacquiredHook) { t.Put(" unacquired "); t.Name(unacquiredHook); }
                if (eh.ClearRaised is { } clearHook) { t.Put(" clear-raised "); t.Name(clearHook); }
                End();
            }
            if (m.EntryPoint is { } entry) { Begin(); t.Put("entry "); t.Name(entry); End(); }
            if (m.UnhandledHandler is { } handler) { Begin(); t.Put("unhandled "); t.Name(handler); End(); }
            foreach (var d in m.DataInitializers) { Begin(); t.Put("data-initializer "); t.Name(d); End(); }
            foreach (var i in m.Initializers) { Begin(); t.Put("initializer "); t.Name(i); End(); }
            foreach (var i in m.FirstUseInitializers) { Begin(); t.Put("first-use "); t.Name(i); End(); }
            foreach (var f in m.Finalizers) { Begin(); t.Put("finalizer "); t.Name(f); End(); }
            foreach (var a in m.InitializeAfter) { Begin(); t.Put("initialize-after "); t.Name(a); End(); }
            foreach (var w in m.WholeProgram) { Begin(); t.Put("whole-program "); t.Name(w); End(); }
            if (m.LibraryNotification is { } notification) { Begin(); t.Put("library-notification "); t.Name(notification); End(); }
            foreach (var e in m.Exports)
            {
                Begin();
                t.Put("export ");
                t.Name(e.Function);
                if (e.Name is { } exported) { t.Put(" as "); t.Name(exported); }
                if (e.Ordinal != 0) t.Put(" index " + e.Ordinal);
                End();
            }
            foreach (var (failure, thrown) in m.Failures.OrderBy(f => f.Key))
            {
                Begin();
                t.Put("failure ");
                t.Put(failure.ToString());
                t.Put(' ');
                t.Name(thrown.Class);
                t.Put(' ');
                t.Name(thrown.Constructor);
                if (thrown.Detailed is { } detailed) { t.Put(" detailed "); t.Name(detailed); }
                if (thrown.FaultConstructor is { } fault) { t.Put(" fault "); t.Name(fault); }
                End();
            }
            foreach (var v in m.ValueMethods)
            {
                Begin();
                t.Put("value-method ");
                Type(v.Type);
                t.Put(' ');
                t.Name(v.Method);
                t.Put(" -> ");
                t.Name(v.Function);
                End();
            }
            foreach (var v in m.ValueInterfaces)
            {
                Begin();
                t.Put("value-interface ");
                Type(v.Type);
                t.Put(' ');
                Type(v.Interface);
                End();
                Implementations(v.Implementations);
            }
            foreach (var a in m.ArrayInterfaces)
            {
                Begin();
                t.Put("array-interface ");
                t.Name(a.Interface);
                if (a.Element is { } element) { t.Put(" element "); Type(element); }
                End();
                Implementations(a.Implementations);
            }
            // The type information templates ask for (generics' section 12.5): `type-info Unit.TBox<T>[T] global $typeinfo kind 7 name "TBox<{0:d}>"`.
            foreach (var e in m.TypeInfos)
            {
                Begin();
                t.Put("type-info ");
                Type(e.Type);
                if (e.Global is { } global) { t.Put(" global "); t.Name(global); }
                t.Put(" kind ");
                t.Int(e.Kind);
                if (e.Name is { } described) { t.Put(" name "); t.Quoted(described); }
                End();
                _indent++;
                TypeParameters(e.TypeParameters);
                _indent--;
            }
            _indent--;
            foreach (var c in m.Classes) Class(c);
            foreach (var s in m.Structs) Struct(s);
            foreach (var i in m.Interfaces) Interface(i);
            foreach (var g in m.Globals) Global(g);
            foreach (var f in m.Functions) Function(f);
            // The debug data's languages and source files (Documents/architecture/native-debug-info-v1-draft.md, section 4.4), where
            // spans are written: a listing without them compares across edits of the source, and across builds that make them.
            if (!options.Spans) return;
            foreach (var l in m.Languages) { Begin(); t.Put("dwarf-language "); t.Name(l.Id); t.Put(' '); t.Name(l.Dwarf); End(); }
            foreach (var f in m.SourceFiles)
            {
                Begin();
                t.Put("source-file ");
                t.Name(f.Document);
                t.Put(" lines ");
                t.Int(f.LineLengths.IsDefault ? 0 : f.LineLengths.Length);
                if (f.Checksum.Length > 0)
                {
                    // Hex digits as they are, a name's rule aside (one starts with a digit); anything else quoted.
                    t.Put(" sha256 ");
                    if (f.Checksum.All(char.IsAsciiHexDigit)) t.Put(f.Checksum);
                    else t.Quoted(f.Checksum);
                }
                if (f.Path is { } path) { t.Put(" path "); t.Name(path); }
                End();
            }
            // The enums the variables' debug types name (debug information's part 5): `enum-debug Color: i32 Red 0, Green 1`.
            foreach (var e in m.Enums)
            {
                Begin();
                t.Put("enum-debug ");
                t.Name(e.Name);
                t.Put(": ");
                Type(e.Underlying);
                for (var i = 0; i < e.Members.Length; i++)
                {
                    t.Put(i == 0 ? " " : ", ");
                    t.Name(e.Members[i].Name);
                    t.Put(' ');
                    t.Put(e.Members[i].Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                End();
            }
        }

        /// <summary>
        /// A variable's debug data after its type, where spans are written (the draft's section 4.4): ` = name @declared in scope`,
        /// each place as a span's comment shows it (`file:line`, else `file@offset`), the scope from its start to its last character,
        /// the end without the start's document where both name it (`in Program.cs:10-15`).
        /// </summary>
        void Debug(VariableDebug? debug)
        {
            if (!options.Spans || debug is null) return;
            t.Put(" = ");
            t.Name(debug.Name);
            if (debug.Declared is { } declared)
            {
                t.Put(" @");
                t.Put(Located(declared));
            }
            if (debug.Scope is { } scope)
            {
                var start = Located(scope);
                var end = Located(new SourceSpan(scope.Document, scope.Length > 0 ? scope.Start + scope.Length - 1 : scope.Start, 0));
                t.Put(" in ");
                t.Put(start);
                t.Put('-');
                var (from, to) = (NumberAt(start), NumberAt(end));
                var oneFile = from == to && from < start.Length && to < end.Length && string.CompareOrdinal(start, 0, end, 0, from) == 0;
                t.Put(oneFile ? end[to..] : end);
            }
            // Debug information's part 5: the type the debugger shows (` as Color`), and the variables kept in fields of what it refers
            // to, each its field and its own debug data (` holds (seed = seed @Program.cs:5 in Program.cs:3-9)`).
            if (debug.Type is { } type)
            {
                t.Put(" as ");
                Type(type);
            }
            if (!debug.Held.IsDefaultOrEmpty)
            {
                t.Put(" holds (");
                for (var i = 0; i < debug.Held.Length; i++)
                {
                    if (i > 0) t.Put(", ");
                    t.Name(debug.Held[i].Field);
                    Debug(debug.Held[i].Debug);
                }
                t.Put(')');
            }
        }

        /// <summary>A span's place as its comment shows it: `file:line` where Locate gives it, else `file@offset`.</summary>
        string Located(SourceSpan span) => options.Locate is { } locate ? locate(span) : span.Document + "@" + span.Start;

        /// <summary>Where the digits a place ends with begin: its length where it ends with none.</summary>
        static int NumberAt(string place)
        {
            var at = place.Length;
            while (at > 0 && char.IsAsciiDigit(place[at - 1])) at--;
            return at;
        }

        void Implementations(IEnumerable<Implementation> implementations)
        {
            _indent++;
            foreach (var i in implementations)
            {
                Begin();
                t.Put("implementation ");
                t.Name(i.InterfaceMethod);
                Arguments(i.InterfaceTypeArguments);
                if (i.Via is not null)
                {
                    t.Put(" via ");
                    t.Name(i.Via);
                }
                t.Put(" -> ");
                t.Name(i.Function);
                End();
            }
            _indent--;
        }

        // The array itself, not an IEnumerable: natively each declaration's boxed it and made its enumerator, for none in a
        // specialized module (TO-DO "Self-Hosting: The Compiler's Own Allocations").
        void TypeParameters(System.Collections.Immutable.ImmutableArray<TypeParameterDef> parameters)
        {
            foreach (var p in parameters)
            {
                var constraints = Enum.GetValues<TypeParameterConstraints>().Where(c => c != TypeParameterConstraints.None && p.Constraints.HasFlag(c))
                    .Select(c => c.ToString().ToLowerInvariant()).ToList();
                if (p.Variance != TypeParameterVariance.None) constraints.Insert(0, p.Variance.ToString().ToLowerInvariant());
                Begin();
                t.Put("type-parameter ");
                t.Name(p.Name);
                var first = true;
                void Bound()
                {
                    t.Put(first ? " : " : ", ");
                    first = false;
                }
                if (p.BaseClass is { } b) { Bound(); Type(b); }
                foreach (var i in p.Interfaces) { Bound(); Type(i); }
                foreach (var c in p.ConvertsTo) { Bound(); t.Name(c); }
                Flags([.. constraints]);
                End();
            }
        }

        public void Class(ClassDef c)
        {
            Begin();
            t.Put("class ");
            t.Name(c.Name);
            if (c.Base is { } b)
            {
                t.Put(" : ");
                t.Name(b);
                Arguments(c.BaseTypeArguments);
            }
            Flags(c.Counted ? "counted" : null, c.Sealed ? "sealed" : null);
            End(c.Span);
            _indent++;
            TypeParameters(c.TypeParameters);
            if (c.RuntimeName is { } runtime) { Begin(); t.Put("runtime-name "); t.Quoted(runtime); End(); }
            if (c.Initializer is { } initializer) { Begin(); t.Put("initializer "); t.Name(initializer); End(); }
            // The class's descriptor data (Documents/architecture/object-model-v1-draft.md, section 4.2), none for a class without it.
            if (c.TypeInfo is { } typeInfo) { Begin(); t.Put("type-info "); t.Name(typeInfo); End(); }
            foreach (var m in c.Messages) { Begin(); t.Put("message "); t.Int(m.Id); t.Put(' '); t.Name(m.Function); End(); }
            foreach (var d in c.Delegations) { Begin(); t.Put("delegates "); t.Name(d.Interface); t.Put(' '); t.Name(d.Getter); End(); }
            // Its own constructors alone make its objects (the draft's section 4.5): the line, then those a handle makes them by.
            if (c.OwnConstructors is { } own)
            {
                Begin();
                t.Put("own-constructors");
                foreach (var k in own.Constructors) { t.Put(' '); t.Name(k); }
                End();
            }
            // Each listed interface with its table's slot where the class names one (ClassDef.Slots), then a slot of an interface it does not list.
            foreach (var i in c.Interfaces)
            {
                Begin();
                t.Put("implements ");
                t.Name(i);
                foreach (var s in c.Slots)
                    if (s.Interface == i) { t.Put(" slot "); t.Int(s.Slot); }
                End();
            }
            foreach (var i in c.ConstructedInterfaces) { Begin(); t.Put("implements "); Type(i); End(); }
            foreach (var s in c.Slots)
                if (!c.Interfaces.Contains(s.Interface)) { Begin(); t.Put("slot "); t.Name(s.Interface); t.Put(' '); t.Int(s.Slot); End(); }
            foreach (var f in c.Fields) Field(f);
            _indent--;
            Implementations(c.Implementations);
        }

        void Field(Field f)
        {
            Begin();
            t.Put("field ");
            t.Name(f.Name);
            t.Put(": ");
            Type(f.Type);
            End();
        }

        public void Struct(StructDef s)
        {
            Begin();
            t.Put("struct ");
            t.Name(s.Name);
            End(s.Span);
            _indent++;
            TypeParameters(s.TypeParameters);
            if (s.RuntimeName is { } runtime) { Begin(); t.Put("runtime-name "); t.Quoted(runtime); End(); }
            if (s.Initializer is { } initializer) { Begin(); t.Put("initializer "); t.Name(initializer); End(); }
            if (s.Finalizer is { } finalizer) { Begin(); t.Put("finalizer "); t.Name(finalizer); End(); }
            if (s.ValueInitializer is { } valueInitializer) { Begin(); t.Put("value-initializer "); t.Name(valueInitializer); End(); }
            if (s.Assigner is { } assigner) { Begin(); t.Put("assigner "); t.Name(assigner); End(); }
            if (s.ObjectField is { } objectField) { Begin(); t.Put("object-field "); t.Name(objectField); End(); }
            if (s.ObjectCast is { } objectCast) { Begin(); t.Put("object-cast "); t.Name(objectCast); End(); }
            if (s.ObjectTest is { } objectTest) { Begin(); t.Put("object-test "); t.Name(objectTest); End(); }
            if (s.FixedArray) { Begin(); t.Put("fixed-array"); End(); }
            if (s.Alignment > 0) { Begin(); t.Put("alignment "); t.Int(s.Alignment); End(); }
            foreach (var i in s.Interfaces) { Begin(); t.Put("implements "); t.Name(i); End(); }
            foreach (var i in s.ConstructedInterfaces) { Begin(); t.Put("implements "); Type(i); End(); }
            foreach (var f in s.Fields) Field(f);
            _indent--;
            Implementations(s.Implementations);
        }

        public void Interface(InterfaceDef i)
        {
            Begin();
            t.Put("interface ");
            t.Name(i.Name);
            Flags(i.Counted ? "counted" : null, i.ComId is { } comId ? "com " + comId : null, i.Guid is { } guid ? "guid " + guid : null);
            End();
            _indent++;
            TypeParameters(i.TypeParameters);
            if (i.RuntimeName is { } runtime) { Begin(); t.Put("runtime-name "); t.Quoted(runtime); End(); }
            if (i.Origin is { } origin)
            {
                Begin();
                t.Put("origin ");
                t.Name(origin);
                Arguments(i.OriginArguments);
                if (i.Variances.Any(v => v != TypeParameterVariance.None))
                    t.Put(" variances " + string.Join(", ", i.Variances.Select(v => v.ToString().ToLowerInvariant())));
                End();
            }
            foreach (var b in i.Bases) { Begin(); t.Put("base "); Type(b); End(); }
            if (i.Retain is { } retain) { Begin(); t.Put("retain "); t.Name(retain); End(); }
            if (i.Release is { } release) { Begin(); t.Put("release "); t.Name(release); End(); }
            if (i.Query is { } query) { Begin(); t.Put("query "); t.Name(query); End(); }
            foreach (var m in i.Methods) { Begin(); t.Put("slot "); t.Name(m); End(); }
            _indent--;
        }

        public void Global(Global g)
        {
            Begin();
            if (g.ThreadLocal) t.Put("thread-local ");
            t.Put("global ");
            t.Name(g.Name);
            t.Put(": ");
            Type(g.Type);
            // A global of constant bytes by their count and hash, not the bytes (Documents/architecture/core-math-library-v1-draft.md,
            // section 5.3): a listing compares two definitions, which the hash does, and a table of thousands of words would bury it.
            if (g.ReadOnly) t.Put(" readonly");
            if (g.HasData)
            {
                t.Put(" data ");
                t.Int(g.Data.Length);
                t.Put(" bytes sha256 ");
                t.Put(SourceFiles.Checksum(System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(g.Data)!));
            }
            if (g.Initial is { } initial)
            {
                t.Put(" = ");
                Expr(initial);
            }
            End(g.Span);
            _indent++;
            TypeParameters(g.TypeParameters);
            if (g.Initializer is { } initializer) { Begin(); t.Put("initializer "); t.Name(initializer); End(); }
            _indent--;
        }

        static readonly string[] s_kinds = [.. Enum.GetValues<FunctionKind>().Select(k => k.ToString().ToLowerInvariant())];

        public void Function(Function f)
        {
            Begin();
            t.Put("func ");
            var kind = (int)f.Kind;
            var kinds = s_kinds;
            t.Put(kind >= 0 && kind < kinds.Length ? kinds[kind] : f.Kind.ToString().ToLowerInvariant());
            t.Put(' ');
            t.Name(f.Name);
            t.Put('(');
            var parameters = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(f.Parameters)!;
            for (var i = 0; i < parameters.Length; i++)
            {
                var p = parameters[i];
                if (i > 0) t.Put(", ");
                if (p.ByRef) t.Put("ref ");
                if (p.InPlaceWhereInMemory) t.Put("in-place-where-in-memory ");
                t.Name(p.Name);
                t.Put(": ");
                Type(p.Type);
                Debug(p.Debug);
            }
            t.Put("): ");
            Type(f.Return);
            // Only where there is one: the flags' array was made for each function, most of which have none.
            if (f.IsAbstract || f.ReturnsByRef || f.NoInline || f.ProcessorVersions || f.NullPointersFault || f.Constructs || f.PreserveNone || f.CallingConvention != CallConvention.Default)
                Flags(f.IsAbstract ? "abstract" : null, f.ReturnsByRef ? "ref-return" : null, f.NoInline ? "noinline" : null, f.ProcessorVersions ? "processor-versions" : null,
                    f.NullPointersFault ? "null-faults" : null, f.Constructs ? "constructs" : null, f.PreserveNone ? "preserve-none" : null,
                    f.CallingConvention != CallConvention.Default ? "cc=" + f.CallingConvention.ToString().ToLowerInvariant() : null);
            End(f.Span);
            _indent++;
            // Its own language, where it is not its module's (a library's of another language joined into a program; the debug
            // information draft's section 4.4), with or without spans: two definitions of one name from two languages differ.
            if (f.Language is { } language) { Begin(); t.Put("language "); t.Name(language); End(); }
            if (f.Owner is { } owner) { Begin(); t.Put("owner "); t.Name(owner); End(); }
            if (f.Overrides is { } overridden) { Begin(); t.Put("overrides "); t.Name(overridden); End(); }
            if (f.ImportLibrary is { } library)
            {
                Begin(); t.Put("import "); t.Name(library); t.Put(' '); t.Name(f.ImportName ?? "");
                if (f.NeverCallsBack) t.Put(" [never-calls-back]");
                End();
            }
            TypeParameters(f.TypeParameters);
            var locals = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(f.Locals)!;
            for (var i = 0; i < locals.Length; i++)
            {
                var l = locals[i];
                Begin();
                t.Put("local ");
                t.Name(l.Name);
                t.Put(": ");
                Type(l.Type);
                Debug(l.Debug);
                if (l.ByRef) t.Put(" [by-ref]");
                End();
            }
            if (!f.IsAbstract && f.ImportLibrary is null)
            {
                _indent--;
                Line("{");
                _indent++;
                Statements(f.Body);
                _indent--;
                Line("}");
                _indent++;
            }
            _indent--;
        }

        // ----- Statements -----

        void Statements(Block b)
        {
            var statements = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(b.Statements);
            if (statements is null) return;
            for (var i = 0; i < statements.Length; i++) Stmt(statements[i]);
        }

        void Body(Block b)
        {
            _indent++;
            Statements(b);
            _indent--;
        }

        void Stmt(Stmt s)
        {
            switch (s)
            {
                case Block b:
                    Line("{", b.Span);
                    Body(b);
                    Line("}");
                    break;
                case If i:
                    Begin();
                    t.Put("if ");
                    Expr(i.Condition);
                    t.Put(" {");
                    End(i.Span);
                    Body(i.Then);
                    if (i.Else is { } otherwise)
                    {
                        Line("} else {");
                        Body(otherwise);
                    }
                    Line("}");
                    break;
                case While w:
                    Begin();
                    t.Put("while ");
                    Expr(w.Condition);
                    t.Put(" {");
                    End(w.Span);
                    Body(w.Body);
                    if (w.Step is { } step)
                    {
                        Line("} step {");
                        Body(step);
                    }
                    Line("}");
                    break;
                case BreakableBlock bb:
                    Line("breakable {", bb.Span);
                    Body(bb.Body);
                    Line("}");
                    break;
                case Try tr:
                    Line("try {", tr.Span);
                    Body(tr.Body);
                    foreach (var c in tr.Catches)
                    {
                        Begin();
                        t.Put("} ");
                        Catch(c);
                        t.Put(" {");
                        End();
                        Body(c.Body);
                    }
                    if (tr.Finally is { } finallyBlock)
                    {
                        Line("} finally {");
                        Body(finallyBlock);
                    }
                    Line("}");
                    break;
                default:
                    Begin();
                    Simple(s);
                    End(s.Span);
                    break;
            }
        }

        void Catch(Catch c)
        {
            t.Put("catch ");
            t.Name(c.ExceptionClass);
            if (c.AnyObject) t.Put(" [any-object]");
            if (c.Local is { } local) { t.Put(' '); t.Name(local); }
            if (c.Filter is { } filter) { t.Put(" when "); Expr(filter); }
        }

        /// <summary>A statement on one line: a simple one, or a compound one with its blocks inline (inside a Sequence).</summary>
        void Simple(Stmt s)
        {
            switch (s)
            {
                case ExprStmt e: Expr(e.Expression); break;
                case Assign a: Expr(a.Target); t.Put(" = "); Expr(a.Value); break;
                case StoreUncounted su: t.Put("store-uncounted *"); Expr(su.Pointer); t.Put(" = "); Expr(su.Value); break;
                case Break: t.Put("break"); break;
                case Continue: t.Put("continue"); break;
                case Label l: t.Put("label "); t.Name(l.Name); break;
                case Goto g: t.Put("goto "); t.Name(g.Label); break;
                case Return r:
                    t.Put("return");
                    if (r.Value is { } value) { t.Put(' '); Expr(value); }
                    break;
                case BindRef b: t.Put("bind "); t.Name(b.Local); t.Put(" = "); Expr(b.Place); break;
                case Free f: t.Put(f.InstanceOnly ? "free-instance " : "free "); Expr(f.Instance); break;
                case EndInstance ei: Of("end-instance", ei.Instance); break;
                case Release r: t.Put("release "); Expr(r.Value); break;
                case Throw th: t.Put("throw "); Expr(th.Exception); break;
                case Rethrow: t.Put("rethrow"); break;
                case RunFinalizers: t.Put("run-finalizers"); break;
                case FailFast f:
                    t.Put("failfast");
                    if (f.Message is { } message) { t.Put(' '); Expr(message); }
                    break;
                case EnsureInitialized e: t.Put("ensure-initialized "); t.Name(e.Initializer); Arguments(e.TypeArguments); break;
                case Block b:
                    t.Put("{ ");
                    SimpleList(b.Statements);
                    t.Put(" }");
                    break;
                case If i:
                    t.Put("if ");
                    Expr(i.Condition);
                    t.Put(' ');
                    Simple(i.Then);
                    if (i.Else is { } otherwise) { t.Put(" else "); Simple(otherwise); }
                    break;
                case While w:
                    t.Put("while ");
                    Expr(w.Condition);
                    t.Put(' ');
                    Simple(w.Body);
                    if (w.Step is { } step) { t.Put(" step "); Simple(step); }
                    break;
                case BreakableBlock bb: t.Put("breakable "); Simple(bb.Body); break;
                case Try tr:
                    t.Put("try ");
                    Simple(tr.Body);
                    foreach (var c in tr.Catches)
                    {
                        t.Put(' ');
                        Catch(c);
                        t.Put(' ');
                        Simple(c.Body);
                    }
                    if (tr.Finally is { } inlineFinally) { t.Put(" finally "); Simple(inlineFinally); }
                    break;
                default: t.Put('?'); t.Put(s.GetType().Name); break;
            }
        }

        /// <summary>Statements on one line, separated by "; ".</summary>
        void SimpleList(System.Collections.Immutable.ImmutableArray<Stmt> statements)
        {
            var items = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(statements);
            if (items is null) return;
            for (var i = 0; i < items.Length; i++)
            {
                if (i > 0) t.Put("; ");
                Simple(items[i]);
            }
        }

        // ----- Expressions -----

        void List(System.Collections.Immutable.ImmutableArray<Expr> arguments)
        {
            t.Put('(');
            var items = System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsArray(arguments);
            if (items is not null)
                for (var i = 0; i < items.Length; i++)
                {
                    if (i > 0) t.Put(", ");
                    Expr(items[i]);
                }
            t.Put(')');
        }

        static string Operator(BinaryOp op) => op switch
        {
            BinaryOp.Add => "+", BinaryOp.Sub => "-", BinaryOp.Mul => "*", BinaryOp.Div => "/", BinaryOp.Rem => "%",
            BinaryOp.And => "&", BinaryOp.Or => "|", BinaryOp.Xor => "^", BinaryOp.Shl => "<<", BinaryOp.Shr => ">>",
            BinaryOp.Eq => "==", BinaryOp.Ne => "!=", BinaryOp.Lt => "<", BinaryOp.Le => "<=", BinaryOp.Gt => ">", BinaryOp.Ge => ">=",
            BinaryOp.LogicalAnd => "&&", _ => "||",
        };

        /// <summary>A call's form: its name, its type arguments and its arguments.</summary>
        void Called(string function, System.Collections.Immutable.ImmutableArray<HType> typeArguments, System.Collections.Immutable.ImmutableArray<Expr> arguments)
        {
            t.Name(function);
            Arguments(typeArguments);
            List(arguments);
        }

        /// <summary>An operation of one operand: name(operand).</summary>
        void Of(string name, Expr operand)
        {
            t.Put(name);
            t.Put('(');
            Expr(operand);
            t.Put(')');
        }

        /// <summary>An operation of two operands: name(left, right).</summary>
        void Of(string name, Expr left, Expr right)
        {
            t.Put(name);
            t.Put('(');
            Expr(left);
            t.Put(", ");
            Expr(right);
            t.Put(')');
        }

        /// <summary>An operation of an operand and a type: name(operand → type).</summary>
        void To(string name, Expr operand, HType type)
        {
            t.Put(name);
            t.Put('(');
            Expr(operand);
            t.Put(" → ");
            Type(type);
            t.Put(')');
        }

        /// <summary>An operation of a type: name(type).</summary>
        void OfType(string name, HType type)
        {
            t.Put(name);
            t.Put('(');
            Type(type);
            t.Put(')');
        }

        void Expr(Expr e)
        {
            switch (e)
            {
                case Const c: Constant(c); break;
                case LocalRef l: t.Name(l.Name); break;
                case ParamRef p: t.Name(p.Name); break;
                case FieldRef f: Expr(f.Instance); t.Put('.'); t.Name(f.Class); t.Put("::"); t.Name(f.Field); break;
                case Default d: OfType("default", d.Type); break;
                case GlobalRef g: t.Put("global "); t.Name(g.Name); Arguments(g.TypeArguments); break;
                case ArrayElement a: Expr(a.Array); t.Put('['); Expr(a.Index); t.Put(']'); break;
                case ArrayLength a: Of("length", a.Array); break;
                case NewArray n: t.Put("new "); Type(n.Element); t.Put('['); Expr(n.Length); t.Put(']'); break;
                case ArrayIsUnique a: Of("unique", a.Array); break;
                case ResizeArray r: t.Put("resize "); Expr(r.Array); t.Put(" to "); Expr(r.Length); break;
                case New n:
                    t.Put(n.InstanceOnly ? "new-instance " : "new ");
                    t.Name(n.Class);
                    Arguments(n.TypeArguments);
                    t.Put(' ');
                    t.Name(n.Constructor);
                    List(n.Arguments);
                    break;
                case CopyOf c:
                    t.Put("copy-of ");
                    t.Name(c.Class);
                    Arguments(c.TypeArguments);
                    t.Put('(');
                    Expr(c.Object);
                    t.Put(')');
                    break;
                case Call c: t.Put("call "); Called(c.Function, c.TypeArguments, c.Arguments); break;
                case VirtualCall v: t.Put("virtual "); Called(v.Function, v.TypeArguments, v.Arguments); break;
                case ConstrainedCall c:
                    t.Put("constrained ");
                    if (c.Static) t.Put("static ");
                    Type(c.Constrained);
                    t.Put(' ');
                    Called(c.Function, c.TypeArguments, c.Arguments);
                    break;
                case MakeDelegate m:
                    t.Put("delegate ");
                    Type(m.Type);
                    t.Put(" of ");
                    t.Name(m.Function);
                    Arguments(m.TypeArguments);
                    if (m.Target is { } target) { t.Put(" on "); Expr(target); }
                    if (m.Direct) t.Put(" direct");
                    if (m.NullTarget) t.Put(" null-target");
                    break;
                case Invoke i:
                    t.Put(i.Direct ? (i.PreserveNone ? "invoke-direct-pn " : "invoke-direct ") : "invoke ");
                    Expr(i.Delegate);
                    List(i.Arguments);
                    break;
                case CombineDelegates c: Of("combine", c.Left, c.Right); break;
                case DelegatesEqual d: Of("delegates-equal", d.Left, d.Right); break;
                case DelegateCode d: Of("delegate-code", d.Delegate); break;
                case DelegateTarget d: Of("delegate-target", d.Delegate); break;
                case DelegateOf d:
                    t.Put("delegate ");
                    Type(d.Type);
                    t.Put(" of code ");
                    Expr(d.Code);
                    t.Put(" on ");
                    Expr(d.Target);
                    break;
                case RemoveDelegate r: Of("remove", r.Source, r.Value); break;
                case NewOf n: OfType("new-of", n.Type); break;
                case Binary b:
                    t.Put('(');
                    Expr(b.Left);
                    t.Put(' ');
                    t.Put(Operator(b.Op));
                    t.Put(' ');
                    Expr(b.Right);
                    t.Put(')');
                    break;
                case Unary u:
                    t.Put(u.Op switch { UnaryOp.Neg => "-", UnaryOp.Not => "!", _ => "~" });
                    Expr(u.Operand);
                    break;
                case Convert c: To("convert", c.Value, c.To); break;
                case IsInstance i: t.Put("is-instance("); Expr(i.Value); t.Put(", "); t.Name(i.Class); t.Put(')'); break;
                case Conditional c:
                    t.Put('(');
                    Expr(c.Condition);
                    t.Put(" ? ");
                    Expr(c.Then);
                    t.Put(" : ");
                    Expr(c.Else);
                    t.Put(')');
                    break;
                case Sequence s:
                    t.Put("sequence { ");
                    SimpleList(s.Statements);
                    t.Put(" } => ");
                    Expr(s.Value);
                    break;
                case ThrowExpression th: To("throw-expression", th.Exception, th.Type); break;
                case MakeNullable m: Of("some", m.Value); break;
                case HasValue h: Of("has-value", h.Nullable); break;
                case ValueOf v: Of(v.Checked ? "checked-value" : "value", v.Nullable); break;
                case StringLength s: Of("string-length", s.String); break;
                case StringChar s: Of("string-char", s.String, s.Index); break;
                case StringOf s:
                    t.Put("string-of(");
                    Expr(s.Source);
                    t.Put(", ");
                    Expr(s.Start);
                    t.Put(", ");
                    Expr(s.Length);
                    t.Put(')');
                    break;
                case UniqueString u:
                    t.Put("unique-string(&");
                    Expr(u.Place);
                    if (u.Length is { } length) { t.Put(", "); Expr(length); }
                    t.Put(')');
                    break;
                case Retain r: Of("retain", r.Value); break;
                case Take tk: t.Put("take "); Expr(tk.Place); break;
                // Results with value hooks given by the caller (the lifetime draft's section 9).
                case ResultPlace: t.Put("result-place"); break;
                case GivenCall g: t.Put("given "); Expr(g.Storage); t.Put(" <- "); Expr(g.Call); break;
                case LiveObjects: t.Put("live-objects"); break;
                case RegionCall r: t.Put("region-"); t.Put(r.Op.ToString().ToLowerInvariant()); List(r.Arguments); break;
                case ElementTypeCall et: t.Put("element-type-"); t.Put(et.Op.ToString().ToLowerInvariant()); List(et.Arguments); break;
                // Class handles (Documents/architecture/object-model-v1-draft.md, section 4.2).
                case ClassHandle h: t.Put("class-handle "); t.Name(h.Class); Arguments(h.TypeArguments); break;
                case ClassOf c: Of("class-of", c.Instance); break;
                case NewThrough n:
                    t.Put(n.InstanceOnly ? "new-through-instance(" : "new-through(");
                    Expr(n.Handle);
                    t.Put(", ");
                    t.Name(n.Constructor);
                    foreach (var argument in n.Arguments) { t.Put(", "); Expr(argument); }
                    t.Put(')');
                    break;
                case BeginInstance bi when bi.Memory is { } memory: Of("begin-instance", bi.Handle, memory); break;
                case BeginInstance bi: Of("begin-instance", bi.Handle); break;
                case ClassHandleCall ch: t.Put("class-"); t.Put(ch.Op.ToString().ToLowerInvariant()); List(ch.Arguments); break;
                case TypeNameOf tn: Of("type-name-of", tn.Instance); break;
                case TypeName tn: OfType("type-name", tn.Type); break;
                case Box b:
                    t.Put("box(");
                    Expr(b.Value);
                    if (b.Enum is { } boxedEnum) { t.Put(" as "); Type(boxedEnum); }
                    t.Put(')');
                    break;
                case Unbox u: To("unbox", u.Object, u.Type); break;
                case TypeTest tt: t.Put("type-test("); Expr(tt.Value); t.Put(", "); Type(tt.Type); if (tt.AsItIs) t.Put(" as it is"); t.Put(')'); break;
                case IdentityHash i: Of("identity-hash", i.Instance); break;
                case BitCast b: To("bitcast", b.Value, b.To); break;
                case SquareRoot s: Of("sqrt", s.Value); break;
                case FusedMultiplyAdd f:
                    t.Put("fma(");
                    Expr(f.X);
                    t.Put(", ");
                    Expr(f.Y);
                    t.Put(", ");
                    Expr(f.Z);
                    t.Put(')');
                    break;
                case MultiplyHigh m: Of("mulhi", m.Left, m.Right); break;
                case LeadingZeroCount l: Of("clz", l.Value); break;
                case MakeVector m: t.Put("vector "); Type(m.Type); List(m.Elements); break;
                case VectorElement v: Of("element", v.Vector, v.Index); break;
                case AddressOf a: t.Put('&'); Expr(a.Place); break;
                case Deref d: t.Put('*'); Expr(d.Pointer); break;
                case StackAlloc s: t.Put("stackalloc "); Type(s.Element); t.Put('['); Expr(s.Count); t.Put(']'); break;
                case SizeOf s: OfType("sizeof", s.Type); break;
                case FieldOffset f: t.Put("field-offset("); Type(f.Type); t.Put(", "); t.Name(f.Field); t.Put(')'); break;
                case SystemValue s: t.Put("system("); t.Put(s.Kind.ToString()); t.Put(')'); break;
                case ContainsReferences c: OfType("contains-references", c.Type); break;
                case IsValueType i: OfType("is-value-type", i.Type); break;
                case Atomic a:
                    t.Put("atomic-");
                    t.Put(a.Op.ToString().ToLowerInvariant());
                    t.Put('(');
                    var first = true;
                    foreach (var x in new[] { a.Place, a.Value, a.Comparand })
                    {
                        if (x is null) continue;
                        if (!first) t.Put(", ");
                        Expr(x);
                        first = false;
                    }
                    t.Put(')');
                    break;
                case FunctionAddress f: t.Put("function-address "); t.Name(f.Function); Arguments(f.TypeArguments); break;
                case FunctionCode f: t.Put("function-code "); t.Name(f.Function); Arguments(f.TypeArguments); break;
                // The generics' neutral forms (section 12.3 and 12.4): value-hook-assign(place, source), type-fact-managed(T).
                case ValueHook h:
                    t.Put("value-hook-");
                    t.Put(h.Kind.ToString().ToLowerInvariant());
                    t.Put('(');
                    Expr(h.Place);
                    if (h.Source is { } source) { t.Put(", "); Expr(source); }
                    t.Put(')');
                    break;
                case TypeFact f: OfType("type-fact-" + f.Kind.ToString().ToLowerInvariant(), f.Type); break;
                default: t.Put('?'); t.Put(e.GetType().Name); break;
            }
        }

        /// <summary>
        /// A constant with its type where the literal would not say it: an int, a double, a bool, a char and a string as C#
        /// writes them, a long with L, other numbers and a typed null as a cast (`(u8)1`, `(string)null`).
        /// </summary>
        void Constant(Const c)
        {
            switch (c.Value, c.Type)
            {
                case (null, NullType): t.Put("null"); break;
                case (null, var type): t.Put('('); Type(type); t.Put(")null"); break;
                case (bool b, _): t.Put(b ? "true" : "false"); break;
                case (string s, StringType): t.Quoted(s); break;
                case (char ch, _):
                    t.Put('\'');
                    if (ch == '\'') t.Put("\\'");
                    else if (ch == '\\') t.Put("\\\\");
                    else if (Text.Escaped(ch) || ch == '"') t.Unit(ch);
                    else t.Put(ch);
                    t.Put('\'');
                    break;
                case (int i, PrimitiveType { Kind: PrimitiveKind.I32 }): t.Int(i); break;
                case (long l, PrimitiveType { Kind: PrimitiveKind.I64 }): t.Int(l); t.Put('L'); break;
                case (double d, PrimitiveType { Kind: PrimitiveKind.F64 }): t.Put(Floating(d.ToString("R", CultureInfo.InvariantCulture))); break;
                case (float f, PrimitiveType { Kind: PrimitiveKind.F32 }): t.Put(Floating(f.ToString("R", CultureInfo.InvariantCulture))); t.Put('f'); break;
                case (var value, var type) when Number(value) is { } number: t.Put('('); Type(type); t.Put(')'); t.Put(number); break;
                case (var value, var type): t.Put('('); Type(type); t.Put(')'); t.Quoted(value.ToString() ?? ""); break;
            }
        }

        /// <summary>
        /// A number's invariant text, by its type (a nint's is a long's, a nuint's a ulong's, as the frontend makes them):
        /// natively a boxed number implements no interface, IFormattable among them (TO-DO "Self-Hosting: Stage 1"), so it
        /// is not asked for one.
        /// </summary>
        static string? Number(object value) => value switch
        {
            sbyte n => n.ToString(CultureInfo.InvariantCulture),
            byte n => n.ToString(CultureInfo.InvariantCulture),
            short n => n.ToString(CultureInfo.InvariantCulture),
            ushort n => n.ToString(CultureInfo.InvariantCulture),
            int n => n.ToString(CultureInfo.InvariantCulture),
            uint n => n.ToString(CultureInfo.InvariantCulture),
            long n => n.ToString(CultureInfo.InvariantCulture),
            ulong n => n.ToString(CultureInfo.InvariantCulture),
            float n => n.ToString(CultureInfo.InvariantCulture),
            double n => n.ToString(CultureInfo.InvariantCulture),
            decimal n => n.ToString(CultureInfo.InvariantCulture),
            _ => null,
        };

        /// <summary>A double's shortest round-trip text, with a point where it has none (1.0, not 1): NaN and the infinities as words.</summary>
        static string Floating(string text) => text.Contains('.') || text.Contains('E') || text is "NaN" || text.Contains("Infinity") ? text : text + ".0";
    }
}
