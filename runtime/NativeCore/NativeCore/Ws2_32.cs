// Windows Winsock2 (ws2_32.dll) declarations for System.Net and System.Net.Sockets in the native core (WebLingo Phase 2.2).
// Lowered by NativeCore.SystemLibraryOf("NativeCore.Ws2_32") -> "ws2_32".
#nullable enable

namespace NativeCore
{
    using System.Threading;

    static unsafe class Ws2_32
    {
        public const int AF_UNSPEC = 0;
        public const int AF_UNIX = 1;
        public const int AF_INET = 2;
#if MACOS
        public const int AF_INET6 = 30;
#elif LINUX
        public const int AF_INET6 = 10;
#else
        public const int AF_INET6 = 23;
#endif
        public const int SOCK_STREAM = 1;
        public const int IPPROTO_TCP = 6;
#if LINUX
        public const int FIONBIO = 0x5421;
        public const int FIONREAD = 0x541B;
#else
        public const int FIONBIO = unchecked((int)0x8004667E);
        public const int FIONREAD = 0x4004667F;
#endif
        public const int SOCKET_ERROR = -1;
        public static readonly nint INVALID_SOCKET = (nint)(-1);

#if UNIX
#if LINUX
        static int s_sigpipeIgnored;
        public static void EnsureStarted()
        {
            if (Volatile.Read(ref s_sigpipeIgnored) == 0)
            {
                LibSystem.Signal(LibSystem.SIGPIPE, 1); // SIG_IGN
                Volatile.Write(ref s_sigpipeIgnored, 1);
            }
        }

        static void TranslateLinuxOption(int level, int optname, out int nativeLevel, out int nativeOpt)
        {
            if (level == 0xFFFF) // SocketOptionLevel.Socket -> Linux SOL_SOCKET (1)
            {
                nativeLevel = 1;
                nativeOpt = optname switch
                {
                    1 => 1,       // Debug -> SO_DEBUG
                    2 => 30,      // AcceptConnection -> SO_ACCEPTCONN
                    4 => 2,       // ReuseAddress -> SO_REUSEADDR
                    8 => 9,       // KeepAlive -> SO_KEEPALIVE
                    16 => 5,      // DontRoute -> SO_DONTROUTE
                    32 => 6,      // Broadcast -> SO_BROADCAST
                    128 => 13,    // Linger -> SO_LINGER
                    256 => 10,    // OutOfBandInline -> SO_OOBINLINE
                    0x1001 => 7,  // SendBuffer -> SO_SNDBUF
                    0x1002 => 8,  // ReceiveBuffer -> SO_RCVBUF
                    0x1003 => 19, // SendLowWater -> SO_SNDLOWAT
                    0x1004 => 18, // ReceiveLowWater -> SO_RCVLOWAT
                    0x1005 => 21, // SendTimeout -> SO_SNDTIMEO
                    0x1006 => 20, // ReceiveTimeout -> SO_RCVTIMEO
                    0x1007 => 4,  // Error -> SO_ERROR
                    0x1008 => 3,  // Type -> SO_TYPE
                    _ => optname,
                };
                return;
            }
            if (level == 41 && optname == 27) // SocketOptionLevel.IPv6 / IPv6Only -> Linux IPV6_V6ONLY (26)
            {
                nativeLevel = 41;
                nativeOpt = 26;
                return;
            }
            nativeLevel = level;
            nativeOpt = optname;
        }
#else
        public static void EnsureStarted() { }
#endif

        public static int WSAGetLastError() => LibSystem.ErrnoToSocketError(LibSystem.Errno);

        public static nint socket(int af, int type, int protocol)
        {
            if (af == 23) af = AF_INET6;
            int fd = LibSystem.Socket(af, type, protocol);
            if (fd < 0) return INVALID_SOCKET;
#if MACOS
            int one = 1;
            LibSystem.SetSockOpt(fd, 0xFFFF, LibSystem.SO_NOSIGPIPE, (byte*)&one, 4);
#endif
            return fd;
        }

        public static int closesocket(nint s) => LibSystem.Close((int)s);

        public static int bind(nint s, byte* name, int namelen) => LibSystem.Bind((int)s, name, (uint)namelen);

        public static int listen(nint s, int backlog) => LibSystem.Listen((int)s, backlog);

        public static nint accept(nint s, byte* addr, int* addrlen)
        {
            uint len = addrlen != null ? (uint)*addrlen : 0;
            int fd = LibSystem.Accept((int)s, addr, addrlen != null ? &len : null);
            if (addrlen != null) *addrlen = (int)len;
            if (fd < 0) return INVALID_SOCKET;
#if MACOS
            int one = 1;
            LibSystem.SetSockOpt(fd, 0xFFFF, LibSystem.SO_NOSIGPIPE, (byte*)&one, 4);
#endif
            return fd;
        }

        public static int connect(nint s, byte* name, int namelen) => LibSystem.Connect((int)s, name, (uint)namelen);

        public static int send(nint s, byte* buf, int len, int flags)
        {
#if LINUX
            return (int)LibSystem.Send((int)s, buf, (nuint)len, flags | LibSystem.MSG_NOSIGNAL);
#else
            return (int)LibSystem.Send((int)s, buf, (nuint)len, flags);
#endif
        }

        public static int recv(nint s, byte* buf, int len, int flags) => (int)LibSystem.Recv((int)s, buf, (nuint)len, flags);

        public static int shutdown(nint s, int how) => LibSystem.Shutdown((int)s, how);

