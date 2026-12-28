// System.Security.Cryptography additions in the native core (WebLingo Phase 2.1): RandomNumberGenerator (Windows
// BCryptGenRandom), HMACSHA1/256/384/512 (RFC 2104 over BlockEngine), Rfc2898DeriveBytes.Pbkdf2 (Windows
// BCryptDeriveKeyPBKDF2), and CryptographicOperations (FixedTimeEquals, ZeroMemory).
#nullable enable

namespace System.Security.Cryptography
{
    using System.Text;

    public abstract class RandomNumberGenerator : IDisposable
    {
        protected RandomNumberGenerator() { }

        public static RandomNumberGenerator Create() => new NativeCore.SystemRng();

        public static unsafe void Fill(Span<byte> data)
        {
            if (data.Length == 0) return;
            fixed (byte* p = data)
            {
#if UNIX
                NativeCore.LibSystem.Arc4RandomBuf(p, (nuint)data.Length);
#else
                NativeCore.Kernel32.RandomBytes(p, data.Length);
#endif
            }
        }

        public static byte[] GetBytes(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Non-negative number required.");
            if (count == 0) return Array.Empty<byte>();
            var bytes = new byte[count];
            Fill(bytes);
            return bytes;
        }

        public abstract void GetBytes(byte[] data);

