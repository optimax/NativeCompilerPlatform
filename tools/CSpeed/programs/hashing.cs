// Hashing (tools\CSpeed, README.md), as hashing.c: Count keys drawn from 2^20 values counted in a hash table of 2^21
// slots (open addressing, linear probing, MurmurHash3's 64-bit finalizer), then Count other keys looked up, Rounds times.
using System;

static class Program
{
    const int Count = 1 << 20, Capacity = 1 << 21, Rounds = 3;

    static ulong Mix(ulong x)
    {
        x ^= x >> 33;
        x *= 0xff51afd7ed558ccdUL;
        x ^= x >> 33;
        x *= 0xc4ceb9fe1a85ec53UL;
        x ^= x >> 33;
        return x;
    }

    static ulong CountKeys(ulong seed)
    {
        var keys = new ulong[Capacity];
        var counts = new int[Capacity];
        int mask = Capacity - 1;
        ulong state = seed;
        int distinct = 0;
        for (int i = 0; i < Count; i++)
        {
            state = Bench.Next(state);
            ulong key = (state >> 44) + 1;
            int slot = (int)(Mix(key) & (ulong)mask);
            while (keys[slot] != 0 && keys[slot] != key) slot = (slot + 1) & mask;
            if (keys[slot] == 0)
            {
                keys[slot] = key;
                distinct++;
            }
            counts[slot]++;
        }
        ulong found = 0;
        for (int i = 0; i < Count; i++)
        {
            state = Bench.Next(state);
            ulong key = (state >> 44) + 1;
            int slot = (int)(Mix(key) & (ulong)mask);
            while (keys[slot] != 0 && keys[slot] != key) slot = (slot + 1) & mask;
            if (keys[slot] == key) found += (ulong)counts[slot];
        }
        return (ulong)distinct * 1000003 + found;
    }

    static int Main()
    {
        Bench.Start();
        ulong checksum = 0;
        for (int round = 0; round < Rounds; round++) checksum = checksum * 31 + CountKeys((ulong)round + 1);
        Bench.Report(checksum);
        return 0;
    }
}
