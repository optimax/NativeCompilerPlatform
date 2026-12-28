// Uri's properties (TO-DO "Native C#: The Surface Report's Rest"), as .NET 10's give them; each but OriginalString,
// IsAbsoluteUri and UserEscaped throws InvalidOperationException for a relative URI.
#nullable enable

namespace System
{
    using System;
    using System.Text;

    public partial class Uri
    {
        void CheckAbsolute()
        {
            if (!_isAbsolute) throw new InvalidOperationException("This operation is not supported for a relative URI.");
        }

        public string OriginalString => _string;

        public bool IsAbsoluteUri => _isAbsolute;

        public bool UserEscaped => _userEscaped;

        public string AbsolutePath
        {
            get
            {
                CheckAbsolute();
                string path = GetParts(UriComponents.Path | UriComponents.KeepDelimiter, FormEscaped);
                if (_dosPath && path.Length > 0 && path[0] == '/') path = path.Substring(1);
                return path;
            }
        }

        public string AbsoluteUri
        {
            get
            {
                CheckAbsolute();
                return GetParts(UriComponents.AbsoluteUri, FormEscaped);
            }
        }

        public string PathAndQuery
        {
            get
            {
                CheckAbsolute();
                string result = GetParts(UriComponents.PathAndQuery, FormEscaped);
                if (_dosPath && result.Length > 0 && result[0] == '/') result = result.Substring(1);
                return result;
            }
        }

        public string Authority
        {
            get
            {
                CheckAbsolute();
                return GetParts(UriComponents.Host | UriComponents.Port, FormEscaped);
            }
        }

        public string Host
        {
            get
            {
                CheckAbsolute();
                return _host;
            }
        }

        public int Port
        {
            get
            {
                CheckAbsolute();
                return _port;
            }
        }

        public bool IsDefaultPort
        {
            get
            {
                CheckAbsolute();
                return !(_portGiven && _port != _defaultPort);
            }
        }

        public string Scheme
        {
            get
            {
                CheckAbsolute();
                return _scheme;
            }
        }

        public string UserInfo
        {
            get
            {
                CheckAbsolute();
                return GetParts(UriComponents.UserInfo, FormEscaped);
            }
        }

        public string Query
        {
            get
            {
                CheckAbsolute();
                return GetParts(UriComponents.Query | UriComponents.KeepDelimiter, FormEscaped);
            }
        }

        public string Fragment
        {
            get
            {
                CheckAbsolute();
                return GetParts(UriComponents.Fragment | UriComponents.KeepDelimiter, FormEscaped);
            }
        }

        public UriHostNameType HostNameType
        {
            get
            {
                CheckAbsolute();
                return _hostKind switch
                {
                    HostDns => UriHostNameType.Dns,
                    HostIPv4 => UriHostNameType.IPv4,
                    HostIPv6 => UriHostNameType.IPv6,
                    HostBasic => UriHostNameType.Basic,
                    HostUnc => UriHostNameType.Basic,
                    _ => UriHostNameType.Unknown,
                };
            }
        }

        public string DnsSafeHost
        {
            get
            {
                CheckAbsolute();
                if (_hostKind == HostIPv6) return _host.Substring(1, _host.Length - 2) + _scopeId;
                return _host;
            }
        }

        public string IdnHost
        {
            get
            {
                CheckAbsolute();
                if (_hostKind == HostIPv6) return _host.Substring(1, _host.Length - 2) + _scopeId;
                if (_hostKind == HostDns && _idnHost is not null) return _idnHost;
                return _host;
            }
        }

        public bool IsFile
        {
            get
            {
                CheckAbsolute();
                return _scheme == "file";
            }
        }

        public bool IsUnc
        {
            get
            {
                CheckAbsolute();
                return _unc;
            }
        }

        public bool IsLoopback
        {
            get
            {
                CheckAbsolute();
                return _isLoopbackHost;
            }
        }
    }
}
