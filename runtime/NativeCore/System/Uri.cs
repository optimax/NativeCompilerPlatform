// .NET's System.Uri (TO-DO "Native C#: The Surface Report's Rest"): .NET declares it in System.Private.Uri, which a native
// program does not reference, so the core declares it. Its parsing follows .NET 10's on Windows, as measured on the CLR:
// the built-in schemes' syntaxes and default ports, implicit file paths (C:\x, \\server\share), hosts (DNS names
// lowercased, IPv4 in .NET's lenient forms written as four decimals, IPv6 compressed as RFC 5952 writes it, UNC names, IDN
// names in Unicode with their punycode from ICU), paths with backslashes made slashes and dot segments removed, and
// escapes: unreserved and UTF-8 escapes decoded, others kept as written; the components' escaped, unescaped and "safe"
// forms, ToString's among them. Relative references resolve against a base as RFC 3986 says, with .NET's exceptions.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri : IEquatable<Uri?>
    {
        public static readonly string UriSchemeFile = "file";
        public static readonly string UriSchemeFtp = "ftp";
        public static readonly string UriSchemeSftp = "sftp";
        public static readonly string UriSchemeFtps = "ftps";
        public static readonly string UriSchemeGopher = "gopher";
        public static readonly string UriSchemeHttp = "http";
        public static readonly string UriSchemeHttps = "https";
        public static readonly string UriSchemeWs = "ws";
        public static readonly string UriSchemeWss = "wss";
        public static readonly string UriSchemeMailto = "mailto";
        public static readonly string UriSchemeNews = "news";
        public static readonly string UriSchemeNntp = "nntp";
        public static readonly string UriSchemeSsh = "ssh";
        public static readonly string UriSchemeTelnet = "telnet";
        public static readonly string UriSchemeNetTcp = "net.tcp";
        public static readonly string UriSchemeNetPipe = "net.pipe";
        public static readonly string SchemeDelimiter = "://";

        // .NET's parsing errors: the first four leave a relative URI possible.
        const int ErrorNone = 0, BadFormat = 1, BadScheme = 2, BadAuthority = 3, EmptyUriString = 4, LastRelativeOk = 4;
        const int SchemeLimit = 5, SizeLimit = 6, MustRootedPath = 7, BadHostName = 8, NonEmptyHost = 9, BadPort = 10;
        const int BadAuthorityTerminator = 11, CannotCreateRelative = 12;

        // The syntaxes' flags, as .NET's UriSyntaxFlags.
        const int MustHaveAuthority = 0x1, OptionalAuthority = 0x2, MayHaveUserInfo = 0x4, MayHavePort = 0x8;
        const int MayHavePath = 0x10, MayHaveQuery = 0x20, MayHaveFragment = 0x40, AllowEmptyHost = 0x80;
        const int AllowUncHost = 0x100, AllowDnsHost = 0x200, AllowIPv4Host = 0x400, AllowIPv6Host = 0x800;
        const int AllowAnInternetHost = AllowDnsHost | AllowIPv4Host | AllowIPv6Host, AllowAnyOtherHost = 0x1000;
        const int FileLikeUri = 0x2000, MailToLikeUri = 0x4000, V1UnknownUri = 0x10000, AllowDosPath = 0x100000;
        const int PathIsRooted = 0x200000, ConvertPathSlashes = 0x400000, CompressPath = 0x800000;
        const int CanonicalizeAsFilePath = 0x1000000, UnEscapeDotsAndSlashes = 0x2000000, AllowIdn = 0x4000000;
        const int AllowIriParsing = 0x10000000;

        const int HttpSyntax = MustHaveAuthority | MayHaveUserInfo | MayHavePort | MayHavePath | MayHaveQuery | MayHaveFragment
            | AllowUncHost | AllowAnInternetHost | PathIsRooted | ConvertPathSlashes | CompressPath | CanonicalizeAsFilePath
            | AllowIdn | AllowIriParsing;
        const int FtpSyntax = MustHaveAuthority | MayHaveUserInfo | MayHavePort | MayHavePath | MayHaveFragment | AllowUncHost
            | AllowAnInternetHost | PathIsRooted | ConvertPathSlashes | CompressPath | CanonicalizeAsFilePath | AllowIdn
            | AllowIriParsing;
        const int FileSyntax = MustHaveAuthority | AllowEmptyHost | AllowUncHost | AllowAnInternetHost | MayHavePath
            | MayHaveFragment | MayHaveQuery | FileLikeUri | PathIsRooted | AllowDosPath | ConvertPathSlashes | CompressPath
            | CanonicalizeAsFilePath | UnEscapeDotsAndSlashes | AllowIdn | AllowIriParsing;
        const int VsmacrosSyntax = MustHaveAuthority | AllowEmptyHost | AllowUncHost | AllowAnInternetHost | MayHavePath
            | MayHaveFragment | FileLikeUri | AllowDosPath | ConvertPathSlashes | CompressPath | CanonicalizeAsFilePath
            | UnEscapeDotsAndSlashes | AllowIdn | AllowIriParsing;
        const int GopherSyntax = MustHaveAuthority | MayHaveUserInfo | MayHavePort | MayHavePath | MayHaveFragment
            | AllowUncHost | AllowAnInternetHost | PathIsRooted | AllowIdn | AllowIriParsing;
        const int NewsSyntax = MayHavePath | MayHaveFragment | AllowIriParsing;
        const int NntpSyntax = MustHaveAuthority | MayHaveUserInfo | MayHavePort | MayHavePath | MayHaveFragment
            | AllowUncHost | AllowAnInternetHost | PathIsRooted | AllowIdn | AllowIriParsing;
        const int TelnetSyntax = NntpSyntax;
        const int LdapSyntax = MustHaveAuthority | AllowEmptyHost | AllowUncHost | AllowAnInternetHost | MayHaveUserInfo
            | MayHavePort | MayHavePath | MayHaveQuery | MayHaveFragment | PathIsRooted | AllowIdn | AllowIriParsing;
        const int MailtoSyntax = AllowEmptyHost | AllowUncHost | AllowAnInternetHost | MayHaveUserInfo | MayHavePort
            | MayHavePath | MayHaveFragment | MayHaveQuery | MailToLikeUri | AllowIdn | AllowIriParsing;
        const int NetPipeSyntax = MustHaveAuthority | MayHavePath | MayHaveQuery | MayHaveFragment | AllowAnInternetHost
            | PathIsRooted | ConvertPathSlashes | CompressPath | CanonicalizeAsFilePath | UnEscapeDotsAndSlashes | AllowIdn
            | AllowIriParsing;
        const int NetTcpSyntax = NetPipeSyntax | MayHavePort;
        const int UnknownSyntax = V1UnknownUri | OptionalAuthority | MayHaveUserInfo | MayHavePort | MayHavePath
            | MayHaveQuery | MayHaveFragment | AllowEmptyHost | AllowUncHost | AllowAnInternetHost | PathIsRooted
            | AllowDosPath | ConvertPathSlashes | CompressPath | AllowIdn | AllowIriParsing;

        // The kinds of host, beyond UriHostNameType: a UNC name is Basic, and so is a host no other kind takes.
        const int HostNone = 0, HostBasic = 1, HostDns = 2, HostIPv4 = 3, HostIPv6 = 4, HostUnc = 5;

        string _string = "";
        bool _isAbsolute;
        bool _userEscaped;
        bool _keepPathAndQuery;

        // An absolute URI's parts. The user info, path, query and fragment are kept in one form from which each of
        // .NET's is made: escapes of unreserved characters and of UTF-8 non-ASCII characters decoded, other escapes as
        // written, a '%' that starts no escape written %25, and every other character as given.
        string _scheme = "";
        int _syntax;
        int _defaultPort = -1;
        bool _hasAuthority;
        string? _userInfo;
        string _host = "";
        string? _idnHost;
        int _hostKind;
        string _scopeId = "";
        bool _isLoopbackHost;
        int _port = -1;
        bool _portGiven;
        string _path = "";
        string? _query;
        string? _fragment;
        bool _implicitFile;
        bool _dosPath;
        bool _unc;
        bool _pathGiven;
        bool _hostNotParsed;
        string _rawLocal = "";
        bool _relativeIri;

        // Whether the path, query or fragment held an escape of an unreserved character or a '%' that starts none,
        // which makes .NET rebuild ToString's user info unescaped too (and the original string not well formed).
        bool _userShown;

        public Uri(string uriString)
        {
            if (uriString is null) throw new ArgumentNullException(nameof(uriString));
            CreateThis(uriString, UriKind.Absolute, false);
        }

        public Uri(string uriString, UriKind uriKind)
        {
            if (uriString is null) throw new ArgumentNullException(nameof(uriString));
            CreateThis(uriString, uriKind, false);
        }

        public Uri(string uriString, in UriCreationOptions creationOptions)
        {
            if (uriString is null) throw new ArgumentNullException(nameof(uriString));
            CreateThis(uriString, UriKind.Absolute, creationOptions.DangerousDisablePathAndQueryCanonicalization);
        }

        public Uri(Uri baseUri, string? relativeUri)
        {
            if (baseUri is null) throw new ArgumentNullException(nameof(baseUri));
            if (!baseUri.IsAbsoluteUri) throw new ArgumentOutOfRangeException(nameof(baseUri));
            CreateFromBase(baseUri, relativeUri ?? "");
        }

        public Uri(Uri baseUri, Uri relativeUri)
        {
            if (baseUri is null) throw new ArgumentNullException(nameof(baseUri));
            if (!baseUri.IsAbsoluteUri) throw new ArgumentOutOfRangeException(nameof(baseUri));
            if (relativeUri is null) throw new ArgumentNullException(nameof(relativeUri));
            if (relativeUri.IsAbsoluteUri)
            {
                CopyFrom(relativeUri);
                return;
            }
            CreateFromBase(baseUri, relativeUri.OriginalString);
        }

        Uri() { }

        void CopyFrom(Uri other)
        {
            _string = other._string;
            _isAbsolute = other._isAbsolute;
            _userEscaped = other._userEscaped;
            _keepPathAndQuery = other._keepPathAndQuery;
            _scheme = other._scheme;
            _syntax = other._syntax;
            _defaultPort = other._defaultPort;
            _hasAuthority = other._hasAuthority;
            _userInfo = other._userInfo;
            _host = other._host;
            _idnHost = other._idnHost;
            _hostKind = other._hostKind;
            _scopeId = other._scopeId;
            _isLoopbackHost = other._isLoopbackHost;
            _port = other._port;
            _portGiven = other._portGiven;
            _path = other._path;
            _query = other._query;
            _fragment = other._fragment;
            _implicitFile = other._implicitFile;
            _dosPath = other._dosPath;
            _unc = other._unc;
            _pathGiven = other._pathGiven;
            _hostNotParsed = other._hostNotParsed;
            _rawLocal = other._rawLocal;
            _relativeIri = other._relativeIri;
            _userShown = other._userShown;
        }

        /// <summary>A relative reference resolved against an absolute base, as .NET's CreateUri resolves it.</summary>
        void CreateFromBase(Uri baseUri, string relative)
        {
            CreateThis(relative, UriKind.RelativeOrAbsolute, false);
            if (_isAbsolute) return;
            string? combined = Combined(baseUri, _string);
            if (combined is null)
            {
                CopyFrom(baseUri);
                return;
            }
            ClearParts();
            CreateThis(combined, UriKind.Absolute, false);
        }

        void ClearParts()
        {
            _isAbsolute = false;
            _scheme = "";
            _syntax = 0;
            _defaultPort = -1;
            _hasAuthority = false;
            _userInfo = null;
            _host = "";
            _idnHost = null;
            _hostKind = HostNone;
            _scopeId = "";
            _isLoopbackHost = false;
            _port = -1;
            _portGiven = false;
            _path = "";
            _query = null;
            _fragment = null;
            _implicitFile = false;
            _dosPath = false;
            _unc = false;
            _pathGiven = false;
            _hostNotParsed = false;
            _rawLocal = "";
            _relativeIri = false;
            _userShown = false;
        }

        void CreateThis(string uriString, UriKind uriKind, bool keepPathAndQuery)
        {
            if (uriKind < UriKind.RelativeOrAbsolute || uriKind > UriKind.Relative)
                throw new ArgumentException("The value '" + ((int)uriKind).ToString() + "' passed for the UriKind parameter is invalid.");
            int error = Create(uriString, uriKind, keepPathAndQuery);
            if (error != ErrorNone) throw new UriFormatException(Message(error));
        }

        bool TryCreateThis(string uriString, UriKind uriKind, bool keepPathAndQuery) =>
            Create(uriString, uriKind, keepPathAndQuery) == ErrorNone;

        /// <summary>Parses the string as the kind asked for, as .NET's InitializeUri decides: the error, or none.</summary>
        int Create(string uriString, UriKind uriKind, bool keepPathAndQuery)
        {
            _string = uriString;
            _keepPathAndQuery = keepPathAndQuery;

            // An implicit file path that is not a DOS path ("//server/share") is relative unless it starts with two
            // backslashes or an absolute URI is asked for, and a DOS path is relative when a relative URI is asked
            // for, as .NET decides before it parses the host.
            int implicitKind = ImplicitFileKind(uriString);
            if (implicitKind == 2 && uriKind != UriKind.Absolute
                && (uriKind == UriKind.Relative || !(uriString.Length >= 2 && uriString[0] == '\\' && uriString[1] == '\\')))
                return ErrorNone;
            if (implicitKind == 1 && uriKind == UriKind.Relative) return ErrorNone;
            int error = ParseAbsolute(uriString);
            if (error == ErrorNone)
            {
                if (uriKind == UriKind.Relative)
                {
                    ClearParts();
                    return CannotCreateRelative;
                }
                if ((_hasAuthority || Has(MailToLikeUri)) && _host.Length == 0)
                {
                    _hostKind = HostBasic;
                    _isLoopbackHost = true;
                    _unc = false;
                }
                _isAbsolute = true;
                return ErrorNone;
            }
            ClearParts();
            if (uriKind != UriKind.Absolute && error <= LastRelativeOk)
            {
                // A relative reference without a scheme is kept with its IRI escapes decoded, as .NET keeps it.
                _relativeIri = error != BadAuthority;
                return ErrorNone;
            }
            return error;
        }

        /// <summary>Whether the string is an implicit file path: 1 a DOS path ("C:\x"), 2 a UNC name ("\\server"), else 0.</summary>
        static int ImplicitFileKind(string s)
        {
            int start = 0, end = s.Length;
            while (start < end && IsLws(s[start])) start++;
            while (end > start && IsLws(s[end - 1])) end--;
            int length = end - start;
            if (length >= 3 && (s[start + 1] == ':' || s[start + 1] == '|') && IsAsciiLetter(s[start]) && IsAnySlash(s[start + 2])) return 1;
            if (length >= 2 && IsAnySlash(s[start]) && IsAnySlash(s[start + 1])) return 2;
            return 0;
        }

        static string Message(int error) => error switch
        {
            BadFormat => "Invalid URI: The format of the URI could not be determined.",
            BadScheme => "Invalid URI: The URI scheme is not valid.",
            BadAuthority => "Invalid URI: The Authority/Host could not be parsed.",
            EmptyUriString => "Invalid URI: The URI is empty.",
            SchemeLimit => "Invalid URI: The Uri scheme is too long.",
            SizeLimit => "Invalid URI: The Uri string is too long.",
            MustRootedPath => "Invalid URI: A Dos path must be rooted, for example, 'c:\\\\'.",
            BadHostName => "Invalid URI: The hostname could not be parsed.",
            NonEmptyHost => "Invalid URI: The URI contains a non-empty host.",
            BadPort => "Invalid URI: Invalid port specified.",
            BadAuthorityTerminator => "Invalid URI: The Authority/Host cannot end with a backslash character ('\\\\').",
            CannotCreateRelative => "A relative URI cannot be created because the 'uriString' parameter represents an absolute URI.",
            _ => "Invalid URI: The format of the URI could not be determined.",
        };

        static bool IsLws(char c) => c <= ' ' && (c == ' ' || c == '\n' || c == '\r' || c == '\t');

        static bool IsAsciiLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

        static bool IsDigit(char c) => c >= '0' && c <= '9';

        static bool IsHex(char c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

        static int HexValue(char c) => c <= '9' ? c - '0' : (c | 0x20) - 'a' + 10;

        /// <summary>The syntax flags and default port of a lowercase scheme, as .NET's built-in parsers have them.</summary>
        static int SyntaxOf(string scheme, out int defaultPort)
        {
            defaultPort = -1;
            switch (scheme)
            {
                case "http": defaultPort = 80; return HttpSyntax;
                case "https": defaultPort = 443; return HttpSyntax;
                case "ws": defaultPort = 80; return HttpSyntax;
                case "wss": defaultPort = 443; return HttpSyntax;
                case "ftp": defaultPort = 21; return FtpSyntax;
                case "file": return FileSyntax;
                case "gopher": defaultPort = 70; return GopherSyntax;
                case "nntp": defaultPort = 119; return NntpSyntax;
                case "news": return NewsSyntax;
                case "mailto": defaultPort = 25; return MailtoSyntax;
                case "uuid": return NewsSyntax;
                case "telnet": defaultPort = 23; return TelnetSyntax;
                case "ldap": defaultPort = 389; return LdapSyntax;
                case "net.tcp": defaultPort = 808; return NetTcpSyntax;
                case "net.pipe": return NetPipeSyntax;
                case "vsmacros": return VsmacrosSyntax;
                default: return UnknownSyntax;
            }
        }

        bool Has(int flag) => (_syntax & flag) != 0;

        void SetScheme(string scheme)
        {
            _scheme = scheme;
            _syntax = SyntaxOf(scheme, out _defaultPort);
        }

        /// <summary>Parses the string as an absolute URI into the parts, or gives .NET's error.</summary>
        int ParseAbsolute(string s)
        {
            int start = 0, end = s.Length;
            while (start < end && IsLws(s[start])) start++;
            while (end > start && IsLws(s[end - 1])) end--;
            if (end - start == 0) return EmptyUriString;
            if (end - start > 0xFFF0) return SizeLimit;
            int length = end - start;

            // A DOS path ("C:\x") or a UNC name ("\\server\share") is an implicit file URI.
            if (length >= 2 && (s[start + 1] == ':' || s[start + 1] == '|') && IsAsciiLetter(s[start]))
            {
                if (length >= 3 && (s[start + 2] == '\\' || s[start + 2] == '/'))
                {
                    SetScheme("file");
                    _implicitFile = true;
                    _dosPath = true;
                    _hasAuthority = true;
                    _hostKind = HostNone;
                    _port = -1;
                    _rawLocal = s.Substring(start, end - start);
                    return ParsePathAndRest(s, start, end);
                }
                return length == 2 ? BadFormat : MustRootedPath;
            }
            if (s[start] == '/' || s[start] == '\\')
            {
                if (length >= 2 && (s[start + 1] == '/' || s[start + 1] == '\\'))
                {
                    SetScheme("file");
                    _implicitFile = true;
                    _unc = true;
                    _hasAuthority = true;
                    int i = start + 2;
                    while (i < end && (s[i] == '/' || s[i] == '\\')) i++;
                    return ParseAuthorityAndRest(s, i, end);
                }
            }

            // A colon after a first char that is no letter makes a bad scheme; a single slash first, no scheme.
            if (length >= 2 && (s[start + 1] == ':' || s[start + 1] == '|')) return BadScheme;
            if (s[start] == '/' || s[start] == '\\') return BadFormat;
            int colon = -1;
            for (int i = start + 1; i < end; i++)
            {
                if (s[i] == ':')
                {
                    colon = i;
                    break;
                }
            }
            if (colon < 0) return BadFormat;
            if (colon - start > 1024) return SchemeLimit;
            if (!CheckSchemeName(s, start, colon)) return BadScheme;
            SetScheme(s.Substring(start, colon - start).ToLowerInvariant());
            return ParseAfterScheme(s, colon + 1, end);
        }

        static bool CheckSchemeName(string s, int start, int end)
        {
            if (end == start || !IsAsciiLetter(s[start])) return false;
            for (int i = start + 1; i < end; i++)
            {
                char c = s[i];
                if (!IsAsciiLetter(c) && !IsDigit(c) && c != '+' && c != '-' && c != '.') return false;
            }
            return true;
        }

        bool IsSlash(char c) => c == '/' || (c == '\\' && Has(ConvertPathSlashes | FileLikeUri));

        static bool IsAnySlash(char c) => c == '/' || c == '\\';

        static bool IsDriveAt(string s, int i, int end) =>
            end - i >= 2 && IsAsciiLetter(s[i]) && (s[i + 1] == ':' || s[i + 1] == '|');

        static bool IsDosPathAt(string s, int i, int end) => IsDriveAt(s, i, end) && end - i >= 3 && IsAnySlash(s[i + 2]);

        int ParseAfterScheme(string s, int i, int end)
        {
            if (Has(MustHaveAuthority | OptionalAuthority))
            {
                if (end - i >= 2 && IsAnySlash(s[i]) && IsAnySlash(s[i + 1]))
                {
                    i += 2;
                    _hasAuthority = true;
                    if (Has(FileLikeUri))
                    {
                        // file://C:/x and file:///C:/x are DOS paths without a host, file:////server a UNC name, and
                        // file:///path a path without a host.
                        if (IsDosPathAt(s, i, end))
                        {
                            _dosPath = true;
                            _port = -1;
                            return ParsePathAndRest(s, i, end);
                        }
                        if (IsDriveAt(s, i, end)) return MustRootedPath;
                        if (i < end && IsAnySlash(s[i]))
                        {
                            int j = i + 1;
                            if (IsDosPathAt(s, j, end))
                            {
                                _dosPath = true;
                                _port = -1;
                                return ParsePathAndRest(s, j, end);
                            }
                            if (IsDriveAt(s, j, end)) return MustRootedPath;
                            if (j < end && IsAnySlash(s[j]))
                            {
                                while (j < end && IsAnySlash(s[j])) j++;
                                if (IsDriveAt(s, j, end) && !IsDosPathAt(s, j, end)) return MustRootedPath;
                                _unc = true;
                                return ParseAuthorityAndRest(s, j, end);
                            }
                            _port = -1;
                            return ParsePathAndRest(s, i, end);
                        }
                        _unc = true;
                    }
                    return ParseAuthorityAndRest(s, i, end);
                }
                if (Has(FileLikeUri))
                {
                    int j = i < end && IsAnySlash(s[i]) ? i + 1 : i;
                    if (IsDosPathAt(s, j, end))
                    {
                        _hasAuthority = true;
                        _dosPath = true;
                        _port = -1;
                        return ParsePathAndRest(s, j, end);
                    }
                }
                if (Has(MustHaveAuthority)) return BadAuthority;
                _port = _defaultPort;
                return ParsePathAndRest(s, i, end);
            }
            if (Has(MailToLikeUri)) return ParseAuthorityAndRest(s, i, end);
            _port = _defaultPort;
            return ParsePathAndRest(s, i, end);
        }

        /// <summary>Whether a char ends the authority: a path, query or fragment begins.</summary>
        bool IsAuthorityEnd(char c) =>
            c == '/' || c == '?' || c == '#' || (c == '\\' && (_implicitFile || Has(FileLikeUri)));

        int ParseAuthorityAndRest(string s, int i, int end)
        {
            int hostStart = i;
            if (Has(MayHaveUserInfo))
            {
                for (int j = i; j < end; j++)
                {
                    char c = s[j];
                    if (c == '/' || c == '\\' || c == '?' || c == '#') break;
                    if (c == '@')
                    {
                        _userInfo = Intermediate(s, i, j, true);
                        hostStart = j + 1;
                        break;
                    }
                }
            }
            int h = hostStart;
            int error = ParseHost(s, ref h, end);
            if (error != ErrorNone) return error;
            if (h < end && s[h] == ':')
            {
                if (!Has(MayHavePort)) return BadHostName;
                int p = h + 1;
                int value = 0;
                bool digits = false;
                while (p < end && IsDigit(s[p]))
                {
                    value = value * 10 + (s[p] - '0');
                    if (value > 0xFFFF) return BadPort;
                    p++;
                    digits = true;
                }
                if (p < end && !IsAuthorityEnd(s[p])) return BadPort;
                if (digits)
                {
                    _port = value;
                    _portGiven = true;
                }
                h = p;
            }
            if (!_portGiven) _port = _defaultPort;
            if (h < end && !IsAuthorityEnd(s[h])) return BadHostName;
            if (_implicitFile)
            {
                if (_host.Length == 0) return BadHostName;
                _rawLocal = s.Substring(h, end - h);
            }
            return ParsePathAndRest(s, h, end);
        }

        /// <summary>The host from h, which it leaves after the host: its kind and canonical text.</summary>
        int ParseHost(string s, ref int h, int end)
        {
            int start = h;
            if (h < end && s[h] == '[')
            {
                if (!Has(AllowIPv6Host)) return BadHostName;
                int close = s.IndexOf(']', h, end - h);
                if (close < 0) return BadHostName;
                string? canonical = IPv6Canonical(s, h + 1, close, out string scope, out bool loopback);
                if (canonical is null) return BadHostName;
                _host = canonical;
                _scopeId = scope;
                _hostKind = HostIPv6;
                _isLoopbackHost = loopback;
                h = close + 1;
                return ErrorNone;
            }
            int j = h;
            while (j < end && s[j] != ':' && s[j] != '/' && s[j] != '\\' && s[j] != '?' && s[j] != '#') j++;
            h = j;
            if (j == start)
            {
                if (!Has(AllowEmptyHost) || (j < end && s[j] == ':')) return BadHostName;
                _host = "";
                _hostKind = HostBasic;
                return ErrorNone;
            }
            string text = s.Substring(start, j - start);
            string? ipv4;
            if (Has(AllowIPv4Host) && (ipv4 = IPv4Canonical(text, !Has(V1UnknownUri))) is not null)
            {
                _host = ipv4;
                _hostKind = HostIPv4;
                _isLoopbackHost = ipv4.StartsWith("127.", StringComparison.Ordinal);
                return ErrorNone;
            }
            if (Has(AllowDnsHost) && IsValidDnsName(text))
            {
                if (IsAscii(text))
                {
                    _host = text.ToLowerInvariant();
                }
                else
                {
                    string? ascii = IdnAscii(text);
                    string? unicode = ascii is null ? null : IdnUnicode(ascii);
                    if (unicode is null) return BadHostName;
                    _host = unicode;
                    _idnHost = ascii;
                }
                _hostKind = HostDns;
                if (_host == "loopback") _host = "localhost";
                _isLoopbackHost = _host == "localhost";
                return ErrorNone;
            }
            if (Has(AllowUncHost) && IsValidUncName(text))
            {
                _host = text.ToLowerInvariant();
                _hostKind = HostUnc;
                return ErrorNone;
            }
            return BadHostName;
        }

        static bool IsAscii(string s)
        {
            for (int i = 0; i < s.Length; i++)
                if (s[i] >= 0x80) return false;
            return true;
        }

        static bool IsIdnDot(char c) => c == '.' || c == 0x3002 || c == 0xFF0E || c == 0xFF61;

        /// <summary>
        /// .NET's DomainNameHelper.IsValid and IsValidByIri: labels of letters, digits, '-' and '_' (and non-ASCII
        /// characters), each starting with a letter or digit, of at most 63 characters; a last empty label is allowed.
        /// </summary>
        static bool IsValidDnsName(string name)
        {
            int i = 0;
            while (true)
            {
                if (i >= name.Length) return false;
                char first = name[i];
                if (first < 0xA0 && !IsAsciiLetter(first) && !IsDigit(first)) return false;
                int labelStart = i;
                while (i < name.Length && !IsIdnDot(name[i]))
                {
                    char c = name[i];
                    if (c < 0x80 && !IsAsciiLetter(c) && !IsDigit(c) && c != '-' && c != '_') return false;
                    if (c >= 0x80 && c < 0xA0) return false;
                    i++;
                }
                if (i - labelStart > 63) return false;
                if (i == name.Length) return true;
                i++;
                if (i == name.Length) return true;
            }
        }

        /// <summary>.NET's UncNameHelper.IsValid: a first segment not all digits, later ones starting with a letter or digit.</summary>
        static bool IsValidUncName(string name)
        {
            bool validShortName = false;
            int i = 0;
            for (; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '.')
                {
                    i++;
                    break;
                }
                if (char.IsLetter(c) || c == '-' || c == '_') validShortName = true;
                else if (!IsDigit(c)) return false;
            }
            if (!validShortName) return false;
            for (; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '.')
                {
                    if (!validShortName || name[i - 1] == '.') return false;
                    validShortName = false;
                }
                else if (c == '-' || c == '_')
                {
                    if (!validShortName) return false;
                }
                else if (char.IsLetter(c) || IsDigit(c))
                {
                    validShortName = true;
                }
                else return false;
            }
            if (name[i - 1] == '.') validShortName = true;
            return validShortName;
        }
    }
}
