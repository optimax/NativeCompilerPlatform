// Uri's comparisons (TO-DO "Native C#: The Surface Report's Rest"): Equals and GetHashCode over the scheme, host, port,
// path and query (not the user info or fragment, but a mailto URI's user info), case-insensitively for UNC and DOS
// paths; ==, !=, Compare, IsBaseOf and MakeRelativeUri, as .NET 10's.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        bool IsUncOrDosPath => _unc || _dosPath;

        string RemoteUrl()
        {
            UriComponents components = UriComponents.HttpRequestUrl;
            if (Has(MailToLikeUri)) components |= UriComponents.UserInfo;
            return GetParts(components, FormSafe);
        }

        public override bool Equals(object? comparand)
        {
            if (comparand is null) return false;
            if (ReferenceEquals(this, comparand)) return true;
            Uri? other = comparand as Uri;
            if (other is null)
            {
                if (comparand is not string text) return false;
                if ((object)text == (object)_string) return true;
                if (!TryCreate(text, UriKind.RelativeOrAbsolute, out other)) return false;
            }
            return Equals(other);
        }

        public bool Equals(Uri? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            if ((object)_string == (object)other._string) return true;
            if (_isAbsolute != other._isAbsolute) return false;
            if (!_isAbsolute) return _string == other._string;
            if (_host != other._host || _port != other._port) return false;
            if (Has(MailToLikeUri) != other.Has(MailToLikeUri)) return false;
            return string.Equals(RemoteUrl(), other.RemoteUrl(), IsUncOrDosPath ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        }

        public override int GetHashCode()
        {
            if (!_isAbsolute) return _string.GetHashCode();
            string remote = RemoteUrl();
            return IsUncOrDosPath ? StringComparer.OrdinalIgnoreCase.GetHashCode(remote) : remote.GetHashCode();
        }

        public static bool operator ==(Uri? uri1, Uri? uri2)
        {
            if (ReferenceEquals(uri1, uri2)) return true;
            if (uri1 is null || uri2 is null) return false;
            return uri1.Equals(uri2);
        }

        public static bool operator !=(Uri? uri1, Uri? uri2) => !(uri1 == uri2);

        public static int Compare(Uri? uri1, Uri? uri2, UriComponents partsToCompare, UriFormat compareFormat, StringComparison comparisonType)
        {
            if (uri1 is null) return uri2 is null ? 0 : -1;
            if (uri2 is null) return 1;
            if (!uri1._isAbsolute || !uri2._isAbsolute)
                return uri1._isAbsolute ? 1 : uri2._isAbsolute ? -1 : string.Compare(uri1._string, uri2._string, comparisonType);
            return string.Compare(uri1.GetComponents(partsToCompare, compareFormat), uri2.GetComponents(partsToCompare, compareFormat), comparisonType);
        }

        public bool IsBaseOf(Uri uri)
        {
            if (uri is null) throw new ArgumentNullException(nameof(uri));
            if (!_isAbsolute) return false;
            if (!uri._isAbsolute)
            {
                if (!TryCreate(this, uri, out Uri? resolved)) return false;
                uri = resolved!;
            }
            if (_scheme != uri._scheme) return false;
            string self = GetParts(UriComponents.HttpRequestUrl, FormSafe);
            string other = uri.GetParts(UriComponents.HttpRequestUrl, FormSafe);
            return TestForSubPath(self, other, IsUncOrDosPath || uri.IsUncOrDosPath);
        }

        static bool TestForSubPath(string self, string other, bool ignoreCase)
        {
            int i = 0;
            bool allSameBeforeSlash = true;
            for (; i < self.Length && i < other.Length; ++i)
            {
                char chSelf = self[i], chOther = other[i];
                if (chSelf == '?' || chSelf == '#') return true;
                if (chSelf == '/')
                {
                    if (chOther != '/' || !allSameBeforeSlash) return false;
                    allSameBeforeSlash = true;
                    continue;
                }
                if (chOther == '?' || chOther == '#') break;
                if (!ignoreCase ? chSelf != chOther : char.ToLowerInvariant(chSelf) != char.ToLowerInvariant(chOther))
                    allSameBeforeSlash = false;
            }
            for (; i < self.Length; ++i)
            {
                char chSelf = self[i];
                if (chSelf == '?' || chSelf == '#') return true;
                if (chSelf == '/') return false;
            }
            return true;
        }

        public Uri MakeRelativeUri(Uri uri)
        {
            if (uri is null) throw new ArgumentNullException(nameof(uri));
            if (!_isAbsolute || !uri._isAbsolute) throw new InvalidOperationException("This operation is not supported for a relative URI.");
            if (_scheme == uri._scheme && _host == uri._host && _port == uri._port)
            {
                string otherPath = uri.AbsolutePath;
                string relative = PathDifference(AbsolutePath, otherPath, !IsUncOrDosPath);
                if (ColonInFirstPathSegment(relative) && !(uri._dosPath && otherPath == relative)) relative = "./" + relative;
                relative += uri.GetParts(UriComponents.Query | UriComponents.Fragment, FormEscaped);
                return new Uri(relative, UriKind.Relative);
            }
            return uri;
        }

        static string PathDifference(string path1, string path2, bool compareCase)
        {
            int i;
            int si = -1;
            for (i = 0; i < path1.Length && i < path2.Length; ++i)
            {
                if (path1[i] != path2[i] && (compareCase || char.ToLowerInvariant(path1[i]) != char.ToLowerInvariant(path2[i]))) break;
                else if (path1[i] == '/') si = i;
            }
            if (i == 0) return path2;
            if (i == path1.Length && i == path2.Length) return "";
            var relPath = new StringBuilder();
            for (; i < path1.Length; ++i)
                if (path1[i] == '/') relPath.Append("../");
            if (relPath.Length == 0 && path2.Length - 1 == si) return "./";
            return relPath.Append(path2, si + 1, path2.Length - si - 1).ToString();
        }

        static bool ColonInFirstPathSegment(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == ':') return true;
                if (c == '\\' || c == '/' || c == '?' || c == '#') return false;
            }
            return false;
        }
    }
}
