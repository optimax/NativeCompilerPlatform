// What the parser harness writes its snapshots with (TO-DO "M8: SHA-256 and JSON Writing"): Utf8JsonWriter with
// JsonWriterOptions' Indented, writing as .NET does to a stream (System\IO\Stream.cs): two spaces a level, Windows'
// new line, ": " after a name, an empty array or object as [] or {}, and the default encoder's escapes (a quote as its code in hex,
// the HTML-sensitive chars and everything outside printable ASCII as \uXXXX in upper case, \\, \n, \r, \t, \b, \f).
// The text waits in a StringBuilder until Flush or Dispose writes it to the stream as UTF-8.
#nullable enable

namespace System.Text.Json
{
    using System.Collections.Generic;
    public struct JsonWriterOptions
    {
        public bool Indented { get; set; }

        public bool SkipValidation { get; set; }
    }

    public sealed class Utf8JsonWriter : IDisposable
    {
        readonly System.IO.Stream _stream;
        readonly bool _indented;
        readonly StringBuilder _text = new StringBuilder();
        // For each open array or object, and the root first, whether it has a value yet.
        readonly List<bool> _filled = new List<bool>();
        bool _afterName;
        bool _disposed;

        public Utf8JsonWriter(System.IO.Stream utf8Json, JsonWriterOptions options = default)
        {
            if (utf8Json == null) throw new ArgumentNullException(nameof(utf8Json));
            _stream = utf8Json;
            _indented = options.Indented;
            _filled.Add(false);
        }

        public int CurrentDepth => _filled.Count - 1;

        public void WriteStartArray() => Start('[');

        public void WriteStartArray(string propertyName)
        {
            WritePropertyName(propertyName);
            Start('[');
        }

        public void WriteEndArray() => End(']');

        public void WriteStartObject() => Start('{');

        public void WriteStartObject(string propertyName)
        {
            WritePropertyName(propertyName);
            Start('{');
        }

        public void WriteEndObject() => End('}');

        public void WritePropertyName(string propertyName)
        {
            if (propertyName == null) throw new ArgumentNullException(nameof(propertyName));
            BeforeValue();
            Quoted(propertyName);
            _text.Append(_indented ? ": " : ":");
            _afterName = true;
        }

        public void WriteStringValue(string? value)
        {
            BeforeValue();
            if (value == null) _text.Append("null");
            else Quoted(value);
        }

        public void WriteString(string propertyName, string? value)
        {
            WritePropertyName(propertyName);
            WriteStringValue(value);
        }

        public void WriteNumberValue(int value)
        {
            BeforeValue();
            _text.Append(NativeCore.Number.Format(value));
        }

        public void WriteNumberValue(long value)
        {
            BeforeValue();
            _text.Append(NativeCore.Number.Format(value));
        }

        public void WriteNumberValue(uint value)
        {
            BeforeValue();
            _text.Append(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public void WriteNumberValue(ulong value)
        {
            BeforeValue();
            _text.Append(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public void WriteNumberValue(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException(".NET number values such as positive and negative infinity cannot be written as valid JSON.", nameof(value));
            BeforeValue();
            _text.Append(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public void WriteNumberValue(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentException(".NET number values such as positive and negative infinity cannot be written as valid JSON.", nameof(value));
            BeforeValue();
            _text.Append(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public void WriteNumberValue(decimal value)
        {
            BeforeValue();
            _text.Append(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public void WriteNumber(string propertyName, int value)
        {
            WritePropertyName(propertyName);
            WriteNumberValue(value);
        }

        public void WriteNumber(string propertyName, long value)
        {
            WritePropertyName(propertyName);
            WriteNumberValue(value);
        }

        public void WriteNumber(string propertyName, double value)
        {
            WritePropertyName(propertyName);
            WriteNumberValue(value);
        }

        public void WriteRawValue(string json, bool skipInputValidation = false)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            BeforeValue();
            _text.Append(json);
        }

        public void WriteBooleanValue(bool value)
        {
            BeforeValue();
            _text.Append(value ? "true" : "false");
        }

        public void WriteBoolean(string propertyName, bool value)
        {
            WritePropertyName(propertyName);
            WriteBooleanValue(value);
        }

        public void WriteNullValue()
        {
            BeforeValue();
            _text.Append("null");
        }

        public void WriteNull(string propertyName)
        {
            WritePropertyName(propertyName);
            WriteNullValue();
        }

        /// <summary>The text written so far, as UTF-8, to the stream.</summary>
        public void Flush()
        {
            if (_text.Length == 0) return;
            var bytes = Encoding.UTF8.GetBytes(_text.ToString());
            _stream.Write(bytes, 0, bytes.Length);
            _text.Clear();
        }

        public void Dispose()
        {
            if (_disposed) return;
            Flush();
            _disposed = true;
        }

        ~Utf8JsonWriter()
        {
            Object.Free(_text);
            Object.Free(_filled);
        }

        void Start(char open)
        {
            BeforeValue();
            _text.Append(open);
            _filled.Add(false);
        }

        void End(char close)
        {
            bool filled = _filled[_filled.Count - 1];
            _filled.RemoveAt(_filled.Count - 1);
            if (_indented && filled) NewLine(_filled.Count - 1);
            _text.Append(close);
        }

        /// <summary>A comma after the value before it, then, indented, a new line at the depth; nothing after a name.</summary>
        void BeforeValue()
        {
            if (_afterName)
            {
                _afterName = false;
                return;
            }
            int depth = _filled.Count - 1;
            if (_filled[depth]) _text.Append(',');
            if (_indented && depth > 0) NewLine(depth);
            _filled[depth] = true;
        }

        void NewLine(int depth)
        {
            _text.Append("\r\n");
            _text.Append(' ', 2 * depth);
        }

        void Quoted(string value)
        {
            _text.Append('"');
            foreach (var c in value)
                switch (c)
                {
                    case '\\': _text.Append('\\').Append('\\'); break;
                    case '\n': _text.Append('\\').Append('n'); break;
                    case '\r': _text.Append('\\').Append('r'); break;
                    case '\t': _text.Append('\\').Append('t'); break;
                    case '\b': _text.Append('\\').Append('b'); break;
                    case '\f': _text.Append('\\').Append('f'); break;
                    default:
                        if (c < ' ' || c > '~' || c == '"' || c == '<' || c == '>' || c == '&' || c == '\'' || c == '+' || c == '`')
                        {
                            _text.Append('\\').Append('u');
                            for (int shift = 12; shift >= 0; shift -= 4) _text.Append("0123456789ABCDEF"[(c >> shift) & 0xF]);
                        }
                        else _text.Append(c);
                        break;
                }
            _text.Append('"');
        }
    }
}
