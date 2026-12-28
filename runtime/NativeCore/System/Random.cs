// System.Random (TO-DO "M9: Core Library II"): Knuth's subtractive generator as .NET computes it for a seeded Random,
// so a seed gives .NET's sequence. An unseeded Random (.NET's is xoshiro256**, seeded by the system) uses the same
// generator, seeded from the tick count and a count of the Randoms made, so its numbers are not .NET's and nothing
// can compare them. One thread natively: Shared is one Random. GetItems, GetString and GetHexString draw one Next per
// item, as .NET's seeded Random does (.NET's unseeded one draws bytes for a power-of-two count of choices).
#nullable enable

namespace System
{
    public class Random
    {
        readonly int[] _seedArray = new int[56];
        int _inext;
        int _inextp = 21;
        static int s_made;
        static Random? s_shared;

        public Random() : this(Entropy()) { }

        public Random(int Seed)
        {
            var seedArray = _seedArray;
            int subtraction = Seed == int.MinValue ? int.MaxValue : Math.Abs(Seed);
            int mj = 161803398 - subtraction;
            seedArray[55] = mj;
            int mk = 1;
            int ii = 0;
            // The range [1..55] is Knuth's; the 0th place is not used.
            for (int i = 1; i < 55; i++)
            {
                if ((ii += 21) >= 55) ii -= 55;
                seedArray[ii] = mk;
                mk = mj - mk;
                if (mk < 0) mk += int.MaxValue;
                mj = seedArray[ii];
            }
            for (int k = 1; k < 5; k++)
                for (int i = 1; i < 56; i++)
                {
                    int n = i + 30;
                    if (n >= 55) n -= 55;
                    seedArray[i] -= seedArray[1 + n];
                    if (seedArray[i] < 0) seedArray[i] += int.MaxValue;
                }
        }

        static int Entropy()
        {
            s_made++;
            return unchecked(Environment.TickCount ^ (s_made * -1640531527));
        }

        public static Random Shared
        {
            get
            {
                if (s_shared == null) { long outside = NativeCore.Lasting.Begin(); s_shared = new Random(); NativeCore.Lasting.End(outside); }
                return s_shared;
            }
        }

        protected virtual double Sample() => InternalSample() * (1.0 / int.MaxValue);

        int InternalSample()
        {
            int next = _inext;
            if (++next >= 56) next = 1;
            int nextp = _inextp;
            if (++nextp >= 56) nextp = 1;
            int result = _seedArray[next] - _seedArray[nextp];
            if (result == int.MaxValue) result--;
            if (result < 0) result += int.MaxValue;
            _seedArray[next] = result;
            _inext = next;
            _inextp = nextp;
            return result;
        }

        /// <summary>A sample over [0, 1) with the bits of two, for a range wider than int's (.NET's GetSampleForLargeRange).</summary>
        double LargeRangeSample()
        {
            int result = InternalSample();
            if (InternalSample() % 2 == 0) result = -result;
            double d = result;
            d += int.MaxValue - 1;
            d /= 2u * int.MaxValue - 1;
            return d;
        }

        public virtual int Next() => InternalSample();

        public virtual int Next(int maxValue)
        {
            if (maxValue < 0) throw new ArgumentOutOfRangeException(nameof(maxValue), $"maxValue ('{maxValue}') must be a non-negative value.");
            return (int)(Sample() * maxValue);
        }

        public virtual int Next(int minValue, int maxValue)
        {
            if (minValue > maxValue) throw new ArgumentOutOfRangeException(nameof(minValue), "'minValue' cannot be greater than maxValue.");
            long range = (long)maxValue - minValue;
            return range <= int.MaxValue ? (int)(Sample() * range) + minValue : (int)((long)(LargeRangeSample() * range) + minValue);
        }

        public virtual double NextDouble() => Sample();

        public virtual void NextBytes(byte[] buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            for (int i = 0; i < buffer.Length; i++) buffer[i] = (byte)InternalSample();
        }

