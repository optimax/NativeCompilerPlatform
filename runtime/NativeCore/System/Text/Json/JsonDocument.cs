// System.Text.Json DOM in the native core (TO-DO "Native C#: System.Text.Json DOM (JsonDocument, JsonElement,
// JsonException) and Basic Serialization in the Native Core"): JsonValueKind, JsonCommentHandling, JsonDocumentOptions,
// JsonException, JsonDocument, JsonElement, JsonProperty, and a strict RFC 8259 JSON parser. Parsed nodes live in an
// ARC-counted NativeCore.JsonTree so JsonDocument.Dispose releases them promptly and standalone JsonElements (from
// Clone() or JsonSerializer.Deserialize<JsonElement>) are freed automatically with zero leaks.
#nullable enable

namespace System.Text.Json
{
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;

    public enum JsonValueKind : byte
    {
        Undefined = 0,
        Object = 1,
        Array = 2,
        String = 3,
        Number = 4,
        True = 5,
        False = 6,
        Null = 7,
    }

    public enum JsonCommentHandling : byte
    {
        Disallow = 0,
        Skip = 1,
        Allow = 2,
    }

    public struct JsonDocumentOptions
    {
        int _maxDepth;
        JsonCommentHandling _commentHandling;

        public JsonCommentHandling CommentHandling
        {
            get => _commentHandling;
            set
            {
                if (value != JsonCommentHandling.Disallow && value != JsonCommentHandling.Skip && value != JsonCommentHandling.Allow)
                    throw new ArgumentOutOfRangeException(nameof(value));
                _commentHandling = value;
            }
        }

        public int MaxDepth
        {
            get => _maxDepth;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
                _maxDepth = value;
            }
        }

