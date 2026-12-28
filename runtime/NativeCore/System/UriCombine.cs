// A relative reference resolved against a base URI (TO-DO "Native C#: The Surface Report's Rest"), as .NET's
// ResolveHelper, GetCombinedString and CombineUri make the string that is then parsed as an absolute URI.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        /// <summary>The string a relative reference and its base make, or null where the result is the base itself.</summary>
        static string? Combined(Uri baseUri, string relative)
        {
            if (relative.Length > 0 && (IsLws(relative[0]) || IsLws(relative[relative.Length - 1])))
                relative = relative.Trim(' ', '\n', '\r', '\t');
            if (relative.Length == 0)
                return baseUri.GetParts(UriComponents.AbsoluteUri, baseUri._userEscaped ? FormEscaped : FormSafe);
            if (relative[0] == '#' && !baseUri._implicitFile && baseUri.Has(MayHaveFragment))
                return baseUri.GetParts(UriComponents.AbsoluteUri & ~UriComponents.Fragment, FormEscaped) + relative;
            if (relative[0] == '?' && !baseUri._implicitFile && baseUri.Has(MayHaveQuery))
                return baseUri.GetParts(UriComponents.AbsoluteUri & ~UriComponents.Query & ~UriComponents.Fragment, FormEscaped) + relative;
            if (relative.Length >= 3 && (relative[1] == ':' || relative[1] == '|') && IsAsciiLetter(relative[0]) && IsAnySlash(relative[2]))
            {
                if (baseUri._implicitFile) return relative;
                if (baseUri.Has(AllowDosPath))
                {
                    string prefix = baseUri._hasAuthority ? (baseUri.Has(PathIsRooted) ? ":///" : "://") : (baseUri.Has(PathIsRooted) ? ":/" : ":");
                    return baseUri._scheme + prefix + relative;
                }
            }

            // A scheme in the reference: the base's own is dropped, another one makes the reference the result.
            for (int i = 0; i < relative.Length; ++i)
            {
                char c = relative[i];
                if (c == '/' || c == '\\' || c == '?' || c == '#') break;
                if (c == ':')
                {
                    if (i < 2) break;
                    if (CheckSchemeName(relative, 0, i))
                    {
                        string scheme = relative.Substring(0, i).ToLowerInvariant();
                        if (SyntaxOf(scheme, out _) == baseUri._syntax && SameParser(scheme, baseUri._scheme))
                            relative = i + 1 < relative.Length ? relative.Substring(i + 1) : "";
                        else return relative;
                    }
                    break;
                }
            }
            if (relative.Length == 0) return null;
            return CombineUri(baseUri, relative, baseUri._userEscaped ? FormEscaped : FormSafe);
        }

        /// <summary>Whether two schemes have the same parser: the same built-in scheme, or the same unknown one.</summary>
        static bool SameParser(string scheme, string other) => scheme == other;

        static string CombineUri(Uri basePart, string relativePart, int form)
        {
            char c1 = relativePart[0];
            if (basePart._dosPath && IsAnySlash(c1) && (relativePart.Length == 1 || !IsAnySlash(relativePart[1])))
            {
                int idx = basePart._string.IndexOf(':');
                if (basePart._implicitFile) return basePart._string.Substring(0, idx + 1) + relativePart;
                idx = basePart._string.IndexOf(':', idx + 1);
                return basePart._string.Substring(0, idx + 1) + relativePart;
            }
            if (basePart._scheme == "file" && IsAnySlash(c1))
            {
                if (relativePart.Length >= 2 && IsAnySlash(relativePart[1]))
                    return basePart._implicitFile ? relativePart : "file:" + relativePart;
                if (basePart._unc)
                {
                    string share = basePart.GetParts(UriComponents.Path | UriComponents.KeepDelimiter, FormUnescaped);
                    int i = share.Length > 1 ? share.IndexOf('/', 1) : -1;
                    if (i >= 0) share = share.Substring(0, i);
                    if (basePart._implicitFile) return "\\\\" + basePart.GetParts(UriComponents.Host, FormUnescaped) + share + relativePart;
                    return "file://" + basePart.GetParts(UriComponents.Host, form) + share + relativePart;
                }
                return "file://" + relativePart;
            }
            bool convertBackslashes = basePart.Has(ConvertPathSlashes);
            string left;
            if (c1 == '/' || (c1 == '\\' && convertBackslashes))
            {
                if (relativePart.Length >= 2 && relativePart[1] == '/') return basePart._scheme + ":" + relativePart;
                left = basePart.LeftOfPath(form);
                return convertBackslashes && c1 == '\\' ? left + "/" + relativePart.Substring(1) : left + relativePart;
            }

            // A relative path: the base's path up to its last slash, the reference after it, then dot segments removed.
            left = basePart.GetParts(UriComponents.Path | UriComponents.KeepDelimiter, basePart._implicitFile ? FormUnescaped : form);
            int length = left.Length;
            var path = new char[length + relativePart.Length];
            if (length > 0)
            {
                left.CopyTo(0, path, 0, length);
                while (length > 0)
                {
                    if (path[--length] == '/')
                    {
                        ++length;
                        break;
                    }
                }
            }
            relativePart.CopyTo(0, path, length, relativePart.Length);
            char queryChar = basePart.Has(MayHaveQuery) ? '?' : (char)0xFFFF;
            char fragmentChar = !basePart._implicitFile && basePart.Has(MayHaveFragment) ? '#' : (char)0xFFFF;
            string extra = "";
            if (queryChar != (char)0xFFFF || fragmentChar != (char)0xFFFF)
            {
                int i = 0;
                for (; i < relativePart.Length; ++i)
                    if (path[length + i] == queryChar || path[length + i] == fragmentChar) break;
                if (i == 0) extra = relativePart;
                else if (i < relativePart.Length) extra = relativePart.Substring(i);
                length += i;
            }
            else length += relativePart.Length;
            if (basePart._hostKind == HostIPv6 && basePart._implicitFile) left = "\\\\[" + basePart.DnsSafeHost + "]";
            else if (basePart._hostKind == HostIPv6) left = basePart.LeftOfPath(form);
            else if (basePart._implicitFile)
            {
                if (basePart._dosPath)
                {
                    Compress(path, 3, ref length, basePart._syntax);
                    return new string(path, 1, length - 1) + extra;
                }
                left = "\\\\" + basePart.GetParts(UriComponents.Host, FormUnescaped);
            }
            else left = basePart.GetParts(UriComponents.SchemeAndServer | UriComponents.UserInfo, form);
            Compress(path, basePart._dosPath ? 3 : 0, ref length, basePart._syntax);
            return left + new string(path, 0, length) + extra;
        }

        /// <summary>The scheme, user info, host and port before a path, an IPv6 host with its scope id.</summary>
        string LeftOfPath(int form)
        {
            if (_hostKind == HostIPv6)
                return GetParts(UriComponents.Scheme | UriComponents.UserInfo, form) + "[" + DnsSafeHost + "]"
                    + GetParts(UriComponents.KeepDelimiter | UriComponents.Port, form);
            return GetParts(UriComponents.SchemeAndServer | UriComponents.UserInfo, form);
        }
    }
}
