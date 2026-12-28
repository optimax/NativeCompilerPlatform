// System.Net.WebUtility in the native core: UrlEncode, UrlDecode, UrlEncodeToBytes, UrlDecodeToBytes, HtmlEncode, HtmlDecode,
// matching .NET's encoding rules (safe URL characters A-Za-z0-9-_.*!(), space as '+', uppercase %XX for UTF-8 bytes).
#nullable enable

namespace System.Net
{
    using System.Text;

    public static class WebUtility
    {
        public static string? UrlEncode(string? value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            var bytes = Encoding.UTF8.GetBytes(value);
            var encoded = UrlEncodeToBytes(bytes, 0, bytes.Length)!;
            return Encoding.ASCII.GetString(encoded);
        }

        public static byte[]? UrlEncodeToBytes(byte[]? value, int offset, int count)
        {
            if (value == null) return null;
            if (offset < 0 || offset > value.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || offset + count > value.Length) throw new ArgumentOutOfRangeException(nameof(count));
            int spaces = 0, unsafeCount = 0;
            for (int i = 0; i < count; i++)
            {
                byte b = value[offset + i];
                if (b == (byte)' ') spaces++;
                else if (!IsUrlSafeChar((char)b)) unsafeCount++;
            }
            if (spaces == 0 && unsafeCount == 0)
            {
                var copy = new byte[count];
                Array.Copy(value, offset, copy, 0, count);
                return copy;
            }
            var result = new byte[count + unsafeCount * 2];
            int pos = 0;
            for (int i = 0; i < count; i++)
            {
                byte b = value[offset + i];
                if (IsUrlSafeChar((char)b)) result[pos++] = b;
                else if (b == (byte)' ') result[pos++] = (byte)'+';
                else
                {
                    result[pos++] = (byte)'%';
                    result[pos++] = HexUpper(b >> 4);
                    result[pos++] = HexUpper(b & 0x0F);
                }
            }
            return result;
        }

        public static string? UrlDecode(string? encodedValue)
        {
            if (string.IsNullOrEmpty(encodedValue)) return encodedValue;
            int len = encodedValue.Length;
            var sb = new StringBuilder(len);
            byte[]? buf = null;
            int bufLen = 0;
            try
            {
                for (int i = 0; i < len; i++)
                {
                    char c = encodedValue[i];
                    if (c == '+')
                    {
                        FlushBytes(sb, ref buf, ref bufLen);
                        sb.Append(' ');
                    }
                    else if (c == '%' && i + 2 < len)
                    {
                        int h1 = HexValue(encodedValue[i + 1]);
                        int h2 = HexValue(encodedValue[i + 2]);
                        if (h1 >= 0 && h2 >= 0)
                        {
                            byte b = (byte)((h1 << 4) | h2);
                            if (buf == null) buf = new byte[16];
                            else if (bufLen == buf.Length)
                            {
                                var bigger = new byte[buf.Length * 2];
                                Array.Copy(buf, bigger, bufLen);
                                buf = bigger;
                            }
                            buf[bufLen++] = b;
                            i += 2;
                            continue;
                        }
                        FlushBytes(sb, ref buf, ref bufLen);
                        sb.Append(c);
                    }
                    else
                    {
                        FlushBytes(sb, ref buf, ref bufLen);
                        sb.Append(c);
                    }
                }
                FlushBytes(sb, ref buf, ref bufLen);
                return sb.ToString();
            }
            finally
            {
                Object.Free(sb);
            }
        }

        public static byte[]? UrlDecodeToBytes(byte[]? encodedValue, int offset, int count)
        {
            if (encodedValue == null) return null;
            if (offset < 0 || offset > encodedValue.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || offset + count > encodedValue.Length) throw new ArgumentOutOfRangeException(nameof(count));
            var decoded = new byte[count];
            int pos = 0;
            for (int i = 0; i < count; i++)
            {
                byte b = encodedValue[offset + i];
                if (b == (byte)'+') decoded[pos++] = (byte)' ';
                else if (b == (byte)'%' && i + 2 < count)
                {
                    int h1 = HexValue((char)encodedValue[offset + i + 1]);
                    int h2 = HexValue((char)encodedValue[offset + i + 2]);
                    if (h1 >= 0 && h2 >= 0)
                    {
                        decoded[pos++] = (byte)((h1 << 4) | h2);
                        i += 2;
                        continue;
                    }
                    decoded[pos++] = b;
                }
                else decoded[pos++] = b;
            }
            if (pos == count) return decoded;
            var trimmed = new byte[pos];
            Array.Copy(decoded, trimmed, pos);
            return trimmed;
        }

        public static string? HtmlEncode(string? value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            var sb = new StringBuilder(value.Length);
            try
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    switch (c)
                    {
                        case '<': sb.Append("&lt;"); break;
                        case '>': sb.Append("&gt;"); break;
                        case '"': sb.Append("&quot;"); break;
                        case '\'': sb.Append("&#39;"); break;
                        case '&': sb.Append("&amp;"); break;
                        default:
                            if (c >= 160 && c < 256)
                            {
                                sb.Append("&#");
                                sb.Append((int)c);
                                sb.Append(';');
                            }
                            else sb.Append(c);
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

        static void FlushBytes(StringBuilder sb, ref byte[]? buf, ref int bufLen)
        {
            if (bufLen == 0) return;
            sb.Append(Encoding.UTF8.GetString(buf!, 0, bufLen));
            bufLen = 0;
        }

        static bool IsUrlSafeChar(char ch)
        {
            if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')) return true;
            return ch == '-' || ch == '_' || ch == '.' || ch == '!' || ch == '*' || ch == '(' || ch == ')';
        }

        static byte HexUpper(int v) => (byte)(v < 10 ? '0' + v : 'A' + (v - 10));

        static int HexValue(char c) =>
            c >= '0' && c <= '9' ? c - '0'
            : c >= 'a' && c <= 'f' ? c - 'a' + 10
            : c >= 'A' && c <= 'F' ? c - 'A' + 10
            : -1;
    }
}
