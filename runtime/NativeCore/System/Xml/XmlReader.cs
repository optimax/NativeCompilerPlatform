// System.Xml.XmlReader in the native core (TO-DO "M6: Binder: XML Reader", the user's answer (b) to TO-DO "M6:
// Binder: XML and Compression"): what Roslyn reads documentation comments and included files with. XmlReader.Create of
// a TextReader or a Stream gives a streaming reader of well-formed XML 1.0 that asks its input for more as it goes, as
// .NET's: elements and their attributes (namespaces resolved), text, white space, CDATA, comments, processing
// instructions and the XML declaration, the five predefined entities and character references. A DTD is refused as
// .NET's DtdProcessing.Prohibit refuses it (Ignore skips it; Parse is not here). What is not well-formed throws
// XmlException with .NET's message, line and position, where the input's end is met as .NET meets it with the whole
// input in its buffer. Lines end with \n, \r\n or \r, read as \n. A stream is decoded as .NET's reader decodes it
// (NativeCore.XmlStreamText).
#nullable enable

namespace System.Xml
{
    using System.IO;
    using System.Text;
    public enum XmlNodeType
    {
        None = 0, Element = 1, Attribute = 2, Text = 3, CDATA = 4, EntityReference = 5, Entity = 6, ProcessingInstruction = 7,
        Comment = 8, Document = 9, DocumentType = 10, DocumentFragment = 11, Notation = 12, Whitespace = 13,
        SignificantWhitespace = 14, EndElement = 15, EndEntity = 16, XmlDeclaration = 17,
    }

    public enum DtdProcessing { Prohibit = 0, Ignore = 1, Parse = 2 }

    public enum ReadState { Initial = 0, Interactive = 1, Error = 2, EndOfFile = 3, Closed = 4 }

    public interface IXmlLineInfo
    {
        bool HasLineInfo();
        int LineNumber { get; }
        int LinePosition { get; }
    }

    public sealed class XmlReaderSettings
    {
        public DtdProcessing DtdProcessing { get; set; } = DtdProcessing.Prohibit;
        public bool IgnoreWhitespace { get; set; }
        public bool IgnoreComments { get; set; }
        public bool IgnoreProcessingInstructions { get; set; }
        public bool CloseInput { get; set; }

        public XmlReaderSettings Clone() => new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing, IgnoreWhitespace = IgnoreWhitespace, IgnoreComments = IgnoreComments,
            IgnoreProcessingInstructions = IgnoreProcessingInstructions, CloseInput = CloseInput,
        };
    }

    public abstract class XmlReader : IDisposable
    {
        public static XmlReader Create(TextReader input) => Create(input, null);

        /// <summary>A reader of a text reader's XML, which it disposes when closed only when the settings say so.</summary>
        public static XmlReader Create(TextReader input, XmlReaderSettings? settings)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return new NativeCore.XmlTextReaderCore(input, settings, false);
        }

        public static XmlReader Create(Stream input) => Create(input, null);

        /// <summary>A reader of a stream's XML, decoded as .NET's reader decodes it; the stream closed with the reader only when the settings say so.</summary>
        public static XmlReader Create(Stream input, XmlReaderSettings? settings)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return new NativeCore.XmlTextReaderCore(new NativeCore.XmlStreamText(input, settings != null && settings.CloseInput), settings, true);
        }

        public abstract XmlNodeType NodeType { get; }
        public abstract string LocalName { get; }
        public abstract string Prefix { get; }
        public abstract string NamespaceURI { get; }
        public virtual string Name => Prefix.Length == 0 ? LocalName : Prefix + ":" + LocalName;
        public abstract string Value { get; }
        public virtual bool HasValue => NodeType is XmlNodeType.Attribute or XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.ProcessingInstruction
            or XmlNodeType.Comment or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace or XmlNodeType.XmlDeclaration;
        public abstract int Depth { get; }
        public abstract bool IsEmptyElement { get; }
        public abstract int AttributeCount { get; }
        public bool HasAttributes => AttributeCount > 0;
        public abstract string? GetAttribute(string name);
        public abstract string GetAttribute(int i);
        public abstract bool MoveToFirstAttribute();
        public abstract bool MoveToNextAttribute();
        public abstract bool MoveToElement();
        public abstract void MoveToAttribute(int i);
        public abstract bool EOF { get; }
        public abstract ReadState ReadState { get; }
        public abstract bool Read();
        public virtual XmlReaderSettings? Settings => null;

        /// <summary>The element the reader is on or reaches past white space, comments and processing instructions; its node type.</summary>
        public virtual XmlNodeType MoveToContent()
        {
            do
            {
                switch (NodeType)
                {
                    case XmlNodeType.Attribute:
                        MoveToElement();
                        return NodeType;
                    case XmlNodeType.Element or XmlNodeType.EndElement or XmlNodeType.CDATA or XmlNodeType.Text or XmlNodeType.EntityReference or XmlNodeType.EndEntity:
                        return NodeType;
                }
            }
            while (Read());
            return NodeType;
        }

        public virtual void Close() { }

        public void Dispose() => Dispose(true);

        protected virtual void Dispose(bool disposing)
        {
            if (disposing && ReadState != ReadState.Closed) Close();
        }
    }
}

namespace NativeCore
{
    using System.IO;
    using System.Text;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Xml;

    /// <summary>The core's reader of XML text: a pull parser over a buffer it fills from its TextReader as it reads.</summary>
    sealed class XmlTextReaderCore : XmlReader, IXmlLineInfo
    {
        const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";
        const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";
        const string DeclarationSyntax = "Syntax for an XML declaration is invalid.";
        const string DtdProhibited = "For security reasons DTD is prohibited in this XML document. To enable DTD processing set the DtdProcessing property on XmlReaderSettings to Parse and pass the settings into XmlReader.Create method.";

        struct Attribute
        {
            public string Prefix, LocalName, NamespaceUri, Value;
            public int Line, Position, ValueLine, ValuePosition;
        }

        struct Open
        {
            public string Name;
            public int Line, Position;
            public int Namespaces;
            public bool Preserve;
        }

        readonly TextReader _input;
        readonly XmlStreamText? _bytes;
        readonly bool _ownsInput, _closeInput, _ignoreWhitespace, _ignoreComments, _ignoreProcessingInstructions;
        readonly DtdProcessing _dtdProcessing;
        char[] _chars = new char[4096];
        int _pos, _end, _consumed;
        bool _inputEnded;
        int _line = 1, _column = 1;