        public virtual void GetBytes(byte[] data, int offset, int count)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), "Non-negative number required.");
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Non-negative number required.");
            if (count > data.Length - offset) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            if (count > 0) GetBytes(new Span<byte>(data, offset, count));
        }

        public virtual void GetBytes(Span<byte> data) => Fill(data);

        public void Dispose()
        {
            Dispose(true);
        }

        protected virtual void Dispose(bool disposing) { }
    }

    public static class CryptographicOperations
    {
        public static bool FixedTimeEquals(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right)
        {
            if (left.Length != right.Length) return false;
            int diff = 0;
            for (int i = 0; i < left.Length; i++)
            {
                diff |= left[i] ^ right[i];
            }
            return diff == 0;
        }

        public static void ZeroMemory(Span<byte> buffer)
        {
            buffer.Clear();
        }
    }

    public static class HMACSHA1
    {
        public static byte[] HashData(byte[] key, byte[] source)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha1Engine();
            var digest = NativeCore.Hmac.Compute(engine, key, source);
            Object.Free(engine);
            return digest;
        }
    }

    public static class HMACSHA256
    {
        public static byte[] HashData(byte[] key, byte[] source)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha256Engine();
            var digest = NativeCore.Hmac.Compute(engine, key, source);
            Object.Free(engine);
            return digest;
        }
    }

    public static class HMACSHA384
    {
        public static byte[] HashData(byte[] key, byte[] source)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha512Engine(true);
            var digest = NativeCore.Hmac.Compute(engine, key, source);
            Object.Free(engine);
            return digest;
        }
    }

    public static class HMACSHA512
    {
        public static byte[] HashData(byte[] key, byte[] source)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha512Engine(false);
            var digest = NativeCore.Hmac.Compute(engine, key, source);
            Object.Free(engine);
            return digest;
        }
    }

    public static class Rfc2898DeriveBytes
    {
        public static byte[] Pbkdf2(byte[] password, byte[] salt, int iterations, HashAlgorithmName hashAlgorithm, int outputLength)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));
            if (salt == null) throw new ArgumentNullException(nameof(salt));
            return Pbkdf2(new ReadOnlySpan<byte>(password), new ReadOnlySpan<byte>(salt), iterations, hashAlgorithm, outputLength);
        }

        public static byte[] Pbkdf2(string password, byte[] salt, int iterations, HashAlgorithmName hashAlgorithm, int outputLength)
        {
            if (password == null) throw new ArgumentNullException(nameof(password));
            if (salt == null) throw new ArgumentNullException(nameof(salt));
            return Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, hashAlgorithm, outputLength);
        }

        public static byte[] Pbkdf2(ReadOnlySpan<char> password, ReadOnlySpan<byte> salt, int iterations, HashAlgorithmName hashAlgorithm, int outputLength)
        {
            var pwBytes = Encoding.UTF8.GetBytes(password.ToString());
            return Pbkdf2(new ReadOnlySpan<byte>(pwBytes), salt, iterations, hashAlgorithm, outputLength);
        }

        public static unsafe byte[] Pbkdf2(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, HashAlgorithmName hashAlgorithm, int outputLength)
        {
            if (iterations <= 0) throw new ArgumentOutOfRangeException(nameof(iterations), "Positive number required.");
            if (outputLength < 0) throw new ArgumentOutOfRangeException(nameof(outputLength), "Non-negative number required.");
            if (string.IsNullOrEmpty(hashAlgorithm.Name))
                throw new ArgumentException("The hash algorithm name cannot be null or empty.", nameof(hashAlgorithm));
#if MACOS
            uint prf = hashAlgorithm.Name switch
            {
                "SHA1" => NativeCore.LibSystem.kCCPRFHmacAlgSHA1,
                "SHA256" => NativeCore.LibSystem.kCCPRFHmacAlgSHA256,
                "SHA384" => NativeCore.LibSystem.kCCPRFHmacAlgSHA384,
                "SHA512" => NativeCore.LibSystem.kCCPRFHmacAlgSHA512,
                _ => 0u,
            };
            if (prf == 0u)
                throw new CryptographicException("'" + hashAlgorithm.Name + "' is not a known hash algorithm.");
            if (outputLength == 0) return Array.Empty<byte>();

            var output = new byte[outputLength];
            byte dummy = 0;
            fixed (byte* pPw = password)
            fixed (byte* pSalt = salt)
            fixed (byte* pOut = output)
            {
                byte* pwPtr = password.Length == 0 ? &dummy : pPw;
                byte* saltPtr = salt.Length == 0 ? &dummy : pSalt;
                int status = NativeCore.LibSystem.CCKeyDerivationPBKDF(
                    NativeCore.LibSystem.kCCPBKDF2,
                    pwPtr,
                    (nuint)password.Length,
                    saltPtr,
                    (nuint)salt.Length,
                    prf,
                    (uint)iterations,
                    pOut,
                    (nuint)outputLength);
                if (status != 0)
                    throw new CryptographicException("CCKeyDerivationPBKDF failed (" + status + ").");
            }
            return output;
#elif LINUX
            int hashLen = hashAlgorithm.Name switch
            {
                "SHA1" => 20,
                "SHA256" => 32,
                "SHA384" => 48,
                "SHA512" => 64,
                _ => 0,
            };
            if (hashLen == 0)
                throw new CryptographicException("'" + hashAlgorithm.Name + "' is not a known hash algorithm.");
            if (outputLength == 0) return Array.Empty<byte>();

            var output = new byte[outputLength];
            var saltBlock = new byte[salt.Length + 4];
            for (int i = 0; i < salt.Length; i++) saltBlock[i] = salt[i];
            var u = new byte[hashLen];
            var t = new byte[hashLen];
            int blockCount = (outputLength + hashLen - 1) / hashLen;
            int outOffset = 0;
            for (int block = 1; block <= blockCount; block++)
            {
                saltBlock[salt.Length] = (byte)(block >> 24);
                saltBlock[salt.Length + 1] = (byte)(block >> 16);
                saltBlock[salt.Length + 2] = (byte)(block >> 8);
                saltBlock[salt.Length + 3] = (byte)block;

                var h = ComputeHmac(hashAlgorithm.Name, password, new ReadOnlySpan<byte>(saltBlock));
                for (int i = 0; i < hashLen; i++) { u[i] = h[i]; t[i] = h[i]; }
                for (int iter = 1; iter < iterations; iter++)
                {
                    h = ComputeHmac(hashAlgorithm.Name, password, new ReadOnlySpan<byte>(u));
                    for (int i = 0; i < hashLen; i++) { u[i] = h[i]; t[i] ^= h[i]; }
                }
                int take = outputLength - outOffset;
                if (take > hashLen) take = hashLen;
                for (int i = 0; i < take; i++) output[outOffset + i] = t[i];
                outOffset += take;
            }
            CryptographicOperations.ZeroMemory(new Span<byte>(u));
            CryptographicOperations.ZeroMemory(new Span<byte>(t));
            return output;
#else
            string? algId = hashAlgorithm.Name switch
            {
                "SHA1" => "SHA1",
                "SHA256" => "SHA256",
                "SHA384" => "SHA384",
                "SHA512" => "SHA512",
                _ => null,
            };
            if (algId == null)
                throw new CryptographicException("'" + hashAlgorithm.Name + "' is not a known hash algorithm.");
            if (outputLength == 0) return Array.Empty<byte>();

            nint alg = 0;
            const uint BCRYPT_ALG_HANDLE_HMAC_FLAG = 0x00000008;
            fixed (char* pAlg = algId)
            {
                int openStatus = NativeCore.Bcrypt.BCryptOpenAlgorithmProvider(&alg, pAlg, null, BCRYPT_ALG_HANDLE_HMAC_FLAG);
                if (openStatus != 0) throw new CryptographicException("BCryptOpenAlgorithmProvider failed (0x" + unchecked((uint)openStatus).ToString("x8") + ").");
            }
            try
            {
                var output = new byte[outputLength];
                byte dummy = 0;
                fixed (byte* pPw = password)
                fixed (byte* pSalt = salt)
                fixed (byte* pOut = output)
                {
                    byte* pwPtr = password.Length == 0 ? &dummy : pPw;
                    byte* saltPtr = salt.Length == 0 ? &dummy : pSalt;
                    int status = NativeCore.Bcrypt.BCryptDeriveKeyPBKDF2(
                        alg,
                        pwPtr,
                        (uint)password.Length,
                        saltPtr,
                        (uint)salt.Length,
                        (ulong)iterations,
                        pOut,
                        (uint)outputLength,
                        0);
                    if (status != 0)
                        throw new CryptographicException("BCryptDeriveKeyPBKDF2 failed (0x" + unchecked((uint)status).ToString("x8") + ").");
                }
                return output;
            }
            finally
            {
                NativeCore.Bcrypt.BCryptCloseAlgorithmProvider(alg, 0);
            }
#endif
        }
