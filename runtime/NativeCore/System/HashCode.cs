// System.HashCode (TO-DO "Self-Hosting: .NET Members II"): .NET's xxHash32 of the values' hash codes, combined and added
// as .NET's are, but from the seed 0, where .NET's is random in each process, so that no program can compare the
// values with .NET's or across runs of its own there.
#nullable enable

namespace System
{
    public struct HashCode
    {
        const uint Seed = 0;
        const uint Prime1 = 2654435761U, Prime2 = 2246822519U, Prime3 = 3266489917U, Prime4 = 668265263U, Prime5 = 374761393U;
        // The four lanes' initial states.
        const uint Lane1 = unchecked(Seed + Prime1 + Prime2), Lane2 = unchecked(Seed + Prime2), Lane3 = Seed, Lane4 = unchecked(Seed - Prime1);

        uint _v1, _v2, _v3, _v4;
        uint _queue1, _queue2, _queue3;
        uint _length;

        public static int Combine<T1>(T1 value1)
        {
            uint hash = Seed + Prime5 + 4;
            hash = QueueRound(hash, Of(value1));
            return (int)MixFinal(hash);
        }

        public static int Combine<T1, T2>(T1 value1, T2 value2)
        {
            uint hc1 = Of(value1), hc2 = Of(value2);
            uint hash = Seed + Prime5 + 8;
            hash = QueueRound(hash, hc1);
            hash = QueueRound(hash, hc2);
            return (int)MixFinal(hash);
        }

        public static int Combine<T1, T2, T3>(T1 value1, T2 value2, T3 value3)
        {
            uint hc1 = Of(value1), hc2 = Of(value2), hc3 = Of(value3);
            uint hash = Seed + Prime5 + 12;
            hash = QueueRound(hash, hc1);
            hash = QueueRound(hash, hc2);
            hash = QueueRound(hash, hc3);
            return (int)MixFinal(hash);
        }

        public static int Combine<T1, T2, T3, T4>(T1 value1, T2 value2, T3 value3, T4 value4)
        {
            uint hc1 = Of(value1), hc2 = Of(value2), hc3 = Of(value3), hc4 = Of(value4);
            uint hash = MixState(Round(Lane1, hc1), Round(Lane2, hc2), Round(Lane3, hc3), Round(Lane4, hc4)) + 16;
            return (int)MixFinal(hash);
        }

        public static int Combine<T1, T2, T3, T4, T5>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5)
        {
            uint hc1 = Of(value1), hc2 = Of(value2), hc3 = Of(value3), hc4 = Of(value4), hc5 = Of(value5);
            uint hash = MixState(Round(Lane1, hc1), Round(Lane2, hc2), Round(Lane3, hc3), Round(Lane4, hc4)) + 20;
            hash = QueueRound(hash, hc5);
            return (int)MixFinal(hash);
        }

        public static int Combine<T1, T2, T3, T4, T5, T6>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5, T6 value6)
        {
            uint hc1 = Of(value1), hc2 = Of(value2), hc3 = Of(value3), hc4 = Of(value4), hc5 = Of(value5), hc6 = Of(value6);
            uint hash = MixState(Round(Lane1, hc1), Round(Lane2, hc2), Round(Lane3, hc3), Round(Lane4, hc4)) + 24;
            hash = QueueRound(hash, hc5);
            hash = QueueRound(hash, hc6);
            return (int)MixFinal(hash);
        }

        public static int Combine<T1, T2, T3, T4, T5, T6, T7>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5, T6 value6, T7 value7)
        {
            uint hc1 = Of(value1), hc2 = Of(value2), hc3 = Of(value3), hc4 = Of(value4), hc5 = Of(value5), hc6 = Of(value6), hc7 = Of(value7);
            uint hash = MixState(Round(Lane1, hc1), Round(Lane2, hc2), Round(Lane3, hc3), Round(Lane4, hc4)) + 28;
            hash = QueueRound(hash, hc5);
            hash = QueueRound(hash, hc6);
            hash = QueueRound(hash, hc7);
            return (int)MixFinal(hash);
        }

        public static int Combine<T1, T2, T3, T4, T5, T6, T7, T8>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5, T6 value6, T7 value7, T8 value8)
        {
            uint hc1 = Of(value1), hc2 = Of(value2), hc3 = Of(value3), hc4 = Of(value4), hc5 = Of(value5), hc6 = Of(value6), hc7 = Of(value7), hc8 = Of(value8);
            uint v1 = Round(Round(Lane1, hc1), hc5), v2 = Round(Round(Lane2, hc2), hc6);
            uint v3 = Round(Round(Lane3, hc3), hc7), v4 = Round(Round(Lane4, hc4), hc8);
            return (int)MixFinal(MixState(v1, v2, v3, v4) + 32);
        }

        public void Add<T>(T value) => Add(NativeCore.Equality.Hash(value));

        public void Add<T>(T value, System.Collections.Generic.IEqualityComparer<T>? comparer) =>
            Add(value == null ? 0 : comparer != null ? comparer.GetHashCode(value) : value.GetHashCode());

        void Add(int value)
        {
            uint val = (uint)value;
            uint previousLength = _length++;
            uint position = previousLength % 4;
            if (position == 0) _queue1 = val;
            else if (position == 1) _queue2 = val;
            else if (position == 2) _queue3 = val;
            else
            {
                if (previousLength == 3)
                {
                    _v1 = Lane1;
                    _v2 = Lane2;
                    _v3 = Lane3;
                    _v4 = Lane4;
                }
                _v1 = Round(_v1, _queue1);
                _v2 = Round(_v2, _queue2);
                _v3 = Round(_v3, _queue3);
                _v4 = Round(_v4, val);
            }
        }

        public int ToHashCode()
        {
            uint length = _length;
            uint position = length % 4;
            uint hash = (length < 4 ? Seed + Prime5 : MixState(_v1, _v2, _v3, _v4)) + length * 4;
            if (position > 0)
            {
                hash = QueueRound(hash, _queue1);
                if (position > 1)
                {
                    hash = QueueRound(hash, _queue2);
                    if (position > 2) hash = QueueRound(hash, _queue3);
                }
            }
            return (int)MixFinal(hash);
        }

        public override int GetHashCode() =>
            throw new NotSupportedException("HashCode is a mutable struct and should not be compared with other HashCodes. Use ToHashCode to retrieve the computed hash code.");

        public override bool Equals(object? obj) => throw new NotSupportedException("HashCode is a mutable struct and should not be compared with other HashCodes.");

        static uint Of<T>(T value) => (uint)NativeCore.Equality.Hash(value);

        static uint Rotate(uint value, int offset) => value << offset | value >> (32 - offset);

        static uint Round(uint hash, uint input) => Rotate(hash + input * Prime2, 13) * Prime1;

        static uint QueueRound(uint hash, uint queuedValue) => Rotate(hash + queuedValue * Prime3, 17) * Prime4;

        static uint MixState(uint v1, uint v2, uint v3, uint v4) => Rotate(v1, 1) + Rotate(v2, 7) + Rotate(v3, 12) + Rotate(v4, 18);

        static uint MixFinal(uint hash)
        {
            hash ^= hash >> 15;
            hash *= Prime2;
            hash ^= hash >> 13;
            hash *= Prime3;
            hash ^= hash >> 16;
            return hash;
        }
    }
}