        XmlNodeType _type;
        string _prefix = "", _localName = "", _namespaceUri = "", _value = "";
        bool _empty;
        int _depth, _nodeLine, _nodePosition;
        readonly List<Attribute> _attributes = new List<Attribute>();
        int _attribute = -1;
        readonly List<Open> _open = new List<Open>();
        readonly List<string> _scopePrefixes = new List<string>(), _scopeUris = new List<string>();
        bool _popAfterEmpty, _rootSeen, _anyNode;
        ReadState _state = ReadState.Initial;

        /// <summary>A reader of the input's XML, which it disposes when closed if it owns the input (and frees it then) or the settings say so.</summary>
        public XmlTextReaderCore(TextReader input, XmlReaderSettings? settings, bool ownsInput)
        {
            _input = input;
            _bytes = input as XmlStreamText;
            _ownsInput = ownsInput;
            _closeInput = ownsInput || settings != null && settings.CloseInput;
            if (settings != null)
            {
                _dtdProcessing = settings.DtdProcessing;
                _ignoreWhitespace = settings.IgnoreWhitespace;
                _ignoreComments = settings.IgnoreComments;
                _ignoreProcessingInstructions = settings.IgnoreProcessingInstructions;
            }
        }

        public override XmlNodeType NodeType => _attribute >= 0 ? XmlNodeType.Attribute : _type;
        public override string LocalName => _attribute >= 0 ? _attributes[_attribute].LocalName : _localName;
        public override string Prefix => _attribute >= 0 ? _attributes[_attribute].Prefix : _prefix;
        public override string NamespaceURI => _attribute >= 0 ? _attributes[_attribute].NamespaceUri : _namespaceUri;
        public override string Value => _attribute >= 0 ? _attributes[_attribute].Value : _value;
        public override int Depth => _attribute >= 0 ? _depth + 1 : _depth;
        public override bool IsEmptyElement => _attribute < 0 && _type == XmlNodeType.Element && _empty;
        public override int AttributeCount => _type is XmlNodeType.Element or XmlNodeType.XmlDeclaration ? _attributes.Count : 0;
        public override bool EOF => _state == ReadState.EndOfFile;
        public override ReadState ReadState => _state;
        public bool HasLineInfo() => true;
        public int LineNumber => _attribute >= 0 ? _attributes[_attribute].Line : _nodeLine;
        public int LinePosition => _attribute >= 0 ? _attributes[_attribute].Position : _nodePosition;

        public override string? GetAttribute(string name)
        {
            for (int i = 0; i < AttributeCount; i++)
                if (QualifiedName(_attributes[i]) == name) return _attributes[i].Value;
            return null;
        }

        public override string GetAttribute(int i)
        {
            if ((uint)i >= (uint)AttributeCount) throw new ArgumentOutOfRangeException(nameof(i));
            return _attributes[i].Value;
        }

        public override bool MoveToFirstAttribute()
        {
            if (AttributeCount == 0) return false;
            _attribute = 0;
            return true;
        }

        public override bool MoveToNextAttribute()
        {
            if (_attribute + 1 >= AttributeCount) return false;
            _attribute++;
            return true;
        }

        public override void MoveToAttribute(int i)
        {
            if ((uint)i >= (uint)AttributeCount) throw new ArgumentOutOfRangeException(nameof(i));
            _attribute = i;
        }

        public override bool MoveToElement()
        {
            if (_attribute < 0) return false;
            _attribute = -1;
            return true;
        }

        public override void Close()
        {
            if (_state == ReadState.Closed) return;
            _state = ReadState.Closed;
            _type = XmlNodeType.None;
            if (_closeInput) _input.Dispose();
            if (_ownsInput) Object.Free(_input);
        }

        static string QualifiedName(Attribute a) => a.Prefix.Length == 0 ? a.LocalName : a.Prefix + ":" + a.LocalName;

        // ----- The input -----

        /// <summary>
        /// The char offset ahead of the next, -1 at the end of the input: the buffer filled from the input as far as
        /// needed. A stream whose bytes are not of its encoding ends there, as .NET's reader throws.
        /// </summary>
        int Peek(int offset = 0)
        {
            while (_pos + offset >= _end)
            {
                if (_inputEnded) return -1;
                if (_pos > 0)
                {
                    for (int i = _pos; i < _end; i++) _chars[i - _pos] = _chars[i];
                    _end -= _pos;
                    _pos = 0;
                }
                // Room for two chars at least, as a surrogate pair decoded takes.
                if (_chars.Length - _end < 2)
                {
                    var bigger = new char[_chars.Length * 2];
                    for (int i = 0; i < _end; i++) bigger[i] = _chars[i];
                    _chars = bigger;
                }
                int read = _input.Read(_chars, _end, _chars.Length - _end);
                if (read > 0) _end += read;
                else
                {
                    _inputEnded = true;
                    if (_bytes != null && _bytes.Invalid) throw ErrorAtEnd("Invalid character in the given encoding.");
                }
            }
            return _chars[_pos + offset];
        }

        /// <summary>The next char, a line's end (\r\n, \r or \n) as \n; the line and the position move past it.</summary>
        char Next()
        {
            int c = Peek();
            if (c < 0) throw EndOfFile();
            _pos++;
            _consumed++;
            if (c == '\r')
            {
                if (Peek() == '\n')
                {
                    _pos++;
                    _consumed++;
                }
                c = '\n';
            }
            if (c == '\n')
            {
                _line++;
                _column = 1;
            }
            else _column++;
            return (char)c;
        }

        bool At(string text)
        {
            for (int i = 0; i < text.Length; i++)
                if (Peek(i) != text[i]) return false;
            return true;
        }

        /// <summary>Whether the input ends within this text: what is left of the input is a part of its start.</summary>
        bool EndsWithin(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                int c = Peek(i);
                if (c < 0) return true;
                if (c != text[i]) return false;
            }
            return false;
        }

        void Skip(int count)
        {
            for (int i = 0; i < count; i++) Next();
        }

        static bool IsWhite(int c) => c == ' ' || c == '\t' || c == '\n' || c == '\r';