#if LINUX
        static byte[] ComputeHmac(string algName, ReadOnlySpan<byte> key, ReadOnlySpan<byte> data) => algName switch
        {
            "SHA1" => HMACSHA1.HashData(key, data),
            "SHA256" => HMACSHA256.HashData(key, data),
            "SHA384" => HMACSHA384.HashData(key, data),
            "SHA512" => HMACSHA512.HashData(key, data),
            _ => throw new CryptographicException("'" + algName + "' is not a known hash algorithm."),
        };
#endif
    }
}

namespace NativeCore
{
    using System;
    using System.Security.Cryptography;

    sealed class SystemRng : RandomNumberGenerator
    {
        public override void GetBytes(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Fill(data);
        }
    }

    static class Hmac
    {
        public static byte[] Compute(BlockEngine engine, ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
        {
            int blockSize = engine.BlockSize;
            var keyBlock = new byte[blockSize];
            if (key.Length > blockSize)
            {
                engine.Append(key);
                var hashed = engine.Finish();
                for (int i = 0; i < hashed.Length; i++) keyBlock[i] = hashed[i];
            }
            else
            {
                for (int i = 0; i < key.Length; i++) keyBlock[i] = key[i];
            }

            var pad = new byte[blockSize];
            for (int i = 0; i < blockSize; i++) pad[i] = (byte)(keyBlock[i] ^ 0x36);
            engine.Append(pad, 0, blockSize);
            engine.Append(source);
            var inner = engine.Finish();

            for (int i = 0; i < blockSize; i++) pad[i] = (byte)(keyBlock[i] ^ 0x5c);
            engine.Append(pad, 0, blockSize);
            engine.Append(inner, 0, inner.Length);
            var outer = engine.Finish();

            Array.Clear(keyBlock, 0, keyBlock.Length);
            Array.Clear(pad, 0, pad.Length);
            return outer;
        }
    }
}
