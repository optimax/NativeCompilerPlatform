// System.Net networking primitives (IPAddress, EndPoint, IPEndPoint, UnixDomainSocketEndPoint, Dns) over Winsock2.
#nullable enable

namespace System.Net.Sockets
{
    public enum AddressFamily
    {
        Unknown = -1,
        Unspecified = 0,
        Unix = 1,
        InterNetwork = 2,
        InterNetworkV6 = 23,
    }
}

namespace System.Net
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Net.Sockets;
    using System.Text;

    public class IPAddress
    {
        static IPAddress? s_any;
        static IPAddress? s_loopback;
        static IPAddress? s_broadcast;
        static IPAddress? s_none;
        static IPAddress? s_ipv6Any;
        static IPAddress? s_ipv6Loopback;
        static IPAddress? s_ipv6None;

        readonly byte[] _bytes;
        readonly AddressFamily _family;
        long _scopeId;

        public static IPAddress Any => EnsureStatic(ref s_any, new byte[] { 0, 0, 0, 0 });
        public static IPAddress Loopback => EnsureStatic(ref s_loopback, new byte[] { 127, 0, 0, 1 });
        public static IPAddress Broadcast => EnsureStatic(ref s_broadcast, new byte[] { 255, 255, 255, 255 });
        public static IPAddress None => EnsureStatic(ref s_none, new byte[] { 255, 255, 255, 255 });
        public static IPAddress IPv6Any => EnsureStatic(ref s_ipv6Any, new byte[16]);
        public static IPAddress IPv6Loopback => EnsureStatic(ref s_ipv6Loopback, new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 });
        public static IPAddress IPv6None => EnsureStatic(ref s_ipv6None, new byte[16]);

        static IPAddress EnsureStatic(ref IPAddress? slot, byte[] bytes)
        {
            if (slot == null)
            {
                long outside = NativeCore.Lasting.Begin();
                slot = new IPAddress(bytes);
                NativeCore.Lasting.End(outside);
            }
            return slot;
        }

        public IPAddress(long newAddress)
        {
            if (newAddress < 0 || newAddress > 0xFFFFFFFFL)
                throw new ArgumentOutOfRangeException(nameof(newAddress));
            _family = AddressFamily.InterNetwork;
            _bytes = new byte[4];
            _bytes[0] = (byte)(newAddress & 0xFF);
            _bytes[1] = (byte)((newAddress >> 8) & 0xFF);
            _bytes[2] = (byte)((newAddress >> 16) & 0xFF);
            _bytes[3] = (byte)((newAddress >> 24) & 0xFF);
        }

        public IPAddress(byte[] address)
        {
            if (address == null) throw new ArgumentNullException(nameof(address));
            if (address.Length == 4) _family = AddressFamily.InterNetwork;
            else if (address.Length == 16) _family = AddressFamily.InterNetworkV6;
            else throw new ArgumentException("A valid IP address must be 4 or 16 bytes.", nameof(address));
            _bytes = new byte[address.Length];
            for (int i = 0; i < address.Length; i++) _bytes[i] = address[i];
        }

        public IPAddress(ReadOnlySpan<byte> address)
        {
            if (address.Length == 4) _family = AddressFamily.InterNetwork;
            else if (address.Length == 16) _family = AddressFamily.InterNetworkV6;
            else throw new ArgumentException("A valid IP address must be 4 or 16 bytes.", nameof(address));
            _bytes = new byte[address.Length];
            for (int i = 0; i < address.Length; i++) _bytes[i] = address[i];
        }

        public IPAddress(byte[] address, long scopeid)
        {
            if (address == null) throw new ArgumentNullException(nameof(address));
            if (address.Length != 16) throw new ArgumentException("ScopeId is only valid for IPv6 addresses.", nameof(address));
            if (scopeid < 0 || scopeid > 0xFFFFFFFFL) throw new ArgumentOutOfRangeException(nameof(scopeid));
            _family = AddressFamily.InterNetworkV6;
            _bytes = new byte[16];
            for (int i = 0; i < 16; i++) _bytes[i] = address[i];
            _scopeId = scopeid;
        }

        public IPAddress(ReadOnlySpan<byte> address, long scopeid)
        {
            if (address.Length != 16) throw new ArgumentException("ScopeId is only valid for IPv6 addresses.", nameof(address));
            if (scopeid < 0 || scopeid > 0xFFFFFFFFL) throw new ArgumentOutOfRangeException(nameof(scopeid));
            _family = AddressFamily.InterNetworkV6;
            _bytes = new byte[16];
            for (int i = 0; i < 16; i++) _bytes[i] = address[i];
            _scopeId = scopeid;
        }

        public AddressFamily AddressFamily => _family;

        public long ScopeId
        {
            get
            {
                if (_family == AddressFamily.InterNetwork)
                    throw new SocketException((int)SocketError.OperationNotSupported);
                return _scopeId;
            }
            set
            {
                if (_family == AddressFamily.InterNetwork)
                    throw new SocketException((int)SocketError.OperationNotSupported);
                if (value < 0 || value > 0xFFFFFFFFL)
                    throw new ArgumentOutOfRangeException(nameof(value));
                _scopeId = value;
            }
        }

        public bool IsIPv4MappedToIPv6
        {
            get
            {
                if (_family != AddressFamily.InterNetworkV6) return false;
                for (int i = 0; i < 10; i++) if (_bytes[i] != 0) return false;
                return _bytes[10] == 0xFF && _bytes[11] == 0xFF;
            }
        }

        public IPAddress MapToIPv4()
        {
            if (_family == AddressFamily.InterNetwork) return this;
            var v4 = new byte[4];
            v4[0] = _bytes[12];
            v4[1] = _bytes[13];
            v4[2] = _bytes[14];
            v4[3] = _bytes[15];
            return new IPAddress(v4);
        }

        public IPAddress MapToIPv6()
        {
            if (_family == AddressFamily.InterNetworkV6) return this;
            var v6 = new byte[16];
            v6[10] = 0xFF;
            v6[11] = 0xFF;
            v6[12] = _bytes[0];
            v6[13] = _bytes[1];
            v6[14] = _bytes[2];
            v6[15] = _bytes[3];
            return new IPAddress(v6);
        }

        public byte[] GetAddressBytes()
        {
            var copy = new byte[_bytes.Length];
            for (int i = 0; i < _bytes.Length; i++) copy[i] = _bytes[i];
            return copy;
        }

        public bool TryWriteBytes(Span<byte> destination, out int bytesWritten)
        {
            if (destination.Length < _bytes.Length)
            {
                bytesWritten = 0;
                return false;
            }
            for (int i = 0; i < _bytes.Length; i++) destination[i] = _bytes[i];
            bytesWritten = _bytes.Length;
            return true;
        }

        internal byte[] RawBytes => _bytes;

        public static bool IsLoopback(IPAddress address)
        {
            if (address == null) throw new ArgumentNullException(nameof(address));
            if (address._family == AddressFamily.InterNetwork)
                return address._bytes[0] == 127;
            for (int i = 0; i < 15; i++) if (address._bytes[i] != 0) return false;
            return address._bytes[15] == 1;
        }

        public static IPAddress Parse(string ipString)
        {
            if (ipString == null) throw new ArgumentNullException(nameof(ipString));
            if (!TryParse(ipString, out var address) || address == null)
                throw new FormatException("An invalid IP address was specified.");
            return address;
        }

        public static unsafe bool TryParse(string? ipString, out IPAddress? address)
        {
            address = null;
            if (string.IsNullOrEmpty(ipString)) return false;
            string s = ipString;
            if (s[0] == '[' && s[s.Length - 1] == ']' && s.Length > 2)
            {
                // .NET IPAddress.TryParse accepts bracketed IPv6 only when no port follows.
                s = s.Substring(1, s.Length - 2);
            }
            long scopeId = 0;
            int pct = s.IndexOf('%');
            if (pct >= 0)
            {
                string scopeText = s.Substring(pct + 1);
                if (scopeText.Length == 0 || !long.TryParse(scopeText, NumberStyles.None, CultureInfo.InvariantCulture, out scopeId) || scopeId > 0xFFFFFFFFL)
                    return false;
                s = s.Substring(0, pct);
                if (s.IndexOf(':') < 0) return false;
            }
            if (s.Length == 0 || s.Length > 64) return false;
            byte* ascii = stackalloc byte[65];
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == 0 || c > 127) return false;
                ascii[i] = (byte)c;
            }
            ascii[s.Length] = 0;

            NativeCore.Ws2_32.EnsureStarted();
            if (s.IndexOf(':') >= 0)
            {
                byte* buf16 = stackalloc byte[16];
                if (NativeCore.Ws2_32.inet_pton(NativeCore.Ws2_32.AF_INET6, ascii, buf16) == 1)
                {
                    var bytes = new byte[16];
                    for (int i = 0; i < 16; i++) bytes[i] = buf16[i];
                    address = new IPAddress(bytes, scopeId);
                    return true;
                }
                return false;
            }
            byte* buf4 = stackalloc byte[4];
            if (NativeCore.Ws2_32.inet_pton(NativeCore.Ws2_32.AF_INET, ascii, buf4) == 1)
            {
                var bytes = new byte[4];
                for (int i = 0; i < 4; i++) bytes[i] = buf4[i];
                address = new IPAddress(bytes);
                return true;
            }
            return false;
        }

        public override unsafe string ToString()
        {
            if (_family == AddressFamily.InterNetwork)
            {
                return _bytes[0].ToString(CultureInfo.InvariantCulture) + "."
                    + _bytes[1].ToString(CultureInfo.InvariantCulture) + "."
                    + _bytes[2].ToString(CultureInfo.InvariantCulture) + "."
                    + _bytes[3].ToString(CultureInfo.InvariantCulture);
            }
            NativeCore.Ws2_32.EnsureStarted();
            byte* outBuf = stackalloc byte[65];
            fixed (byte* pBytes = _bytes)
            {
                if (NativeCore.Ws2_32.inet_ntop(NativeCore.Ws2_32.AF_INET6, pBytes, outBuf, 65) == null)
                    return "";
            }
            int len = 0;
            while (len < 65 && outBuf[len] != 0) len++;
            string text = Encoding.ASCII.GetString(outBuf, len);
            if (_scopeId != 0) text = text + "%" + _scopeId.ToString(CultureInfo.InvariantCulture);
            return text;
        }

        public override bool Equals(object? comparand)
        {
            if (comparand is not IPAddress other) return false;
            if (_family != other._family || _scopeId != other._scopeId) return false;
            if (_bytes.Length != other._bytes.Length) return false;
            for (int i = 0; i < _bytes.Length; i++) if (_bytes[i] != other._bytes[i]) return false;
            return true;
        }

        public override int GetHashCode()
        {
            int h = (int)_family * 31 + (int)_scopeId;
            for (int i = 0; i < _bytes.Length; i++) h = h * 31 + _bytes[i];
            return h;
        }
    }

    public abstract class EndPoint
    {
        public virtual AddressFamily AddressFamily => AddressFamily.Unknown;
    }

    public class IPEndPoint : EndPoint
    {
        public const int MinPort = 0;
        public const int MaxPort = 65535;

        IPAddress _address;
        int _port;

        public IPEndPoint(IPAddress address, int port)
        {
            if (address == null) throw new ArgumentNullException(nameof(address));
            if (port < MinPort || port > MaxPort) throw new ArgumentOutOfRangeException(nameof(port));
            _address = address;
            _port = port;
        }

        public IPEndPoint(long address, int port)
        {
            if (port < MinPort || port > MaxPort) throw new ArgumentOutOfRangeException(nameof(port));
            _address = new IPAddress(address);
            _port = port;
        }

        public override AddressFamily AddressFamily => _address.AddressFamily;

        public IPAddress Address
        {
            get => _address;
            set => _address = value ?? throw new ArgumentNullException(nameof(value));
        }

        public int Port
        {
            get => _port;
            set
            {
                if (value < MinPort || value > MaxPort) throw new ArgumentOutOfRangeException(nameof(value));
                _port = value;
            }
        }

        public override string ToString()
        {
            string addr = _address.ToString();
            string port = _port.ToString(CultureInfo.InvariantCulture);
            return _address.AddressFamily == AddressFamily.InterNetworkV6 ? "[" + addr + "]:" + port : addr + ":" + port;
        }

        public override bool Equals(object? comparand) =>
            comparand is IPEndPoint other && _port == other._port && _address.Equals(other._address);

        public override int GetHashCode() => _address.GetHashCode() ^ _port;
    }

    public static class Dns
    {
        public static unsafe string GetHostName()
        {
            NativeCore.Ws2_32.EnsureStarted();
            byte* buf = stackalloc byte[256];
            if (NativeCore.Ws2_32.gethostname(buf, 256) != 0)
                throw new SocketException(NativeCore.Ws2_32.WSAGetLastError());
            int len = 0;
            while (len < 256 && buf[len] != 0) len++;
            return Encoding.ASCII.GetString(buf, len);
        }

        public static unsafe IPAddress[] GetHostAddresses(string hostNameOrAddress)
        {
            if (hostNameOrAddress == null) throw new ArgumentNullException(nameof(hostNameOrAddress));
            if (IPAddress.TryParse(hostNameOrAddress, out var parsed) && parsed != null)
                return new IPAddress[] { parsed };

            NativeCore.Ws2_32.EnsureStarted();
            byte[] utf8 = Encoding.UTF8.GetBytes(hostNameOrAddress);
            byte[] zname = new byte[utf8.Length + 1];
            for (int i = 0; i < utf8.Length; i++) zname[i] = utf8[i];

            byte* hints = stackalloc byte[48];
            for (int i = 0; i < 48; i++) hints[i] = 0;
            *(int*)(hints + 4) = NativeCore.Ws2_32.AF_UNSPEC;
            *(int*)(hints + 8) = NativeCore.Ws2_32.SOCK_STREAM;

            nint head = 0;
            int rc;
            fixed (byte* pName = zname)
            {
                rc = NativeCore.Ws2_32.getaddrinfo(pName, null, hints, &head);
            }
            if (rc != 0) throw new SocketException(rc);

            var list = new List<IPAddress>();
            try
            {
                nint cur = head;
                while (cur != 0)
                {
                    byte* ai = (byte*)cur;
                    int family = *(int*)(ai + 4);
#if LINUX || X86
                    byte* sa = *(byte**)(ai + 24);
#else
                    byte* sa = *(byte**)(ai + 32);
#endif
                    if (sa != null)
                    {
                        if (family == NativeCore.Ws2_32.AF_INET)
                        {
                            var b = new byte[4];
                            for (int i = 0; i < 4; i++) b[i] = sa[4 + i];
                            list.Add(new IPAddress(b));
                        }
                        else if (family == NativeCore.Ws2_32.AF_INET6)
                        {
                            var b = new byte[16];
                            for (int i = 0; i < 16; i++) b[i] = sa[8 + i];
                            long scope = *(uint*)(sa + 24);
                            list.Add(new IPAddress(b, scope));
                        }
                    }
#if X86
                    cur = *(nint*)(ai + 28);
#else
                    cur = *(nint*)(ai + 40);
#endif
                }
            }
            finally
            {
                if (head != 0) NativeCore.Ws2_32.freeaddrinfo(head);
            }
            var result = list.ToArray();
            Object.Free(list);
            return result;
        }
    }
}
