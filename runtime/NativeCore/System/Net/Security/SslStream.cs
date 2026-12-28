// Client TLS (SslStream, SslClientAuthenticationOptions, SslProtocols, SslPolicyErrors, AuthenticationException,
// X509Certificate, X509Chain): Windows Schannel (secur32.dll) + CryptoAPI (crypt32.dll) on Windows; OpenSSL 3 via
// memory BIOs + Apple Security.framework Keychain trust evaluation on macOS (approved Q4(b)).
#nullable enable

namespace System.Security.Authentication
{
    [Flags]
    public enum SslProtocols
    {
        None = 0,
        Tls12 = 3072,
        Tls13 = 12288,
    }

    public class AuthenticationException : SystemException
    {
        public AuthenticationException() : base("Authentication failed.") { }
        public AuthenticationException(string? message) : base(message) { }
        public AuthenticationException(string? message, Exception? innerException) : base(message, innerException) { }
    }
}

namespace System.Security.Cryptography.X509Certificates
{
    using System;
    using System.Security.Cryptography;

    public class X509Certificate : IDisposable
    {
        readonly byte[] _rawData;

        public X509Certificate(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            _rawData = new byte[data.Length];
            for (int i = 0; i < data.Length; i++) _rawData[i] = data[i];
        }

        public byte[] GetRawCertData()
        {
            var copy = new byte[_rawData.Length];
            for (int i = 0; i < _rawData.Length; i++) copy[i] = _rawData[i];
            return copy;
        }

        public virtual byte[] GetCertHash() => SHA1.HashData(_rawData);

        public virtual byte[] GetCertHash(HashAlgorithmName hashAlgorithm)
        {
            if (hashAlgorithm == HashAlgorithmName.SHA1) return SHA1.HashData(_rawData);
            if (hashAlgorithm == HashAlgorithmName.SHA256) return SHA256.HashData(_rawData);
            if (hashAlgorithm == HashAlgorithmName.SHA384) return SHA384.HashData(_rawData);
            if (hashAlgorithm == HashAlgorithmName.SHA512) return SHA512.HashData(_rawData);
            throw new CryptographicException("'" + hashAlgorithm.Name + "' is not a known hash algorithm.");
        }

        public virtual string GetCertHashString() => Convert.ToHexString(GetCertHash());

        public virtual string GetCertHashString(HashAlgorithmName hashAlgorithm) => Convert.ToHexString(GetCertHash(hashAlgorithm));

        public void Dispose() { }
    }

    public class X509Chain : IDisposable
    {
        public void Dispose() { }
    }
}

