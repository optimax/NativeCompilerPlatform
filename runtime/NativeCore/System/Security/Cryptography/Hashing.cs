// System.Security.Cryptography's hashes in the native core (TO-DO "M6: Binder: Hashing"): HashAlgorithm with SHA1,
// SHA256, SHA384 and SHA512 (FIPS 180-4, their constants those of .NET's digests), IncrementalHash and
// HashAlgorithmName, as Roslyn computes its checksums with them, and SHA256.HashData, as the parser harness hashes each
// file; RSAParameters as the data it is. Each algorithm is an engine of the core's (NativeCore.BlockEngine) that keeps
// the block it has not finished; a hash frees its engine.
#nullable enable

namespace System.Security.Cryptography
{
    using System.IO;
    public readonly struct HashAlgorithmName : IEquatable<HashAlgorithmName>
    {
        readonly string? _name;

        public HashAlgorithmName(string? name) { _name = name; }

        public string? Name => _name;

        public static HashAlgorithmName MD5 => new HashAlgorithmName("MD5");
        public static HashAlgorithmName SHA1 => new HashAlgorithmName("SHA1");
        public static HashAlgorithmName SHA256 => new HashAlgorithmName("SHA256");
        public static HashAlgorithmName SHA384 => new HashAlgorithmName("SHA384");
        public static HashAlgorithmName SHA512 => new HashAlgorithmName("SHA512");

        public bool Equals(HashAlgorithmName other) => _name == other._name;

        public override bool Equals(object? obj) => obj is HashAlgorithmName other && Equals(other);

        public override int GetHashCode() => _name == null ? 0 : _name.GetHashCode();

        public override string ToString() => _name ?? "";

        public static bool operator ==(HashAlgorithmName left, HashAlgorithmName right) => left.Equals(right);

        public static bool operator !=(HashAlgorithmName left, HashAlgorithmName right) => !left.Equals(right);

        /// <summary>The engine of a name, or null for one the core does not have.</summary>
        internal NativeCore.BlockEngine? Engine() => _name switch
        {
            "SHA1" => new NativeCore.Sha1Engine(),
            "SHA256" => new NativeCore.Sha256Engine(),
            "SHA384" => new NativeCore.Sha512Engine(true),
            "SHA512" => new NativeCore.Sha512Engine(false),
            _ => null,
        };
    }

    /// <summary>A hash of bytes over an engine of the core's; ComputeHash gives the digest and starts again.</summary>
    public abstract class HashAlgorithm : IDisposable
    {
        readonly NativeCore.BlockEngine _engine;
        readonly int _hashSize;
        bool _disposed;

        private protected HashAlgorithm(NativeCore.BlockEngine engine, int hashSize)
        {
            _engine = engine;
            _hashSize = hashSize;
        }

        public virtual int HashSize => _hashSize;

        public void Initialize() => _engine.Reset();

        public byte[] ComputeHash(byte[] buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            return ComputeHash(buffer, 0, buffer.Length);
        }