        /// <summary>A char that may start a name, as XML 1.0's fifth edition has them (a surrogate pair's high surrogate for those past U+FFFF).</summary>
        internal static bool IsNameStart(int c) =>
            c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c == '_' || c == ':' || c >= 0xC0 && c <= 0xD6 || c >= 0xD8 && c <= 0xF6
            || c >= 0xF8 && c <= 0x2FF || c >= 0x370 && c <= 0x37D || c >= 0x37F && c <= 0x1FFF || c == 0x200C || c == 0x200D
            || c >= 0x2070 && c <= 0x218F || c >= 0x2C00 && c <= 0x2FEF || c >= 0x3001 && c <= 0xDBFF || c >= 0xF900 && c <= 0xFDCF
            || c >= 0xFDF0 && c <= 0xFFFD;

        internal static bool IsName(int c) =>
            IsNameStart(c) || c >= '0' && c <= '9' || c == '-' || c == '.' || c == 0xB7 || c >= 0x300 && c <= 0x36F || c == 0x203F || c == 0x2040
            || c >= 0xDC00 && c <= 0xDFFF;

        static bool IsNCName(int c) => c != ':' && IsName(c);

        /// <summary>A char XML does not allow in a document: a control char other than tab, line feed and carriage return.</summary>
        static bool IsInvalid(int c) => c < 0x20 && c != '\t' && c != '\n' && c != '\r' || c == 0xFFFE || c == 0xFFFF;

        /// <summary>A char a character reference may stand for alone, without a surrogate pair.</summary>
        static bool IsCharData(int c) => c == '\t' || c == '\n' || c == '\r' || c >= 0x20 && c <= 0xD7FF || c >= 0xE000 && c <= 0xFFFD;

        bool SkipWhite()
        {
            bool any = false;
            while (IsWhite(Peek()))
            {
                Next();
                any = true;
            }
            return any;
        }

        /// <summary>The next char of character data appended, checked as .NET checks it: an invalid char, or a surrogate without its pair, throws.</summary>
        void AppendData(StringBuilder text)
        {
            int c = Peek();
            if (c >= 0xD800 && c <= 0xDBFF)
            {
                int low = Peek(1);
                if (low < 0) throw EndOfFile();
                if (low < 0xDC00 || low > 0xDFFF) throw InvalidChar(low, _line, _column + 1);
                text.Append(Next()).Append(Next());
                return;
            }
            if (c >= 0xDC00 && c <= 0xDFFF || IsInvalid(c)) throw InvalidChar(c, _line, _column);
            text.Append(Next());
        }

        /// <summary>
        /// A name, the next char starting it: a qualified name's one colon followed by a name's start, as .NET checks it.
        /// The input ending in a name throws "while parsing Name", but in an end tag's name once begun it ends the elements.
        /// </summary>
        string ReadName(bool qualified, bool inEndTag)
        {
            CheckNameStart(qualified, true, false);
            var name = new StringBuilder();
            string result;
            try
            {
                bool colon = false;
                while (true)
                {
                    int c = Peek();
                    if (c < 0) throw inEndTag ? EndOfFile() : EndOfFileIn("Name");
                    if (!IsName(c)) break;
                    name.Append(Next());
                    if (c == ':' && qualified)
                    {
                        if (colon) throw Error("The ':' character, hexadecimal value 0x3A, cannot be included in a name.", _line, _column - 1);
                        colon = true;
                        CheckNameStart(qualified, false, inEndTag);
                    }
                }
                result = name.ToString();
            }
            finally
            {
                Object.Free(name);
            }
            return result;
        }

        void CheckNameStart(bool qualified, bool first, bool inEndTag)
        {
            int c = Peek();
            if (c < 0) throw inEndTag && !first ? EndOfFile() : EndOfFileIn("Name");
            if (!IsNameStart(c) || qualified && c == ':')
                throw Error("Name cannot begin with the '" + Shown(c) + "' character, hexadecimal value " + Hex(c) + ".", _line, _column);
        }

        static void Split(string name, out string prefix, out string localName)
        {
            int colon = name.IndexOf(':');
            prefix = colon < 0 ? "" : name.Substring(0, colon);
            localName = colon < 0 ? name : name.Substring(colon + 1);
        }

        // ----- Errors, as .NET words them and places them -----

        XmlException Error(string message, int line, int position)
        {
            _state = ReadState.Error;
            return new XmlException(message, null, line, position);
        }

        /// <summary>The line and position where the input ends, past what the buffer holds of it.</summary>
        void EndPosition(out int line, out int position)
        {
            line = _line;
            position = _column;
            for (int i = _pos; i < _end; i++)
            {
                char c = _chars[i];
                if (c == '\n' || c == '\r' && (i + 1 >= _end || _chars[i + 1] != '\n'))
                {
                    line++;
                    position = 1;
                }
                else if (c != '\r') position++;
            }
        }

        XmlException ErrorAtEnd(string message)
        {
            EndPosition(out int line, out int position);
            return Error(message, line, position);
        }

        /// <summary>The input ended where an element's content or markup goes on: .NET names the elements not closed, innermost first.</summary>
        XmlException EndOfFile()
        {
            var message = new StringBuilder();
            message.Append("Unexpected end of file has occurred. The following elements are not closed: ");
            for (int i = _open.Count - 1; i >= 0; i--) message.Append(_open[i].Name).Append(i > 0 ? ", " : ".");
            var text = message.ToString();
            Object.Free(message);
            return ErrorAtEnd(text);
        }

        XmlException PlainEndOfFile() => ErrorAtEnd("Unexpected end of file has occurred.");

        XmlException EndOfFileIn(string what) => ErrorAtEnd("Unexpected end of file while parsing " + what + " has occurred.");

        /// <summary>
        /// The input ended in a comment or a CDATA section: .NET reports it where it stopped reading, at the content's start
        /// when fewer than three chars of it were left, else at its end before a last one or two chars that may begin its end.
        /// </summary>
        XmlException EndOfFileInMarkup(string what, int line, int position, int start, StringBuilder text, char stop)
        {
            if (_consumed - start + (_end - _pos) < 3) return Error("Unexpected end of file while parsing " + what + " has occurred.", line, position);
            int stops = 0, i = _end - 1;
            while (stops < 2 && i >= _pos && _chars[i] == stop)
            {
                stops++;
                i--;
            }
            if (i < _pos)
                for (int k = text.Length - 1; stops < 2 && k >= 0 && text[k] == stop; k--) stops++;
            EndPosition(out int endLine, out int endPosition);
            return Error("Unexpected end of file while parsing " + what + " has occurred.", endLine, endPosition - stops);
        }

