// System.Text.Json.JsonSerializer in the native core (TO-DO "Native C#: System.Text.Json DOM (JsonDocument,
// JsonElement, JsonException) and Basic Serialization in the Native Core"): non-reflection deserialization (JsonElement,
// primitives) and UTF-8/string serialization (JsonElement, primitives, dictionaries, arrays/enumerables) over
// Utf8JsonWriter and JsonDocument.
#nullable enable

namespace System.Text.Json
{
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;

    public sealed class JsonSerializerOptions
    {
        public bool WriteIndented { get; set; }
        public bool AllowTrailingCommas { get; set; }
        public JsonCommentHandling ReadCommentHandling { get; set; }
        public int MaxDepth { get; set; }

        internal JsonDocumentOptions ToDocumentOptions() => new JsonDocumentOptions
        {
            AllowTrailingCommas = AllowTrailingCommas,
            CommentHandling = ReadCommentHandling,
            MaxDepth = MaxDepth,
        };
    }

    public static class JsonSerializer
    {
        public static TValue? Deserialize<TValue>(string json, JsonSerializerOptions? options = null)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            return DeserializeCore<TValue>(json, options);
        }

        public static TValue? Deserialize<TValue>(ReadOnlySpan<byte> utf8Json, JsonSerializerOptions? options = null)
        {
            var text = JsonDocument.DecodeUtf8(utf8Json);
            return DeserializeCore<TValue>(text, options);
        }

        static TValue? DeserializeCore<TValue>(string json, JsonSerializerOptions? options)
        {
            var docOpts = options != null ? options.ToDocumentOptions() : default;
            var tree = NativeCore.JsonParser.Parse(json, docOpts);
            var root = new JsonElement(tree, 0);
            if (typeof(TValue) == typeof(JsonElement)) return (TValue)(object)root;
            if (typeof(TValue) == typeof(string))
            {
                if (root.ValueKind == JsonValueKind.Null) return default;
                if (root.ValueKind == JsonValueKind.String) return (TValue)(object)root.GetString()!;
                throw new JsonException("The JSON value could not be converted to System.String.");
            }
            if (typeof(TValue) == typeof(bool))
            {
                if (root.ValueKind == JsonValueKind.True || root.ValueKind == JsonValueKind.False) return (TValue)(object)root.GetBoolean();
                throw new JsonException("The JSON value could not be converted to System.Boolean.");
            }
            if (typeof(TValue) == typeof(int))
            {
                if (root.ValueKind == JsonValueKind.Number && root.TryGetInt32(out var iv)) return (TValue)(object)iv;
                throw new JsonException("The JSON value could not be converted to System.Int32.");
            }
            if (typeof(TValue) == typeof(long))
            {
                if (root.ValueKind == JsonValueKind.Number && root.TryGetInt64(out var lv)) return (TValue)(object)lv;
                throw new JsonException("The JSON value could not be converted to System.Int64.");
            }
            if (typeof(TValue) == typeof(double))
            {
                if (root.ValueKind == JsonValueKind.Number && root.TryGetDouble(out var dv)) return (TValue)(object)dv;
                throw new JsonException("The JSON value could not be converted to System.Double.");
            }
            if (typeof(TValue) == typeof(decimal))
            {
                if (root.ValueKind == JsonValueKind.Number && root.TryGetDecimal(out var dec)) return (TValue)(object)dec;
                throw new JsonException("The JSON value could not be converted to System.Decimal.");
            }
            if (typeof(TValue) == typeof(object))
            {
                if (root.ValueKind == JsonValueKind.Null) return default;
                return (TValue)(object)root;
            }
            throw new NotSupportedException("Reflection-based JSON deserialization is not supported natively for type '" + typeof(TValue).FullName + "'.");
        }