        // ----- .NET 6 to 10's members (TO-DO "Native C#: Random, Guid, BitConverter, Nullable and Lazy: the Rest"), each
        // drawing what .NET's seeded Random draws, so a seed gives .NET's values -----

        public virtual void NextBytes(Span<byte> buffer)
        {
            for (int i = 0; i < buffer.Length; i++) buffer[i] = (byte)InternalSample();
        }

        /// <summary>A value over [0, ulong.MaxValue] of three draws, 22, 22 and 20 bits, as .NET's seeded Random makes it.</summary>
        ulong NextUInt64() => (ulong)(uint)Next(1 << 22) | ((ulong)(uint)Next(1 << 22) << 22) | ((ulong)(uint)Next(1 << 20) << 44);

        public virtual long NextInt64()
        {
            while (true)
            {
                ulong result = NextUInt64() >> 1;
                if (result != long.MaxValue) return (long)result;
            }
        }

        public virtual long NextInt64(long maxValue)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(maxValue, nameof(maxValue));
            return NextInt64(0, maxValue);
        }

        public virtual long NextInt64(long minValue, long maxValue)
        {
            if (minValue > maxValue) throw new ArgumentOutOfRangeException(nameof(minValue), "'minValue' cannot be greater than maxValue.");
            ulong exclusiveRange = unchecked((ulong)(maxValue - minValue));
            if (exclusiveRange <= 1) return minValue;
            // The smallest power of two that holds the range, drawn until a value falls in it.
            int bits = 64 - System.Numerics.BitOperations.LeadingZeroCount(exclusiveRange - 1);
            while (true)
            {
                ulong result = NextUInt64() >> (64 - bits);
                if (result < exclusiveRange) return unchecked((long)result + minValue);
            }
        }

        public virtual float NextSingle() => (float)Sample();

        /// <summary>Fisher and Yates' shuffle from the front, as .NET's: each place swapped with one at or after it.</summary>
        public void Shuffle<T>(Span<T> values)
        {
            int n = values.Length;
            for (int i = 0; i < n - 1; i++)
            {
                int j = Next(i, n);
                if (j != i)
                {
                    T temp = values[i];
                    values[i] = values[j];
                    values[j] = temp;
                }
            }
        }

        public void Shuffle<T>(T[] values)
        {
            if (values == null) throw new ArgumentNullException(nameof(values));
            Shuffle(new Span<T>(values));
        }

        public void GetItems<T>(ReadOnlySpan<T> choices, Span<T> destination)
        {
            if (choices.IsEmpty) throw new ArgumentException("Span may not be empty.", nameof(choices));
            for (int i = 0; i < destination.Length; i++) destination[i] = choices[Next(choices.Length)];
        }

        public T[] GetItems<T>(ReadOnlySpan<T> choices, int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            var items = new T[length];
            GetItems(choices, new Span<T>(items));
            return items;
        }

        public T[] GetItems<T>(T[] choices, int length)
        {
            if (choices == null) throw new ArgumentNullException(nameof(choices));
            return GetItems(new ReadOnlySpan<T>(choices), length);
        }

        public string GetString(ReadOnlySpan<char> choices, int length)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(length, nameof(length));
            var chars = new char[length];
            GetItems(choices, new Span<char>(chars));
            return NativeCore.Intrinsics.StringOf(chars, 0, length);
        }

        /// <summary>Hex digits drawn as GetItems draws them, which is what .NET's seeded Random does.</summary>
        public void GetHexString(Span<char> destination, bool lowercase = false) =>
            GetItems(NativeCoreMemoryExtensions.AsSpan(lowercase ? "0123456789abcdef" : "0123456789ABCDEF"), destination);

        public string GetHexString(int stringLength, bool lowercase = false)
        {
            // .NET names the parameter "length" here.
            ArgumentOutOfRangeException.ThrowIfNegative(stringLength, "length");
            var chars = new char[stringLength];
            GetHexString(new Span<char>(chars), lowercase);
            return NativeCore.Intrinsics.StringOf(chars, 0, stringLength);
        }
    }
}