namespace System.Net.Security
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Security.Authentication;
    using System.Security.Cryptography.X509Certificates;

    [Flags]
    public enum SslPolicyErrors
    {
        None = 0,
        RemoteCertificateNotAvailable = 1,
        RemoteCertificateNameMismatch = 2,
        RemoteCertificateChainErrors = 4,
    }

    public delegate bool RemoteCertificateValidationCallback(
        object sender,
        X509Certificate? certificate,
        X509Chain? chain,
        SslPolicyErrors sslPolicyErrors);

    public class SslClientAuthenticationOptions
    {
        public string? TargetHost { get; set; }
        public SslProtocols EnabledSslProtocols { get; set; } = SslProtocols.None;
        public RemoteCertificateValidationCallback? RemoteCertificateValidationCallback { get; set; }
    }

    public unsafe class SslStream : Stream
    {
#if UNIX
        static unsafe class OpenSsl3
        {
            public const int SSL_CTRL_SET_TLSEXT_HOSTNAME = 55;
            public const int SSL_CTRL_SET_MIN_PROTO_VERSION = 123;
            public const int SSL_CTRL_SET_MAX_PROTO_VERSION = 124;
            public const long TLSEXT_NAMETYPE_host_name = 0;
            public const long TLS1_2_VERSION = 0x0303;
            public const long TLS1_3_VERSION = 0x0304;

            public const int SSL_ERROR_NONE = 0;
            public const int SSL_ERROR_SSL = 1;
            public const int SSL_ERROR_WANT_READ = 2;
            public const int SSL_ERROR_WANT_WRITE = 3;
            public const int SSL_ERROR_ZERO_RETURN = 6;

            public const int BIO_CTRL_PENDING = 10;

            public const long X509_V_OK = 0;
            public const long X509_V_ERR_HOSTNAME_MISMATCH = 62;
            public const long X509_V_ERR_IP_ADDRESS_MISMATCH = 64;

            static int s_lock;
            static volatile int s_state; // 0 = uninitialized, 1 = loaded, -1 = failed
            static string? s_loadError;

            static nint s_tlsClientMethod;
            static nint s_sslCtxNew;
            static nint s_sslCtxFree;
            static nint s_sslCtxCtrl;
            static nint s_sslCtxSetDefaultVerifyPaths;
            static nint s_sslNew;
            static nint s_sslFree;
            static nint s_sslSetBio;
            static nint s_sslSetConnectState;
            static nint s_sslCtrl;
            static nint s_sslSet1Host;
            static nint s_sslGet0Param;
            static nint s_sslGetVerifyResult;
            static nint s_sslDoHandshake;
            static nint s_sslRead;
            static nint s_sslWrite;
            static nint s_sslShutdown;
            static nint s_sslGetError;
            static nint s_sslGetPeerCert;
            static nint s_sslGetPeerCertChain;

            static nint s_bioSMem;
            static nint s_bioNew;
            static nint s_bioRead;
            static nint s_bioWrite;
            static nint s_bioCtrl;
            static nint s_i2dX509;
            static nint s_x509Free;
            static nint s_x509VerifyParamSet1IpAsc;
            static nint s_skNum;
            static nint s_skValue;
            static nint s_errGetError;

            public static void EnsureLoaded()
            {
                int state = s_state;
                if (state == 1) return;
                if (state == -1) throw new PlatformNotSupportedException(s_loadError ?? "OpenSSL 3 could not be loaded.");

                fixed (int* lk = &s_lock) NativeCore.LibSystem.AcquireLock(lk);
                try
                {
                    if (s_state == 1) return;
                    if (s_state == -1) throw new PlatformNotSupportedException(s_loadError ?? "OpenSSL 3 could not be loaded.");

#if MACOS
                    nint sslLib = OpenDylib("libssl.3.dylib");
                    nint cryptoLib = OpenDylib("libcrypto.3.dylib");
                    if (sslLib == 0 || cryptoLib == 0)
                    {
                        s_loadError = "OpenSSL 3 (libssl.3.dylib / libcrypto.3.dylib) was not found. Install OpenSSL 3 (e.g. 'brew install openssl@3') or set OPENSSL_LIB_DIR.";
                        s_state = -1;
                        throw new PlatformNotSupportedException(s_loadError);
                    }
#else
                    nint sslLib = OpenLinuxLib("libssl.so.3", "libssl.so.1.1", "libssl.so");
                    nint cryptoLib = OpenLinuxLib("libcrypto.so.3", "libcrypto.so.1.1", "libcrypto.so");
                    if (sslLib == 0 || cryptoLib == 0)
                    {
                        s_loadError = "OpenSSL (libssl.so.3 / libcrypto.so.3) was not found. Install libssl3 or set OPENSSL_LIB_DIR.";
                        s_state = -1;
                        throw new PlatformNotSupportedException(s_loadError);
                    }
#endif

                    s_tlsClientMethod = Sym(sslLib, "TLS_client_method");
                    s_sslCtxNew = Sym(sslLib, "SSL_CTX_new");
                    s_sslCtxFree = Sym(sslLib, "SSL_CTX_free");
                    s_sslCtxCtrl = Sym(sslLib, "SSL_CTX_ctrl");
                    s_sslCtxSetDefaultVerifyPaths = Sym(sslLib, "SSL_CTX_set_default_verify_paths");
                    s_sslNew = Sym(sslLib, "SSL_new");
                    s_sslFree = Sym(sslLib, "SSL_free");
                    s_sslSetBio = Sym(sslLib, "SSL_set_bio");
                    s_sslSetConnectState = Sym(sslLib, "SSL_set_connect_state");
                    s_sslCtrl = Sym(sslLib, "SSL_ctrl");
                    s_sslSet1Host = Sym(sslLib, "SSL_set1_host");
                    s_sslGet0Param = Sym(sslLib, "SSL_get0_param");
                    s_sslGetVerifyResult = Sym(sslLib, "SSL_get_verify_result");
                    s_sslDoHandshake = Sym(sslLib, "SSL_do_handshake");
                    s_sslRead = Sym(sslLib, "SSL_read");
                    s_sslWrite = Sym(sslLib, "SSL_write");
                    s_sslShutdown = Sym(sslLib, "SSL_shutdown");
                    s_sslGetError = Sym(sslLib, "SSL_get_error");
                    s_sslGetPeerCert = Sym(sslLib, "SSL_get1_peer_certificate");
                    if (s_sslGetPeerCert == 0) s_sslGetPeerCert = Sym(sslLib, "SSL_get_peer_certificate");
                    s_sslGetPeerCertChain = Sym(sslLib, "SSL_get_peer_cert_chain");

                    s_bioSMem = Sym(cryptoLib, "BIO_s_mem");
                    s_bioNew = Sym(cryptoLib, "BIO_new");
                    s_bioRead = Sym(cryptoLib, "BIO_read");
                    s_bioWrite = Sym(cryptoLib, "BIO_write");
                    s_bioCtrl = Sym(cryptoLib, "BIO_ctrl");
                    s_i2dX509 = Sym(cryptoLib, "i2d_X509");
                    s_x509Free = Sym(cryptoLib, "X509_free");
                    s_x509VerifyParamSet1IpAsc = Sym(cryptoLib, "X509_VERIFY_PARAM_set1_ip_asc");
                    s_skNum = Sym(cryptoLib, "OPENSSL_sk_num");
                    s_skValue = Sym(cryptoLib, "OPENSSL_sk_value");
                    s_errGetError = Sym(cryptoLib, "ERR_get_error");

                    if (s_tlsClientMethod == 0 || s_sslCtxNew == 0 || s_sslNew == 0 || s_sslSetBio == 0
                        || s_sslDoHandshake == 0 || s_sslRead == 0 || s_sslWrite == 0 || s_bioSMem == 0 || s_bioNew == 0)
                    {
                        s_loadError = "Loaded OpenSSL libraries are missing required TLS symbols.";
                        s_state = -1;
                        throw new PlatformNotSupportedException(s_loadError);
                    }
                    s_state = 1;
                }
                finally
                {
                    fixed (int* lk = &s_lock) NativeCore.LibSystem.ReleaseLock(lk);
                }
            }

#if MACOS
            static nint OpenDylib(string fileName)
            {
                int mode = NativeCore.LibSystem.RTLD_LAZY | NativeCore.LibSystem.RTLD_LOCAL;
                string? envDir = Environment.GetEnvironmentVariable("OPENSSL_LIB_DIR");
                if (!string.IsNullOrEmpty(envDir))
                {
                    nint h = TryDlOpen(Path.Combine(envDir, fileName), mode);
                    if (h != 0) return h;
                }
                nint hArm = TryDlOpen("/opt/homebrew/opt/openssl@3/lib/" + fileName, mode);
                if (hArm != 0) return hArm;
                nint hX64 = TryDlOpen("/usr/local/opt/openssl@3/lib/" + fileName, mode);
                if (hX64 != 0) return hX64;
                nint hRpath = TryDlOpen("@rpath/" + fileName, mode);
                if (hRpath != 0) return hRpath;
                return TryDlOpen(fileName, mode);
            }
#else
            static nint OpenLinuxLib(string primary, string fallback1, string fallback2)
            {
                int mode = NativeCore.LibSystem.RTLD_LAZY | NativeCore.LibSystem.RTLD_LOCAL;
                string? envDir = Environment.GetEnvironmentVariable("OPENSSL_LIB_DIR");
                if (!string.IsNullOrEmpty(envDir))
                {
                    nint h = TryDlOpen(Path.Combine(envDir, primary), mode);
                    if (h != 0) return h;
                    h = TryDlOpen(Path.Combine(envDir, fallback1), mode);
                    if (h != 0) return h;
                    h = TryDlOpen(Path.Combine(envDir, fallback2), mode);
                    if (h != 0) return h;
                }
                nint lib = TryDlOpen(primary, mode);
                if (lib != 0) return lib;
                lib = TryDlOpen(fallback1, mode);
                if (lib != 0) return lib;
                return TryDlOpen(fallback2, mode);
            }
#endif

            static nint TryDlOpen(string path, int mode)
            {
                byte[] utf8 = NativeCore.LibSystem.ToUtf8(path);
                fixed (byte* p = utf8) return NativeCore.LibSystem.DlOpen(p, mode);
            }

            static nint Sym(nint lib, string name)
            {
                byte[] utf8 = NativeCore.LibSystem.ToUtf8(name);
                fixed (byte* p = utf8) return NativeCore.LibSystem.DlSym(lib, p);
            }

            public static nint TLS_client_method() => ((delegate* unmanaged<nint>)s_tlsClientMethod)();
            public static nint SSL_CTX_new(nint method) => ((delegate* unmanaged<nint, nint>)s_sslCtxNew)(method);
            public static void SSL_CTX_free(nint ctx) => ((delegate* unmanaged<nint, void>)s_sslCtxFree)(ctx);
            public static long SSL_CTX_ctrl(nint ctx, int cmd, long larg, void* parg) => ((delegate* unmanaged<nint, int, long, void*, long>)s_sslCtxCtrl)(ctx, cmd, larg, parg);
            public static int SSL_CTX_set_default_verify_paths(nint ctx) => s_sslCtxSetDefaultVerifyPaths == 0 ? 0 : ((delegate* unmanaged<nint, int>)s_sslCtxSetDefaultVerifyPaths)(ctx);
            public static nint SSL_new(nint ctx) => ((delegate* unmanaged<nint, nint>)s_sslNew)(ctx);
            public static void SSL_free(nint ssl) => ((delegate* unmanaged<nint, void>)s_sslFree)(ssl);
            public static void SSL_set_bio(nint ssl, nint rbio, nint wbio) => ((delegate* unmanaged<nint, nint, nint, void>)s_sslSetBio)(ssl, rbio, wbio);
            public static void SSL_set_connect_state(nint ssl) => ((delegate* unmanaged<nint, void>)s_sslSetConnectState)(ssl);
            public static long SSL_ctrl(nint ssl, int cmd, long larg, void* parg) => ((delegate* unmanaged<nint, int, long, void*, long>)s_sslCtrl)(ssl, cmd, larg, parg);
            public static int SSL_set1_host(nint ssl, byte* host) => s_sslSet1Host == 0 ? 0 : ((delegate* unmanaged<nint, byte*, int>)s_sslSet1Host)(ssl, host);
            public static nint SSL_get0_param(nint ssl) => s_sslGet0Param == 0 ? 0 : ((delegate* unmanaged<nint, nint>)s_sslGet0Param)(ssl);
            public static long SSL_get_verify_result(nint ssl) => s_sslGetVerifyResult == 0 ? -1 : ((delegate* unmanaged<nint, long>)s_sslGetVerifyResult)(ssl);
            public static int SSL_do_handshake(nint ssl) => ((delegate* unmanaged<nint, int>)s_sslDoHandshake)(ssl);
            public static int SSL_read(nint ssl, void* buf, int num) => ((delegate* unmanaged<nint, void*, int, int>)s_sslRead)(ssl, buf, num);
            public static int SSL_write(nint ssl, void* buf, int num) => ((delegate* unmanaged<nint, void*, int, int>)s_sslWrite)(ssl, buf, num);
            public static int SSL_shutdown(nint ssl) => ((delegate* unmanaged<nint, int>)s_sslShutdown)(ssl);
            public static int SSL_get_error(nint ssl, int ret) => ((delegate* unmanaged<nint, int, int>)s_sslGetError)(ssl, ret);
            public static nint SSL_get1_peer_certificate(nint ssl) => s_sslGetPeerCert == 0 ? 0 : ((delegate* unmanaged<nint, nint>)s_sslGetPeerCert)(ssl);
            public static nint SSL_get_peer_cert_chain(nint ssl) => s_sslGetPeerCertChain == 0 ? 0 : ((delegate* unmanaged<nint, nint>)s_sslGetPeerCertChain)(ssl);

            public static nint BIO_s_mem() => ((delegate* unmanaged<nint>)s_bioSMem)();
            public static nint BIO_new(nint type) => ((delegate* unmanaged<nint, nint>)s_bioNew)(type);
            public static int BIO_read(nint b, void* data, int dlen) => ((delegate* unmanaged<nint, void*, int, int>)s_bioRead)(b, data, dlen);
            public static int BIO_write(nint b, void* data, int dlen) => ((delegate* unmanaged<nint, void*, int, int>)s_bioWrite)(b, data, dlen);
            public static long BIO_ctrl(nint bp, int cmd, long larg, void* parg) => ((delegate* unmanaged<nint, int, long, void*, long>)s_bioCtrl)(bp, cmd, larg, parg);
            public static int i2d_X509(nint x509, byte** ppout) => s_i2dX509 == 0 ? -1 : ((delegate* unmanaged<nint, byte**, int>)s_i2dX509)(x509, ppout);
            public static void X509_free(nint x509) { if (s_x509Free != 0 && x509 != 0) ((delegate* unmanaged<nint, void>)s_x509Free)(x509); }
            public static int X509_VERIFY_PARAM_set1_ip_asc(nint param, byte* ipasc) => s_x509VerifyParamSet1IpAsc == 0 || param == 0 ? 0 : ((delegate* unmanaged<nint, byte*, int>)s_x509VerifyParamSet1IpAsc)(param, ipasc);
            public static int OPENSSL_sk_num(nint sk) => s_skNum == 0 || sk == 0 ? 0 : ((delegate* unmanaged<nint, int>)s_skNum)(sk);
            public static nint OPENSSL_sk_value(nint sk, int i) => s_skValue == 0 || sk == 0 ? 0 : ((delegate* unmanaged<nint, int, nint>)s_skValue)(sk, i);
            public static ulong ERR_get_error() => s_errGetError == 0 ? 0 : ((delegate* unmanaged<ulong>)s_errGetError)();
        }

        readonly Stream _innerStream;
        readonly bool _leaveInnerStreamOpen;
        readonly RemoteCertificateValidationCallback? _defaultValidationCallback;

        nint _sslCtx;
        nint _ssl;
        nint _rbio;
        nint _wbio;
        bool _authenticated;
        bool _eof;
        bool _disposed;

        byte[] _ioBuffer = new byte[16384];
        X509Certificate? _remoteCertificate;

        public SslStream(Stream innerStream) : this(innerStream, false, null) { }

        public SslStream(Stream innerStream, bool leaveInnerStreamOpen) : this(innerStream, leaveInnerStreamOpen, null) { }

        public SslStream(Stream innerStream, bool leaveInnerStreamOpen, RemoteCertificateValidationCallback? userCertificateValidationCallback)
        {
            if (innerStream == null) throw new ArgumentNullException(nameof(innerStream));
            _innerStream = innerStream;
            _leaveInnerStreamOpen = leaveInnerStreamOpen;
            _defaultValidationCallback = userCertificateValidationCallback;
        }

        ~SslStream()
        {
            ReleaseHandles();
            if (_remoteCertificate != null) Object.Free(_remoteCertificate);
        }

        public bool IsAuthenticated => _authenticated;
        public X509Certificate? RemoteCertificate => _remoteCertificate;
        public override bool CanRead => !_disposed && _innerStream.CanRead;
        public override bool CanWrite => !_disposed && _innerStream.CanWrite;
        public override bool CanSeek => false;
        public override bool CanTimeout => _innerStream.CanTimeout;

        public override int ReadTimeout
        {
            get => _innerStream.ReadTimeout;
            set => _innerStream.ReadTimeout = value;
        }

        public override int WriteTimeout
        {
            get => _innerStream.WriteTimeout;
            set => _innerStream.WriteTimeout = value;
        }

        public override long Length => throw new NotSupportedException("This stream does not support seek operations.");
        public override long Position
        {
            get => throw new NotSupportedException("This stream does not support seek operations.");
            set => throw new NotSupportedException("This stream does not support seek operations.");
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This stream does not support seek operations.");
        public override void SetLength(long value) => throw new NotSupportedException("This stream does not support seek operations.");
        public override void Flush() => _innerStream.Flush();

        public void AuthenticateAsClient(string targetHost)
        {
            var opts = new SslClientAuthenticationOptions
            {
                TargetHost = targetHost,
                RemoteCertificateValidationCallback = _defaultValidationCallback,
            };
            try { AuthenticateAsClient(opts); }
            finally { Object.Free(opts); }
        }

        public void AuthenticateAsClient(SslClientAuthenticationOptions clientAuthenticationOptions)
        {
            if (clientAuthenticationOptions == null) throw new ArgumentNullException(nameof(clientAuthenticationOptions));
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (_authenticated) throw new InvalidOperationException("This stream is already authenticated.");

            OpenSsl3.EnsureLoaded();
            string targetHost = clientAuthenticationOptions.TargetHost ?? "";
            var callback = clientAuthenticationOptions.RemoteCertificateValidationCallback ?? _defaultValidationCallback;

            try
            {
                nint method = OpenSsl3.TLS_client_method();
                _sslCtx = OpenSsl3.SSL_CTX_new(method);
                if (_sslCtx == 0) throw new AuthenticationException("OpenSSL SSL_CTX_new failed.");
#if LINUX
                OpenSsl3.SSL_CTX_set_default_verify_paths(_sslCtx);
#endif

                ConfigureProtocols(_sslCtx, clientAuthenticationOptions.EnabledSslProtocols);

                _ssl = OpenSsl3.SSL_new(_sslCtx);
                if (_ssl == 0) throw new AuthenticationException("OpenSSL SSL_new failed.");

                _rbio = OpenSsl3.BIO_new(OpenSsl3.BIO_s_mem());
                _wbio = OpenSsl3.BIO_new(OpenSsl3.BIO_s_mem());
                if (_rbio == 0 || _wbio == 0) throw new AuthenticationException("OpenSSL BIO_new(BIO_s_mem) failed.");
                OpenSsl3.SSL_set_bio(_ssl, _rbio, _wbio);

                if (targetHost.Length > 0)
                {
                    byte[] hostUtf8 = NativeCore.LibSystem.ToUtf8(targetHost);
                    fixed (byte* pHost = hostUtf8)
                    {
                        bool isIp = System.Net.IPAddress.TryParse(targetHost, out _);
                        if (!isIp)
                            OpenSsl3.SSL_ctrl(_ssl, OpenSsl3.SSL_CTRL_SET_TLSEXT_HOSTNAME, OpenSsl3.TLSEXT_NAMETYPE_host_name, pHost);
#if LINUX
                        if (isIp)
                        {
                            nint param = OpenSsl3.SSL_get0_param(_ssl);
                            OpenSsl3.X509_VERIFY_PARAM_set1_ip_asc(param, pHost);
                        }
                        else
                        {
                            OpenSsl3.SSL_set1_host(_ssl, pHost);
                        }
#endif
                    }
                }
                OpenSsl3.SSL_set_connect_state(_ssl);

                RunHandshake();
                ValidateServerCertificate(targetHost, callback);
                _authenticated = true;
            }
            catch
            {
                ReleaseHandles();
                throw;
            }
        }

        static void ConfigureProtocols(nint ctx, SslProtocols protocols)
        {
            if (protocols == SslProtocols.None)
            {
                OpenSsl3.SSL_CTX_ctrl(ctx, OpenSsl3.SSL_CTRL_SET_MIN_PROTO_VERSION, OpenSsl3.TLS1_2_VERSION, null);
                return;
            }
            bool allow12 = (protocols & SslProtocols.Tls12) != 0;
            bool allow13 = (protocols & SslProtocols.Tls13) != 0;
            if (allow12 && allow13)
            {
                OpenSsl3.SSL_CTX_ctrl(ctx, OpenSsl3.SSL_CTRL_SET_MIN_PROTO_VERSION, OpenSsl3.TLS1_2_VERSION, null);
                OpenSsl3.SSL_CTX_ctrl(ctx, OpenSsl3.SSL_CTRL_SET_MAX_PROTO_VERSION, OpenSsl3.TLS1_3_VERSION, null);
            }
            else if (allow13)
            {
                OpenSsl3.SSL_CTX_ctrl(ctx, OpenSsl3.SSL_CTRL_SET_MIN_PROTO_VERSION, OpenSsl3.TLS1_3_VERSION, null);
                OpenSsl3.SSL_CTX_ctrl(ctx, OpenSsl3.SSL_CTRL_SET_MAX_PROTO_VERSION, OpenSsl3.TLS1_3_VERSION, null);
            }
            else if (allow12)
            {
                OpenSsl3.SSL_CTX_ctrl(ctx, OpenSsl3.SSL_CTRL_SET_MIN_PROTO_VERSION, OpenSsl3.TLS1_2_VERSION, null);
                OpenSsl3.SSL_CTX_ctrl(ctx, OpenSsl3.SSL_CTRL_SET_MAX_PROTO_VERSION, OpenSsl3.TLS1_2_VERSION, null);
            }
        }

        void FlushWriteBio()
        {
            if (_wbio == 0) return;
            while (OpenSsl3.BIO_ctrl(_wbio, OpenSsl3.BIO_CTRL_PENDING, 0, null) > 0)
            {
                int n;
                fixed (byte* p = _ioBuffer) n = OpenSsl3.BIO_read(_wbio, p, _ioBuffer.Length);
                if (n <= 0) break;
                _innerStream.Write(_ioBuffer, 0, n);
                _innerStream.Flush();
            }
        }

        bool FeedReadBio()
        {
            int n = _innerStream.Read(_ioBuffer, 0, _ioBuffer.Length);
            if (n <= 0) return false;
            fixed (byte* p = _ioBuffer)
            {
                int written = OpenSsl3.BIO_write(_rbio, p, n);
                if (written <= 0) throw new IOException("OpenSSL BIO_write failed.");
            }
            return true;
        }

        void RunHandshake()
        {
            while (true)
            {
                int ret = OpenSsl3.SSL_do_handshake(_ssl);
                FlushWriteBio();
                if (ret == 1) return;
                int err = OpenSsl3.SSL_get_error(_ssl, ret);
                if (err == OpenSsl3.SSL_ERROR_WANT_READ)
                {
                    if (!FeedReadBio())
                        throw new IOException("The remote party closed the TLS connection unexpectedly.");
                    continue;
                }
                if (err == OpenSsl3.SSL_ERROR_WANT_WRITE) continue;
                ulong code = OpenSsl3.ERR_get_error();
                throw new AuthenticationException("OpenSSL TLS handshake failed (err=" + err + ", code=0x" + code.ToString("x") + ").");
            }
        }

        static byte[]? SerializeX509Der(nint x509)
        {
            if (x509 == 0) return null;
            int len = OpenSsl3.i2d_X509(x509, null);
            if (len <= 0) return null;
            var der = new byte[len];
            fixed (byte* p = der)
            {
                byte* cursor = p;
                int written = OpenSsl3.i2d_X509(x509, &cursor);
                if (written <= 0) return null;
            }
            return der;
        }

        void ValidateServerCertificate(string targetHost, RemoteCertificateValidationCallback? callback)
        {
            SslPolicyErrors errors = SslPolicyErrors.None;
            X509Certificate? cert = null;

            nint peer = OpenSsl3.SSL_get1_peer_certificate(_ssl);
            if (peer == 0)
            {
                errors = SslPolicyErrors.RemoteCertificateNotAvailable;
            }
            else
            {
                try
                {
                    byte[]? leafDer = SerializeX509Der(peer);
                    if (leafDer == null)
                    {
                        errors = SslPolicyErrors.RemoteCertificateNotAvailable;
                    }
                    else
                    {
                        cert = new X509Certificate(leafDer);
                        _remoteCertificate = cert;

#if MACOS
                        nint chainSk = OpenSsl3.SSL_get_peer_cert_chain(_ssl);
                        int chainCount = OpenSsl3.OPENSSL_sk_num(chainSk);
                        var derList = new System.Collections.Generic.List<byte[]>();
                        derList.Add(leafDer);
                        for (int i = 0; i < chainCount; i++)
                        {
                            nint elem = OpenSsl3.OPENSSL_sk_value(chainSk, i);
                            if (elem == 0) continue;
                            byte[]? d = SerializeX509Der(elem);
                            if (d == null) continue;
                            if (i == 0 && d.Length == leafDer.Length)
                            {
                                bool same = true;
                                for (int k = 0; k < d.Length; k++) if (d[k] != leafDer[k]) { same = false; break; }
                                if (same) continue;
                            }
                            derList.Add(d);
                        }
                        errors = NativeCore.LibSecurity.VerifyPeerCertificateChain(derList.ToArray(), targetHost);
#else
                        long verify = OpenSsl3.SSL_get_verify_result(_ssl);
                        if (verify == OpenSsl3.X509_V_OK)
                            errors = SslPolicyErrors.None;
                        else if (verify == OpenSsl3.X509_V_ERR_HOSTNAME_MISMATCH || verify == OpenSsl3.X509_V_ERR_IP_ADDRESS_MISMATCH)
                            errors = SslPolicyErrors.RemoteCertificateNameMismatch;
                        else
                            errors = SslPolicyErrors.RemoteCertificateChainErrors;
#endif
                    }
                }
                finally
                {
                    OpenSsl3.X509_free(peer);
                }
            }

            if (callback != null)
            {
                if (!callback(this, cert, null, errors))
                    throw new AuthenticationException("The remote certificate is invalid according to the validation procedure.");
            }
            else if (errors != SslPolicyErrors.None)
            {
                throw new AuthenticationException("The remote certificate is invalid (" + errors + ").");
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            return Read(new Span<byte>(buffer, offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (!_authenticated) throw new InvalidOperationException("This operation is only allowed on an authenticated SslStream.");
            if (buffer.Length == 0 || _eof) return 0;

            while (true)
            {
                int ret;
                fixed (byte* p = buffer) ret = OpenSsl3.SSL_read(_ssl, p, buffer.Length);
                FlushWriteBio();
                if (ret > 0) return ret;

                int err = OpenSsl3.SSL_get_error(_ssl, ret);
                if (err == OpenSsl3.SSL_ERROR_ZERO_RETURN)
                {
                    _eof = true;
                    return 0;
                }
                if (err == OpenSsl3.SSL_ERROR_WANT_READ)
                {
                    if (!FeedReadBio())
                    {
                        _eof = true;
                        return 0;
                    }
                    continue;
                }
                if (err == OpenSsl3.SSL_ERROR_WANT_WRITE) continue;
                throw new IOException("OpenSSL SSL_read failed (err=" + err + ").");
            }
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            Write(new ReadOnlySpan<byte>(buffer, offset, count));
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (!_authenticated) throw new InvalidOperationException("This operation is only allowed on an authenticated SslStream.");
            if (buffer.Length == 0) return;

            int sent = 0;
            while (sent < buffer.Length)
            {
                int ret;
                fixed (byte* p = buffer) ret = OpenSsl3.SSL_write(_ssl, p + sent, buffer.Length - sent);
                FlushWriteBio();
                if (ret > 0)
                {
                    sent += ret;
                    continue;
                }
                int err = OpenSsl3.SSL_get_error(_ssl, ret);
                if (err == OpenSsl3.SSL_ERROR_WANT_WRITE) continue;
                if (err == OpenSsl3.SSL_ERROR_WANT_READ)
                {
                    if (!FeedReadBio()) throw new IOException("The remote party closed the TLS connection unexpectedly.");
                    continue;
                }
                throw new IOException("OpenSSL SSL_write failed (err=" + err + ").");
            }
        }

        void ReleaseHandles()
        {
            if (_ssl != 0)
            {
                if (_authenticated)
                {
                    try
                    {
                        OpenSsl3.SSL_shutdown(_ssl);
                        FlushWriteBio();
                    }
                    catch { }
                }
                OpenSsl3.SSL_free(_ssl);
                _ssl = 0;
                _rbio = 0;
                _wbio = 0;
            }
            if (_sslCtx != 0)
            {
                OpenSsl3.SSL_CTX_free(_sslCtx);
                _sslCtx = 0;
            }
            _authenticated = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseHandles();
            if (!_leaveInnerStreamOpen) _innerStream.Dispose();
            base.Dispose(disposing);
        }
#else
        const uint SECPKG_CRED_OUTBOUND = 2;
        const uint SECURITY_NATIVE_DREP = 0x10;
        const uint ISC_REQ_REPLAY_DETECT = 0x00000004;
        const uint ISC_REQ_SEQUENCE_DETECT = 0x00000008;
        const uint ISC_REQ_CONFIDENTIALITY = 0x00000010;
        const uint ISC_REQ_ALLOCATE_MEMORY = 0x00000100;
        const uint ISC_REQ_STREAM = 0x00008000;
        const uint ISC_REQ_MANUAL_CRED_VALIDATION = 0x00080000;

        const uint SECBUFFER_EMPTY = 0;
        const uint SECBUFFER_DATA = 1;
        const uint SECBUFFER_TOKEN = 2;
        const uint SECBUFFER_EXTRA = 5;
        const uint SECBUFFER_STREAM_TRAILER = 6;
        const uint SECBUFFER_STREAM_HEADER = 7;

        const int SEC_E_OK = 0;
        const int SEC_I_CONTINUE_NEEDED = 0x00090312;
        const int SEC_I_CONTEXT_EXPIRED = 0x00090317;
        const int SEC_I_RENEGOTIATE = 0x00090321;
        const int SEC_E_INCOMPLETE_MESSAGE = unchecked((int)0x80090318);

        const uint SECPKG_ATTR_STREAM_SIZES = 4;
        const uint SECPKG_ATTR_REMOTE_CERT_CONTEXT = 83;
        const uint SP_PROT_TLS1_2_CLIENT = 0x00000800;
        const uint SP_PROT_TLS1_3_CLIENT = 0x00002000;
        const uint SCH_CRED_MANUAL_CRED_VALIDATION = 0x00000008;
        const uint SCH_CRED_NO_DEFAULT_CREDS = 0x00000010;
        const uint SCH_USE_STRONG_CRYPTO = 0x00400000;
        const uint CERT_E_CN_NO_MATCH = 0x800B010Fu;

#if X86
        const int SecBufSize = 12;
#else
        const int SecBufSize = 16;
#endif

        readonly Stream _innerStream;
        readonly bool _leaveInnerStreamOpen;
        readonly RemoteCertificateValidationCallback? _defaultValidationCallback;

        nint _credLo, _credHi;
        bool _hasCred;
        nint _ctxLo, _ctxHi;
        bool _hasCtx;
        bool _authenticated;
        bool _eof;
        bool _disposed;

        int _headerSize;
        int _trailerSize;
        int _maxMessageSize;

        byte[] _encBuffer = new byte[32768];
        int _encCount;

        byte[] _decBuffer = Array.Empty<byte>();
        int _decOffset;
        int _decCount;

        X509Certificate? _remoteCertificate;

        public SslStream(Stream innerStream) : this(innerStream, false, null) { }

        public SslStream(Stream innerStream, bool leaveInnerStreamOpen) : this(innerStream, leaveInnerStreamOpen, null) { }

        public SslStream(Stream innerStream, bool leaveInnerStreamOpen, RemoteCertificateValidationCallback? userCertificateValidationCallback)
        {
            if (innerStream == null) throw new ArgumentNullException(nameof(innerStream));
            _innerStream = innerStream;
            _leaveInnerStreamOpen = leaveInnerStreamOpen;
            _defaultValidationCallback = userCertificateValidationCallback;
        }

        ~SslStream()
        {
            ReleaseHandles();
            if (_remoteCertificate != null) Object.Free(_remoteCertificate);
        }

        public bool IsAuthenticated => _authenticated;
        public X509Certificate? RemoteCertificate => _remoteCertificate;
        public override bool CanRead => !_disposed && _innerStream.CanRead;
        public override bool CanWrite => !_disposed && _innerStream.CanWrite;
        public override bool CanSeek => false;
        public override bool CanTimeout => _innerStream.CanTimeout;

        public override int ReadTimeout
        {
            get => _innerStream.ReadTimeout;
            set => _innerStream.ReadTimeout = value;
        }

        public override int WriteTimeout
        {
            get => _innerStream.WriteTimeout;
            set => _innerStream.WriteTimeout = value;
        }

        public override long Length => throw new NotSupportedException("This stream does not support seek operations.");
        public override long Position
        {
            get => throw new NotSupportedException("This stream does not support seek operations.");
            set => throw new NotSupportedException("This stream does not support seek operations.");
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This stream does not support seek operations.");
        public override void SetLength(long value) => throw new NotSupportedException("This stream does not support seek operations.");
        public override void Flush() => _innerStream.Flush();

        public void AuthenticateAsClient(string targetHost)
        {
            var opts = new SslClientAuthenticationOptions
            {
                TargetHost = targetHost,
                RemoteCertificateValidationCallback = _defaultValidationCallback,
            };
            try { AuthenticateAsClient(opts); }
            finally { Object.Free(opts); }
        }

        public void AuthenticateAsClient(SslClientAuthenticationOptions clientAuthenticationOptions)
        {
            if (clientAuthenticationOptions == null) throw new ArgumentNullException(nameof(clientAuthenticationOptions));
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (_authenticated) throw new InvalidOperationException("This stream is already authenticated.");

            string targetHost = clientAuthenticationOptions.TargetHost ?? "";
            var callback = clientAuthenticationOptions.RemoteCertificateValidationCallback ?? _defaultValidationCallback;

            AcquireClientCredentials(clientAuthenticationOptions.EnabledSslProtocols);
            try
            {
                RunHandshake(targetHost);
                ValidateServerCertificate(targetHost, callback);
                QueryStreamSizes();
                _authenticated = true;
            }
            catch
            {
                ReleaseHandles();
                throw;
            }
        }

        void AcquireClientCredentials(SslProtocols protocols)
        {
#if X86
            const int schannelCredSize = 56;
            const int protOffset = 32;
            const int flagsOffset = 48;
#else
            const int schannelCredSize = 80;
            const int protOffset = 56;
            const int flagsOffset = 72;
#endif
            byte* credData = stackalloc byte[schannelCredSize];
            for (int i = 0; i < schannelCredSize; i++) credData[i] = 0;
            *(uint*)(credData + 0) = 4; // SCHANNEL_CRED_VERSION
            uint prot = 0;
            if ((protocols & SslProtocols.Tls12) != 0) prot |= SP_PROT_TLS1_2_CLIENT;
            if ((protocols & SslProtocols.Tls13) != 0) prot |= SP_PROT_TLS1_3_CLIENT;
            *(uint*)(credData + protOffset) = prot;
            *(uint*)(credData + flagsOffset) = SCH_CRED_MANUAL_CRED_VALIDATION | SCH_CRED_NO_DEFAULT_CREDS | SCH_USE_STRONG_CRYPTO;

            nint* cred = stackalloc nint[2];
            long expiry = 0;
            string pkg = "Microsoft Unified Security Protocol Provider";
            int status;
            fixed (char* pPkg = pkg)
            {
                status = NativeCore.Secur32.AcquireCredentialsHandleW(
                    null, pPkg, SECPKG_CRED_OUTBOUND, null, credData, null, null, cred, &expiry);
            }
            if (status != SEC_E_OK)
                throw new AuthenticationException("Schannel AcquireCredentialsHandleW failed (0x" + unchecked((uint)status).ToString("x8") + ").");
            _credLo = cred[0];
            _credHi = cred[1];
            _hasCred = true;
        }

        void RunHandshake(string targetHost)
        {
            const uint reqFlags = ISC_REQ_SEQUENCE_DETECT | ISC_REQ_REPLAY_DETECT | ISC_REQ_CONFIDENTIALITY
                | ISC_REQ_ALLOCATE_MEMORY | ISC_REQ_STREAM | ISC_REQ_MANUAL_CRED_VALIDATION;

            nint* cred = stackalloc nint[2];
            cred[0] = _credLo;
            cred[1] = _credHi;
            nint* ctx = stackalloc nint[2];
            ctx[0] = _ctxLo;
            ctx[1] = _ctxHi;

            bool firstCall = !_hasCtx;
            while (true)
            {
                byte* outBuf = stackalloc byte[SecBufSize];
                *(uint*)(outBuf + 0) = 0;
                *(uint*)(outBuf + 4) = SECBUFFER_TOKEN;
                *(void**)(outBuf + 8) = null;

                byte* outDesc = stackalloc byte[SecBufSize];
                *(uint*)(outDesc + 0) = 0; // SECBUFFER_VERSION
                *(uint*)(outDesc + 4) = 1;
                *(void**)(outDesc + 8) = outBuf;

                byte* inBufs = stackalloc byte[2 * SecBufSize];
                byte* inDesc = stackalloc byte[SecBufSize];
                void* inDescPtr = null;

                uint outAttr = 0;
                long expiry = 0;
                int status;

                fixed (char* pTarget = targetHost)
                fixed (byte* pEnc = _encBuffer)
                {
                    if (!firstCall)
                    {
                        *(uint*)(inBufs + 0) = (uint)_encCount;
                        *(uint*)(inBufs + 4) = SECBUFFER_TOKEN;
                        *(void**)(inBufs + 8) = pEnc;

                        *(uint*)(inBufs + SecBufSize + 0) = 0;
                        *(uint*)(inBufs + SecBufSize + 4) = SECBUFFER_EMPTY;
                        *(void**)(inBufs + SecBufSize + 8) = null;

                        *(uint*)(inDesc + 0) = 0;
                        *(uint*)(inDesc + 4) = 2;
                        *(void**)(inDesc + 8) = inBufs;
                        inDescPtr = inDesc;
                    }

                    status = NativeCore.Secur32.InitializeSecurityContextW(
                        cred,
                        firstCall ? null : ctx,
                        targetHost.Length > 0 ? pTarget : null,
                        reqFlags,
                        0,
                        SECURITY_NATIVE_DREP,
                        inDescPtr,
                        0,
                        ctx,
                        outDesc,
                        &outAttr,
                        &expiry);
                }

                if (firstCall && (status == SEC_I_CONTINUE_NEEDED || status == SEC_E_OK))
                {
                    _ctxLo = ctx[0];
                    _ctxHi = ctx[1];
                    _hasCtx = true;
                    firstCall = false;
                }

                // Send any output handshake token generated by Schannel.
                uint outLen = *(uint*)(outBuf + 0);
                void* outPtr = *(void**)(outBuf + 8);
                if (outPtr != null)
                {
                    try
                    {
                        if (outLen > 0)
                        {
                            var token = new byte[outLen];
                            new ReadOnlySpan<byte>(outPtr, (int)outLen).CopyTo(token);
                            _innerStream.Write(token, 0, token.Length);
                            _innerStream.Flush();
                        }
                    }
                    finally
                    {
                        NativeCore.Secur32.FreeContextBuffer(outPtr);
                    }
                }

                if (status == SEC_E_INCOMPLETE_MESSAGE)
                {
                    ReadMoreEncrypted();
                    continue;
                }

                // Preserve any extra encrypted bytes after the consumed handshake message.
                if (inDescPtr != null)
                {
                    uint extraType = *(uint*)(inBufs + SecBufSize + 4);
                    uint extraLen = *(uint*)(inBufs + SecBufSize + 0);
                    if (extraType == SECBUFFER_EXTRA && extraLen > 0 && (int)extraLen <= _encCount)
                    {
                        int start = _encCount - (int)extraLen;
                        for (int i = 0; i < (int)extraLen; i++) _encBuffer[i] = _encBuffer[start + i];
                        _encCount = (int)extraLen;
                    }
                    else
                    {
                        _encCount = 0;
                    }
                }

                if (status == SEC_E_OK) break;
                if (status == SEC_I_CONTINUE_NEEDED)
                {
                    if (_encCount == 0) ReadMoreEncrypted();
                    continue;
                }
                throw new AuthenticationException("TLS handshake failed (0x" + unchecked((uint)status).ToString("x8") + ").");
            }
        }

        void ValidateServerCertificate(string targetHost, RemoteCertificateValidationCallback? callback)
        {
            nint* ctx = stackalloc nint[2];
            ctx[0] = _ctxLo;
            ctx[1] = _ctxHi;

            nint certCtx = 0;
            int qStatus = NativeCore.Secur32.QueryContextAttributesW(ctx, SECPKG_ATTR_REMOTE_CERT_CONTEXT, &certCtx);
            SslPolicyErrors errors = SslPolicyErrors.None;
            X509Certificate? cert = null;

            if (qStatus != SEC_E_OK || certCtx == 0)
            {
                errors = SslPolicyErrors.RemoteCertificateNotAvailable;
            }
            else
            {
                try
                {
#if X86
                    byte* pRaw = *(byte**)((byte*)certCtx + 4);
                    int cbRaw = (int)(*(uint*)((byte*)certCtx + 8));
#else
                    byte* pRaw = *(byte**)((byte*)certCtx + 8);
                    int cbRaw = (int)(*(uint*)((byte*)certCtx + 16));
#endif
                    var raw = new byte[cbRaw];
                    new ReadOnlySpan<byte>(pRaw, cbRaw).CopyTo(raw);
                    cert = new X509Certificate(raw);
                    _remoteCertificate = cert;
                    errors = VerifyCertificateChain(certCtx, targetHost);
                }
                finally
                {
                    NativeCore.Crypt32.CertFreeCertificateContext(certCtx);
                }
            }

            if (callback != null)
            {
                if (!callback(this, cert, null, errors))
                    throw new AuthenticationException("The remote certificate is invalid according to the validation procedure.");
            }
            else if (errors != SslPolicyErrors.None)
            {
                throw new AuthenticationException("The remote certificate is invalid (" + errors + ").");
            }
        }

        static SslPolicyErrors VerifyCertificateChain(nint certCtx, string targetHost)
        {
#if X86
            const int chainParaSize = 16;
            const int sslParaSize = 16;
            const int serverNameOffset = 12;
            const int policyParaSize = 12;
            const int policyStatusSize = 20;
#else
            const int chainParaSize = 32;
            const int sslParaSize = 24;
            const int serverNameOffset = 16;
            const int policyParaSize = 24;
            const int policyStatusSize = 24;
#endif
            byte* chainPara = stackalloc byte[chainParaSize];
            for (int i = 0; i < chainParaSize; i++) chainPara[i] = 0;
            *(uint*)chainPara = chainParaSize;

            nint chainCtx = 0;
            if (NativeCore.Crypt32.CertGetCertificateChain(0, certCtx, null, 0, chainPara, 0, null, &chainCtx) == 0 || chainCtx == 0)
                return SslPolicyErrors.RemoteCertificateChainErrors;

            try
            {
                byte* sslPara = stackalloc byte[sslParaSize];
                for (int i = 0; i < sslParaSize; i++) sslPara[i] = 0;
                *(uint*)(sslPara + 0) = sslParaSize;
                *(uint*)(sslPara + 4) = 2; // AUTHTYPE_SERVER

                byte* policyPara = stackalloc byte[policyParaSize];
                for (int i = 0; i < policyParaSize; i++) policyPara[i] = 0;
                *(uint*)(policyPara + 0) = policyParaSize;
                *(void**)(policyPara + 8) = sslPara;

                byte* policyStatus = stackalloc byte[policyStatusSize];
                for (int i = 0; i < policyStatusSize; i++) policyStatus[i] = 0;
                *(uint*)(policyStatus + 0) = policyStatusSize;

                fixed (char* pHost = targetHost)
                {
                    *(char**)(sslPara + serverNameOffset) = targetHost.Length > 0 ? pHost : null;
                    if (NativeCore.Crypt32.CertVerifyCertificateChainPolicy((nint)4, chainCtx, policyPara, policyStatus) == 0)
                        return SslPolicyErrors.RemoteCertificateChainErrors;
                }

                uint dwError = *(uint*)(policyStatus + 4);
                if (dwError == 0) return SslPolicyErrors.None;
                if (dwError == CERT_E_CN_NO_MATCH) return SslPolicyErrors.RemoteCertificateNameMismatch;
                return SslPolicyErrors.RemoteCertificateChainErrors;
            }
            finally
            {
                NativeCore.Crypt32.CertFreeCertificateChain(chainCtx);
            }
        }

        void QueryStreamSizes()
        {
            nint* ctx = stackalloc nint[2];
            ctx[0] = _ctxLo;
            ctx[1] = _ctxHi;
            byte* sizes = stackalloc byte[20];
            int status = NativeCore.Secur32.QueryContextAttributesW(ctx, SECPKG_ATTR_STREAM_SIZES, sizes);
            if (status != SEC_E_OK)
                throw new AuthenticationException("QueryContextAttributesW(STREAM_SIZES) failed (0x" + unchecked((uint)status).ToString("x8") + ").");
            _headerSize = (int)(*(uint*)(sizes + 0));
            _trailerSize = (int)(*(uint*)(sizes + 4));
            _maxMessageSize = (int)(*(uint*)(sizes + 8));
            if (_maxMessageSize <= 0) _maxMessageSize = 16384;
        }

        void ReadMoreEncrypted()
        {
            if (_encCount == _encBuffer.Length)
            {
                var bigger = new byte[_encBuffer.Length * 2];
                for (int i = 0; i < _encCount; i++) bigger[i] = _encBuffer[i];
                _encBuffer = bigger;
            }
            int read = _innerStream.Read(_encBuffer, _encCount, _encBuffer.Length - _encCount);
            if (read <= 0) throw new IOException("The remote party closed the TLS connection unexpectedly.");
            _encCount += read;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            return Read(new Span<byte>(buffer, offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (!_authenticated) throw new InvalidOperationException("This operation is only allowed on an authenticated SslStream.");
            if (buffer.Length == 0) return 0;

            while (_decCount == 0)
            {
                if (_eof) return 0;
                if (_encCount == 0)
                {
                    int read = _innerStream.Read(_encBuffer, 0, _encBuffer.Length);
                    if (read <= 0) { _eof = true; return 0; }
                    _encCount = read;
                }
                if (!DecryptNextRecord())
                {
                    if (_eof) return 0;
                }
            }

            int take = buffer.Length < _decCount ? buffer.Length : _decCount;
            new ReadOnlySpan<byte>(_decBuffer, _decOffset, take).CopyTo(buffer);
            _decOffset += take;
            _decCount -= take;
            return take;
        }

        bool DecryptNextRecord()
        {
            nint* ctx = stackalloc nint[2];
            ctx[0] = _ctxLo;
            ctx[1] = _ctxHi;

            byte* bufs = stackalloc byte[4 * SecBufSize];
            byte* desc = stackalloc byte[SecBufSize];
            *(uint*)(desc + 0) = 0;
            *(uint*)(desc + 4) = 4;
            *(void**)(desc + 8) = bufs;

            uint qop = 0;
            int status;
            fixed (byte* pEnc = _encBuffer)
            {
                *(uint*)(bufs + 0) = (uint)_encCount;
                *(uint*)(bufs + 4) = SECBUFFER_DATA;
                *(void**)(bufs + 8) = pEnc;
                for (int i = 1; i < 4; i++)
                {
                    *(uint*)(bufs + i * SecBufSize + 0) = 0;
                    *(uint*)(bufs + i * SecBufSize + 4) = SECBUFFER_EMPTY;
                    *(void**)(bufs + i * SecBufSize + 8) = null;
                }

                status = NativeCore.Secur32.DecryptMessage(ctx, desc, 0, &qop);
                if (status == SEC_E_INCOMPLETE_MESSAGE)
                {
                    ReadMoreEncrypted();
                    return false;
                }
                if (status == SEC_I_CONTEXT_EXPIRED)
                {
                    _encCount = 0;
                    _eof = true;
                    return false;
                }
                if (status != SEC_E_OK && status != SEC_I_RENEGOTIATE)
                {
                    throw new IOException("TLS DecryptMessage failed (0x" + unchecked((uint)status).ToString("x8") + ").");
                }

                int dataOffset = 0, dataLen = 0;
                int extraOffset = 0, extraLen = 0;
                for (int i = 0; i < 4; i++)
                {
                    uint bType = *(uint*)(bufs + i * SecBufSize + 4);
                    uint bLen = *(uint*)(bufs + i * SecBufSize + 0);
                    byte* bPtr = *(byte**)(bufs + i * SecBufSize + 8);
                    if (bType == SECBUFFER_DATA && bLen > 0 && bPtr != null)
                    {
                        dataOffset = (int)(bPtr - pEnc);
                        dataLen = (int)bLen;
                    }
                    else if (bType == SECBUFFER_EXTRA && bLen > 0 && bPtr != null)
                    {
                        extraOffset = (int)(bPtr - pEnc);
                        extraLen = (int)bLen;
                    }
                }

                if (dataLen > 0)
                {
                    if (_decBuffer.Length < dataLen) _decBuffer = new byte[dataLen];
                    for (int i = 0; i < dataLen; i++) _decBuffer[i] = _encBuffer[dataOffset + i];
                    _decOffset = 0;
                    _decCount = dataLen;
                }

                if (extraLen > 0)
                {
                    for (int i = 0; i < extraLen; i++) _encBuffer[i] = _encBuffer[extraOffset + i];
                    _encCount = extraLen;
                }
                else
                {
                    _encCount = 0;
                }
            }

            if (status == SEC_I_RENEGOTIATE)
            {
                RunHandshake("");
            }
            return _decCount > 0;
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0 || offset > buffer.Length) throw new ArgumentOutOfRangeException(nameof(offset));
            if (count < 0 || count > buffer.Length - offset) throw new ArgumentOutOfRangeException(nameof(count));
            Write(new ReadOnlySpan<byte>(buffer, offset, count));
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(SslStream));
            if (!_authenticated) throw new InvalidOperationException("This operation is only allowed on an authenticated SslStream.");
            if (buffer.Length == 0) return;

            nint* ctx = stackalloc nint[2];
            ctx[0] = _ctxLo;
            ctx[1] = _ctxHi;

            int sent = 0;
            while (sent < buffer.Length)
            {
                int chunk = buffer.Length - sent;
                if (chunk > _maxMessageSize) chunk = _maxMessageSize;

                int totalAlloc = _headerSize + chunk + _trailerSize;
                var msg = new byte[totalAlloc];
                buffer.Slice(sent, chunk).CopyTo(new Span<byte>(msg, _headerSize, chunk));

                byte* bufs = stackalloc byte[4 * SecBufSize];
                byte* desc = stackalloc byte[SecBufSize];
                *(uint*)(desc + 0) = 0;
                *(uint*)(desc + 4) = 4;
                *(void**)(desc + 8) = bufs;

                int wireLen;
                fixed (byte* pMsg = msg)
                {
                    *(uint*)(bufs + 0) = (uint)_headerSize;
                    *(uint*)(bufs + 4) = SECBUFFER_STREAM_HEADER;
                    *(void**)(bufs + 8) = pMsg;

                    *(uint*)(bufs + SecBufSize + 0) = (uint)chunk;
                    *(uint*)(bufs + SecBufSize + 4) = SECBUFFER_DATA;
                    *(void**)(bufs + SecBufSize + 8) = pMsg + _headerSize;

                    *(uint*)(bufs + 2 * SecBufSize + 0) = (uint)_trailerSize;
                    *(uint*)(bufs + 2 * SecBufSize + 4) = SECBUFFER_STREAM_TRAILER;
                    *(void**)(bufs + 2 * SecBufSize + 8) = pMsg + _headerSize + chunk;

                    *(uint*)(bufs + 3 * SecBufSize + 0) = 0;
                    *(uint*)(bufs + 3 * SecBufSize + 4) = SECBUFFER_EMPTY;
                    *(void**)(bufs + 3 * SecBufSize + 8) = null;

                    int status = NativeCore.Secur32.EncryptMessage(ctx, 0, desc, 0);
                    if (status != SEC_E_OK)
                        throw new IOException("TLS EncryptMessage failed (0x" + unchecked((uint)status).ToString("x8") + ").");

                    wireLen = (int)(*(uint*)(bufs + 0) + *(uint*)(bufs + SecBufSize) + *(uint*)(bufs + 2 * SecBufSize));
                }

                _innerStream.Write(msg, 0, wireLen);
                sent += chunk;
            }
        }

        void ReleaseHandles()
        {
            if (_hasCtx)
            {
                nint* ctx = stackalloc nint[2];
                ctx[0] = _ctxLo;
                ctx[1] = _ctxHi;
                NativeCore.Secur32.DeleteSecurityContext(ctx);
                _hasCtx = false;
            }
            if (_hasCred)
            {
                nint* cred = stackalloc nint[2];
                cred[0] = _credLo;
                cred[1] = _credHi;
                NativeCore.Secur32.FreeCredentialsHandle(cred);
                _hasCred = false;
            }
            _authenticated = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseHandles();
            if (!_leaveInnerStreamOpen) _innerStream.Dispose();
            base.Dispose(disposing);
        }
#endif
    }
}
