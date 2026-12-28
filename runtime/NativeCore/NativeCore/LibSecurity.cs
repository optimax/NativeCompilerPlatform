// Apple CoreFoundation.framework and Security.framework bindings for macOS X.509 certificate chain validation
// against the macOS System/Keychain trust store (approved Q4(b), Documents/architecture/macos-target-v1-draft.md).
// Compiled only when targeting macOS (#if MACOS); Windows builds are completely unaffected.
#nullable enable
#if MACOS

namespace NativeCore
{
    using System;
    using System.Net.Security;
    using System.Runtime.InteropServices;

    static unsafe class LibCoreFoundation
    {
        const string Lib = "CoreFoundation.framework";

        public const uint kCFStringEncodingUTF8 = 0x08000100u;

        [LibraryImport(Lib, EntryPoint = "CFDataCreate")]
        public static extern nint CFDataCreate(nint allocator, byte* bytes, nint length);

        [LibraryImport(Lib, EntryPoint = "CFStringCreateWithCString")]
        public static extern nint CFStringCreateWithCString(nint allocator, byte* cStr, uint encoding);

        [LibraryImport(Lib, EntryPoint = "CFArrayCreate")]
        public static extern nint CFArrayCreate(nint allocator, void** values, nint numValues, void* callBacks);

        [LibraryImport(Lib, EntryPoint = "CFRelease")]
        public static extern void CFRelease(nint cf);
    }

    static unsafe class LibSecurity
    {
        const string Lib = "Security.framework";

        [LibraryImport(Lib, EntryPoint = "SecCertificateCreateWithData")]
        public static extern nint SecCertificateCreateWithData(nint allocator, nint data);

        [LibraryImport(Lib, EntryPoint = "SecPolicyCreateSSL")]
        public static extern nint SecPolicyCreateSSL(byte server, nint hostname);

        [LibraryImport(Lib, EntryPoint = "SecTrustCreateWithCertificates")]
        public static extern int SecTrustCreateWithCertificates(nint certificates, nint policies, nint* trust);

        [LibraryImport(Lib, EntryPoint = "SecTrustEvaluateWithError")]
        public static extern byte SecTrustEvaluateWithError(nint trust, nint* error);

        /// <summary>
        /// Evaluates a DER-encoded peer certificate chain (leaf first) against the macOS Keychain trust store using
        /// Security.framework (SecTrustEvaluateWithError). Distinguishes hostname mismatch from chain trust failure.
        /// </summary>
        public static SslPolicyErrors VerifyPeerCertificateChain(byte[][] derChain, string targetHost)
        {
            if (derChain == null || derChain.Length == 0)
                return SslPolicyErrors.RemoteCertificateNotAvailable;

            var certs = new nint[derChain.Length];
            int certCount = 0;
            nint cfArray = 0;
            try
            {
                for (int i = 0; i < derChain.Length; i++)
                {
                    byte[] der = derChain[i];
                    if (der == null || der.Length == 0) continue;
                    nint cfData;
                    fixed (byte* p = der) cfData = LibCoreFoundation.CFDataCreate(0, p, der.Length);
                    if (cfData == 0) continue;
                    nint secCert;
                    try { secCert = SecCertificateCreateWithData(0, cfData); }
                    finally { LibCoreFoundation.CFRelease(cfData); }
                    if (secCert != 0) certs[certCount++] = secCert;
                }
                if (certCount == 0) return SslPolicyErrors.RemoteCertificateChainErrors;

                fixed (nint* pCerts = certs)
                    cfArray = LibCoreFoundation.CFArrayCreate(0, (void**)pCerts, certCount, null);
                if (cfArray == 0) return SslPolicyErrors.RemoteCertificateChainErrors;

                if (EvaluateTrust(cfArray, targetHost))
                    return SslPolicyErrors.None;

                // Distinguish hostname mismatch from chain/expiry/untrusted-root failure when targetHost is non-empty.
                if (targetHost.Length > 0 && EvaluateTrust(cfArray, string.Empty))
                    return SslPolicyErrors.RemoteCertificateNameMismatch;

                return SslPolicyErrors.RemoteCertificateChainErrors;
            }
            finally
            {
                if (cfArray != 0) LibCoreFoundation.CFRelease(cfArray);
                for (int i = 0; i < certCount; i++)
                    if (certs[i] != 0) LibCoreFoundation.CFRelease(certs[i]);
            }
        }

        static bool EvaluateTrust(nint cfCertArray, string targetHost)
        {
            nint cfHost = 0;
            nint policy = 0;
            nint trust = 0;
            nint cfError = 0;
            try
            {
                if (targetHost.Length > 0)
                {
                    byte[] hostUtf8 = LibSystem.ToUtf8(targetHost);
                    fixed (byte* pHost = hostUtf8)
                        cfHost = LibCoreFoundation.CFStringCreateWithCString(0, pHost, LibCoreFoundation.kCFStringEncodingUTF8);
                    if (cfHost == 0) return false;
                }
                policy = SecPolicyCreateSSL(1, cfHost);
                if (policy == 0) return false;
                int status = SecTrustCreateWithCertificates(cfCertArray, policy, &trust);
                if (status != 0 || trust == 0) return false;
                return SecTrustEvaluateWithError(trust, &cfError) != 0;
            }
            finally
            {
                if (cfError != 0) LibCoreFoundation.CFRelease(cfError);
                if (trust != 0) LibCoreFoundation.CFRelease(trust);
                if (policy != 0) LibCoreFoundation.CFRelease(policy);
                if (cfHost != 0) LibCoreFoundation.CFRelease(cfHost);
            }
        }
    }
}

#endif
