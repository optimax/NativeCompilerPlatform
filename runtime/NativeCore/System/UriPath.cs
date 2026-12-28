// Uri's path, query and fragment (TO-DO "Native C#: The Surface Report's Rest"): the form they are kept in (escapes of
// unreserved characters and UTF-8 escapes of IRI characters decoded, other escapes as written, a lone '%' as %25), and
// the path's canonicalization: backslashes made slashes, dot segments removed as .NET's Compress removes them.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        int ParsePathAndRest(string s, int i, int end)
        {
            bool queryOk = Has(MayHaveQuery) && !_implicitFile;
            bool fragmentOk = Has(MayHaveFragment) && !_implicitFile;
            int j = i;
            while (j < end && !(s[j] == '?' && queryOk) && !(s[j] == '#' && fragmentOk)) j++;
            _pathGiven = j > i;
            _path = _keepPathAndQuery ? s.Substring(i, j - i) : CanonicalPath(s, i, j);
            if (j < end && s[j] == '?')
            {
                int k = j + 1;
                while (k < end && !(s[k] == '#' && fragmentOk)) k++;
                _query = _keepPathAndQuery ? s.Substring(j + 1, k - j - 1) : Intermediate(s, j + 1, k, false);
                j = k;
            }
            if (j < end && s[j] == '#') _fragment = Intermediate(s, j + 1, end, false);
            return ErrorNone;
        }

        string CanonicalPath(string s, int i, int j)
        {
            var b = new StringBuilder();
            bool rooted = _dosPath || (_hasAuthority && Has(PathIsRooted));
            if (rooted && (i == j || !IsAnySlash(s[i]) || (s[i] == '\\' && !Has(ConvertPathSlashes)))) b.Append('/');
            AppendIntermediate(b, s, i, j, false, true);
            if (!Has(CompressPath) || !_hasAuthority) return b.ToString();
            var chars = new char[b.Length];
            b.CopyTo(0, chars, 0, b.Length);
            int length = chars.Length;
            Compress(chars, _dosPath ? 3 : 0, ref length, _syntax);
            return new string(chars, 0, length);
        }

        string Intermediate(string s, int i, int j, bool user)
        {
            var b = new StringBuilder();
            AppendIntermediate(b, s, i, j, user, false);
            return b.ToString();
        }

        static bool IsUnreserved(int c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '.' || c == '_' || c == '~';

        /// <summary>
        /// A component in the form the parts are kept in. In a path, backslashes become slashes where the syntax converts
        /// them, and '?' and '#' (in a path only where the syntax has no query or fragment, or an implicit file's) escapes.
        /// </summary>
        void AppendIntermediate(StringBuilder b, string s, int i, int j, bool user, bool path)
        {
            bool unescapeSlashes = path && Has(UnEscapeDotsAndSlashes) && !_implicitFile;
            // An implicit file's '%' is a character, unless the path holds escapes of IRI characters.
            bool literalPercent = _implicitFile && !HasIriEscape(s, i, j);
            for (int k = i; k < j; k++)
            {
                char c = s[k];
                if (c == '%')
                {
                    // An implicit file's escapes of unreserved characters are decoded, its other '%'s are characters.
                    if (literalPercent && k + 2 < j && IsHex(s[k + 1]) && IsHex(s[k + 2]) && IsUnreserved(HexValue(s[k + 1]) * 16 + HexValue(s[k + 2])))
                    {
                        b.Append((char)(HexValue(s[k + 1]) * 16 + HexValue(s[k + 2])));
                        k += 2;
                        continue;
                    }
                    int fileCodePoint = 0;
                    int fileConsumed = literalPercent ? DecodeUtf8Escapes(s, k, j, out fileCodePoint) : 0;
                    if (fileConsumed > 0 && IriAllowed(fileCodePoint, false))
                    {
                        AppendCodePoint(b, fileCodePoint);
                        k += fileConsumed - 1;
                        continue;
                    }
                    if (!literalPercent && k + 2 < j && IsHex(s[k + 1]) && IsHex(s[k + 2]))
                    {
                        int value = HexValue(s[k + 1]) * 16 + HexValue(s[k + 2]);
                        if (value < 0x80)
                        {
                            if (IsUnreserved(value))
                            {
                                b.Append((char)value);
                                if (!user) _userShown = true;
                            }
                            else if (unescapeSlashes && (value == '/' || value == '\\')) b.Append('/');
                            else b.Append(s, k, 3);
                            k += 2;
                            continue;
                        }
                        int consumed = DecodeUtf8Escapes(s, k, j, out int codePoint);
                        if (consumed > 0 && IriAllowed(codePoint, !path && !user))
                        {
                            AppendCodePoint(b, codePoint);
                            k += consumed - 1;
                            continue;
                        }
                        b.Append(s, k, 3);
                        k += 2;
                        continue;
                    }
                    if (!user) _userShown = true;
                    b.Append("%25");
                    continue;
                }
                if (path)
                {
                    if (c == '\\' && Has(ConvertPathSlashes) && _hasAuthority) c = '/';
                    else if (c == '?') { b.Append("%3F"); continue; }
                    else if (c == '#') { b.Append("%23"); continue; }
                }
                b.Append(c);
            }
        }

        static bool HasIriEscape(string s, int i, int j)
        {
            for (int k = i; k < j; k++)
                if (s[k] == '%' && DecodeUtf8Escapes(s, k, j, out int codePoint) > 0 && IriAllowed(codePoint, false)) return true;
            return false;
        }

        static void AppendCodePoint(StringBuilder b, int codePoint)
        {
            if (codePoint < 0x10000)
            {
                b.Append((char)codePoint);
                return;
            }
            codePoint -= 0x10000;
            b.Append((char)(0xD800 + (codePoint >> 10)));
            b.Append((char)(0xDC00 + (codePoint & 0x3FF)));
        }

        static int EscapedByte(string s, int k, int end) =>
            k + 2 < end && s[k] == '%' && IsHex(s[k + 1]) && IsHex(s[k + 2]) ? HexValue(s[k + 1]) * 16 + HexValue(s[k + 2]) : -1;

        /// <summary>The chars of a well-formed UTF-8 sequence of escapes at k (the code point), or 0.</summary>
        static int DecodeUtf8Escapes(string s, int k, int end, out int codePoint)
        {
            codePoint = 0;
            int b0 = EscapedByte(s, k, end);
            int n = b0 >= 0xF0 && b0 <= 0xF4 ? 4 : b0 >= 0xE0 && b0 <= 0xEF ? 3 : b0 >= 0xC2 && b0 <= 0xDF ? 2 : 0;
            if (n == 0) return 0;
            int cp = b0 & (n == 2 ? 0x1F : n == 3 ? 0x0F : 0x07);
            for (int m = 1; m < n; m++)
            {
                int next = EscapedByte(s, k + 3 * m, end);
                if (next < 0x80 || next > 0xBF) return 0;
                cp = (cp << 6) | (next & 0x3F);
            }
            if ((n == 3 && cp < 0x800) || (n == 4 && (cp < 0x10000 || cp > 0x10FFFF)) || (cp >= 0xD800 && cp <= 0xDFFF)) return 0;
            codePoint = cp;
            return 3 * n;
        }

        /// <summary>.NET's IriHelper.CheckIriUnicodeRange: the characters an IRI may hold unescaped.</summary>
        static bool IriAllowed(int c, bool query)
        {
            if (c < 0x10000)
                return (c >= 0xA0 && c <= 0xD7FF) || (c >= 0xF900 && c <= 0xFDCF) || (c >= 0xFDF0 && c <= 0xFFEF)
                    || (query && c >= 0xE000 && c <= 0xF8FF);
            if ((c & 0xFFFF) >= 0xFFFE) return false;
            if (c >= 0xE0000 && c <= 0xE0FFF) return false;
            return c < 0xF0000 || query;
        }

        /// <summary>
        /// .NET's Uri.Compress: removes "." and ".." segments from dest[start..destLength), scanning backwards; ".."
        /// removes the segment before it, repeated slashes keep their segments, and segments of three or more dots stay.
        /// </summary>
        static void Compress(char[] dest, int start, ref int destLength, int syntax)
        {
            int slashCount = 0;
            int lastSlash = 0;
            int dotCount = 0;
            int removeSegments = 0;
            int i = destLength - 1;
            start -= 1;
            for (; i != start; --i)
            {
                char ch = dest[i];
                if (ch == '\\' && (syntax & ConvertPathSlashes) != 0) dest[i] = ch = '/';
                if (ch == '/') ++slashCount;
                else
                {
                    if (slashCount > 1) lastSlash = i + 1;
                    slashCount = 0;
                }
                if (ch == '.')
                {
                    ++dotCount;
                    continue;
                }
                else if (dotCount != 0)
                {
                    bool skipSegment = (syntax & CanonicalizeAsFilePath) == 0 && (dotCount > 2 || ch != '/');
                    if (!skipSegment && ch == '/')
                    {
                        if ((lastSlash == i + dotCount + 1 || (lastSlash == 0 && i + dotCount + 1 == destLength)) && dotCount <= 2)
                        {
                            lastSlash = i + 1 + dotCount + (lastSlash == 0 ? 0 : 1);
                            Array.Copy(dest, lastSlash, dest, i + 1, destLength - lastSlash);
                            destLength -= lastSlash - i - 1;
                            lastSlash = i;
                            if (dotCount == 2) ++removeSegments;
                            dotCount = 0;
                            continue;
                        }
                    }
                    dotCount = 0;
                }
                if (ch == '/')
                {
                    if (removeSegments != 0)
                    {
                        --removeSegments;
                        lastSlash++;
                        Array.Copy(dest, lastSlash, dest, i + 1, destLength - lastSlash);
                        destLength -= lastSlash - i - 1;
                    }
                    lastSlash = i;
                }
            }
            if (destLength > 0 && (syntax & CanonicalizeAsFilePath) != 0)
            {
                if (slashCount <= 1)
                {
                    if (removeSegments != 0 && dest[start + 1] != '/')
                    {
                        lastSlash++;
                        Array.Copy(dest, lastSlash, dest, start + 1, destLength - lastSlash);
                        destLength -= lastSlash - start - 1;
                    }
                    else if (dotCount != 0)
                    {
                        if (lastSlash == start + 1 + dotCount || (lastSlash == 0 && dotCount == destLength))
                        {
                            dotCount += lastSlash == 0 ? 0 : 1;
                            Array.Copy(dest, start + 1 + dotCount, dest, start + 1, destLength - start - 1 - dotCount);
                            destLength -= dotCount;
                        }
                    }
                }
            }
        }
    }
}