        public static byte[] SerializeToUtf8Bytes<TValue>(TValue value, JsonSerializerOptions? options = null)
        {
            var ms = new MemoryStream();
            var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = options != null && options.WriteIndented });
            try
            {
                WriteValue(writer, value);
                writer.Flush();
                return ms.ToArray();
            }
            finally
            {
                writer.Dispose();
                Object.Free(writer);
                ms.Dispose();
                Object.Free(ms);
            }
        }

        public static string Serialize<TValue>(TValue value, JsonSerializerOptions? options = null)
        {
            var bytes = SerializeToUtf8Bytes(value, options);
            return Encoding.UTF8.GetString(bytes);
        }

        static void WriteValue(Utf8JsonWriter writer, object? value)
        {
            if (value == null) { writer.WriteNullValue(); return; }
            if (value is JsonElement element) { element.WriteTo(writer); return; }
            if (value is string s) { writer.WriteStringValue(s); return; }
            if (value is bool b) { writer.WriteBooleanValue(b); return; }
            if (value is int i) { writer.WriteNumberValue(i); return; }
            if (value is long l) { writer.WriteNumberValue(l); return; }
            if (value is uint ui) { writer.WriteNumberValue(ui); return; }
            if (value is ulong ul) { writer.WriteNumberValue(ul); return; }
            if (value is double d) { writer.WriteNumberValue(d); return; }
            if (value is float f) { writer.WriteNumberValue(f); return; }
            if (value is decimal dec) { writer.WriteNumberValue(dec); return; }
            if (value is short sh) { writer.WriteNumberValue(sh); return; }
            if (value is ushort ush) { writer.WriteNumberValue(ush); return; }
            if (value is byte by) { writer.WriteNumberValue(by); return; }
            if (value is sbyte sby) { writer.WriteNumberValue(sby); return; }
            if (value is char ch) { writer.WriteStringValue(ch.ToString()); return; }
            if (value is byte[] rawBytes) { writer.WriteStringValue(Convert.ToBase64String(rawBytes)); return; }
            if (value is IDictionary<string, object?> dictObj)
            {
                writer.WriteStartObject();
                foreach (var kv in dictObj)
                {
                    writer.WritePropertyName(kv.Key);
                    WriteValue(writer, kv.Value);
                }
                writer.WriteEndObject();
                return;
            }
            if (value is IReadOnlyDictionary<string, object?> roDictObj)
            {
                writer.WriteStartObject();
                foreach (var kv in roDictObj)
                {
                    writer.WritePropertyName(kv.Key);
                    WriteValue(writer, kv.Value);
                }
                writer.WriteEndObject();
                return;
            }
            if (value is IDictionary<string, string?> dictStr)
            {
                writer.WriteStartObject();
                foreach (var kv in dictStr)
                {
                    writer.WritePropertyName(kv.Key);
                    if (kv.Value == null) writer.WriteNullValue();
                    else writer.WriteStringValue(kv.Value);
                }
                writer.WriteEndObject();
                return;
            }
            if (value is IReadOnlyDictionary<string, string?> roDictStr)
            {
                writer.WriteStartObject();
                foreach (var kv in roDictStr)
                {
                    writer.WritePropertyName(kv.Key);
                    if (kv.Value == null) writer.WriteNullValue();
                    else writer.WriteStringValue(kv.Value);
                }
                writer.WriteEndObject();
                return;
            }
            if (value is IDictionary dict)
            {
                writer.WriteStartObject();
                foreach (DictionaryEntry entry in dict)
                {
                    writer.WritePropertyName(entry.Key.ToString() ?? "");
                    WriteValue(writer, entry.Value);
                }
                writer.WriteEndObject();
                return;
            }
            if (value is IEnumerable enumerable)
            {
                writer.WriteStartArray();
                foreach (var item in enumerable) WriteValue(writer, item);
                writer.WriteEndArray();
                return;
            }
            throw new NotSupportedException("Reflection-based JSON serialization is not supported natively for type '" + value.GetType().FullName + "'.");
        }
    }
}
