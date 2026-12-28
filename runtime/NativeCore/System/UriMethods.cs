// Uri's methods over an absolute URI's parts (TO-DO "Native C#: The Surface Report's Rest"): Segments, LocalPath,
// ToString, GetComponents, GetLeftPart and TryFormat, as .NET 10's.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        public string[] Segments
        {
            get
            {
                CheckAbsolute();
                string path = GetParts(UriComponents.Path | UriComponents.KeepDelimiter, FormEscaped);
                if (path.Length == 0) return new string[0];
                var segments = new System.Collections.Generic.List<string>();
                int current = 0;
                while (current < path.Length)
                {
                    int next = path.IndexOf('/', current);
                    if (next == -1) next = path.Length - 1;
                    segments.Add(path.Substring(current, next - current + 1));
                    current = next + 1;
                }
                return segments.ToArray();
            }
        }

        public string LocalPath
        {
            get
            {
                CheckAbsolute();
                if (_implicitFile)
                {
                    // The path as given, its dot segments removed, with backslashes.
                    var chars = DecodeUnreserved(_rawLocal).ToCharArray();
                    int length = chars.Length;
                    for (int i = 0; i < length; i++)
                        if (chars[i] == '\\') chars[i] = '/';
                    Compress(chars, _dosPath ? 2 : 0, ref length, _syntax);
                    for (int i = 0; i < length; i++)
                        if (chars[i] == '/') chars[i] = '\\';
                    if (_dosPath && length > 1 && chars[1] == '|') chars[1] = ':';
                    string local = new string(chars, 0, length);
                    return _dosPath ? local : "\\\\" + _host + local;
                }
                string path = GetParts(UriComponents.Path | UriComponents.KeepDelimiter, FormUnescaped);
                if (_unc && _host.Length > 0)
                    return "\\\\" + _host + (_pathGiven ? path.Replace('/', '\\') : "");
                if (_dosPath)
                {
                    if (path.Length > 0 && path[0] == '/') path = path.Substring(1);
                    return path.Replace('/', '\\');
                }
                return path;
            }
        }

        public override string ToString()
        {
            if (!_isAbsolute) return RelativeString;
            return GetParts(UriComponents.AbsoluteUri, FormToString);
        }

        string RelativeString => _relativeIri ? RelativeIri(_string) : _string;

        static string DecodeUnreserved(string s)
        {
            if (s.IndexOf('%') < 0) return s;
            var b = new StringBuilder();
            for (int k = 0; k < s.Length; k++)
            {
                if (s[k] == '%' && k + 2 < s.Length && IsHex(s[k + 1]) && IsHex(s[k + 2]) && IsUnreserved(HexValue(s[k + 1]) * 16 + HexValue(s[k + 2])))
                {
                    b.Append((char)(HexValue(s[k + 1]) * 16 + HexValue(s[k + 2])));
                    k += 2;
                    continue;
                }
                int codePoint = 0;
                int consumed = s[k] == '%' ? DecodeUtf8Escapes(s, k, s.Length, out codePoint) : 0;
                if (consumed > 0 && IriAllowed(codePoint, false))
                {
                    AppendCodePoint(b, codePoint);
                    k += consumed - 1;
                    continue;
                }
                b.Append(s[k]);
            }
            return b.ToString();
        }

        /// <summary>
        /// A relative reference as .NET keeps it: escapes of unreserved and of IRI characters decoded, and where there
        /// were any, also those ToString decodes (a space, quotes, brackets).
        /// </summary>
        static string RelativeIri(string s)
        {
            if (s.IndexOf('%') < 0) return s;
            string once = RelativeIri(s, false);
            return once == s && IsAscii(s) ? s : RelativeIri(s, true);
        }

        static string RelativeIri(string s, bool safe)
        {
            var b = new StringBuilder();
            for (int k = 0; k < s.Length; k++)
            {
                if (s[k] == '%' && k + 2 < s.Length && IsHex(s[k + 1]) && IsHex(s[k + 2]))
                {
                    int value = HexValue(s[k + 1]) * 16 + HexValue(s[k + 2]);
                    if (IsUnreserved(value) || (safe && value < 0x80 && SafeToDecode(value)))
                    {
                        b.Append((char)value);
                        k += 2;
                        continue;
                    }
                    int consumed = DecodeUtf8Escapes(s, k, s.Length, out int codePoint);
                    if (consumed > 0 && IriAllowed(codePoint, false))
                    {
                        AppendCodePoint(b, codePoint);
                        k += consumed - 1;
                        continue;
                    }
                }
                b.Append(s[k]);
            }
            return b.ToString();
        }

        public bool TryFormat(Span<char> destination, out int charsWritten)
        {
            string text = ToString();
            if (text.Length > destination.Length)
            {
                charsWritten = 0;
                return false;
            }
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }

        public string GetComponents(UriComponents components, UriFormat format)
        {
            if ((components & UriComponents.SerializationInfoString) != 0 && components != UriComponents.SerializationInfoString)
                throw new ArgumentOutOfRangeException(nameof(components), components, "UriComponents.SerializationInfoString must not be combined with other UriComponents.");
            if (((int)format & ~(int)UriFormat.SafeUnescaped) != 0)
                throw new ArgumentOutOfRangeException(nameof(format));
            if (!_isAbsolute)
            {
                if (components == UriComponents.SerializationInfoString) return RelativeSerialization(format);
                throw new InvalidOperationException("This operation is not supported for a relative URI.");
            }
            return Components(components, (int)format);
        }

        string RelativeSerialization(UriFormat format)
        {
            if (format == UriFormat.UriEscaped) return EscapeRelative(RelativeString);
            if (format == UriFormat.Unescaped) return UnescapeDataString(_string);
            return _string;
        }

        static string EscapeRelative(string s)
        {
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '%' && i + 2 < s.Length && IsHex(s[i + 1]) && IsHex(s[i + 2])) b.Append(c);
                else if (NeedsEscape(c) || c == '%') i += AppendUtf8Escaped(b, s, i, s.Length) - 1;
                else b.Append(c);
            }
            return b.ToString();
        }

        string Components(UriComponents components, int form)
        {
            if (components == UriComponents.Scheme) return _scheme;
            if ((components & UriComponents.SerializationInfoString) != 0) components |= UriComponents.AbsoluteUri;
            if ((components & UriComponents.NormalizedHost) != 0) components |= UriComponents.Host;
            if (components == UriComponents.Port || components == UriComponents.StrongPort)
            {
                if ((_portGiven && _port != _defaultPort) || (components == UriComponents.StrongPort && _defaultPort != -1))
                    return _port.ToString();
                return "";
            }
            if ((components & UriComponents.StrongPort) != 0) components |= UriComponents.Port;
            return GetParts(components, form);
        }

        public string GetLeftPart(UriPartial part)
        {
            CheckAbsolute();
            const UriComponents NonPathPart = UriComponents.Scheme | UriComponents.UserInfo | UriComponents.Host | UriComponents.Port;
            switch (part)
            {
                case UriPartial.Scheme:
                    return GetParts(UriComponents.Scheme | UriComponents.KeepDelimiter, FormEscaped);
                case UriPartial.Authority:
                    if (!_hasAuthority || _dosPath) return "";
                    return GetParts(NonPathPart, FormEscaped);
                case UriPartial.Path:
                    return GetParts(NonPathPart | UriComponents.Path, FormEscaped);
                case UriPartial.Query:
                    return GetParts(NonPathPart | UriComponents.Path | UriComponents.Query, FormEscaped);
            }
            throw new ArgumentException("The subcomponent, " + part.ToString() + ", of this uri is not valid.", nameof(part));
        }
    }
}