        public byte[] ComputeHash(byte[] buffer, int offset, int count)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), "Non-negative number required.");
            if (count < 0 || count > buffer.Length) throw new ArgumentException("Value was invalid.");
            if (buffer.Length - count < offset) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            if (_disposed) throw new ObjectDisposedException(null);
            _engine.Append(buffer, offset, count);
            return _engine.Finish();
        }

        /// <summary>The digest of what is left of a stream, read in blocks of 4096 bytes.</summary>
        public byte[] ComputeHash(Stream inputStream)
        {
            if (_disposed) throw new ObjectDisposedException(null);
            var buffer = new byte[4096];
            int read;
            while ((read = inputStream.Read(buffer, 0, buffer.Length)) > 0) _engine.Append(buffer, 0, read);
            return _engine.Finish();
        }

        public void Dispose() => _disposed = true;

        public void Clear() => Dispose();

        ~HashAlgorithm()
        {
            Object.Free(_engine);
        }
    }

    public abstract class SHA1 : HashAlgorithm
    {
        private protected SHA1() : base(new NativeCore.Sha1Engine(), 160) { }

        public static SHA1 Create() => new NativeCore.Sha1Hash();

        public static byte[] HashData(byte[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha1Engine();
            engine.Append(source);
            var digest = engine.Finish();
            Object.Free(engine);
            return digest;
        }
    }

    public abstract class SHA256 : HashAlgorithm
    {
        private protected SHA256() : base(new NativeCore.Sha256Engine(), 256) { }

        public static SHA256 Create() => new NativeCore.Sha256Hash();

        /// <summary>The 32-byte digest of the bytes (the parser harness's hash of each file's text).</summary>
        public static byte[] HashData(byte[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha256Engine();
            engine.Append(source);
            var digest = engine.Finish();
            Object.Free(engine);
            return digest;
        }
    }

    public abstract class SHA384 : HashAlgorithm
    {
        private protected SHA384() : base(new NativeCore.Sha512Engine(true), 384) { }

        public static SHA384 Create() => new NativeCore.Sha384Hash();

        public static byte[] HashData(byte[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha512Engine(true);
            engine.Append(source);
            var digest = engine.Finish();
            Object.Free(engine);
            return digest;
        }
    }

    public abstract class SHA512 : HashAlgorithm
    {
        private protected SHA512() : base(new NativeCore.Sha512Engine(false), 512) { }

        public static SHA512 Create() => new NativeCore.Sha512Hash();

        public static byte[] HashData(byte[] source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return HashData(new ReadOnlySpan<byte>(source));
        }

        public static byte[] HashData(ReadOnlySpan<byte> source)
        {
            var engine = new NativeCore.Sha512Engine(false);
            engine.Append(source);
            var digest = engine.Finish();
            Object.Free(engine);
            return digest;
        }
    }

    /// <summary>A hash appended to piece by piece, which GetHashAndReset finishes and starts again.</summary>
    public sealed class IncrementalHash : IDisposable
    {
        readonly NativeCore.BlockEngine _engine;
        readonly HashAlgorithmName _name;
        bool _disposed;

        IncrementalHash(HashAlgorithmName name, NativeCore.BlockEngine engine)
        {
            _name = name;
            _engine = engine;
        }

        public HashAlgorithmName AlgorithmName => _name;

        public static IncrementalHash CreateHash(HashAlgorithmName hashAlgorithm)
        {
            if (string.IsNullOrEmpty(hashAlgorithm.Name)) throw new ArgumentException("The hash algorithm name cannot be null or empty.", nameof(hashAlgorithm));
            var engine = hashAlgorithm.Engine() ?? throw new CryptographicException("'" + hashAlgorithm.Name + "' is not a known hash algorithm.");
            return new IncrementalHash(hashAlgorithm, engine);
        }

        public void AppendData(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            AppendData(data, 0, data.Length);
        }

        public void AppendData(byte[] data, int offset, int count)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), "Non-negative number required.");
            if (count < 0 || count > data.Length) throw new ArgumentOutOfRangeException(nameof(count), "Value was invalid.");
            if (data.Length - count < offset) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
            if (_disposed) throw new ObjectDisposedException(nameof(IncrementalHash));
            _engine.Append(data, offset, count);
        }

        public void AppendData(ReadOnlySpan<byte> data)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(IncrementalHash));
            var bytes = data.ToArray();
            _engine.Append(bytes, 0, bytes.Length);
        }

        public byte[] GetHashAndReset()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(IncrementalHash));
            return _engine.Finish();
        }

        public void Dispose() => _disposed = true;

        ~IncrementalHash()
        {
            Object.Free(_engine);
        }
    }

    public class CryptographicException : SystemException
    {
        public CryptographicException() : base("Error occurred during a cryptographic operation.") { }
        public CryptographicException(string? message) : base(message) { }
        public CryptographicException(string? message, Exception? inner) : base(message, inner) { }
    }

    /// <summary>An RSA key's parameters, as the data Roslyn's CryptoBlobParser reads into them.</summary>
    public struct RSAParameters
    {
        public byte[]? D;
        public byte[]? DP;
        public byte[]? DQ;
        public byte[]? Exponent;
        public byte[]? InverseQ;
        public byte[]? Modulus;
        public byte[]? P;
        public byte[]? Q;
    }
}

namespace NativeCore
{
    using System.IO;
    using System.Security.Cryptography;

    sealed class Sha1Hash : SHA1 { }

    sealed class Sha256Hash : SHA256 { }

    sealed class Sha384Hash : SHA384 { }

