// Uri's static members (TO-DO "Native C#: The Surface Report's Rest"): escaping and unescaping data, the hex helpers,
// the checks of host and scheme names, and TryCreate, as .NET 10's, with its exceptions.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        public static string EscapeDataString(string stringToEscape)
        {
            if (stringToEscape is null) throw new ArgumentNullException(nameof(stringToEscape));
            return EscapeData(stringToEscape);
        }

        public static string EscapeDataString(ReadOnlySpan<char> charsToEscape) => EscapeData(charsToEscape.ToString());

        public static bool TryEscapeDataString(ReadOnlySpan<char> charsToEscape, Span<char> destination, out int charsWritten) =>
            CopyTo(EscapeData(charsToEscape.ToString()), destination, out charsWritten);

        public static string UnescapeDataString(string stringToUnescape)
        {
            if (stringToUnescape is null) throw new ArgumentNullException(nameof(stringToUnescape));
            return UnescapeData(stringToUnescape);
        }

        public static string UnescapeDataString(ReadOnlySpan<char> charsToUnescape) => UnescapeData(charsToUnescape.ToString());

        public static bool TryUnescapeDataString(ReadOnlySpan<char> charsToUnescape, Span<char> destination, out int charsWritten) =>
            CopyTo(UnescapeData(charsToUnescape.ToString()), destination, out charsWritten);

        static bool CopyTo(string text, Span<char> destination, out int charsWritten)
        {
            if (text.Length > destination.Length)
            {
                charsWritten = 0;
                return false;
            }
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }

        static string EscapeData(string s)
        {
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (IsUnreserved(c)) b.Append(c);
                else i += AppendUtf8Escaped(b, s, i, s.Length) - 1;
            }
            return b.ToString();
        }

        static string UnescapeData(string s)
        {
            if (s.IndexOf('%') < 0) return s;
            var b = new StringBuilder();
            AppendForm(b, s, FormUnescaped, false);
            return b.ToString();
        }

        public static string HexEscape(char character)
        {
            if (character > (char)0xFF)
                throw new ArgumentOutOfRangeException(nameof(character), character,
                    "character ('" + character.ToString() + "') must be less than or equal to '" + ((char)0xFF).ToString() + "'.");
            var b = new StringBuilder();
            AppendHexEscape(b, character);
            return b.ToString();
        }

        public static char HexUnescape(string pattern, ref int index)
        {
            if (index < 0 || index >= pattern.Length) throw new ArgumentOutOfRangeException(nameof(index));
            if (pattern[index] == '%' && pattern.Length - index >= 3 && IsHex(pattern[index + 1]) && IsHex(pattern[index + 2]))
            {
                char result = (char)(HexValue(pattern[index + 1]) * 16 + HexValue(pattern[index + 2]));
                index += 3;
                return result;
            }
            return pattern[index++];
        }

        public static bool IsHexDigit(char character) => IsHex(character);

        public static bool IsHexEncoding(string pattern, int index) =>
            pattern.Length - index >= 3 && pattern[index] == '%' && IsHex(pattern[index + 1]) && IsHex(pattern[index + 2]);

        public static int FromHex(char digit)
        {
            if (!IsHex(digit)) throw new ArgumentException("Value does not fall within the expected range.", nameof(digit));
            return HexValue(digit);
        }

        public static bool CheckSchemeName(string? schemeName) =>
            schemeName is not null && CheckSchemeName(schemeName, 0, schemeName.Length);

        public static UriHostNameType CheckHostName(string? name)
        {
            if (name is null || name.Length == 0 || name.Length > short.MaxValue) return UriHostNameType.Unknown;
            if (name[0] == '[' && name[name.Length - 1] == ']' && IPv6Canonical(name, 1, name.Length - 1, out _, out _) is not null)
                return UriHostNameType.IPv6;
            if (IPv4Canonical(name, true) is not null) return UriHostNameType.IPv4;
            if (IsValidDnsName(name)) return UriHostNameType.Dns;
            if (name.IndexOf('[') < 0 && name.IndexOf(']') < 0 && IPv6Canonical(name, 0, name.Length, out _, out _) is not null)
                return UriHostNameType.IPv6;
            return UriHostNameType.Unknown;
        }

        public static bool TryCreate(string? uriString, UriKind uriKind, out Uri? result)
        {
            result = null;
            if (uriString is null) return false;
            if (uriKind < UriKind.RelativeOrAbsolute || uriKind > UriKind.Relative)
                throw new ArgumentException("The value '" + ((int)uriKind).ToString() + "' passed for the UriKind parameter is invalid.");
            var uri = new Uri();
            if (!uri.TryCreateThis(uriString, uriKind, false)) return false;
            result = uri;
            return true;
        }

        public static bool TryCreate(string? uriString, in UriCreationOptions creationOptions, out Uri? result)
        {
            result = null;
            if (uriString is null) return false;
            var uri = new Uri();
            if (!uri.TryCreateThis(uriString, UriKind.Absolute, creationOptions.DangerousDisablePathAndQueryCanonicalization)) return false;
            result = uri;
            return true;
        }

        public static bool TryCreate(Uri? baseUri, string? relativeUri, out Uri? result)
        {
            if (TryCreate(relativeUri, UriKind.RelativeOrAbsolute, out Uri? relativeLink))
            {
                if (!relativeLink!.IsAbsoluteUri) return TryCreate(baseUri, relativeLink, out result);
                result = relativeLink;
                return true;
            }
            result = null;
            return false;
        }

        public static bool TryCreate(Uri? baseUri, Uri? relativeUri, out Uri? result)
        {
            result = null;
            if (baseUri is null || relativeUri is null || !baseUri._isAbsolute) return false;
            if (relativeUri._isAbsolute)
            {
                result = relativeUri;
                return true;
            }
            string? combined = Combined(baseUri, relativeUri._string);
            if (combined is null)
            {
                result = baseUri;
                return true;
            }
            var uri = new Uri();
            if (!uri.TryCreateThis(combined, UriKind.Absolute, false) || !uri._isAbsolute) return false;
            result = uri;
            return true;
        }
    }
}
