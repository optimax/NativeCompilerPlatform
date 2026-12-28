// Generics (tools\CSpeed, README.md), as generics.c: a generic binary min-heap and drain algorithm constrained by a
// generic interface (IEntry<T>), instantiated over two sealed classes (RecordA, RecordB) and a struct (ValueC), each
// pushing and popping Count elements Rounds times and folding their weights.
#nullable enable
using System;

interface IEntry<T>
{
    int Compare(T other);
    ulong Weight(ulong acc);
}

sealed class RecordA : IEntry<RecordA>
{
    readonly int _key;
    readonly ulong _tag;

    public RecordA(int key, ulong tag)
    {
        _key = key;
        _tag = tag;
    }

    public int Compare(RecordA other) => _key < other._key ? -1 : (_key > other._key ? 1 : 0);

    public ulong Weight(ulong acc) => (acc ^ _tag) * 1099511628211UL + (ulong)_key;
}

sealed class RecordB : IEntry<RecordB>
{
    readonly int _major, _minor;
    readonly ulong _value;

    public RecordB(int major, int minor, ulong value)
    {
        _major = major;
        _minor = minor;
        _value = value;
    }

    public int Compare(RecordB other)
    {
        if (_major != other._major) return _major < other._major ? -1 : 1;
        return _minor < other._minor ? -1 : (_minor > other._minor ? 1 : 0);
    }

    public ulong Weight(ulong acc) => acc * 6364136223846793005UL + _value + (ulong)(_major ^ _minor);
}

readonly struct ValueC : IEntry<ValueC>
{
    readonly int _key;
    readonly ulong _tag;

    public ValueC(int key, ulong tag)
    {
        _key = key;
        _tag = tag;
    }

    public int Compare(ValueC other) => _key < other._key ? -1 : (_key > other._key ? 1 : 0);

    public ulong Weight(ulong acc) => (acc + _tag) * 11400714819323198485UL ^ (ulong)_key;
}

sealed class MinHeap<T> where T : IEntry<T>
{
    T[] _items = new T[16];
    int _count;

    public void Push(T item)
    {
        if (_count == _items.Length)
        {
            var grown = new T[_items.Length * 2];
            for (int k = 0; k < _count; k++) grown[k] = _items[k];
            _items = grown;
        }
        int i = _count++;
        while (i > 0)
        {
            int parent = (i - 1) >> 1;
            T parentItem = _items[parent];
            if (item.Compare(parentItem) >= 0) break;
            _items[i] = parentItem;
            i = parent;
        }
        _items[i] = item;
    }

    public T Pop()
    {
        T root = _items[0];
        _count--;
        if (_count > 0)
        {
            T last = _items[_count];
            int i = 0;
            while (true)
            {
                int left = (i << 1) + 1;
                if (left >= _count) break;
                int smallest = left;
                T best = _items[left];
                int right = left + 1;
                if (right < _count)
                {
                    T candidate = _items[right];
                    if (candidate.Compare(best) < 0)
                    {
                        smallest = right;
                        best = candidate;
                    }
                }
                if (last.Compare(best) <= 0) break;
                _items[i] = best;
                i = smallest;
            }
            _items[i] = last;
        }
        return root;
    }
}

static class Program
{
    const int Count = 1 << 15, Rounds = 20;

    static ulong Drain<T>(MinHeap<T> heap, T[] items, int rounds) where T : IEntry<T>
    {
        int count = items.Length;
        int mask = count - 1;
        ulong total = 0;
        for (int r = 0; r < rounds; r++)
        {
            int step = ((r * 4099) | 1) & mask;
            int offset = (r * 7919) & mask;
            for (int i = 0; i < count; i++) heap.Push(items[(i * step + offset) & mask]);
            ulong hash = 14695981039346656037UL;
            int unordered = 0;
            T prev = heap.Pop();
            hash = prev.Weight(hash);
            for (int i = 1; i < count; i++)
            {
                T item = heap.Pop();
                if (prev.Compare(item) > 0) unordered++;
                hash = item.Weight(hash);
                prev = item;
            }
            total = total * 31 + hash + (ulong)unordered * 1000003;
        }
        return total;
    }

    static ulong RunA(ulong seed)
    {
        var items = new RecordA[Count];
        ulong state = seed;
        for (int i = 0; i < Count; i++)
        {
            state = Bench.Next(state);
            int key = (int)(state >> 33);
            state = Bench.Next(state);
            items[i] = new RecordA(key, state);
        }
        var heap = new MinHeap<RecordA>();
        ulong result = Drain(heap, items, Rounds);
        heap.Free();
        for (int i = 0; i < Count; i++) items[i].Free();
        return result;
    }

    static ulong RunB(ulong seed)
    {
        var items = new RecordB[Count];
        ulong state = seed;
        for (int i = 0; i < Count; i++)
        {
            state = Bench.Next(state);
            int major = (int)(state >> 48);
            int minor = (int)((state >> 17) & 0x7FFFFFFFUL);
            state = Bench.Next(state);
            items[i] = new RecordB(major, minor, state);
        }
        var heap = new MinHeap<RecordB>();
        ulong result = Drain(heap, items, Rounds);
        heap.Free();
        for (int i = 0; i < Count; i++) items[i].Free();
        return result;
    }

    static ulong RunC(ulong seed)
    {
        var items = new ValueC[Count];
        ulong state = seed;
        for (int i = 0; i < Count; i++)
        {
            state = Bench.Next(state);
            int key = (int)(state >> 33);
            state = Bench.Next(state);
            items[i] = new ValueC(key, state);
        }
        var heap = new MinHeap<ValueC>();
        ulong result = Drain(heap, items, Rounds);
        heap.Free();
        return result;
    }

    static int Main()
    {
        Bench.Start();
        ulong checksum = RunA(1);
        checksum = checksum * 31 + RunB(2);
        checksum = checksum * 31 + RunC(3);
        Bench.Report(checksum);
        return 0;
    }
}