        static string Hex(int c) => "0x" + ((uint)c).ToString("X2");

        /// <summary>A char as .NET's messages show it: a zero as '.'.</summary>
        static string Shown(int c) => c == 0 ? "." : ((char)c).ToString();

        XmlException InvalidChar(int c, int line, int position) =>
            Error("'" + Shown(c) + "', hexadecimal value " + Hex(c) + ", is an invalid character.", line, position);

        /// <summary>The token at a char ahead, as .NET names an unexpected one: a name's chars all, else the one char.</summary>
        string Token(int offset)
        {
            int c = Peek(offset);
            if (!IsNCName(c)) return ((char)c).ToString();
            var token = new StringBuilder();
            for (int i = offset; IsNCName(Peek(i)); i++) token.Append((char)Peek(i));
            var text = token.ToString();
            Object.Free(token);
            return text;
        }

        XmlException Unexpected(string expected, int offset = 0)
        {
            if (Peek(offset) < 0) return EndOfFile();
            return Error("'" + Token(offset) + "' is an unexpected token. The expected token is '" + expected + "'.", _line, _column + offset);
        }

        // ----- Reading -----

        public override bool Read()
        {
            if (_state is ReadState.Closed or ReadState.EndOfFile or ReadState.Error) return false;
            _state = ReadState.Interactive;
            _attribute = -1;
            if (_popAfterEmpty)
            {
                _popAfterEmpty = false;
                Pop();
            }
            while (true)
            {
                _attributes.Clear();
                _empty = false;
                _prefix = _localName = _namespaceUri = _value = "";
                _nodeLine = _line;
                _nodePosition = _column;
                int c = Peek();
                if (c < 0)
                {
                    if (_open.Count > 0) throw EndOfFile();
                    if (!_rootSeen) throw Error("Root element is missing.", 0, 0);
                    _state = ReadState.EndOfFile;
                    _type = XmlNodeType.None;
                    _depth = 0;
                    return false;
                }
                bool first = !_anyNode;
                _anyNode = true;
                _depth = _open.Count;
                if (c == '<')
                {
                    if (_open.Count == 0 ? ReadDocumentMarkup(first) : ReadContentMarkup()) return true;
                    continue;
                }
                if (_open.Count == 0)
                {
                    // .NET looks past white space at the document's level before it gives it, and throws at what is not markup.
                    var white = new StringBuilder();
                    while (IsWhite(Peek())) white.Append(Next());
                    _value = white.ToString();
                    Object.Free(white);
                    int after = Peek();
                    if (after >= 0 && after != '<')
                    {
                        if (IsInvalid(after)) throw InvalidChar(after, _line, _column);
                        throw Error("Data at the root level is invalid.", _line, _column);
                    }
                    _type = XmlNodeType.Whitespace;
                    if (_ignoreWhitespace) continue;
                    return true;
                }
                if (ReadText()) return true;
            }
        }

        /// <summary>Markup at the document's level, outside the root element: whether it is a node to return.</summary>
        bool ReadDocumentMarkup(bool first)
        {
            // .NET tells markup by four chars, and finds the document's level invalid when the input ends sooner.
            if (Peek(3) < 0) throw Error("Data at the root level is invalid.", _line, _column);
            int c1 = Peek(1);
            if (c1 == '?') return ReadProcessingInstruction(first);
            if (c1 == '/') throw Error("Unexpected end tag.", _line, _column + 2);
            if (c1 == '!')
            {
                if (Peek(2) == '-' && Peek(3) == '-')
                {
                    ReadComment();
                    return !_ignoreComments;
                }
                if (Peek(2) == '[') throw Error("Data at the root level is invalid.", _line, _column);
                if (_dtdProcessing == DtdProcessing.Prohibit) throw Error(DtdProhibited, 0, 0);
                if (_dtdProcessing == DtdProcessing.Parse) throw new NotSupportedException("The native core does not parse DTDs.");
                if (Peek(8) < 0) throw Error("Unexpected end of file while parsing DOCTYPE has occurred.", _line, _column + 2);
                if (!At("<!DOCTYPE")) throw Unexpected("DOCTYPE", 2);
                if (_rootSeen) throw Error("DTD must be defined before the document root element.", _line, _column);
                SkipDoctype();
                return false;
            }
            ReadStartTag();
            return true;
        }

        /// <summary>Markup in an element's content: whether it is a node to return.</summary>
        bool ReadContentMarkup()
        {
            int c1 = Peek(1);
            if (c1 < 0) throw EndOfFile();
            if (c1 == '/')
            {
                ReadEndTag();
                return true;
            }
            if (c1 == '?') return ReadProcessingInstruction(false);
            if (c1 == '!')
            {
                if (At("<!--"))
                {
                    ReadComment();
                    return !_ignoreComments;
                }
                if (At("<![CDATA["))
                {
                    ReadCData();
                    return true;
                }
                if (At("<!DOCTYPE")) throw Error("Unexpected DTD declaration.", _line, _column + 2);
                if (EndsWithin("<!--") || EndsWithin("<![CDATA[")) throw EndOfFile();
                throw Unexpected("<!--' or '<[CDATA[", 2);
            }
            ReadStartTag();
            return true;
        }

        /// <summary>Text up to the next markup: Whitespace when it is only white space (SignificantWhitespace under xml:space="preserve"); false when that is ignored.</summary>
        bool ReadText()
        {
            var text = new StringBuilder();
            bool white = true;
            try
            {
                while (true)
                {
                    int c = Peek();
                    if (c < 0 || c == '<') break;
                    if (c == '&')
                    {
                        ReadReference(text);
                        white = false;
                        continue;
                    }
                    if (c == ']' && Peek(1) == ']' && Peek(2) == '>') throw Error("']]>' is not allowed in character data.", _line, _column);
                    if (!IsWhite(c)) white = false;
                    AppendData(text);
                }
                _value = text.ToString();
            }
            finally
            {
                Object.Free(text);
            }
            if (!white)
            {
                _type = XmlNodeType.Text;
                return true;
            }
            _type = _open[_open.Count - 1].Preserve ? XmlNodeType.SignificantWhitespace : XmlNodeType.Whitespace;
            return !(_type == XmlNodeType.Whitespace && _ignoreWhitespace);
        }