    sealed class Sha512Hash : SHA512 { }
}

namespace NativeCore
{
    using System.IO;
    using System;

    /// <summary>
    /// A hash of FIPS 180-4 over blocks of 64 or 128 bytes: the bytes not yet a block kept, then the padding and the
    /// length in bits, big-endian, after the last.
    /// </summary>
    abstract class BlockEngine
    {
        readonly byte[] _block;
        int _filled;
        long _length;

        protected BlockEngine(int blockSize) { _block = new byte[blockSize]; }

        protected abstract void Start();

        protected abstract void Compress(byte[] data, int offset);

        protected abstract byte[] Digest();

        public void Reset()
        {
            _filled = 0;
            _length = 0;
            Start();
        }

        public int BlockSize => _block.Length;

        public void Append(ReadOnlySpan<byte> data)
        {
            int count = data.Length;
            int offset = 0;
            _length += count;
            while (count > 0)
            {
                int take = _block.Length - _filled < count ? _block.Length - _filled : count;
                for (int i = 0; i < take; i++) _block[_filled + i] = data[offset + i];
                _filled += take;
                offset += take;
                count -= take;
                if (_filled == _block.Length)
                {
                    Compress(_block, 0);
                    _filled = 0;
                }
            }
        }

        public void Append(byte[] data, int offset, int count)
        {
            _length += count;
            while (count > 0)
            {
                if (_filled == 0 && count >= _block.Length)
                {
                    Compress(data, offset);
                    offset += _block.Length;
                    count -= _block.Length;
                    continue;
                }
                int take = _block.Length - _filled < count ? _block.Length - _filled : count;
                for (int i = 0; i < take; i++) _block[_filled + i] = data[offset + i];
                _filled += take;
                offset += take;
                count -= take;
                if (_filled == _block.Length)
                {
                    Compress(_block, 0);
                    _filled = 0;
                }
            }
        }

        /// <summary>The digest of all appended, then the engine restarted.</summary>
        public byte[] Finish()
        {
            int lengthBytes = _block.Length / 8;
            _block[_filled++] = 0x80;
            if (_filled > _block.Length - lengthBytes)
            {
                while (_filled < _block.Length) _block[_filled++] = 0;
                Compress(_block, 0);
                _filled = 0;
            }
            while (_filled < _block.Length - 8) _block[_filled++] = 0;
            ulong bits = (ulong)_length << 3;
            for (int i = 7; i >= 0; i--) _block[_filled++] = (byte)(bits >> (8 * i));
            Compress(_block, 0);
            var digest = Digest();
            Reset();
            return digest;
        }

        protected static uint Word(byte[] data, int at) => (uint)data[at] << 24 | (uint)data[at + 1] << 16 | (uint)data[at + 2] << 8 | data[at + 3];

        protected static ulong Long(byte[] data, int at) => (ulong)Word(data, at) << 32 | Word(data, at + 4);

        protected static void Put(byte[] digest, int at, uint value)
        {
            for (int i = 0; i < 4; i++) digest[at + i] = (byte)(value >> (24 - 8 * i));
        }

        protected static void Put(byte[] digest, int at, ulong value)
        {
            Put(digest, at, (uint)(value >> 32));
            Put(digest, at + 4, (uint)value);
        }
    }

    sealed class Sha1Engine : BlockEngine
    {
        readonly uint[] _h = new uint[5];
        readonly uint[] _w = new uint[80];

        public Sha1Engine() : base(64) { Start(); }

        protected override void Start()
        {
            _h[0] = 0x67452301U;
            _h[1] = 0xEFCDAB89U;
            _h[2] = 0x98BADCFEU;
            _h[3] = 0x10325476U;
            _h[4] = 0xC3D2E1F0U;
        }

        static uint Rotl(uint x, int n) => (x << n) | (x >> (32 - n));