        public static int setsockopt(nint s, int level, int optname, byte* optval, int optlen)
        {
#if LINUX
            TranslateLinuxOption(level, optname, out int nativeLevel, out int nativeOpt);
#else
            int nativeLevel = level;
            int nativeOpt = optname;
#endif
            if (level == 0xFFFF && (optname == 0x1005 || optname == 0x1006) && optlen == 4)
            {
                int ms = *(int*)optval;
                DarwinTimeVal tv = new DarwinTimeVal { TvSec = ms / 1000, TvUSec = (ms % 1000) * 1000 };
                return LibSystem.SetSockOpt((int)s, nativeLevel, nativeOpt, (byte*)&tv, 16);
            }
            return LibSystem.SetSockOpt((int)s, nativeLevel, nativeOpt, optval, (uint)optlen);
        }

        public static int getsockopt(nint s, int level, int optname, byte* optval, int* optlen)
        {
#if LINUX
            TranslateLinuxOption(level, optname, out int nativeLevel, out int nativeOpt);
#else
            int nativeLevel = level;
            int nativeOpt = optname;
#endif
            if (level == 0xFFFF && (optname == 0x1005 || optname == 0x1006) && optlen != null && *optlen == 4)
            {
                DarwinTimeVal tv = default;
                uint tvLen = 16;
                int rc = LibSystem.GetSockOpt((int)s, nativeLevel, nativeOpt, (byte*)&tv, &tvLen);
                if (rc == 0) *(int*)optval = (int)(tv.TvSec * 1000 + tv.TvUSec / 1000);
                return rc;
            }
            uint len = optlen != null ? (uint)*optlen : 0;
            int res = LibSystem.GetSockOpt((int)s, nativeLevel, nativeOpt, optval, optlen != null ? &len : null);
            if (optlen != null) *optlen = (int)len;
            return res;
        }

        public static int getsockname(nint s, byte* name, int* namelen)
        {
            uint len = namelen != null ? (uint)*namelen : 0;
            int rc = LibSystem.GetSockName((int)s, name, namelen != null ? &len : null);
            if (namelen != null) *namelen = (int)len;
            return rc;
        }

        public static int getpeername(nint s, byte* name, int* namelen)
        {
            uint len = namelen != null ? (uint)*namelen : 0;
            int rc = LibSystem.GetPeerName((int)s, name, namelen != null ? &len : null);
            if (namelen != null) *namelen = (int)len;
            return rc;
        }

        public static int ioctlsocket(nint s, int cmd, uint* argp) => LibSystem.IoCtl((int)s, (uint)cmd, argp);

        public static int getaddrinfo(byte* nodeName, byte* serviceName, byte* hints, nint* result) => LibSystem.GetAddrInfo(nodeName, serviceName, hints, result);

        public static void freeaddrinfo(nint addrInfo) => LibSystem.FreeAddrInfo(addrInfo);

        public static int gethostname(byte* name, int namelen) => LibSystem.GetHostName(name, (nuint)namelen);

        public static int inet_pton(int family, byte* addrString, byte* addrBuf)
        {
            if (family == 23) family = AF_INET6;
            return LibSystem.InetPton(family, addrString, addrBuf);
        }

        public static byte* inet_ntop(int family, byte* addr, byte* stringBuf, nuint stringBufSize)
        {
            if (family == 23) family = AF_INET6;
            return LibSystem.InetNtop(family, addr, stringBuf, (uint)stringBufSize);
        }
#else
        static int s_started;

        public static void EnsureStarted()
        {
            if (Volatile.Read(ref s_started) != 0) return;
            byte* data = stackalloc byte[512];
            int rc = WSAStartup(0x0202, data);
            if (rc != 0) throw new System.Net.Sockets.SocketException(rc);
            Volatile.Write(ref s_started, 1);
        }

        [NeverCallsBack] public static extern int WSAStartup(ushort versionRequested, byte* wsaData);
        [NeverCallsBack] public static extern int WSAGetLastError();
        [NeverCallsBack] public static extern nint socket(int af, int type, int protocol);
        [NeverCallsBack] public static extern int closesocket(nint s);
        [NeverCallsBack] public static extern int bind(nint s, byte* name, int namelen);
        [NeverCallsBack] public static extern int listen(nint s, int backlog);
        [NeverCallsBack] public static extern nint accept(nint s, byte* addr, int* addrlen);
        [NeverCallsBack] public static extern int connect(nint s, byte* name, int namelen);
        [NeverCallsBack] public static extern int send(nint s, byte* buf, int len, int flags);
        [NeverCallsBack] public static extern int recv(nint s, byte* buf, int len, int flags);
        [NeverCallsBack] public static extern int shutdown(nint s, int how);
        [NeverCallsBack] public static extern int setsockopt(nint s, int level, int optname, byte* optval, int optlen);
        [NeverCallsBack] public static extern int getsockopt(nint s, int level, int optname, byte* optval, int* optlen);
        [NeverCallsBack] public static extern int getsockname(nint s, byte* name, int* namelen);
        [NeverCallsBack] public static extern int getpeername(nint s, byte* name, int* namelen);
        [NeverCallsBack] public static extern int ioctlsocket(nint s, int cmd, uint* argp);
        [NeverCallsBack] public static extern int select(int nfds, byte* readfds, byte* writefds, byte* exceptfds, byte* timeout);
        [NeverCallsBack] public static extern int getaddrinfo(byte* nodeName, byte* serviceName, byte* hints, nint* result);
        [NeverCallsBack] public static extern void freeaddrinfo(nint addrInfo);
        [NeverCallsBack] public static extern int gethostname(byte* name, int namelen);
        [NeverCallsBack] public static extern int inet_pton(int family, byte* addrString, byte* addrBuf);
        [NeverCallsBack] public static extern byte* inet_ntop(int family, byte* addr, byte* stringBuf, nuint stringBufSize);
#endif
    }
}
