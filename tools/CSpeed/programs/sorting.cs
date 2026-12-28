// Sorting (tools\CSpeed, README.md), as sorting.c: Count pseudo-random ints sorted by a quicksort (the median of three,
// Hoare's partition, recursion on the smaller part, insertion sort below 17 elements), then hashed with a count of the
// pairs out of order, Rounds times.
using System;

static class Program
{
    const int Count = 1 << 20, Rounds = 4;

    static void Sort(int[] a, int lo, int hi)
    {
        while (hi - lo > 16)
        {
            int mid = lo + (hi - lo) / 2;
            int x = a[lo], y = a[mid], z = a[hi - 1];
            int pivot = x < y ? (y < z ? y : (x < z ? z : x)) : (x < z ? x : (y < z ? z : y));
            int i = lo, j = hi - 1;
            while (true)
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
                Sort(a, lo, j + 1);
                lo = j + 1;
            }
            else
            {
                Sort(a, j + 1, hi);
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

    static ulong SortRound(ulong seed)
    {
        var a = new int[Count];
        ulong state = seed;
        for (int i = 0; i < Count; i++)
        {
            state = Bench.Next(state);
            a[i] = (int)(state >> 33);
        }
        Sort(a, 0, Count);
        ulong hash = 0;
        int unordered = 0;
        for (int i = 0; i < Count; i++)
        {
            hash = hash * 31 + (ulong)a[i];
            if (i > 0 && a[i - 1] > a[i]) unordered++;
        }
        return hash + (ulong)unordered * 1000003;
    }

    static int Main()
    {
        Bench.Start();
        ulong checksum = 0;
        for (int round = 0; round < Rounds; round++) checksum = checksum * 31 + SortRound((ulong)round + 1);
        Bench.Report(checksum);
        return 0;
    }
}