        /// <summary>An entity or character reference, its text appended: the five predefined entities and &amp;#n; &amp;#xh;, as .NET checks them.</summary>
        void ReadReference(StringBuilder text)
        {
            int line = _line, position = _column;
            Next();
            int c = Peek();
            if (c < 0) throw Error("Unexpected end of file has occurred.", line, position);
            if (c == '#')
            {
                Next();
                bool hex = Peek() == 'x';
                if (hex) Next();
                int digitsLine = _line, digitsPosition = _column;
                long value = 0;
                int digits = 0;
                while (true)
                {
                    int d = Peek();
                    int digit = d >= '0' && d <= '9' ? d - '0' : hex && d >= 'a' && d <= 'f' ? d - 'a' + 10 : hex && d >= 'A' && d <= 'F' ? d - 'A' + 10 : -1;
                    if (digit < 0) break;
                    // .NET's checked sum of a decimal digit adds its char before taking '0' away, and overflows sooner so.
                    long next = hex ? value * 16 + digit : value * 10 + d;
                    if (next > int.MaxValue) throw Error("Invalid value of a character entity reference.", _line, _column);
                    value = hex ? next : next - '0';
                    digits++;
                    Next();
                }
                int end = Peek();
                if (end < 0) throw Error("Unexpected end of file while parsing  has occurred.", line, position);
                if (end != ';' || digits == 0)
                    throw Error(hex ? "Invalid syntax for a hexadecimal numeric entity reference." : "Invalid syntax for a decimal numeric entity reference.", _line, _column);
                Next();
                if (value <= 0xFFFF)
                {
                    if (!IsCharData((int)value)) throw InvalidChar((int)value, digitsLine, digitsPosition);
                    text.Append((char)value);
                    return;
                }
                // A surrogate pair, whose high surrogate .NET checks as it computes it.
                int v = (int)value - 0x10000;
                char high = (char)(0xD800 + v / 1024), low = (char)(0xDC00 + v % 1024);
                if (high < 0xD800 || high > 0xDBFF) throw InvalidChar(high, digitsLine, digitsPosition);
                text.Append(high).Append(low);
                return;
            }
            int nameLine = _line, namePosition = _column;
            if (!IsNameStart(c)) throw Error("An error occurred while parsing EntityName.", nameLine, namePosition);
            var name = new StringBuilder();
            string entity;
            try
            {
                while (IsName(Peek())) name.Append(Next());
                if (Peek() < 0) throw Error("An error occurred while parsing EntityName.", nameLine, namePosition);
                entity = name.ToString();
            }
            finally
            {
                Object.Free(name);
            }
            if (Peek() != ';') throw Unexpected(";");
            Next();
            switch (entity)
            {
                case "lt": text.Append('<'); break;
                case "gt": text.Append('>'); break;
                case "amp": text.Append('&'); break;
                case "quot": text.Append('"'); break;
                case "apos": text.Append('\''); break;
                default: throw Error("Reference to undeclared entity '" + entity + "'.", nameLine, namePosition);
            }
        }

        void ReadStartTag()
        {
            if (_open.Count == 0 && _rootSeen) throw Error("There are multiple root elements.", _line, _column + 1);
            Next();
            _nodeLine = _line;
            _nodePosition = _column;
            var name = ReadName(true, false);
            var open = new Open { Name = name, Line = _nodeLine, Position = _nodePosition, Preserve = _open.Count > 0 && _open[_open.Count - 1].Preserve };
            var value = new StringBuilder();
            try
            {
                ReadAttributes(value, ref open);
            }
            finally
            {
                Object.Free(value);
            }
            for (int i = 1; i < _attributes.Count; i++)
                for (int j = 0; j < i; j++)
                    if (_attributes[i].Prefix == _attributes[j].Prefix && _attributes[i].LocalName == _attributes[j].LocalName)
                        throw Error("'" + QualifiedName(_attributes[i]) + "' is a duplicate attribute name.", _attributes[i].Line, _attributes[i].Position);
            // The element's and the attributes' names resolved in the element's scope; then attributes the same by namespace.
            _open.Add(open);
            Split(name, out _prefix, out _localName);
            _namespaceUri = Resolve(_prefix, open.Line, open.Position);
            for (int i = 0; i < _attributes.Count; i++)
            {
                var a = _attributes[i];
                a.NamespaceUri = a.Prefix == "xmlns" || a.Prefix.Length == 0 && a.LocalName == "xmlns" ? XmlnsNamespace
                    : a.Prefix.Length == 0 ? "" : Resolve(a.Prefix, a.Line, a.Position);
                _attributes[i] = a;
            }
            for (int i = 1; i < _attributes.Count; i++)
                if (_attributes[i].NamespaceUri.Length > 0)
                    for (int j = 0; j < i; j++)
                        if (_attributes[i].LocalName == _attributes[j].LocalName && _attributes[i].NamespaceUri == _attributes[j].NamespaceUri)
                            throw Error("'" + QualifiedName(_attributes[i]) + "' is a duplicate attribute name.", _attributes[i].Line, _attributes[i].Position);
            _rootSeen = true;
            _type = XmlNodeType.Element;
            _depth = _open.Count - 1;
            if (_empty) _popAfterEmpty = true;
        }

        /// <summary>A start tag's attributes up to its end, '>' or '/>'; value is the builder their values are read with.</summary>
        void ReadAttributes(StringBuilder value, ref Open open)
        {
            while (true)
            {
                bool white = SkipWhite();
                int c = Peek();
                if (c < 0) throw EndOfFile();
                if (c == '>')
                {
                    Next();
                    return;
                }
                if (c == '/')
                {
                    int c1 = Peek(1);
                    if (c1 < 0) throw EndOfFile();
                    if (c1 != '>') throw Error("'/' is an unexpected token. The expected token is '>'.", _line, _column);
                    Skip(2);
                    _empty = true;
                    return;
                }
                if (!white) throw Error("'" + Token(0) + "' is an unexpected token. Expecting whitespace.", _line, _column);
                var attribute = new Attribute { Line = _line, Position = _column, NamespaceUri = "" };
                var attributeName = ReadName(true, false);
                SkipWhite();
                int eq = Peek();
                if (eq < 0) throw PlainEndOfFile();
                if (eq != '=') throw Unexpected("=");
                Next();
                SkipWhite();
                int quote = Peek();
                if (quote < 0) throw PlainEndOfFile();
                if (quote != '"' && quote != '\'') throw Unexpected("\"' or ''");
                Next();
                attribute.ValueLine = _line;
                attribute.ValuePosition = _column;
                value.Clear();
                while (true)
                {
                    int v = Peek();
                    if (v < 0) throw ErrorAtEnd("There is an unclosed literal string.");
                    if (v == quote)
                    {
                        Next();
                        break;
                    }
                    if (v == '<') throw Error("'<', hexadecimal value 0x3C, is an invalid attribute character.", _line, _column);
                    if (v == '&')
                    {
                        ReadReference(value);
                        continue;
                    }
                    if (v == '\t' || v == '\n' || v == '\r')
                    {
                        Next();
                        value.Append(' ');
                        continue;
                    }
                    AppendData(value);
                }
                attribute.Value = value.ToString();
                Split(attributeName, out attribute.Prefix, out attribute.LocalName);
                Reserved(attribute, ref open);
                _attributes.Add(attribute);
            }
        }

