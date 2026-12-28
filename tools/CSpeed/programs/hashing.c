// Hashing (tools\CSpeed, README.md), as hashing.cs: Count keys drawn from 2^20 values counted in a hash table of 2^21
// slots (open addressing, linear probing, MurmurHash3's 64-bit finalizer), then Count other keys looked up, Rounds times.
#include "bench.h"

enum { Count = 1 << 20, Capacity = 1 << 21, Rounds = 3 };

static u64 mix(u64 x)
{
    x ^= x >> 33;
    x *= 0xff51afd7ed558ccdull;
    x ^= x >> 33;
    x *= 0xc4ceb9fe1a85ec53ull;
    x ^= x >> 33;
    return x;
}

static u64 count_keys(void* heap, u64 seed)
{
    u64* keys = HeapAlloc(heap, HEAP_ZERO_MEMORY, Capacity * sizeof(u64));
    int* counts = HeapAlloc(heap, HEAP_ZERO_MEMORY, Capacity * sizeof(int));
    int mask = Capacity - 1;
    u64 state = seed;
    int distinct = 0;
    for (int i = 0; i < Count; i++)
    {
        state = bench_next(state);
        u64 key = (state >> 44) + 1;
        int slot = (int)(mix(key) & (u64)mask);
        while (keys[slot] != 0 && keys[slot] != key) slot = (slot + 1) & mask;
        if (keys[slot] == 0)
        {
            keys[slot] = key;
            distinct++;
        }
        counts[slot]++;
    }
    u64 found = 0;
    for (int i = 0; i < Count; i++)
    {
        state = bench_next(state);
        u64 key = (state >> 44) + 1;
        int slot = (int)(mix(key) & (u64)mask);
        while (keys[slot] != 0 && keys[slot] != key) slot = (slot + 1) & mask;
        if (keys[slot] == key) found += (u64)counts[slot];
    }
    HeapFree(heap, 0, counts);
    HeapFree(heap, 0, keys);
    return (u64)distinct * 1000003 + found;
}

void start(void)
{
    void* heap = GetProcessHeap();
    bench_start();
    u64 checksum = 0;
    for (int round = 0; round < Rounds; round++) checksum = checksum * 31 + count_keys(heap, (u64)round + 1);
    bench_report(checksum);
}
