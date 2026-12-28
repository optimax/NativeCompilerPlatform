// The types of .NET's System.Uri's members (TO-DO "Native C#: The Surface Report's Rest"): .NET declares them in
// System.Private.Uri, which a native program does not reference, so the core declares them as .NET 10 does, with the
// same values and messages.
#nullable enable

namespace System
{
    using System;

    public enum UriKind
    {
        RelativeOrAbsolute = 0,
        Absolute = 1,
        Relative = 2,
    }

    [Flags]
    public enum UriComponents
    {
        Scheme = 0x1,
        UserInfo = 0x2,
        Host = 0x4,
        Port = 0x8,
        Path = 0x10,
        Query = 0x20,
        Fragment = 0x40,
        StrongPort = 0x80,
        NormalizedHost = 0x100,
        KeepDelimiter = 0x40000000,
        SerializationInfoString = unchecked((int)0x80000000),
        AbsoluteUri = Scheme | UserInfo | Host | Port | Path | Query | Fragment,
        HostAndPort = Host | StrongPort,
        StrongAuthority = UserInfo | Host | StrongPort,
        SchemeAndServer = Scheme | Host | Port,
        HttpRequestUrl = Scheme | Host | Port | Path | Query,
        PathAndQuery = Path | Query,
    }

    public enum UriFormat
    {
        UriEscaped = 1,
        Unescaped = 2,
        SafeUnescaped = 3,
    }

    public enum UriPartial
    {
        Scheme = 0,
        Authority = 1,
        Path = 2,
        Query = 3,
    }

    public enum UriHostNameType
    {
        Unknown = 0,
        Basic = 1,
        Dns = 2,
        IPv4 = 3,
        IPv6 = 4,
    }

    /// <summary>.NET's options of a Uri's creation: whether its path and query are kept as given.</summary>
    public struct UriCreationOptions
    {
        bool _disablePathAndQueryCanonicalization;

        public bool DangerousDisablePathAndQueryCanonicalization
        {
            readonly get => _disablePathAndQueryCanonicalization;
            set => _disablePathAndQueryCanonicalization = value;
        }
    }

    public class UriFormatException : FormatException
    {
        public UriFormatException() : base() { }
        public UriFormatException(string? textString) : base(textString) { }
        public UriFormatException(string? textString, Exception? e) : base(textString, e) { }
    }
}