        /// <summary>A namespace declaration or an xml:space attribute, checked as .NET checks it once read; a declaration's prefix in the element's scope.</summary>
        void Reserved(Attribute a, ref Open open)
        {
            if (a.Prefix.Length == 0 && a.LocalName == "xmlns")
            {
                if (a.Value == XmlNamespace || a.Value == XmlnsNamespace)
                    throw Error("Prefix '' cannot be mapped to namespace name reserved for \"xml\" or \"xmlns\".", a.ValueLine, a.ValuePosition);
                Declare("", a.Value, ref open);
            }
            else if (a.Prefix == "xmlns")
            {
                if (a.LocalName == "xmlns") throw Error("Prefix \"xmlns\" is reserved for use by XML.", a.Line, a.Position);
                if (a.LocalName == "xml")
                {
                    if (a.Value != XmlNamespace)
                        throw Error("Prefix \"xml\" is reserved for use by XML and can be mapped only to namespace name \"http://www.w3.org/XML/1998/namespace\".", a.Line, a.Position);
                    return;
                }
                if (a.Value.Length == 0) throw Error("Invalid namespace declaration.", a.ValueLine, a.ValuePosition - 1);
                if (a.Value == XmlNamespace || a.Value == XmlnsNamespace)
                    throw Error("Prefix '" + a.LocalName + "' cannot be mapped to namespace name reserved for \"xml\" or \"xmlns\".", a.ValueLine, a.ValuePosition);
                Declare(a.LocalName, a.Value, ref open);
            }
            else if (a.Prefix == "xml" && a.LocalName == "space")
            {
                var space = a.Value.Trim(' ', '\t', '\n', '\r');
                if (space == "preserve") open.Preserve = true;
                else if (space == "default") open.Preserve = false;
                else throw Error("'" + a.Value + "' is an invalid xml:space value.", a.Line, a.Position);
            }
        }

        void Declare(string prefix, string uri, ref Open open)
        {
            _scopePrefixes.Add(prefix);
            _scopeUris.Add(uri);
            open.Namespaces++;
        }

        string Resolve(string prefix, int line, int position)
        {
            if (prefix == "xml") return XmlNamespace;
            if (prefix == "xmlns") return XmlnsNamespace;
            for (int i = _scopePrefixes.Count - 1; i >= 0; i--)
                if (_scopePrefixes[i] == prefix) return _scopeUris[i];
            if (prefix.Length == 0) return "";
            throw Error("'" + prefix + "' is an undeclared prefix.", line, position);
        }

        void Pop()
        {
            var open = _open[_open.Count - 1];
            _open.RemoveAt(_open.Count - 1);
            for (int i = 0; i < open.Namespaces; i++)
            {
                _scopePrefixes.RemoveAt(_scopePrefixes.Count - 1);
                _scopeUris.RemoveAt(_scopeUris.Count - 1);
            }
        }

        void ReadEndTag()
        {
            Skip(2);
            _nodeLine = _line;
            _nodePosition = _column;
            var name = ReadName(true, true);
            SkipWhite();
            int c = Peek();
            if (c < 0) throw EndOfFile();
            var open = _open[_open.Count - 1];
            if (open.Name != name)
                throw Error("The '" + open.Name + "' start tag on line " + open.Line + " position " + open.Position + " does not match the end tag of '" + name + "'.", _nodeLine, _nodePosition);
            if (c != '>') throw Unexpected(">");
            Next();
            Split(name, out _prefix, out _localName);
            _namespaceUri = Resolve(_prefix, _nodeLine, _nodePosition);
            Pop();
            _type = XmlNodeType.EndElement;
            _depth = _open.Count;
        }

        void ReadComment()
        {
            Skip(4);
            _nodeLine = _line;
            _nodePosition = _column;
            int start = _consumed;
            var text = new StringBuilder();
            try
            {
                while (true)
                {
                    int c = Peek();
                    if (c < 0) throw EndOfFileInMarkup("Comment", _nodeLine, _nodePosition, start, text, '-');
                    if (c == '-' && Peek(1) == '-')
                    {
                        int c2 = Peek(2);
                        if (c2 == '>')
                        {
                            Skip(3);
                            break;
                        }
                        if (c2 < 0) throw EndOfFileInMarkup("Comment", _nodeLine, _nodePosition, start, text, '-');
                        throw Error("An XML comment cannot contain '--', and '-' cannot be the last character.", _line, _column);
                    }
                    AppendData(text);
                }
                _value = text.ToString();
            }
            finally
            {
                Object.Free(text);
            }
            _type = XmlNodeType.Comment;
        }

        void ReadCData()
        {
            Skip(9);
            _nodeLine = _line;
            _nodePosition = _column;
            int start = _consumed;
            var text = new StringBuilder();
            try
            {
                while (true)
                {
                    int c = Peek();
                    if (c < 0) throw EndOfFileInMarkup("CDATA", _nodeLine, _nodePosition, start, text, ']');
                    if (c == ']' && Peek(1) == ']' && Peek(2) == '>')
                    {
                        Skip(3);
                        break;
                    }
                    AppendData(text);
                }
                _value = text.ToString();
            }
            finally
            {
                Object.Free(text);
            }
            _type = XmlNodeType.CDATA;
        }

