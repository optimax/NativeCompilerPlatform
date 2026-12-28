// Uri's components in each of .NET's forms (TO-DO "Native C#: The Surface Report's Rest"): UriEscaped (AbsoluteUri's),
// Unescaped, SafeUnescaped, and ToString's, as .NET's ReCreateParts assembles them, with their delimiters.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        // The forms: .NET's UriFormat values, and ToString's (.NET's V1ToStringUnescape).
        const int FormEscaped = 1, FormUnescaped = 2, FormSafe = 3, FormToString = 0x7FFF;

        static void AppendHexEscape(StringBuilder b, int value)
        {
            const string Digits = "0123456789ABCDEF";
            b.Append('%').Append(Digits[value >> 4]).Append(Digits[value & 0xF]);
        }

        /// <summary>A char's UTF-8 bytes as escapes; a lone surrogate as U+FFFD's. Gives the chars it took (1 or 2).</summary>
        static int AppendUtf8Escaped(StringBuilder b, string s, int i, int end)
        {
            int c = s[i];
            int taken = 1;
            if (c >= 0xD800 && c <= 0xDFFF)
            {
                if (c <= 0xDBFF && i + 1 < end && s[i + 1] >= 0xDC00 && s[i + 1] <= 0xDFFF)
                {
                    c = 0x10000 + ((c - 0xD800) << 10) + (s[i + 1] - 0xDC00);
                    taken = 2;
                }
                else c = 0xFFFD;
            }
            if (c < 0x80) AppendHexEscape(b, c);
            else if (c < 0x800)
            {
                AppendHexEscape(b, 0xC0 | (c >> 6));
                AppendHexEscape(b, 0x80 | (c & 0x3F));
            }
            else if (c < 0x10000)
            {
                AppendHexEscape(b, 0xE0 | (c >> 12));
                AppendHexEscape(b, 0x80 | ((c >> 6) & 0x3F));
                AppendHexEscape(b, 0x80 | (c & 0x3F));
            }
            else
            {
                AppendHexEscape(b, 0xF0 | (c >> 18));
                AppendHexEscape(b, 0x80 | ((c >> 12) & 0x3F));
                AppendHexEscape(b, 0x80 | ((c >> 6) & 0x3F));
                AppendHexEscape(b, 0x80 | (c & 0x3F));
            }
            return taken;
        }

        /// <summary>The chars AbsoluteUri escapes in a component.</summary>
        static bool NeedsEscape(char c) =>
            c <= ' ' || c >= 0x7F || c == '"' || c == '<' || c == '>' || c == '\\' || c == '^' || c == '`' || c == '{' || c == '|' || c == '}';

        /// <summary>The escapes ToString and SafeUnescaped decode.</summary>
        static bool SafeToDecode(int value) =>
            value == ' ' || value == '"' || value == '<' || value == '>' || value == '^' || value == '`' || value == '{' || value == '|' || value == '}'
            || IsUnreserved(value);

        /// <summary>A kept component in a form.</summary>
        static void AppendForm(StringBuilder b, string part, int form, bool user)
        {
            int end = part.Length;
            for (int i = 0; i < end; i++)
            {
                char c = part[i];
                if (c == '%' && i + 2 < end && IsHex(part[i + 1]) && IsHex(part[i + 2]))
                {
                    int value = HexValue(part[i + 1]) * 16 + HexValue(part[i + 2]);
                    if (form == FormUnescaped)
                    {
                        if (value < 0x80)
                        {
                            b.Append((char)value);
                            i += 2;
                            continue;
                        }
                        int consumed = DecodeUtf8Escapes(part, i, end, out int codePoint);
                        if (consumed > 0)
                        {
                            AppendCodePoint(b, codePoint);
                            i += consumed - 1;
                            continue;
                        }
                    }
                    else if ((form == FormSafe || (form == FormToString && !user)) && value < 0x80 && SafeToDecode(value))
                    {
                        b.Append((char)value);
                        i += 2;
                        continue;
                    }
                    b.Append(part, i, 3);
                    i += 2;
                    continue;
                }
                if (form == FormEscaped && (NeedsEscape(c) || c == '%'))
                {
                    i += AppendUtf8Escaped(b, part, i, end) - 1;
                    continue;
                }
                if (form == FormSafe && (c < ' ' || c == 0x7F))
                {
                    AppendHexEscape(b, c);
                    continue;
                }
                b.Append(c);
            }
        }

        /// <summary>The components asked for in a form, with their delimiters, as .NET's ReCreateParts gives them.</summary>
        string GetParts(UriComponents parts, int form)
        {
            var b = new StringBuilder();
            if ((parts & UriComponents.Scheme) != 0)
            {
                b.Append(_scheme);
                if (parts != UriComponents.Scheme)
                {
                    b.Append(':');
                    if (_hasAuthority) b.Append("//");
                }
            }
            if ((parts & UriComponents.UserInfo) != 0 && _userInfo is not null)
            {
                AppendForm(b, _userInfo, form, !_userShown);
                if (parts != UriComponents.UserInfo) b.Append('@');
            }
            if ((parts & UriComponents.Host) != 0 && _host.Length > 0)
            {
                b.Append((parts & UriComponents.NormalizedHost) != 0 ? NormalizedHost() : _host);
                if ((parts & UriComponents.SerializationInfoString) != 0 && _hostKind == HostIPv6 && _scopeId.Length > 0)
                    b.Insert(b.Length - 1, _scopeId);
            }
            if ((parts & UriComponents.Port) != 0 || (parts & UriComponents.StrongPort) != 0)
            {
                bool notDefault = _portGiven && _port != _defaultPort;
                if (notDefault || ((parts & UriComponents.StrongPort) != 0 && _port != -1))
                {
                    b.Append(':');
                    b.Append(_port.ToString());
                }
            }
            if ((parts & UriComponents.Path) != 0)
            {
                int pathStart = b.Length;
                if (_keepPathAndQuery) b.Append(_path);
                else AppendForm(b, _path, form, false);
                if (parts == UriComponents.Path && _hasAuthority && b.Length > pathStart && b[pathStart] == '/') b.Remove(pathStart, 1);
            }
            if ((parts & UriComponents.Query) != 0 && _query is not null)
            {
                if (parts != UriComponents.Query) b.Append('?');
                if (_keepPathAndQuery) b.Append(_query);
                else AppendForm(b, _query, form, false);
            }
            if ((parts & UriComponents.Fragment) != 0 && _fragment is not null)
            {
                if (parts != UriComponents.Fragment) b.Append('#');
                AppendForm(b, _fragment, form, false);
            }
            return b.ToString();
        }
    }
}