        protected override void Compress(byte[] data, int offset)
        {
            var w = _w;
            for (int t = 0; t < 16; t++) w[t] = Word(data, offset + 4 * t);
            for (int t = 16; t < 80; t++) w[t] = Rotl(w[t - 3] ^ w[t - 8] ^ w[t - 14] ^ w[t - 16], 1);
            uint a = _h[0], b = _h[1], c = _h[2], d = _h[3], e = _h[4];
            for (int t = 0; t < 80; t++)
            {
                uint f, k;
                if (t < 20)
                {
                    f = (b & c) | (~b & d);
                    k = 0x5A827999U;
                }
                else if (t < 40)
                {
                    f = b ^ c ^ d;
                    k = 0x6ED9EBA1U;
                }
                else if (t < 60)
                {
                    f = (b & c) | (b & d) | (c & d);
                    k = 0x8F1BBCDCU;
                }
                else
                {
                    f = b ^ c ^ d;
                    k = 0xCA62C1D6U;
                }
                uint temp = Rotl(a, 5) + f + e + k + w[t];
                e = d;
                d = c;
                c = Rotl(b, 30);
                b = a;
                a = temp;
            }
            var hs = _h;
            hs[0] += a;
            hs[1] += b;
            hs[2] += c;
            hs[3] += d;
            hs[4] += e;
        }

        protected override byte[] Digest()
        {
            var digest = new byte[20];
            for (int i = 0; i < 5; i++) Put(digest, 4 * i, _h[i]);
            return digest;
        }
    }

    sealed class Sha256Engine : BlockEngine
    {
        // The round constants, each engine's own: a static array's initializer would run, and the array live, in every
        // program.
        readonly uint[] _k =
        {
            0x428A2F98U, 0x71374491U, 0xB5C0FBCFU, 0xE9B5DBA5U, 0x3956C25BU, 0x59F111F1U, 0x923F82A4U, 0xAB1C5ED5U,
            0xD807AA98U, 0x12835B01U, 0x243185BEU, 0x550C7DC3U, 0x72BE5D74U, 0x80DEB1FEU, 0x9BDC06A7U, 0xC19BF174U,
            0xE49B69C1U, 0xEFBE4786U, 0x0FC19DC6U, 0x240CA1CCU, 0x2DE92C6FU, 0x4A7484AAU, 0x5CB0A9DCU, 0x76F988DAU,
            0x983E5152U, 0xA831C66DU, 0xB00327C8U, 0xBF597FC7U, 0xC6E00BF3U, 0xD5A79147U, 0x06CA6351U, 0x14292967U,
            0x27B70A85U, 0x2E1B2138U, 0x4D2C6DFCU, 0x53380D13U, 0x650A7354U, 0x766A0ABBU, 0x81C2C92EU, 0x92722C85U,
            0xA2BFE8A1U, 0xA81A664BU, 0xC24B8B70U, 0xC76C51A3U, 0xD192E819U, 0xD6990624U, 0xF40E3585U, 0x106AA070U,
            0x19A4C116U, 0x1E376C08U, 0x2748774CU, 0x34B0BCB5U, 0x391C0CB3U, 0x4ED8AA4AU, 0x5B9CCA4FU, 0x682E6FF3U,
            0x748F82EEU, 0x78A5636FU, 0x84C87814U, 0x8CC70208U, 0x90BEFFFAU, 0xA4506CEBU, 0xBEF9A3F7U, 0xC67178F2U
        };

        readonly uint[] _h = new uint[8];
        readonly uint[] _w = new uint[64];

        public Sha256Engine() : base(64) { Start(); }

        protected override void Start()
        {
            uint[] h =
            {
                0x6A09E667U, 0xBB67AE85U, 0x3C6EF372U, 0xA54FF53AU, 0x510E527FU, 0x9B05688CU, 0x1F83D9ABU, 0x5BE0CD19U
            };
            for (int i = 0; i < 8; i++) _h[i] = h[i];
        }

