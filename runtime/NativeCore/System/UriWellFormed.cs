// Whether a URI's string is well formed (TO-DO "Native C#: The Surface Report's Rest"), as .NET's
// InternalIsWellFormedOriginalString decides: nothing to escape, no backslashes, no implicit file paths.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        public static bool IsWellFormedUriString(string? uriString, UriKind uriKind)
        {
            if (!TryCreate(uriString, uriKind, out Uri? result)) return false;
            return result!.IsWellFormedOriginalString();
        }

        public bool IsWellFormedOriginalString()
        {
            string s = _string;
            if (!_isAbsolute)
            {
                if (ColonInFirstPathSegment(s) || s.IndexOf('#') >= 0) return false;
                string kept = RelativeString;
                for (int k = 0; k < kept.Length; k++)
                    if (kept[k] >= 0x80) return false;
                return IsEscapedCanonical(kept, 0, kept.Length, true);
            }
            if (_implicitFile) return false;
            int start = 0, end = s.Length;
            while (start < end && IsLws(s[start])) start++;
            while (end > start && IsLws(s[end - 1])) end--;
            int i = s.IndexOf(':', start) + 1;
            int authority = -1;
            if (_hasAuthority)
            {
                authority = i + 2;
                if (i + 1 >= end || s[i] != '/' || s[i + 1] != '/') return false;
                i += 2;
                if (_dosPath && (i >= end || s[i] != '/')) return false;
                if (_unc && i < end && IsAnySlash(s[i])) return false;
                // The authority: an IPv6 host's scope id may hold anything.
                while (i < end && s[i] != '/' && s[i] != '?' && s[i] != '#')
                {
                    if (s[i] == '[')
                    {
                        int close = s.IndexOf(']', i);
                        if (close > 0) i = close;
                    }
                    else if (s[i] == '\\' || (s[i] < 0x80 && NeedsEscape(s[i]))) return false;
                    i++;
                }
            }
            // An IRI's chars to escape are judged in its components' IRI forms below.
            bool unicode = HasUnicode(s);
            if (!unicode && !IsEscapedCanonical(s, i, end, false)) return false;
            bool inPath = true, inFragment = false;
            int query = -1, fragment = -1;
            for (int k = i; k < end; k++)
            {
                char c = s[k];
                if (c >= 0xD800 && c <= 0xDFFF) return false;
                if (c == '?' && inPath)
                {
                    if (!Has(MayHaveQuery)) return false;
                    inPath = false;
                    query = k;
                }
                else if (c == '#')
                {
                    if (!Has(MayHaveFragment) || (inFragment && !unicode)) return false;
                    if (inFragment) continue;
                    inPath = false;
                    inFragment = true;
                    fragment = k;
                }
                else if (c == '[' || c == ']') return false;
                else if (c == '%' && k + 2 < end)
                {
                    int value = HexValue(s[k + 1]) * 16 + HexValue(s[k + 2]);
                    if (DecodeUtf8Escapes(s, k, end, out int codePoint) > 0 && codePoint >= 0x10000) return false;
                    if (inPath && Has(UnEscapeDotsAndSlashes) && (value == '/' || value == '\\' || value == '.')) return false;
                }
            }
            if (!unicode) return true;
            // .NET checks the IRI form of each component, and the user info together with a host outside ASCII.
            int queryEnd = fragment >= 0 ? fragment : end;
            if (IriNotCanonical(s, i, query >= 0 ? query : queryEnd, false, false)) return false;
            if (query >= 0 && IriNotCanonical(s, query + 1, queryEnd, true, false)) return false;
            if (fragment >= 0 && IriNotCanonical(s, fragment + 1, end, true, false)) return false;
            if (authority < 0 || _hostKind == HostIPv6) return true;
            int at = s.LastIndexOf('@', i - 1, i - authority);
            bool nonAsciiHost = false;
            for (int k = at + 1 > authority ? at + 1 : authority; k < i; k++)
                if (s[k] >= 0x80) nonAsciiHost = true;
            return !(at >= authority ? IriNotCanonical(s, authority, at, false, nonAsciiHost) : false);
        }

        /// <summary>Whether a string holds what makes .NET parse it as an IRI: a char outside ASCII, an escape of one, or of an unreserved char.</summary>
        static bool HasUnicode(string s)
        {
            for (int k = 0; k < s.Length; k++)
            {
                if (s[k] >= 0x80) return true;
                int value = s[k] == '%' ? EscapedByte(s, k, s.Length) : -1;
                if (value >= 0x80 || (value >= 0 && IsUnreserved(value))) return true;
            }
            return false;
        }

        /// <summary>
        /// Whether a component of an IRI is not well formed as .NET finds it: in its IRI form (escapes of unreserved, IRI and other
        /// unreserved-for-the-component characters decoded), a char to escape meets a kept escape, or no char outside ASCII, or one the
        /// IRI form cannot hold as it is.
        /// </summary>
        static bool IriNotCanonical(string s, int start, int end, bool query, bool nonAsciiHost)
        {
            bool needs = nonAsciiHost, escaped = false, nonAscii = nonAsciiHost, notIri = false;
            for (int k = start; k < end; k++)
            {
                int c = s[k];
                if (c == '%')
                {
                    int value = EscapedByte(s, k, end);
                    if (value < 0)
                    {
                        needs = escaped = true;
                        continue;
                    }
                    if (value >= 0x80)
                    {
                        int consumed = DecodeUtf8Escapes(s, k, end, out int codePoint);
                        if (consumed > 0 && IriAllowed(codePoint, query))
                        {
                            needs = nonAscii = true;
                            if (codePoint >= 0x10000) notIri = true;
                            k += consumed - 1;
                        }
                        else
                        {
                            escaped = true;
                            k += 2;
                        }
                        continue;
                    }
                    k += 2;
                    if (IsUnreserved(value)) continue;
                    if (value <= 0x1F || value == 0x7F || "%\\#;/?:@&=+$,[]!'()*".IndexOf((char)value) >= 0)
                    {
                        escaped = true;
                        continue;
                    }
                    c = value;
                }
                if (c >= 0xD800 && c <= 0xDFFF) needs = nonAscii = notIri = true;
                else if (c >= 0x80)
                {
                    if (IriAllowed(c, query)) needs = nonAscii = true;
                    else escaped = true;
                }
                else if (c < 0x20 || c == 0x7F) needs = escaped = true;
                else if (c == ' ' || c == '"' || c == '<' || c == '>' || (c >= '[' && c <= '^') || c == '`') needs = notIri = true;
                else if (c == '{' || c == '|' || c == '}' || c == '#') needs = true;
            }
            return needs && (escaped || notIri || !nonAscii);
        }

        /// <summary>Whether a range holds nothing AbsoluteUri would escape: no backslash, no lone '%', no char to escape.</summary>
        static bool IsEscapedCanonical(string s, int start, int end, bool relative)
        {
            for (int i = start; i < end; i++)
            {
                char c = s[i];
                if (c == '%')
                {
                    if (i + 2 < end && IsHex(s[i + 1]) && IsHex(s[i + 2]))
                    {
                        i += 2;
                        continue;
                    }
                    return false;
                }
                if (c >= 0x80) continue;
                if (NeedsEscape(c)) return false;
            }
            return true;
        }
    }
}