        /// <summary>A processing instruction, or the XML declaration when it is the first thing in the input: whether it is a node to return.</summary>
        bool ReadProcessingInstruction(bool first)
        {
            Skip(2);
            _nodeLine = _line;
            _nodePosition = _column;
            var target = ReadName(false, false);
            if (target == "xml")
            {
                if (!first)
                    throw Error("Unexpected XML declaration. The XML declaration must be the first node in the document, and no whitespace characters are allowed to appear before it.", _nodeLine, _nodePosition);
                ReadXmlDeclaration();
                return true;
            }
            if (string.Equals(target, "xml", StringComparison.OrdinalIgnoreCase))
                throw Error("'" + target + "' is an invalid name for processing instructions.", _nodeLine, _nodePosition);
            if (!SkipWhite())
            {
                int c = Peek();
                if (c != '?' || Peek(1) != '>') throw Error("The '" + Shown(c) + "' character, hexadecimal value " + Hex(c) + ", cannot be included in a name.", _line, _column);
            }
            var text = new StringBuilder();
            try
            {
                while (true)
                {
                    int c = Peek();
                    if (c < 0) throw EndOfFileIn("PI");
                    if (c == '?' && Peek(1) == '>')
                    {
                        Skip(2);
                        break;
                    }
                    AppendData(text);
                }
                _value = text.ToString();
            }
            finally
            {
                Object.Free(text);
            }
            _localName = target;
            _type = XmlNodeType.ProcessingInstruction;
            return !_ignoreProcessingInstructions;
        }

        /// <summary>
        /// The XML declaration's pseudo-attributes, as .NET checks them: version first and 1.0, then encoding, then standalone
        /// yes or no; its value is their text. A stream's text switches to the encoding it names after it.
        /// </summary>
        void ReadXmlDeclaration()
        {
            var raw = new StringBuilder();
            var value = new StringBuilder();
            string? encoding = null;
            int encodingLine = 0, encodingPosition = 0;
            try
            {
                int stage = 0;
                while (true)
                {
                    bool white = false;
                    while (IsWhite(Peek()))
                    {
                        var w = Next();
                        if (stage > 0) raw.Append(w);
                        white = true;
                    }
                    int c = Peek();
                    if (c < 0) throw PlainEndOfFile();
                    if (c == '?')
                    {
                        int c1 = Peek(1);
                        if (c1 == '>')
                        {
                            if (stage == 0) throw Error(DeclarationSyntax, _line, _column);
                            Skip(2);
                            break;
                        }
                        if (c1 < 0) throw Error("Unexpected end of file has occurred.", _line, _column);
                        if (stage > 0) throw Error("'?' is an unexpected token. The expected token is ''>''.", _line, _column);
                    }
                    if (!white)
                    {
                        if (stage == 0) throw Error(DeclarationSyntax, _line, _column);
                        throw Unexpected("?>");
                    }
                    int nameLine = _line, namePosition = _column;
                    if (!IsNameStart(c)) throw Error(DeclarationSyntax, nameLine, namePosition);
                    var name = ReadName(false, false);
                    if (name == "version" && stage == 0) stage = 1;
                    else if (name == "encoding" && stage == 1) stage = 2;
                    else if (name == "standalone" && (stage == 1 || stage == 2)) stage = 3;
                    else throw Error(DeclarationSyntax, nameLine, namePosition);
                    raw.Append(name);
                    while (IsWhite(Peek())) raw.Append(Next());
                    int eq = Peek();
                    if (eq < 0) throw PlainEndOfFile();
                    if (eq != '=') throw Unexpected("=");
                    raw.Append(Next());
                    while (IsWhite(Peek())) raw.Append(Next());
                    int quote = Peek();
                    if (quote < 0) throw PlainEndOfFile();
                    if (quote != '"' && quote != '\'') throw Unexpected("\"' or ''");
                    int quoteLine = _line, quotePosition = _column;
                    raw.Append(Next());
                    int valueLine = _line, valuePosition = _column;
                    value.Clear();
                    while (true)
                    {
                        int v = Peek();
                        if (v < 0) throw PlainEndOfFile();
                        if (v == quote) break;
                        value.Append(Next());
                    }
                    var text = value.ToString();
                    raw.Append(text).Append(Next());
                    if (stage == 1 && text != "1.0") throw Error("Version number '" + text + "' is invalid.", valueLine, valuePosition);
                    if (stage == 3 && text != "yes" && text != "no") throw Error(DeclarationSyntax, quoteLine, quotePosition);
                    if (stage == 2)
                    {
                        encoding = text;
                        encodingLine = valueLine;
                        encodingPosition = valuePosition;
                    }
                    _attributes.Add(new Attribute { Prefix = "", LocalName = name, NamespaceUri = "", Value = text, Line = nameLine, Position = namePosition, ValueLine = valueLine, ValuePosition = valuePosition });
                }
                int length = raw.Length;
                while (length > 0 && IsWhite(raw[length - 1])) length--;
                _value = raw.ToString(0, length);
            }
            finally
            {
                Object.Free(raw);
                Object.Free(value);
            }
            // The text after the declaration is not decoded yet: a stream's text up to its '>' comes a char a read.
            if (encoding != null && _bytes != null)
            {
                var failure = _bytes.Switch(encoding, out bool positioned);
                if (failure != null) throw positioned ? Error(failure, encodingLine, encodingPosition) : Error(failure, 0, 0);
            }
            _localName = "xml";
            _type = XmlNodeType.XmlDeclaration;
        }

        /// <summary>A document type declaration skipped, as DtdProcessing.Ignore skips it: up to its '>', past an internal subset in brackets.</summary>
        void SkipDoctype()
        {
            int brackets = 0;
            while (true)
            {
                int c = Peek();
                if (c < 0) throw PlainEndOfFile();
                Next();
                if (c == '[') brackets++;
                else if (c == ']') brackets--;
                else if (c == '>' && brackets == 0) return;
            }
        }