        protected override void Compress(byte[] data, int offset)
        {
            // The arrays as locals: a field's array is retained and released at each element natively, which made the hash
            // of a core's .nlib, read by every build, several times slower (TO-DO "Self-Hosting: The C# Frontend's Lowering
            // and the Core Natively at Speed").
            // The rotations and the words are written out here, not called: a module split into parts for LLVM inlines no
            // call across a part's edge, and Rotr and Word are most often in another part (the backend's implementation.md,
            // Parts): Rotr's calls were a quarter of the hash's time natively.
            var w = _w;
            var k = _k;
            var hs = _h;
            for (int t = 0, at = offset; t < 16; t++, at += 4)
                w[t] = (uint)data[at] << 24 | (uint)data[at + 1] << 16 | (uint)data[at + 2] << 8 | data[at + 3];
            for (int t = 16; t < 64; t++)
            {
                uint x = w[t - 15], y = w[t - 2];
                uint s0 = (x >> 7 | x << 25) ^ (x >> 18 | x << 14) ^ (x >> 3);
                uint s1 = (y >> 17 | y << 15) ^ (y >> 19 | y << 13) ^ (y >> 10);
                w[t] = w[t - 16] + s0 + w[t - 7] + s1;
            }
            uint a = hs[0], b = hs[1], c = hs[2], d = hs[3], e = hs[4], f = hs[5], g = hs[6], h = hs[7];
            for (int t = 0; t < 64; t++)
            {
                uint t1 = h + ((e >> 6 | e << 26) ^ (e >> 11 | e << 21) ^ (e >> 25 | e << 7)) + ((e & f) ^ (~e & g)) + k[t] + w[t];
                uint t2 = ((a >> 2 | a << 30) ^ (a >> 13 | a << 19) ^ (a >> 22 | a << 10)) + ((a & b) ^ (a & c) ^ (b & c));
                h = g;
                g = f;
                f = e;
                e = d + t1;
                d = c;
                c = b;
                b = a;
                a = t1 + t2;
            }
            hs[0] += a;
            hs[1] += b;
            hs[2] += c;
            hs[3] += d;
            hs[4] += e;
            hs[5] += f;
            hs[6] += g;
            hs[7] += h;
        }

        protected override byte[] Digest()
        {
            var digest = new byte[32];
            for (int i = 0; i < 8; i++) Put(digest, 4 * i, _h[i]);
            return digest;
        }
    }

    /// <summary>SHA-512, or SHA-384: SHA-512 with a start of its own and a digest of the first six words.</summary>
    sealed class Sha512Engine : BlockEngine
    {
        // The round constants, each engine's own, as SHA-256's.
        readonly ulong[] _k =
        {
            0x428A2F98D728AE22UL, 0x7137449123EF65CDUL, 0xB5C0FBCFEC4D3B2FUL, 0xE9B5DBA58189DBBCUL,
            0x3956C25BF348B538UL, 0x59F111F1B605D019UL, 0x923F82A4AF194F9BUL, 0xAB1C5ED5DA6D8118UL,
            0xD807AA98A3030242UL, 0x12835B0145706FBEUL, 0x243185BE4EE4B28CUL, 0x550C7DC3D5FFB4E2UL,
            0x72BE5D74F27B896FUL, 0x80DEB1FE3B1696B1UL, 0x9BDC06A725C71235UL, 0xC19BF174CF692694UL,
            0xE49B69C19EF14AD2UL, 0xEFBE4786384F25E3UL, 0x0FC19DC68B8CD5B5UL, 0x240CA1CC77AC9C65UL,
            0x2DE92C6F592B0275UL, 0x4A7484AA6EA6E483UL, 0x5CB0A9DCBD41FBD4UL, 0x76F988DA831153B5UL,
            0x983E5152EE66DFABUL, 0xA831C66D2DB43210UL, 0xB00327C898FB213FUL, 0xBF597FC7BEEF0EE4UL,
            0xC6E00BF33DA88FC2UL, 0xD5A79147930AA725UL, 0x06CA6351E003826FUL, 0x142929670A0E6E70UL,
            0x27B70A8546D22FFCUL, 0x2E1B21385C26C926UL, 0x4D2C6DFC5AC42AEDUL, 0x53380D139D95B3DFUL,
            0x650A73548BAF63DEUL, 0x766A0ABB3C77B2A8UL, 0x81C2C92E47EDAEE6UL, 0x92722C851482353BUL,
            0xA2BFE8A14CF10364UL, 0xA81A664BBC423001UL, 0xC24B8B70D0F89791UL, 0xC76C51A30654BE30UL,
            0xD192E819D6EF5218UL, 0xD69906245565A910UL, 0xF40E35855771202AUL, 0x106AA07032BBD1B8UL,
            0x19A4C116B8D2D0C8UL, 0x1E376C085141AB53UL, 0x2748774CDF8EEB99UL, 0x34B0BCB5E19B48A8UL,
            0x391C0CB3C5C95A63UL, 0x4ED8AA4AE3418ACBUL, 0x5B9CCA4F7763E373UL, 0x682E6FF3D6B2B8A3UL,
            0x748F82EE5DEFB2FCUL, 0x78A5636F43172F60UL, 0x84C87814A1F0AB72UL, 0x8CC702081A6439ECUL,
            0x90BEFFFA23631E28UL, 0xA4506CEBDE82BDE9UL, 0xBEF9A3F7B2C67915UL, 0xC67178F2E372532BUL,
            0xCA273ECEEA26619CUL, 0xD186B8C721C0C207UL, 0xEADA7DD6CDE0EB1EUL, 0xF57D4F7FEE6ED178UL,
            0x06F067AA72176FBAUL, 0x0A637DC5A2C898A6UL, 0x113F9804BEF90DAEUL, 0x1B710B35131C471BUL,
            0x28DB77F523047D84UL, 0x32CAAB7B40C72493UL, 0x3C9EBE0A15C9BEBCUL, 0x431D67C49C100D4CUL,
            0x4CC5D4BECB3E42B6UL, 0x597F299CFC657E2AUL, 0x5FCB6FAB3AD6FAECUL, 0x6C44198C4A475817UL
        };

