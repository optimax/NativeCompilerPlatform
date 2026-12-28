// System.Net.Sockets (Socket, TcpClient, TcpListener, NetworkStream, SafeSocketHandle, SocketException) over Winsock2.
#nullable enable

namespace System.Net.Sockets
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Net;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    public enum SocketType
    {
        Stream = 1,
        Dgram = 2,
        Raw = 3,
        Rdm = 4,
        Seqpacket = 5,
        Unknown = -1,
    }

    public enum ProtocolType
    {
        IP = 0,
        Unspecified = 0,
        Icmp = 1,
        Igmp = 2,
        IPv4 = 4,
        Tcp = 6,
        Udp = 17,
        IPv6 = 41,
        Raw = 255,
        Unknown = -1,
    }

    public enum SocketShutdown
    {
        Receive = 0,
        Send = 1,
        Both = 2,
    }

    [Flags]
    public enum SocketFlags
    {
        None = 0,
        OutOfBand = 1,
        Peek = 2,
        DontRoute = 4,
    }

    public enum SocketOptionLevel
    {
        Socket = 0xFFFF,
        IP = 0,
        IPv6 = 41,
        Tcp = 6,
        Udp = 17,
    }

    public enum SocketOptionName
    {
        Debug = 1,
        AcceptConnection = 2,
        ReuseAddress = 4,
        KeepAlive = 8,
        DontRoute = 16,
        Broadcast = 32,
        UseLoopback = 64,
        Linger = 128,
        OutOfBandInline = 256,
        DontLinger = ~128,
        ExclusiveAddressUse = ~4,
        SendBuffer = 0x1001,
        ReceiveBuffer = 0x1002,
        SendLowWater = 0x1003,
        ReceiveLowWater = 0x1004,
        SendTimeout = 0x1005,
        ReceiveTimeout = 0x1006,
        Error = 0x1007,
        Type = 0x1008,
        NoDelay = 1,
        IPv6Only = 27,
    }

    public enum SocketError
    {
        Success = 0,
        SocketError = -1,
        Interrupted = 10004,
        AccessDenied = 10013,
        Fault = 10014,
        InvalidArgument = 10022,
        TooManyOpenSockets = 10024,
        WouldBlock = 10035,
        InProgress = 10036,
        AlreadyInProgress = 10037,
        NotSocket = 10038,
        DestinationAddressRequired = 10039,
        MessageSize = 10040,
        ProtocolType = 10041,
        ProtocolOption = 10042,
        ProtocolNotSupported = 10043,
        SocketNotSupported = 10044,
        OperationNotSupported = 10045,
        ProtocolFamilyNotSupported = 10046,
        AddressFamilyNotSupported = 10047,
        AddressAlreadyInUse = 10048,
        AddressNotAvailable = 10049,
        NetworkDown = 10050,
        NetworkUnreachable = 10051,
        NetworkReset = 10052,
        ConnectionAborted = 10053,
        ConnectionReset = 10054,
        NoBufferSpaceAvailable = 10055,
        IsConnected = 10056,
        NotConnected = 10057,
        Shutdown = 10058,
        TimedOut = 10060,
        ConnectionRefused = 10061,
        HostDown = 10064,
        HostUnreachable = 10065,
        SystemNotReady = 10091,
        VersionNotSupported = 10092,
        NotInitialized = 10093,
        Disconnecting = 10101,
        HostNotFound = 11001,
        TryAgain = 11002,
        NoRecovery = 11003,
        NoData = 11004,
    }

    public class SocketException : Win32Exception
    {
        public SocketException() : this(NativeCore.Ws2_32.WSAGetLastError()) { }

        public SocketException(int errorCode)
#if UNIX
            : base(errorCode, "Socket error " + errorCode)
#else
            : base(errorCode, NativeCore.Kernel32.ErrorText(errorCode))
#endif
        {
        }

        public SocketException(int errorCode, string? message)
            : base(errorCode, message)
        {
        }

        public int ErrorCode => NativeErrorCode;

        public SocketError SocketErrorCode => (SocketError)NativeErrorCode;
    }

    public sealed class SafeSocketHandle : SafeHandle
    {
        public SafeSocketHandle() : base(NativeCore.Ws2_32.INVALID_SOCKET, true) { }

        public SafeSocketHandle(nint preexistingHandle, bool ownsHandle)
            : base(NativeCore.Ws2_32.INVALID_SOCKET, ownsHandle)
        {
            SetHandle(preexistingHandle);
        }

#if UNIX
        public override bool IsInvalid => handle < 0;

        protected override bool ReleaseHandle()
        {
            nint h = handle;
            handle = NativeCore.Ws2_32.INVALID_SOCKET;
            if (h < 0) return true;
            return NativeCore.Ws2_32.closesocket(h) == 0;
        }
#else
        public override bool IsInvalid => handle == 0 || handle == NativeCore.Ws2_32.INVALID_SOCKET;

        protected override bool ReleaseHandle()
        {
            nint h = handle;
            handle = NativeCore.Ws2_32.INVALID_SOCKET;
            if (h == 0 || h == NativeCore.Ws2_32.INVALID_SOCKET) return true;
            return NativeCore.Ws2_32.closesocket(h) == 0;
        }
#endif
    }

    public unsafe class Socket : IDisposable
    {
        static int s_ipv6Checked;
        static bool s_ipv6Supported;

        readonly SafeSocketHandle _handle;
        readonly bool _createdHandle;
        readonly AddressFamily _family;
        readonly SocketType _socketType;
        readonly ProtocolType _protocolType;
        bool _blocking = true;
        bool _connecting;
        bool _connected;
        bool _disposed;

        public static bool OSSupportsIPv6
        {
            get
            {
                if (Volatile.Read(ref s_ipv6Checked) == 0)
                {
                    NativeCore.Ws2_32.EnsureStarted();
                    nint s = NativeCore.Ws2_32.socket(NativeCore.Ws2_32.AF_INET6, NativeCore.Ws2_32.SOCK_STREAM, NativeCore.Ws2_32.IPPROTO_TCP);
                    if (s != NativeCore.Ws2_32.INVALID_SOCKET)
                    {
                        NativeCore.Ws2_32.closesocket(s);
                        s_ipv6Supported = true;
                    }
                    Volatile.Write(ref s_ipv6Checked, 1);
                }
                return s_ipv6Supported;
            }
        }

        public static bool OSSupportsIPv4 => true;

        public Socket(SocketType socketType, ProtocolType protocolType)
            : this(OSSupportsIPv6 ? AddressFamily.InterNetworkV6 : AddressFamily.InterNetwork, socketType, protocolType)
        {
            if (_family == AddressFamily.InterNetworkV6) DualMode = true;
        }

        public Socket(AddressFamily addressFamily, SocketType socketType, ProtocolType protocolType)
        {
            NativeCore.Ws2_32.EnsureStarted();
            nint s = NativeCore.Ws2_32.socket((int)addressFamily, (int)socketType, (int)protocolType);
            if (s == NativeCore.Ws2_32.INVALID_SOCKET)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
            _handle = new SafeSocketHandle(s, true);
            _createdHandle = true;
            _family = addressFamily;
            _socketType = socketType;
            _protocolType = protocolType;
        }

        public Socket(SafeSocketHandle handle)
        {
            if (handle == null) throw new ArgumentNullException(nameof(handle));
            NativeCore.Ws2_32.EnsureStarted();
            _handle = handle;
            _createdHandle = false;
            _family = AddressFamily.Unspecified;
            _socketType = SocketType.Stream;
            _protocolType = ProtocolType.Tcp;
            if (!handle.IsInvalid)
            {
                byte* sa = stackalloc byte[128];
                int len = 128;
                if (NativeCore.Ws2_32.getsockname(handle.DangerousGetHandle(), sa, &len) == 0 && len >= 2)
                {
#if MACOS
                    byte fam = sa[1];
                    _family = fam == NativeCore.Ws2_32.AF_INET6 ? AddressFamily.InterNetworkV6 : (AddressFamily)fam;
#elif LINUX
                    ushort fam = *(ushort*)sa;
                    _family = fam == NativeCore.Ws2_32.AF_INET6 ? AddressFamily.InterNetworkV6 : (AddressFamily)fam;
#else
                    _family = (AddressFamily)(*(ushort*)sa);
#endif
                }
                int st = 0;
                int stLen = 4;
                if (NativeCore.Ws2_32.getsockopt(handle.DangerousGetHandle(), (int)SocketOptionLevel.Socket, (int)SocketOptionName.Type, (byte*)&st, &stLen) == 0)
                {
                    _socketType = (SocketType)st;
                }
                int peerLen = 128;
                if (NativeCore.Ws2_32.getpeername(handle.DangerousGetHandle(), sa, &peerLen) == 0)
                {
                    _connected = true;
                }
            }
        }

        Socket(nint accepted, AddressFamily family, SocketType socketType, ProtocolType protocolType)
        {
            _handle = new SafeSocketHandle(accepted, true);
            _createdHandle = true;
            _family = family;
            _socketType = socketType;
            _protocolType = protocolType;
            _connected = true;
        }

        ~Socket()
        {
            Dispose(false);
            if (_createdHandle) Object.Free(_handle);
        }

        public nint Handle
        {
            get
            {
                ThrowIfDisposed();
                return _handle.DangerousGetHandle();
            }
        }

        public SafeSocketHandle SafeHandle => _handle;
        public AddressFamily AddressFamily => _family;
        public SocketType SocketType => _socketType;
        public ProtocolType ProtocolType => _protocolType;
        public bool Connected
        {
            get
            {
                if (_disposed) return false;
                if (_connected) return true;
                if (_connecting)
                {
                    byte* sa = stackalloc byte[128];
                    int len = 128;
                    if (NativeCore.Ws2_32.getpeername(_handle.DangerousGetHandle(), sa, &len) == 0)
                    {
                        _connected = true;
                        _connecting = false;
                        return true;
                    }
                }
                return false;
            }
        }

        public bool Blocking
        {
            get => _blocking;
            set
            {
                ThrowIfDisposed();
                uint mode = value ? 0u : 1u;
                if (NativeCore.Ws2_32.ioctlsocket(_handle.DangerousGetHandle(), NativeCore.Ws2_32.FIONBIO, &mode) != 0)
                    throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
                _blocking = value;
            }
        }

        public bool NoDelay
        {
            get => (int)GetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay)! != 0;
            set => SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, value ? 1 : 0);
        }

        public bool DualMode
        {
            get
            {
                if (_family != AddressFamily.InterNetworkV6) throw new NotSupportedException("DualMode is only valid for IPv6 sockets.");
                return (int)GetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only)! == 0;
            }
            set
            {
                if (_family != AddressFamily.InterNetworkV6) throw new NotSupportedException("DualMode is only valid for IPv6 sockets.");
                SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only, value ? 0 : 1);
            }
        }

        public int ReceiveTimeout
        {
            get => (int)GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout)!;
            set
            {
                if (value < -1) throw new ArgumentOutOfRangeException(nameof(value));
                SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReceiveTimeout, value == -1 ? 0 : value);
            }
        }

        public int SendTimeout
        {
            get => (int)GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendTimeout)!;
            set
            {
                if (value < -1) throw new ArgumentOutOfRangeException(nameof(value));
                SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.SendTimeout, value == -1 ? 0 : value);
            }
        }

        public int Available
        {
            get
            {
                ThrowIfDisposed();
                uint avail = 0;
                if (NativeCore.Ws2_32.ioctlsocket(_handle.DangerousGetHandle(), NativeCore.Ws2_32.FIONREAD, &avail) != 0)
                    throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
                return (int)avail;
            }
        }

        public EndPoint? LocalEndPoint
        {
            get
            {
                ThrowIfDisposed();
                byte* sa = stackalloc byte[128];
                int len = 128;
                if (NativeCore.Ws2_32.getsockname(_handle.DangerousGetHandle(), sa, &len) != 0)
                    return null;
                return DecodeSockAddr(sa, len);
            }
        }

        public EndPoint? RemoteEndPoint
        {
            get
            {
                ThrowIfDisposed();
                byte* sa = stackalloc byte[128];
                int len = 128;
                if (NativeCore.Ws2_32.getpeername(_handle.DangerousGetHandle(), sa, &len) != 0)
                    return null;
                return DecodeSockAddr(sa, len);
            }
        }

        public void SetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName, int optionValue)
        {
            ThrowIfDisposed();
            int val = optionValue;
            if (NativeCore.Ws2_32.setsockopt(_handle.DangerousGetHandle(), (int)optionLevel, (int)optionName, (byte*)&val, 4) != 0)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
        }

        public void SetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName, bool optionValue) =>
            SetSocketOption(optionLevel, optionName, optionValue ? 1 : 0);

        public object? GetSocketOption(SocketOptionLevel optionLevel, SocketOptionName optionName)
        {
            ThrowIfDisposed();
            int val = 0;
            int len = 4;
            if (NativeCore.Ws2_32.getsockopt(_handle.DangerousGetHandle(), (int)optionLevel, (int)optionName, (byte*)&val, &len) != 0)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
            return val;
        }

        public void Bind(EndPoint localEP)
        {
            if (localEP == null) throw new ArgumentNullException(nameof(localEP));
            ThrowIfDisposed();
            byte* sa = stackalloc byte[128];
            int len = EncodeSockAddr(localEP, sa);
            if (NativeCore.Ws2_32.bind(_handle.DangerousGetHandle(), sa, len) != 0)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
        }

        public void Listen() => Listen(int.MaxValue);

        public void Listen(int backlog)
        {
            ThrowIfDisposed();
            if (NativeCore.Ws2_32.listen(_handle.DangerousGetHandle(), backlog) != 0)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
        }

        public Socket Accept()
        {
            ThrowIfDisposed();
            byte* sa = stackalloc byte[128];
            int len = 128;
            nint accepted = NativeCore.Ws2_32.accept(_handle.DangerousGetHandle(), sa, &len);
            if (accepted == NativeCore.Ws2_32.INVALID_SOCKET)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
#if MACOS
            AddressFamily fam = len >= 2 ? (sa[1] == NativeCore.Ws2_32.AF_INET6 ? AddressFamily.InterNetworkV6 : (AddressFamily)sa[1]) : _family;
#elif LINUX
            AddressFamily fam = len >= 2 ? (*(ushort*)sa == NativeCore.Ws2_32.AF_INET6 ? AddressFamily.InterNetworkV6 : (AddressFamily)(*(ushort*)sa)) : _family;
#else
            AddressFamily fam = len >= 2 ? (AddressFamily)(*(ushort*)sa) : _family;
#endif
            return new Socket(accepted, fam, _socketType, _protocolType);
        }

        public Task<Socket> AcceptAsync() => AcceptAsync(CancellationToken.None);

        public Task<Socket> AcceptAsync(CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return Task.FromCanceled<Socket>(cancellationToken);
            if (!cancellationToken.CanBeCanceled)
                return Task.Run(() => Accept());
            return Task.Run(() =>
            {
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    ThrowIfDisposed();
#if UNIX
                    byte* pfd = stackalloc byte[8];
                    *(int*)pfd = (int)_handle.DangerousGetHandle();
                    *(short*)(pfd + 4) = NativeCore.LibSystem.POLLIN;
                    *(short*)(pfd + 6) = 0;
                    int ready = NativeCore.LibSystem.Poll(pfd, 1, 50);
                    if (ready < 0)
                    {
                        if (NativeCore.LibSystem.Errno == NativeCore.LibSystem.EINTR) continue;
                        if (cancellationToken.IsCancellationRequested) cancellationToken.ThrowIfCancellationRequested();
                        throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
                    }
                    if (ready > 0) return Accept();
#else
                    byte* rset = stackalloc byte[520];
                    *(uint*)rset = 1;
#if X86
                    *(nint*)(rset + 4) = _handle.DangerousGetHandle();
#else
                    *(nint*)(rset + 8) = _handle.DangerousGetHandle();
#endif
                    byte* tv = stackalloc byte[8];
                    *(int*)tv = 0;
                    *(int*)(tv + 4) = 50_000; // 50ms poll slice
                    int ready = NativeCore.Ws2_32.select(0, rset, null, null, tv);
                    if (ready < 0)
                    {
                        if (cancellationToken.IsCancellationRequested) cancellationToken.ThrowIfCancellationRequested();
                        throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
                    }
                    if (ready > 0) return Accept();
#endif
                }
            }, cancellationToken);
        }

        public void Connect(EndPoint remoteEP)
        {
            if (remoteEP == null) throw new ArgumentNullException(nameof(remoteEP));
            ThrowIfDisposed();
            byte* sa = stackalloc byte[128];
            int len = EncodeSockAddr(remoteEP, sa);
            if (NativeCore.Ws2_32.connect(_handle.DangerousGetHandle(), sa, len) != 0)
            {
                int err = NativeCore.Ws2_32.WSAGetLastError();
                if (err == (int)SocketError.WouldBlock || err == (int)SocketError.InProgress)
                    _connecting = true;
                throw new SocketException(err);
            }
            _connecting = false;
            _connected = true;
        }

        public void Connect(IPAddress address, int port)
        {
            var ep = new IPEndPoint(address, port);
            try { Connect(ep); }
            finally { Object.Free(ep); }
        }

        public void Connect(string host, int port)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            var addresses = Dns.GetHostAddresses(host);
            SocketException? last = null;
            try
            {
                for (int i = 0; i < addresses.Length; i++)
                {
                    if (addresses[i].AddressFamily != _family) continue;
                    try
                    {
                        Connect(addresses[i], port);
                        return;
                    }
                    catch (SocketException ex)
                    {
                        last = ex;
                    }
                }
            }
            finally
            {
                for (int i = 0; i < addresses.Length; i++) Object.Free(addresses[i]);
            }
            if (last != null) throw last;
            throw new SocketException((int)SocketError.HostNotFound);
        }

        public int Send(byte[] buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            return Send(buffer, 0, buffer.Length, SocketFlags.None);
        }

        public int Send(byte[] buffer, int offset, int size, SocketFlags socketFlags)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (size < 0 || size > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(size));
            return Send(new ReadOnlySpan<byte>(buffer, offset, size), socketFlags);
        }

        public int Send(ReadOnlySpan<byte> buffer, SocketFlags socketFlags = SocketFlags.None)
        {
            ThrowIfDisposed();
            if (buffer.Length == 0) return 0;
            fixed (byte* p = buffer)
            {
                int sent = NativeCore.Ws2_32.send(_handle.DangerousGetHandle(), p, buffer.Length, (int)socketFlags);
                if (sent == NativeCore.Ws2_32.SOCKET_ERROR)
                    throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
                return sent;
            }
        }

        public int Receive(byte[] buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            return Receive(buffer, 0, buffer.Length, SocketFlags.None);
        }

        public int Receive(byte[] buffer, int offset, int size, SocketFlags socketFlags)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (size < 0 || size > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(size));
            return Receive(new Span<byte>(buffer, offset, size), socketFlags);
        }

        public int Receive(Span<byte> buffer, SocketFlags socketFlags = SocketFlags.None)
        {
            ThrowIfDisposed();
            if (buffer.Length == 0) return 0;
            fixed (byte* p = buffer)
            {
                int recvd = NativeCore.Ws2_32.recv(_handle.DangerousGetHandle(), p, buffer.Length, (int)socketFlags);
                if (recvd == NativeCore.Ws2_32.SOCKET_ERROR)
                    throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
                if (recvd == 0) _connected = false;
                return recvd;
            }
        }

        public void Shutdown(SocketShutdown how)
        {
            ThrowIfDisposed();
            if (NativeCore.Ws2_32.shutdown(_handle.DangerousGetHandle(), (int)how) != 0)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
        }

        public static void Select(IList? checkRead, IList? checkWrite, IList? checkError, int microSeconds)
        {
            if ((checkRead == null || checkRead.Count == 0)
                && (checkWrite == null || checkWrite.Count == 0)
                && (checkError == null || checkError.Count == 0))
            {
                throw new ArgumentNullException(nameof(checkRead), "The socket lists cannot all be null or empty.");
            }
            NativeCore.Ws2_32.EnsureStarted();
#if UNIX
            int rCount = checkRead?.Count ?? 0;
            int wCount = checkWrite?.Count ?? 0;
            int eCount = checkError?.Count ?? 0;
            int total = rCount + wCount + eCount;
            var pfds = new byte[total * 8];
            int idx = 0;
            fixed (byte* p = pfds)
            {
                for (int i = 0; i < rCount; i++, idx++)
                {
                    if (checkRead![i] is not Socket sock) throw new ArgumentException("All elements must be Socket instances.");
                    *(int*)(p + idx * 8) = (int)sock.Handle;
                    *(short*)(p + idx * 8 + 4) = NativeCore.LibSystem.POLLIN;
                    *(short*)(p + idx * 8 + 6) = 0;
                }
                for (int i = 0; i < wCount; i++, idx++)
                {
                    if (checkWrite![i] is not Socket sock) throw new ArgumentException("All elements must be Socket instances.");
                    *(int*)(p + idx * 8) = (int)sock.Handle;
                    *(short*)(p + idx * 8 + 4) = NativeCore.LibSystem.POLLOUT;
                    *(short*)(p + idx * 8 + 6) = 0;
                }
                for (int i = 0; i < eCount; i++, idx++)
                {
                    if (checkError![i] is not Socket sock) throw new ArgumentException("All elements must be Socket instances.");
                    *(int*)(p + idx * 8) = (int)sock.Handle;
                    *(short*)(p + idx * 8 + 4) = 0;
                    *(short*)(p + idx * 8 + 6) = 0;
                }
                int timeoutMs = microSeconds < 0 ? -1 : microSeconds / 1000;
                int rc = NativeCore.LibSystem.Poll(p, (uint)total, timeoutMs);
                if (rc < 0) throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
                for (int i = rCount - 1; i >= 0; i--)
                    if ((*(short*)(p + i * 8 + 6) & (NativeCore.LibSystem.POLLIN | NativeCore.LibSystem.POLLHUP | NativeCore.LibSystem.POLLERR)) == 0)
                        checkRead!.RemoveAt(i);
                for (int i = wCount - 1; i >= 0; i--)
                    if ((*(short*)(p + (rCount + i) * 8 + 6) & (NativeCore.LibSystem.POLLOUT | NativeCore.LibSystem.POLLERR)) == 0)
                        checkWrite!.RemoveAt(i);
                for (int i = eCount - 1; i >= 0; i--)
                    if ((*(short*)(p + (rCount + wCount + i) * 8 + 6) & (NativeCore.LibSystem.POLLERR | NativeCore.LibSystem.POLLHUP | NativeCore.LibSystem.POLLNVAL)) == 0)
                        checkError!.RemoveAt(i);
            }
#else
            byte[]? rBuf = PackFdSet(checkRead);
            byte[]? wBuf = PackFdSet(checkWrite);
            byte[]? eBuf = PackFdSet(checkError);
            byte* tv = stackalloc byte[8];
            byte* tvPtr = null;
            if (microSeconds >= 0)
            {
                *(int*)tv = microSeconds / 1_000_000;
                *(int*)(tv + 4) = microSeconds % 1_000_000;
                tvPtr = tv;
            }
            int rc;
            fixed (byte* pR = rBuf)
            fixed (byte* pW = wBuf)
            fixed (byte* pE = eBuf)
            {
                rc = NativeCore.Ws2_32.select(0, rBuf != null ? pR : null, wBuf != null ? pW : null, eBuf != null ? pE : null, tvPtr);
            }
            if (rc == NativeCore.Ws2_32.SOCKET_ERROR)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
            FilterFdSet(checkRead, rBuf);
            FilterFdSet(checkWrite, wBuf);
            FilterFdSet(checkError, eBuf);
#endif
        }

        static byte[]? PackFdSet(IList? list)
        {
            if (list == null || list.Count == 0) return null;
            int count = list.Count;
#if X86
            const int word = 4;
#else
            const int word = 8;
#endif
            var buf = new byte[word + count * word];
            fixed (byte* p = buf)
            {
                *(uint*)p = (uint)count;
                for (int i = 0; i < count; i++)
                {
                    if (list[i] is not Socket sock) throw new ArgumentException("All elements must be Socket instances.");
                    *(nint*)(p + word + i * word) = sock.Handle;
                }
            }
            return buf;
        }

        static void FilterFdSet(IList? list, byte[]? buf)
        {
            if (list == null || buf == null) return;
#if X86
            const int word = 4;
#else
            const int word = 8;
#endif
            fixed (byte* p = buf)
            {
                int readyCount = (int)(*(uint*)p);
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    var sock = (Socket)list[i]!;
                    nint h = sock._handle.DangerousGetHandle();
                    bool found = false;
                    for (int j = 0; j < readyCount; j++)
                    {
                        if (*(nint*)(p + word + j * word) == h) { found = true; break; }
                    }
                    if (!found) list.RemoveAt(i);
                }
            }
        }

        public void Close() => Dispose();

        public void Dispose()
        {
            Dispose(true);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            _connecting = false;
            _connected = false;
            _handle.Dispose();
        }

        void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(Socket));
        }

        internal static int EncodeSockAddr(EndPoint ep, byte* sa)
        {
            if (ep is IPEndPoint ipep)
            {
                if (ipep.AddressFamily == AddressFamily.InterNetwork)
                {
                    for (int i = 0; i < 16; i++) sa[i] = 0;
#if MACOS
                    sa[0] = 16;
                    sa[1] = (byte)NativeCore.Ws2_32.AF_INET;
#else
                    *(ushort*)sa = (ushort)NativeCore.Ws2_32.AF_INET;
#endif
                    sa[2] = (byte)((ipep.Port >> 8) & 0xFF);
                    sa[3] = (byte)(ipep.Port & 0xFF);
                    var b = ipep.Address.RawBytes;
                    sa[4] = b[0]; sa[5] = b[1]; sa[6] = b[2]; sa[7] = b[3];
                    return 16;
                }
                if (ipep.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    for (int i = 0; i < 28; i++) sa[i] = 0;
#if MACOS
                    sa[0] = 28;
                    sa[1] = (byte)NativeCore.Ws2_32.AF_INET6;
#else
                    *(ushort*)sa = (ushort)NativeCore.Ws2_32.AF_INET6;
#endif
                    sa[2] = (byte)((ipep.Port >> 8) & 0xFF);
                    sa[3] = (byte)(ipep.Port & 0xFF);
                    var b = ipep.Address.RawBytes;
                    for (int i = 0; i < 16; i++) sa[8 + i] = b[i];
                    *(uint*)(sa + 24) = (uint)ipep.Address.ScopeId;
                    return 28;
                }
            }
            if (ep is UnixDomainSocketEndPoint unix)
            {
                for (int i = 0; i < 110; i++) sa[i] = 0;
                byte[] utf8 = Encoding.UTF8.GetBytes(unix.ToString());
#if MACOS
                if (utf8.Length >= 104) throw new ArgumentException("Unix domain socket path is too long.");
                int totalLen = 2 + utf8.Length + 1;
                sa[0] = (byte)totalLen;
                sa[1] = (byte)NativeCore.Ws2_32.AF_UNIX;
                for (int i = 0; i < utf8.Length; i++) sa[2 + i] = utf8[i];
                return totalLen;
#else
                *(ushort*)sa = (ushort)NativeCore.Ws2_32.AF_UNIX;
                if (utf8.Length >= 108) throw new ArgumentException("Unix domain socket path is too long.");
                for (int i = 0; i < utf8.Length; i++) sa[2 + i] = utf8[i];
                return 2 + utf8.Length + 1;
#endif
            }
            throw new NotSupportedException("Unsupported EndPoint type.");
        }

        internal static EndPoint? DecodeSockAddr(byte* sa, int len)
        {
            if (len < 2) return null;
#if MACOS
            ushort family = sa[1];
#else
            ushort family = *(ushort*)sa;
#endif
            if (family == NativeCore.Ws2_32.AF_INET && len >= 16)
            {
                int port = (sa[2] << 8) | sa[3];
                var b = new byte[4];
                b[0] = sa[4]; b[1] = sa[5]; b[2] = sa[6]; b[3] = sa[7];
                return new IPEndPoint(new IPAddress(b), port);
            }
            if (family == NativeCore.Ws2_32.AF_INET6 && len >= 28)
            {
                int port = (sa[2] << 8) | sa[3];
                var b = new byte[16];
                for (int i = 0; i < 16; i++) b[i] = sa[8 + i];
                long scope = *(uint*)(sa + 24);
                return new IPEndPoint(new IPAddress(b, scope), port);
            }
            if (family == NativeCore.Ws2_32.AF_UNIX)
            {
                int pathLen = 0;
                while (2 + pathLen < len && sa[2 + pathLen] != 0) pathLen++;
                return new UnixDomainSocketEndPoint(Encoding.UTF8.GetString(sa + 2, pathLen));
            }
            return null;
        }
    }

    public sealed class UnixDomainSocketEndPoint : EndPoint
    {
        readonly string _path;

        public UnixDomainSocketEndPoint(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            _path = path;
        }

        public override AddressFamily AddressFamily => AddressFamily.Unix;

        public override string ToString() => _path;

        public override bool Equals(object? obj) => obj is UnixDomainSocketEndPoint other && _path == other._path;

        public override int GetHashCode() => _path.GetHashCode();
    }

    public class NetworkStream : Stream
    {
        readonly Socket _socket;
        readonly bool _ownsSocket;
        readonly bool _readable;
        readonly bool _writeable;
        bool _disposed;

        public NetworkStream(Socket socket) : this(socket, FileAccess.ReadWrite, false) { }
        public NetworkStream(Socket socket, bool ownsSocket) : this(socket, FileAccess.ReadWrite, ownsSocket) { }
        public NetworkStream(Socket socket, FileAccess access) : this(socket, access, false) { }

        public NetworkStream(Socket socket, FileAccess access, bool ownsSocket)
        {
            if (socket == null) throw new ArgumentNullException(nameof(socket));
            _socket = socket;
            _ownsSocket = ownsSocket;
            _readable = access == FileAccess.Read || access == FileAccess.ReadWrite;
            _writeable = access == FileAccess.Write || access == FileAccess.ReadWrite;
        }

        public Socket Socket => _socket;
        public override bool CanRead => _readable;
        public override bool CanWrite => _writeable;
        public override bool CanSeek => false;
        public override bool CanTimeout => true;
        public virtual bool DataAvailable => !_disposed && _socket.Available > 0;

        public override int ReadTimeout
        {
            get
            {
                int t = _socket.ReceiveTimeout;
                return t == 0 ? Timeout.Infinite : t;
            }
            set => _socket.ReceiveTimeout = value == Timeout.Infinite ? 0 : value;
        }

        public override int WriteTimeout
        {
            get
            {
                int t = _socket.SendTimeout;
                return t == 0 ? Timeout.Infinite : t;
            }
            set => _socket.SendTimeout = value == Timeout.Infinite ? 0 : value;
        }

        public override long Length => throw new NotSupportedException("This stream does not support seek operations.");
        public override long Position
        {
            get => throw new NotSupportedException("This stream does not support seek operations.");
            set => throw new NotSupportedException("This stream does not support seek operations.");
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This stream does not support seek operations.");
        public override void SetLength(long value) => throw new NotSupportedException("This stream does not support seek operations.");
        public override void Flush() { }

        public override Task FlushAsync(CancellationToken cancellationToken) =>
            cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;

        unsafe void WaitReadable(CancellationToken cancellationToken)
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
#if UNIX
                byte* pfd = stackalloc byte[8];
                *(int*)pfd = (int)_socket.Handle;
                *(short*)(pfd + 4) = NativeCore.LibSystem.POLLIN;
                *(short*)(pfd + 6) = 0;
                int ready = NativeCore.LibSystem.Poll(pfd, 1, 25);
                if (ready < 0)
                {
                    if (NativeCore.LibSystem.Errno == NativeCore.LibSystem.EINTR) continue;
                    if (cancellationToken.IsCancellationRequested) cancellationToken.ThrowIfCancellationRequested();
                    if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
                    throw new IOException("Unable to read data from the transport connection.");
                }
                if (ready > 0) return;
#else
                byte* rset = stackalloc byte[520];
                *(uint*)rset = 1;
#if X86
                *(nint*)(rset + 4) = _socket.Handle;
#else
                *(nint*)(rset + 8) = _socket.Handle;
#endif
                byte* tv = stackalloc byte[8];
                *(int*)tv = 0;
                *(int*)(tv + 4) = 25_000; // 25ms poll slice for responsive cancellation
                int ready = NativeCore.Ws2_32.select(0, rset, null, null, tv);
                if (ready < 0)
                {
                    if (cancellationToken.IsCancellationRequested) cancellationToken.ThrowIfCancellationRequested();
                    if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
                    throw new IOException("Unable to read data from the transport connection.");
                }
                if (ready > 0) return;
#endif
            }
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            if (!_readable) throw new InvalidOperationException("The stream does not support reading.");
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
            if (!cancellationToken.CanBeCanceled)
                return Task.Run(() => Read(buffer, offset, count));
            return Task.Run(() =>
            {
                WaitReadable(cancellationToken);
                return Read(buffer, offset, count);
            }, cancellationToken);
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            MemoryMarshal.TryGetArray<byte>(buffer, out var segment);
            return new ValueTask<int>(ReadAsync(segment.Array ?? new byte[0], segment.Offset, segment.Count, cancellationToken));
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            if (!_writeable) throw new InvalidOperationException("The stream does not support writing.");
            if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
            return Task.Run(() => Write(buffer, offset, count), cancellationToken);
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            MemoryMarshal.TryGetArray(buffer, out var segment);
            return new ValueTask(WriteAsync(segment.Array ?? new byte[0], segment.Offset, segment.Count, cancellationToken));
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            if (!_readable) throw new InvalidOperationException("The stream does not support reading.");
            try
            {
                return _socket.Receive(buffer, offset, count, SocketFlags.None);
            }
            catch (SocketException ex)
            {
                throw new IOException("Unable to read data from the transport connection: " + ex.Message, ex);
            }
        }

        public override int Read(Span<byte> buffer)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
            if (!_readable) throw new InvalidOperationException("The stream does not support reading.");
            try
            {
                return _socket.Receive(buffer, SocketFlags.None);
            }
            catch (SocketException ex)
            {
                throw new IOException("Unable to read data from the transport connection: " + ex.Message, ex);
            }
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            if (!_writeable) throw new InvalidOperationException("The stream does not support writing.");
            Write(new ReadOnlySpan<byte>(buffer, offset, count));
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(NetworkStream));
            if (!_writeable) throw new InvalidOperationException("The stream does not support writing.");
            try
            {
                int written = 0;
                while (written < buffer.Length)
                {
                    int n = _socket.Send(buffer.Slice(written), SocketFlags.None);
                    if (n <= 0) throw new IOException("The connection closed while writing.");
                    written += n;
                }
            }
            catch (SocketException ex)
            {
                throw new IOException("Unable to write data to the transport connection: " + ex.Message, ex);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            if (_ownsSocket) _socket.Dispose();
            base.Dispose(disposing);
        }
    }

    public class TcpClient : IDisposable
    {
        Socket? _client;
        bool _active;
        bool _disposed;

        public TcpClient()
        {
            _client = new Socket(SocketType.Stream, ProtocolType.Tcp);
        }

        public TcpClient(AddressFamily family)
        {
            _client = new Socket(family, SocketType.Stream, ProtocolType.Tcp);
        }

        public TcpClient(string hostname, int port) : this()
        {
            Connect(hostname, port);
        }

        internal TcpClient(Socket acceptedSocket)
        {
            _client = acceptedSocket;
            _active = true;
        }

        ~TcpClient()
        {
            Dispose(false);
            if (_client != null) Object.Free(_client);
        }

        public Socket Client
        {
            get => _client!;
            set
            {
                if (_client != null && _client != value)
                {
                    _client.Dispose();
                    Object.Free(_client);
                }
                _client = value;
                _active = value != null && value.Connected;
            }
        }

        public bool Connected => _client != null && _client.Connected;
        public int Available => _client?.Available ?? 0;

        public bool NoDelay
        {
            get => _client!.NoDelay;
            set => _client!.NoDelay = value;
        }

        public int ReceiveTimeout
        {
            get => _client!.ReceiveTimeout;
            set => _client!.ReceiveTimeout = value;
        }

        public int SendTimeout
        {
            get => _client!.SendTimeout;
            set => _client!.SendTimeout = value;
        }

        public void Connect(IPAddress address, int port)
        {
            if (address == null) throw new ArgumentNullException(nameof(address));
            ThrowIfDisposed();
            EnsureSocketForFamily(address.AddressFamily);
            _client!.Connect(address, port);
            _active = true;
        }

        public void Connect(IPEndPoint remoteEP)
        {
            if (remoteEP == null) throw new ArgumentNullException(nameof(remoteEP));
            Connect(remoteEP.Address, remoteEP.Port);
        }

        public void Connect(string hostname, int port)
        {
            if (hostname == null) throw new ArgumentNullException(nameof(hostname));
            ThrowIfDisposed();
            var addresses = Dns.GetHostAddresses(hostname);
            SocketException? last = null;
            try
            {
                for (int i = 0; i < addresses.Length; i++)
                {
                    try
                    {
                        EnsureSocketForFamily(addresses[i].AddressFamily);
                        _client!.Connect(addresses[i], port);
                        _active = true;
                        return;
                    }
                    catch (SocketException ex)
                    {
                        last = ex;
                    }
                }
            }
            finally
            {
                for (int i = 0; i < addresses.Length; i++) Object.Free(addresses[i]);
            }
            if (last != null) throw last;
            throw new SocketException((int)SocketError.HostNotFound);
        }

        void EnsureSocketForFamily(AddressFamily family)
        {
            if (_client != null && _client.AddressFamily == family) return;
            if (_client != null)
            {
                _client.Dispose();
                Object.Free(_client);
            }
            _client = new Socket(family, SocketType.Stream, ProtocolType.Tcp);
        }

        public NetworkStream GetStream()
        {
            ThrowIfDisposed();
            if (!_active && !Connected) throw new InvalidOperationException("The operation is not allowed on non-connected sockets.");
            return new NetworkStream(_client!, true);
        }

        public void Close() => Dispose();

        public void Dispose() => Dispose(true);

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            _active = false;
            _client?.Dispose();
        }

        void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(TcpClient));
        }
    }

    public class TcpListener : IDisposable
    {
        readonly IPEndPoint _localEp;
        Socket? _server;
        bool _active;

        public TcpListener(IPEndPoint localEP)
        {
            if (localEP == null) throw new ArgumentNullException(nameof(localEP));
            _localEp = localEP;
            _server = new Socket(_localEp.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        }

        public TcpListener(IPAddress localaddr, int port)
            : this(new IPEndPoint(localaddr, port))
        {
        }

        ~TcpListener()
        {
            Stop();
            if (_server != null) Object.Free(_server);
        }

        public Socket Server => _server!;

        public EndPoint LocalEndpoint => _active && _server != null ? (_server.LocalEndPoint ?? _localEp) : _localEp;

        public void Start() => Start(int.MaxValue);

        public void Start(int backlog)
        {
            if (_active) return;
            if (_server == null) _server = new Socket(_localEp.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            _server.Bind(_localEp);
            _server.Listen(backlog);
            _active = true;
        }

        public void Stop()
        {
            _active = false;
            if (_server != null)
            {
                _server.Dispose();
                Object.Free(_server);
                _server = null;
            }
        }

        public Socket AcceptSocket()
        {
            if (!_active || _server == null) throw new InvalidOperationException("Not listening.");
            return _server.Accept();
        }

        public TcpClient AcceptTcpClient() => new TcpClient(AcceptSocket());

        public void Dispose() => Stop();
    }
}