        public bool AllowTrailingCommas { get; set; }
    }

    public class JsonException : Exception
    {
        public JsonException() { }
        public JsonException(string? message) : base(message) { }
        public JsonException(string? message, Exception? innerException) : base(message, innerException) { }

        public JsonException(string? message, string? path, long? lineNumber, long? bytePositionInLine) : base(message)
        {
            Path = path;
            LineNumber = lineNumber;
            BytePositionInLine = bytePositionInLine;
        }

        public JsonException(string? message, string? path, long? lineNumber, long? bytePositionInLine, Exception? innerException)
            : base(message, innerException)
        {
            Path = path;
            LineNumber = lineNumber;
            BytePositionInLine = bytePositionInLine;
        }

        public string? Path { get; }
        public long? LineNumber { get; }
        public long? BytePositionInLine { get; }
    }

    [NativeCore.Counted]
    public sealed class JsonDocument : IDisposable
    {
        NativeCore.JsonTree? _tree;
        bool _disposed;

        internal JsonDocument(NativeCore.JsonTree tree)
        {
            _tree = tree;
        }

        public JsonElement RootElement
        {
            get
            {
                if (_disposed || _tree == null) throw new ObjectDisposedException("JsonDocument");
                return new JsonElement(_tree, 0);
            }
        }

        public static JsonDocument Parse(string json, JsonDocumentOptions options = default)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            return new JsonDocument(NativeCore.JsonParser.Parse(json, options));
        }

        public static JsonDocument Parse(ReadOnlyMemory<byte> utf8Json, JsonDocumentOptions options = default)
        {
            var text = DecodeUtf8(utf8Json.Span);
            return new JsonDocument(NativeCore.JsonParser.Parse(text, options));
        }

        public static JsonDocument Parse(Stream utf8Json, JsonDocumentOptions options = default)
        {
            if (utf8Json == null) throw new ArgumentNullException(nameof(utf8Json));
            var ms = new MemoryStream();
            utf8Json.CopyTo(ms);
            var bytes = ms.ToArray();
            ms.Dispose();
            Object.Free(ms);
            return new JsonDocument(NativeCore.JsonParser.Parse(DecodeUtf8(bytes), options));
        }

        internal static string DecodeUtf8(ReadOnlySpan<byte> utf8Json)
        {
            var arr = utf8Json.ToArray();
            return Encoding.UTF8.GetString(arr);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_tree != null)
            {
                _tree.Disposed = true;
                _tree = null;
            }
        }
    }

    public readonly struct JsonElement
    {
        readonly NativeCore.JsonTree? _tree;
        readonly int _index;

        internal JsonElement(NativeCore.JsonTree? tree, int index)
        {
            _tree = tree;
            _index = index;
        }

        NativeCore.JsonTree RequireTree()
        {
            var t = _tree;
            if (t == null) throw new InvalidOperationException("Cannot get the value of a token type 'None'.");
            if (t.Disposed) throw new ObjectDisposedException("JsonDocument");
            return t;
        }

        public JsonValueKind ValueKind
        {
            get
            {
                var t = _tree;
                if (t == null) return JsonValueKind.Undefined;
                if (t.Disposed) throw new ObjectDisposedException("JsonDocument");
                return (JsonValueKind)t.Kinds[_index];
            }
        }

        public int GetArrayLength()
        {
            var t = RequireTree();
            if ((JsonValueKind)t.Kinds[_index] != JsonValueKind.Array)
                throw new InvalidOperationException("The requested operation requires an element of type 'Array', but the target element has type '" + (JsonValueKind)t.Kinds[_index] + "'.");
            return t.Counts[_index];
        }

        public JsonElement this[int index]
        {
            get
            {
                var t = RequireTree();
                if ((JsonValueKind)t.Kinds[_index] != JsonValueKind.Array)
                    throw new InvalidOperationException("The requested operation requires an element of type 'Array', but the target element has type '" + (JsonValueKind)t.Kinds[_index] + "'.");
                if (index < 0 || index >= t.Counts[_index]) throw new IndexOutOfRangeException();
                int cur = t.FirstChild[_index];
                for (int i = 0; i < index; i++) cur = t.Next[cur];
                return new JsonElement(t, cur);
            }
        }

        public JsonElement GetProperty(string propertyName)
        {
            if (TryGetProperty(propertyName, out var value)) return value;
            throw new KeyNotFoundException("The given property '" + propertyName + "' was not present in the JSON object.");
        }

        public bool TryGetProperty(string propertyName, out JsonElement value)
        {
            if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));
            var t = RequireTree();
            if ((JsonValueKind)t.Kinds[_index] != JsonValueKind.Object)
                throw new InvalidOperationException("The requested operation requires an element of type 'Object', but the target element has type '" + (JsonValueKind)t.Kinds[_index] + "'.");
            int found = -1;
            int cur = t.FirstChild[_index];
            while (cur >= 0)
            {
                if (t.Names[cur] == propertyName) found = cur;
                cur = t.Next[cur];
            }
            if (found >= 0)
            {
                value = new JsonElement(t, found);
                return true;
            }
            value = default;
            return false;
        }

        public string? GetString()
        {
            var t = RequireTree();
            var kind = (JsonValueKind)t.Kinds[_index];
            if (kind == JsonValueKind.Null) return null;
            if (kind != JsonValueKind.String)
                throw new InvalidOperationException("The requested operation requires an element of type 'String', but the target element has type '" + kind + "'.");
            return t.Strings[_index];
        }

        public bool GetBoolean()
        {
            var t = RequireTree();
            var kind = (JsonValueKind)t.Kinds[_index];
            if (kind == JsonValueKind.True) return true;
            if (kind == JsonValueKind.False) return false;
            throw new InvalidOperationException("The requested operation requires an element of type 'True' or 'False', but the target element has type '" + kind + "'.");
        }

        string RequireNumberText()
        {
            var t = RequireTree();
            var kind = (JsonValueKind)t.Kinds[_index];
            if (kind != JsonValueKind.Number)
                throw new InvalidOperationException("The requested operation requires an element of type 'Number', but the target element has type '" + kind + "'.");
            return t.RawSlice(_index);
        }

        public bool TryGetInt32(out int value)
        {
            var raw = RequireNumberText();
            return int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }

        public int GetInt32() => TryGetInt32(out var v) ? v : throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for an Int32.");

        public bool TryGetInt64(out long value)
        {
            var raw = RequireNumberText();
            return long.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }

        public long GetInt64() => TryGetInt64(out var v) ? v : throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for an Int64.");

        public bool TryGetUInt32(out uint value)
        {
            var raw = RequireNumberText();
            return uint.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        public uint GetUInt32() => TryGetUInt32(out var v) ? v : throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for a UInt32.");

        public bool TryGetUInt64(out ulong value)
        {
            var raw = RequireNumberText();
            return ulong.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        public ulong GetUInt64() => TryGetUInt64(out var v) ? v : throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for a UInt64.");

        public bool TryGetDouble(out double value)
        {
            var raw = RequireNumberText();
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public double GetDouble() => TryGetDouble(out var v) ? v : throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for a Double.");

        public bool TryGetSingle(out float value)
        {
            var raw = RequireNumberText();
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public float GetSingle() => TryGetSingle(out var v) ? v : throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for a Single.");

        public bool TryGetDecimal(out decimal value)
        {
            var raw = RequireNumberText();
            return decimal.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public decimal GetDecimal() => TryGetDecimal(out var v) ? v : throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for a Decimal.");

        public string GetRawText()
        {
            var t = RequireTree();
            return t.RawSlice(_index);
        }

        public JsonElement Clone()
        {
            if (_tree == null) return default;
            var raw = GetRawText();
            var copy = NativeCore.JsonParser.Parse(raw, default);
            return new JsonElement(copy, 0);
        }

        public void WriteTo(Utf8JsonWriter writer)
        {
            if (writer == null) throw new ArgumentNullException(nameof(writer));
            var t = RequireTree();
            WriteNode(writer, t, _index);
        }

        static void WriteNode(Utf8JsonWriter writer, NativeCore.JsonTree t, int idx)
        {
            switch ((JsonValueKind)t.Kinds[idx])
            {
                case JsonValueKind.Object:
                    writer.WriteStartObject();
                    for (int cur = t.FirstChild[idx]; cur >= 0; cur = t.Next[cur])
                    {
                        writer.WritePropertyName(t.Names[cur]!);
                        WriteNode(writer, t, cur);
                    }
                    writer.WriteEndObject();
                    break;
                case JsonValueKind.Array:
                    writer.WriteStartArray();
                    for (int cur = t.FirstChild[idx]; cur >= 0; cur = t.Next[cur])
                        WriteNode(writer, t, cur);
                    writer.WriteEndArray();
                    break;
                case JsonValueKind.String:
                    writer.WriteStringValue(t.Strings[idx]);
                    break;
                case JsonValueKind.Number:
                    writer.WriteRawValue(t.RawSlice(idx), skipInputValidation: true);
                    break;
                case JsonValueKind.True:
                    writer.WriteBooleanValue(true);
                    break;
                case JsonValueKind.False:
                    writer.WriteBooleanValue(false);
                    break;
                case JsonValueKind.Null:
                    writer.WriteNullValue();
                    break;
            }
        }

        public ArrayEnumerator EnumerateArray()
        {
            var t = RequireTree();
            if ((JsonValueKind)t.Kinds[_index] != JsonValueKind.Array)
                throw new InvalidOperationException("The requested operation requires an element of type 'Array', but the target element has type '" + (JsonValueKind)t.Kinds[_index] + "'.");
            return new ArrayEnumerator(t, _index);
        }

        public ObjectEnumerator EnumerateObject()
        {
            var t = RequireTree();
            if ((JsonValueKind)t.Kinds[_index] != JsonValueKind.Object)
                throw new InvalidOperationException("The requested operation requires an element of type 'Object', but the target element has type '" + (JsonValueKind)t.Kinds[_index] + "'.");
            return new ObjectEnumerator(t, _index);
        }

        public override string ToString()
        {
            var t = _tree;
            if (t == null) return "";
            if (t.Disposed) throw new ObjectDisposedException("JsonDocument");
            return (JsonValueKind)t.Kinds[_index] switch
            {
                JsonValueKind.String => t.Strings[_index] ?? "",
                JsonValueKind.True => "True",
                JsonValueKind.False => "False",
                JsonValueKind.Null => "",
                JsonValueKind.Undefined => "",
                _ => t.RawSlice(_index),
            };
        }

        public struct ArrayEnumerator : IEnumerable<JsonElement>, IEnumerator<JsonElement>
        {
            readonly NativeCore.JsonTree? _tree;
            readonly int _parent;
            int _current;
            bool _started;

            internal ArrayEnumerator(NativeCore.JsonTree tree, int parent)
            {
                _tree = tree;
                _parent = parent;
                _current = -1;
                _started = false;
            }

            public JsonElement Current => _current < 0 || _tree == null ? default : new JsonElement(_tree, _current);
            object IEnumerator.Current => Current;

            public ArrayEnumerator GetEnumerator()
            {
                var copy = this;
                copy.Reset();
                return copy;
            }

            IEnumerator<JsonElement> IEnumerable<JsonElement>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public bool MoveNext()
            {
                if (_tree == null) return false;
                if (_tree.Disposed) throw new ObjectDisposedException("JsonDocument");
                if (!_started)
                {
                    _started = true;
                    _current = _tree.FirstChild[_parent];
                }
                else if (_current >= 0)
                {
                    _current = _tree.Next[_current];
                }
                return _current >= 0;
            }

            public void Reset()
            {
                _started = false;
                _current = -1;
            }

            public void Dispose() { }
        }

        public struct ObjectEnumerator : IEnumerable<JsonProperty>, IEnumerator<JsonProperty>
        {
            readonly NativeCore.JsonTree? _tree;
            readonly int _parent;
            int _current;
            bool _started;

            internal ObjectEnumerator(NativeCore.JsonTree tree, int parent)
            {
                _tree = tree;
                _parent = parent;
                _current = -1;
                _started = false;
            }

            public JsonProperty Current => _current < 0 || _tree == null ? default : new JsonProperty(_tree, _current);
            object IEnumerator.Current => Current;

            public ObjectEnumerator GetEnumerator()
            {
                var copy = this;
                copy.Reset();
                return copy;
            }

            IEnumerator<JsonProperty> IEnumerable<JsonProperty>.GetEnumerator() => GetEnumerator();
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            public bool MoveNext()
            {
                if (_tree == null) return false;
                if (_tree.Disposed) throw new ObjectDisposedException("JsonDocument");
                if (!_started)
                {
                    _started = true;
                    _current = _tree.FirstChild[_parent];
                }
                else if (_current >= 0)
                {
                    _current = _tree.Next[_current];
                }
                return _current >= 0;
            }

            public void Reset()
            {
                _started = false;
                _current = -1;
            }

            public void Dispose() { }
        }
    }

    public readonly struct JsonProperty
    {
        readonly NativeCore.JsonTree? _tree;
        readonly int _index;

        internal JsonProperty(NativeCore.JsonTree tree, int index)
        {
            _tree = tree;
            _index = index;
        }

        public string Name
        {
            get
            {
                if (_tree == null) return "";
                if (_tree.Disposed) throw new ObjectDisposedException("JsonDocument");
                return _tree.Names[_index] ?? "";
            }
        }

        public JsonElement Value => _tree == null ? default : new JsonElement(_tree, _index);

        public bool NameEquals(string? text) => Name == text;

        public void WriteTo(Utf8JsonWriter writer)
        {
            if (writer == null) throw new ArgumentNullException(nameof(writer));
            writer.WritePropertyName(Name);
            Value.WriteTo(writer);
        }

        public override string ToString()
        {
            if (_tree == null) return "";
            return "\"" + Name + "\":" + Value.GetRawText();
        }
    }
}

namespace NativeCore
{
    using System;
    using System.Text;
    using System.Text.Json;

    /// <summary>ARC-counted flat storage for a parsed JSON document or cloned JsonElement.</summary>
    [Counted]
    sealed class JsonTree
    {
        public readonly string Source;
        public byte[] Kinds;
        public int[] FirstChild;
        public int[] Next;
        public int[] Counts;
        public string?[] Names;
        public string?[] Strings;
        public int[] RawStart;
        public int[] RawLength;
        public int Count;
        public bool Disposed;

        public JsonTree(string source, int capacity)
        {
            Source = source;
            Kinds = new byte[capacity];
            FirstChild = new int[capacity];
            Next = new int[capacity];
            Counts = new int[capacity];
            Names = new string?[capacity];
            Strings = new string?[capacity];
            RawStart = new int[capacity];
            RawLength = new int[capacity];
        }

        public int Add(JsonValueKind kind, int rawStart, int rawLength, string? text = null)
        {
            int idx = Count;
            if (idx == Kinds.Length)
            {
                int n = Kinds.Length * 2;
                GrowByte(ref Kinds, n);
                GrowInt(ref FirstChild, n);
                GrowInt(ref Next, n);
                GrowInt(ref Counts, n);
                GrowStr(ref Names, n);
                GrowStr(ref Strings, n);
                GrowInt(ref RawStart, n);
                GrowInt(ref RawLength, n);
            }
            Kinds[idx] = (byte)kind;
            FirstChild[idx] = -1;
            Next[idx] = -1;
            Counts[idx] = 0;
            Names[idx] = null;
            Strings[idx] = text;
            RawStart[idx] = rawStart;
            RawLength[idx] = rawLength;
            Count = idx + 1;
            return idx;
        }

        public string RawSlice(int idx) => Source.Substring(RawStart[idx], RawLength[idx]);

        static void GrowByte(ref byte[] a, int n) { var b = new byte[n]; Array.Copy(a, b, a.Length); a = b; }
        static void GrowInt(ref int[] a, int n) { var b = new int[n]; Array.Copy(a, b, a.Length); a = b; }
        static void GrowStr(ref string?[] a, int n) { var b = new string?[n]; Array.Copy(a, b, a.Length); a = b; }
    }

    struct JsonParser
    {
        readonly string _s;
        readonly JsonTree _tree;
        readonly int _maxDepth;
        readonly bool _allowTrailingCommas;
        readonly JsonCommentHandling _comments;
        int _pos;
        long _line;
        int _lineStart;

        JsonParser(string s, JsonDocumentOptions options)
        {
            _s = s;
            _tree = new JsonTree(s, 16);
            _maxDepth = options.MaxDepth == 0 ? 64 : options.MaxDepth;
            _allowTrailingCommas = options.AllowTrailingCommas;
            _comments = options.CommentHandling;
            _pos = 0;
            _line = 0;
            _lineStart = 0;
        }

        public static JsonTree Parse(string json, JsonDocumentOptions options)
        {
            var p = new JsonParser(json, options);
            p.SkipTrivia();
            if (p._pos >= p._s.Length) p.Fail("The input does not contain any JSON tokens.");
            p.ParseValue(0);
            p.SkipTrivia();
            if (p._pos < p._s.Length) p.Fail("Unexpected trailing character '" + p._s[p._pos] + "'.");
            return p._tree;
        }

        void Fail(string message) =>
            throw new JsonException(message, null, _line, _pos - _lineStart);

        void SkipTrivia()
        {
            while (_pos < _s.Length)
            {
                char c = _s[_pos];
                if (c == ' ' || c == '\t' || c == '\r')
                {
                    _pos++;
                }
                else if (c == '\n')
                {
                    _pos++;
                    _line++;
                    _lineStart = _pos;
                }
                else if (c == '/' && _comments != JsonCommentHandling.Disallow && _pos + 1 < _s.Length)
                {
                    char next = _s[_pos + 1];
                    if (next == '/')
                    {
                        _pos += 2;
                        while (_pos < _s.Length && _s[_pos] != '\n') _pos++;
                    }
                    else if (next == '*')
                    {
                        _pos += 2;
                        bool closed = false;
                        while (_pos + 1 < _s.Length)
                        {
                            if (_s[_pos] == '*' && _s[_pos + 1] == '/') { _pos += 2; closed = true; break; }
                            if (_s[_pos] == '\n') { _line++; _lineStart = _pos + 1; }
                            _pos++;
                        }
                        if (!closed) Fail("Unterminated block comment.");
                    }
                    else break;
                }
                else break;
            }
        }

        int ParseValue(int depth)
        {
            SkipTrivia();
            if (_pos >= _s.Length) Fail("Unexpected end of JSON input.");
            char c = _s[_pos];
            return c switch
            {
                '{' => ParseObject(depth),
                '[' => ParseArray(depth),
                '"' => ParseStringNode(),
                't' => ParseLiteral("true", JsonValueKind.True),
                'f' => ParseLiteral("false", JsonValueKind.False),
                'n' => ParseLiteral("null", JsonValueKind.Null),
                _ when c == '-' || (c >= '0' && c <= '9') => ParseNumber(),
                _ => throw new JsonException("Unexpected character '" + c + "' in JSON.", null, _line, _pos - _lineStart),
            };
        }

        int ParseObject(int depth)
        {
            if (depth >= _maxDepth) Fail("The maximum configured depth of " + _maxDepth + " has been exceeded.");
            int start = _pos++;
            int node = _tree.Add(JsonValueKind.Object, start, 0);
            int lastChild = -1;
            int count = 0;
            SkipTrivia();
            if (_pos < _s.Length && _s[_pos] == '}')
            {
                _pos++;
                _tree.RawLength[node] = _pos - start;
                return node;
            }
            while (true)
            {
                SkipTrivia();
                if (_pos >= _s.Length || _s[_pos] != '"') Fail("Expected property name string.");
                string name = ParseStringValue();
                SkipTrivia();
                if (_pos >= _s.Length || _s[_pos] != ':') Fail("Expected ':' after property name.");
                _pos++;
                int child = ParseValue(depth + 1);
                _tree.Names[child] = name;
                if (lastChild < 0) _tree.FirstChild[node] = child;
                else _tree.Next[lastChild] = child;
                lastChild = child;
                count++;
                SkipTrivia();
                if (_pos >= _s.Length) Fail("Unterminated JSON object.");
                if (_s[_pos] == ',')
                {
                    _pos++;
                    SkipTrivia();
                    if (_allowTrailingCommas && _pos < _s.Length && _s[_pos] == '}')
                    {
                        _pos++;
                        break;
                    }
                    continue;
                }
                if (_s[_pos] == '}') { _pos++; break; }
                Fail("Expected ',' or '}' in JSON object.");
            }
            _tree.Counts[node] = count;
            _tree.RawLength[node] = _pos - start;
            return node;
        }

        int ParseArray(int depth)
        {
            if (depth >= _maxDepth) Fail("The maximum configured depth of " + _maxDepth + " has been exceeded.");
            int start = _pos++;
            int node = _tree.Add(JsonValueKind.Array, start, 0);
            int lastChild = -1;
            int count = 0;
            SkipTrivia();
            if (_pos < _s.Length && _s[_pos] == ']')
            {
                _pos++;
                _tree.RawLength[node] = _pos - start;
                return node;
            }
            while (true)
            {
                int child = ParseValue(depth + 1);
                if (lastChild < 0) _tree.FirstChild[node] = child;
                else _tree.Next[lastChild] = child;
                lastChild = child;
                count++;
                SkipTrivia();
                if (_pos >= _s.Length) Fail("Unterminated JSON array.");
                if (_s[_pos] == ',')
                {
                    _pos++;
                    SkipTrivia();
                    if (_allowTrailingCommas && _pos < _s.Length && _s[_pos] == ']')
                    {
                        _pos++;
                        break;
                    }
                    continue;
                }
                if (_s[_pos] == ']') { _pos++; break; }
                Fail("Expected ',' or ']' in JSON array.");
            }
            _tree.Counts[node] = count;
            _tree.RawLength[node] = _pos - start;
            return node;
        }

        int ParseStringNode()
        {
            int start = _pos;
            string text = ParseStringValue();
            return _tree.Add(JsonValueKind.String, start, _pos - start, text);
        }

        string ParseStringValue()
        {
            _pos++; // skip opening '"'
            int start = _pos;
            bool hasEscape = false;
            while (_pos < _s.Length)
            {
                char c = _s[_pos];
                if (c == '"')
                {
                    int end = _pos++;
                    if (!hasEscape) return _s.Substring(start, end - start);
                    return Unescape(start, end);
                }
                if (c == '\\')
                {
                    hasEscape = true;
                    _pos++;
                    if (_pos >= _s.Length) Fail("Unterminated escape sequence.");
                    char esc = _s[_pos++];
                    if (esc == 'u')
                    {
                        if (_pos + 4 > _s.Length) Fail("Incomplete \\u escape sequence.");
                        for (int i = 0; i < 4; i++)
                            if (HexValue(_s[_pos + i]) < 0) Fail("Invalid hex digit in \\u escape sequence.");
                        _pos += 4;
                    }
                    else if (esc != '"' && esc != '\\' && esc != '/' && esc != 'b' && esc != 'f' && esc != 'n' && esc != 'r' && esc != 't')
                    {
                        Fail("Invalid escape character '\\" + esc + "'.");
                    }
                    continue;
                }
                if (c < 0x20) Fail("Unescaped control character in JSON string.");
                _pos++;
            }
            Fail("Unterminated JSON string.");
            return "";
        }

        string Unescape(int start, int end)
        {
            var sb = new StringBuilder(end - start);
            try
            {
                int i = start;
                while (i < end)
                {
                    char c = _s[i++];
                    if (c != '\\') { sb.Append(c); continue; }
                    char esc = _s[i++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            int code = (HexValue(_s[i]) << 12) | (HexValue(_s[i + 1]) << 8) | (HexValue(_s[i + 2]) << 4) | HexValue(_s[i + 3]);
                            i += 4;
                            char ch = (char)code;
                            if (char.IsHighSurrogate(ch))
                            {
                                if (i + 6 > end || _s[i] != '\\' || _s[i + 1] != 'u')
                                    Fail("Invalid high surrogate in JSON string.");
                                int low = (HexValue(_s[i + 2]) << 12) | (HexValue(_s[i + 3]) << 8) | (HexValue(_s[i + 4]) << 4) | HexValue(_s[i + 5]);
                                char lowCh = (char)low;
                                if (!char.IsLowSurrogate(lowCh))
                                    Fail("Invalid surrogate pair in JSON string.");
                                i += 6;
                                sb.Append(ch);
                                sb.Append(lowCh);
                            }
                            else if (char.IsLowSurrogate(ch))
                            {
                                Fail("Unexpected low surrogate in JSON string.");
                            }
                            else
                            {
                                sb.Append(ch);
                            }
                            break;
                    }
                }
                return sb.ToString();
            }
            finally
            {
                Object.Free(sb);
            }
        }

        static int HexValue(char c) =>
            c >= '0' && c <= '9' ? c - '0'
            : c >= 'a' && c <= 'f' ? c - 'a' + 10
            : c >= 'A' && c <= 'F' ? c - 'A' + 10
            : -1;

        int ParseLiteral(string expected, JsonValueKind kind)
        {
            int start = _pos;
            if (_pos + expected.Length > _s.Length) Fail("Unexpected end of JSON input.");
            for (int i = 0; i < expected.Length; i++)
                if (_s[_pos + i] != expected[i]) Fail("Invalid JSON literal.");
            _pos += expected.Length;
            return _tree.Add(kind, start, expected.Length);
        }

        int ParseNumber()
        {
            int start = _pos;
            if (_s[_pos] == '-') _pos++;
            if (_pos >= _s.Length) Fail("Invalid JSON number.");
            if (_s[_pos] == '0')
            {
                _pos++;
                if (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') Fail("Leading zeros are not allowed in JSON numbers.");
            }
            else if (_s[_pos] >= '1' && _s[_pos] <= '9')
            {
                _pos++;
                while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
            }
            else
            {
                Fail("Invalid JSON number.");
            }
            if (_pos < _s.Length && _s[_pos] == '.')
            {
                _pos++;
                if (_pos >= _s.Length || _s[_pos] < '0' || _s[_pos] > '9') Fail("Expected digit after decimal point in JSON number.");
                while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
            }
            if (_pos < _s.Length && (_s[_pos] == 'e' || _s[_pos] == 'E'))
            {
                _pos++;
                if (_pos < _s.Length && (_s[_pos] == '+' || _s[_pos] == '-')) _pos++;
                if (_pos >= _s.Length || _s[_pos] < '0' || _s[_pos] > '9') Fail("Expected digit in JSON number exponent.");
                while (_pos < _s.Length && _s[_pos] >= '0' && _s[_pos] <= '9') _pos++;
            }
            return _tree.Add(JsonValueKind.Number, start, _pos - start);
        }
    }
}