        ~XmlTextReaderCore()
        {
            if (_ownsInput && _state != ReadState.Closed) Object.Free(_input);
            Object.Free(_attributes);
            Object.Free(_open);
            Object.Free(_scopePrefixes);
            Object.Free(_scopeUris);
        }
    }

    /// <summary>
    /// A stream's bytes as the XML reader's text, decoded as .NET's XmlReader decodes them: UTF-8, or UTF-16 when a byte
    /// order mark or a first '&lt;' with a zero byte says so; UTF-8 strictly, its first bad bytes ending the text (Invalid
    /// then says so, and the reader throws there). Until the first '>' it gives one char a read, so that the XML
    /// declaration's encoding is switched to before any text after it is decoded; a declared encoding other than UTF-8
    /// and UTF-16 is read a byte a char (Latin-1, ASCII and the code pages of one byte).
    /// </summary>
    sealed class XmlStreamText : TextReader
    {
        readonly Stream _stream;
        readonly bool _closeStream;
        readonly byte[] _bytes = new byte[4096];
        int _start, _end;
        bool _streamEnded, _detected, _pastDeclaration, _invalid, _disposed;
        int _codePage = 65001;
        Encoding? _other;

        public XmlStreamText(Stream stream, bool closeStream)
        {
            _stream = stream;
            _closeStream = closeStream;
        }

        public bool Invalid => _invalid;

        /// <summary>Whether count bytes are buffered, reading the stream for them; false when it ends sooner.</summary>
        bool Fill(int count)
        {
            while (_end - _start < count)
            {
                if (_streamEnded) return false;
                if (_start > 0)
                {
                    for (int i = _start; i < _end; i++) _bytes[i - _start] = _bytes[i];
                    _end -= _start;
                    _start = 0;
                }
                int read = _stream.Read(_bytes, _end, _bytes.Length - _end);
                if (read <= 0) _streamEnded = true;
                else _end += read;
            }
            return true;
        }

        /// <summary>The encoding of the first bytes, as .NET's reader detects it: a byte order mark (skipped), or UTF-16's '&lt;'.</summary>
        void Detect()
        {
            _detected = true;
            Fill(4);
            int n = _end - _start;
            int b0 = n > 0 ? _bytes[_start] : -1, b1 = n > 1 ? _bytes[_start + 1] : -1, b2 = n > 2 ? _bytes[_start + 2] : -1;
            if (b0 == 0xEF && b1 == 0xBB && b2 == 0xBF) _start += 3;
            else if (b0 == 0xFF && b1 == 0xFE)
            {
                _codePage = 1200;
                _start += 2;
            }
            else if (b0 == 0xFE && b1 == 0xFF)
            {
                _codePage = 1201;
                _start += 2;
            }
            else if (b0 == 0x3C && b1 == 0x00) _codePage = 1200;
            else if (b0 == 0x00 && b1 == 0x3C) _codePage = 1201;
        }

        public override int Read(char[] buffer, int index, int count)
        {
            if (!_detected) Detect();
            int produced = 0;
            bool oneChar = !_pastDeclaration;
            while (produced < count && !_invalid && (!oneChar || produced == 0))
            {
                int before = produced;
                if (!Decode(buffer, index + produced, count - produced, ref produced)) break;
                for (int i = before; i < produced; i++)
                    if (buffer[index + i] == '>') _pastDeclaration = true;
            }
            return produced;
        }

        /// <summary>The next code point decoded into the buffer: false at the stream's end, at bad bytes, or when its two chars do not fit.</summary>
        bool Decode(char[] buffer, int at, int room, ref int produced)
        {
            if (_codePage == 1200 || _codePage == 1201)
            {
                if (!Fill(2)) return false;
                int b0 = _bytes[_start], b1 = _bytes[_start + 1];
                buffer[at] = (char)(_codePage == 1200 ? b0 | b1 << 8 : b1 | b0 << 8);
                _start += 2;
                produced++;
                return true;
            }
            if (_other != null)
            {
                if (!Fill(1)) return false;
                _other.GetChars(_bytes, _start, 1, buffer, at);
                _start++;
                produced++;
                return true;
            }
            if (!Fill(1)) return false;
            int b = _bytes[_start];
            if (b < 0x80)
            {
                buffer[at] = (char)b;
                _start++;
                produced++;
                return true;
            }
            int length = b >= 0xC2 && b <= 0xDF ? 2 : b >= 0xE0 && b <= 0xEF ? 3 : b >= 0xF0 && b <= 0xF4 ? 4 : 0;
            if (length == 0)
            {
                _invalid = true;
                return false;
            }
            // A sequence the stream ends in is left undecoded, as .NET's decoder keeps it for bytes that never come.
            int available = Fill(length) ? length : _end - _start;
            int value = length == 2 ? b & 0x1F : length == 3 ? b & 0x0F : b & 0x07;
            for (int i = 1; i < available; i++)
            {
                // The second byte's range rules out overlong forms, surrogates and code points past U+10FFFF.
                int next = _bytes[_start + i];
                int low = i > 1 ? 0x80 : b == 0xE0 ? 0xA0 : b == 0xF0 ? 0x90 : 0x80, high = i > 1 ? 0xBF : b == 0xED ? 0x9F : b == 0xF4 ? 0x8F : 0xBF;
                if (next < low || next > high)
                {
                    _invalid = true;
                    return false;
                }
                value = value << 6 | next & 0x3F;
            }
            if (available < length) return false;
            if (value > 0xFFFF)
            {
                if (room < 2) return false;
                value -= 0x10000;
                buffer[at] = (char)(0xD800 + (value >> 10));
                buffer[at + 1] = (char)(0xDC00 + (value & 0x3FF));
                produced += 2;
            }
            else
            {
                buffer[at] = (char)value;
                produced++;
            }
            _start += length;
            return true;
        }

        /// <summary>
        /// The XML declaration's encoding switched to, as .NET's reader switches: UTF-16's names need UTF-16 read already;
        /// another name is Encoding.GetEncoding's. A failure's message, and whether it is at the name, else null.
        /// </summary>
        public string? Switch(string name, out bool positioned)
        {
            positioned = false;
            if (Encoding.Named(name, "ucs-2", "utf-16", "iso-10646-ucs-2", "ucs-4"))
                return _codePage == 1200 || _codePage == 1201 ? null : "There is no Unicode byte order mark. Cannot switch to Unicode.";
            positioned = true;
            Encoding? other = null;
            int codePage = 65001;
            if (!Encoding.Named(name, "utf-8"))
            {
                Encoding encoding;
                try
                {
                    encoding = Encoding.GetEncoding(name);
                }
                catch (ArgumentException)
                {
                    return "System does not support '" + name + "' encoding.";
                }
                catch (NotSupportedException)
                {
                    return "System does not support '" + name + "' encoding.";
                }
                codePage = encoding.CodePage;
                if (codePage != 65001 && codePage != 1200 && codePage != 1201) other = encoding;
            }
            _codePage = codePage;
            _other = other;
            return null;
        }

        protected override void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            if (_closeStream) _stream.Dispose();
        }
    }
}
