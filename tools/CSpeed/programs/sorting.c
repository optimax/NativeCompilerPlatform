// Sorting (tools\CSpeed, README.md), as sorting.cs: Count pseudo-random ints sorted by a quicksort (the median of three,
// Hoare's partition, recursion on the smaller part, insertion sort below 17 elements), then hashed with a count of the
// pairs out of order, Rounds times.
#include "bench.h"

enum { Count = 1 << 20, Rounds = 4 };

static void sort(int* a, int lo, int hi)
{
    while (hi - lo > 16)
    {
        int mid = lo + (hi - lo) / 2;
        int x = a[lo], y = a[mid], z = a[hi - 1];
        int pivot = x < y ? (y < z ? y : (x < z ? z : x)) : (x < z ? x : (y < z ? z : y));
        int i = lo, j = hi - 1;
        while (1)
        {
            while (a[i] < pivot) i++;
            while (a[j] > pivot) j--;
            if (i >= j) break;
            int t = a[i];
            a[i] = a[j];
            a[j] = t;
            i++;
            j--;
        }
        if (j + 1 - lo < hi - (j + 1))
        {
            sort(a, lo, j + 1);
            lo = j + 1;
        }
        else
        {
            sort(a, j + 1, hi);
            hi = j + 1;
        }
    }
    for (int i = lo + 1; i < hi; i++)
    {
        int v = a[i];
        int k = i - 1;
        while (k >= lo && a[k] > v)
        {
            a[k + 1] = a[k];
            k--;
        }
        a[k + 1] = v;
    }
}

static u64 sort_round(void* heap, u64 seed)
{
    int* a = HeapAlloc(heap, HEAP_ZERO_MEMORY, Count * sizeof(int));
    u64 state = seed;
    for (int i = 0; i < Count; i++)
    {
        state = bench_next(state);
        a[i] = (int)(state >> 33);
    }
    sort(a, 0, Count);
    u64 hash = 0;
    int unordered = 0;
    for (int i = 0; i < Count; i++)
    {
        hash = hash * 31 + (u64)a[i];
        if (i > 0 && a[i - 1] > a[i]) unordered++;
    }
    HeapFree(heap, 0, a);
    return hash + (u64)unordered * 1000003;
}

void start(void)
{
    void* heap = GetProcessHeap();
    bench_start();
    u64 checksum = 0;
    for (int round = 0; round < Rounds; round++) checksum = checksum * 31 + sort_round(heap, (u64)round + 1);
    bench_report(checksum);
}