        readonly bool _is384;
        readonly ulong[] _h = new ulong[8];
        readonly ulong[] _w = new ulong[80];

        public Sha512Engine(bool is384) : base(128)
        {
            _is384 = is384;
            Start();
        }

        protected override void Start()
        {
            ulong[] h = _is384
                ? new ulong[]
                {
                    0xCBBB9D5DC1059ED8UL, 0x629A292A367CD507UL, 0x9159015A3070DD17UL, 0x152FECD8F70E5939UL,
                    0x67332667FFC00B31UL, 0x8EB44A8768581511UL, 0xDB0C2E0D64F98FA7UL, 0x47B5481DBEFA4FA4UL
                }
                : new ulong[]
                {
                    0x6A09E667F3BCC908UL, 0xBB67AE8584CAA73BUL, 0x3C6EF372FE94F82BUL, 0xA54FF53A5F1D36F1UL,
                    0x510E527FADE682D1UL, 0x9B05688C2B3E6C1FUL, 0x1F83D9ABFB41BD6BUL, 0x5BE0CD19137E2179UL
                };
            for (int i = 0; i < 8; i++) _h[i] = h[i];
        }

        static ulong Rotr(ulong x, int n) => (x >> n) | (x << (64 - n));

        protected override void Compress(byte[] data, int offset)
        {
            var w = _w;
            for (int t = 0; t < 16; t++) w[t] = Long(data, offset + 8 * t);
            for (int t = 16; t < 80; t++)
            {
                ulong s0 = Rotr(w[t - 15], 1) ^ Rotr(w[t - 15], 8) ^ (w[t - 15] >> 7);
                ulong s1 = Rotr(w[t - 2], 19) ^ Rotr(w[t - 2], 61) ^ (w[t - 2] >> 6);
                w[t] = w[t - 16] + s0 + w[t - 7] + s1;
            }
            ulong a = _h[0], b = _h[1], c = _h[2], d = _h[3], e = _h[4], f = _h[5], g = _h[6], h = _h[7];
            for (int t = 0; t < 80; t++)
            {
                ulong t1 = h + (Rotr(e, 14) ^ Rotr(e, 18) ^ Rotr(e, 41)) + ((e & f) ^ (~e & g)) + _k[t] + w[t];
                ulong t2 = (Rotr(a, 28) ^ Rotr(a, 34) ^ Rotr(a, 39)) + ((a & b) ^ (a & c) ^ (b & c));
                h = g;
                g = f;
                f = e;
                e = d + t1;
                d = c;
                c = b;
                b = a;
                a = t1 + t2;
            }
            var hs = _h;
            hs[0] += a;
            hs[1] += b;
            hs[2] += c;
            hs[3] += d;
            hs[4] += e;
            hs[5] += f;
            hs[6] += g;
            hs[7] += h;
        }

        protected override byte[] Digest()
        {
            int words = _is384 ? 6 : 8;
            var digest = new byte[8 * words];
            for (int i = 0; i < words; i++) Put(digest, 8 * i, _h[i]);
            return digest;
        }
    }
}
