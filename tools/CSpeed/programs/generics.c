// Generics (tools\CSpeed, README.md), as generics.cs: the binary min-heap and drain algorithm written out for each of
// the three types (RecordA and RecordB on the process heap, ValueC by value), as Native C#'s specializer makes it.
#include "bench.h"

enum { Count = 1 << 15, Rounds = 20, InitialCapacity = 16 };

typedef struct
{
    int key;
    u64 tag;
} RecordA;

static inline int record_a_compare(const RecordA* a, const RecordA* b)
{
    return a->key < b->key ? -1 : (a->key > b->key ? 1 : 0);
}

static inline u64 record_a_weight(const RecordA* a, u64 acc)
{
    return (acc ^ a->tag) * 1099511628211ull + (u64)a->key;
}

typedef struct
{
    RecordA** items;
    int count;
    int capacity;
} HeapA;

static void heap_a_push(void* heap, HeapA* h, RecordA* item)
{
    if (h->count == h->capacity)
    {
        int next = h->capacity * 2;
        RecordA** grown = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)next * sizeof(RecordA*));
        for (int k = 0; k < h->count; k++) grown[k] = h->items[k];
        HeapFree(heap, 0, h->items);
        h->items = grown;
        h->capacity = next;
    }
    int i = h->count++;
    while (i > 0)
    {
        int parent = (i - 1) >> 1;
        RecordA* parent_item = h->items[parent];
        if (record_a_compare(item, parent_item) >= 0) break;
        h->items[i] = parent_item;
        i = parent;
    }
    h->items[i] = item;
}

static RecordA* heap_a_pop(HeapA* h)
{
    RecordA* root = h->items[0];
    h->count--;
    if (h->count > 0)
    {
        RecordA* last = h->items[h->count];
        int i = 0;
        while (1)
        {
            int left = (i << 1) + 1;
            if (left >= h->count) break;
            int smallest = left;
            RecordA* best = h->items[left];
            int right = left + 1;
            if (right < h->count)
            {
                RecordA* candidate = h->items[right];
                if (record_a_compare(candidate, best) < 0)
                {
                    smallest = right;
                    best = candidate;
                }
            }
            if (record_a_compare(last, best) <= 0) break;
            h->items[i] = best;
            i = smallest;
        }
        h->items[i] = last;
    }
    return root;
}

static u64 drain_a(void* heap, HeapA* h, RecordA** items, int count, int rounds)
{
    int mask = count - 1;
    u64 total = 0;
    for (int r = 0; r < rounds; r++)
    {
        int step = ((r * 4099) | 1) & mask;
        int offset = (r * 7919) & mask;
        for (int i = 0; i < count; i++) heap_a_push(heap, h, items[(i * step + offset) & mask]);
        u64 hash = 14695981039346656037ull;
        int unordered = 0;
        RecordA* prev = heap_a_pop(h);
        hash = record_a_weight(prev, hash);
        for (int i = 1; i < count; i++)
        {
            RecordA* item = heap_a_pop(h);
            if (record_a_compare(prev, item) > 0) unordered++;
            hash = record_a_weight(item, hash);
            prev = item;
        }
        total = total * 31 + hash + (u64)unordered * 1000003;
    }
    return total;
}

static u64 run_a(void* heap, u64 seed)
{
    RecordA** items = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)Count * sizeof(RecordA*));
    u64 state = seed;
    for (int i = 0; i < Count; i++)
    {
        state = bench_next(state);
        int key = (int)(state >> 33);
        state = bench_next(state);
        RecordA* r = HeapAlloc(heap, 0, sizeof(RecordA));
        r->key = key;
        r->tag = state;
        items[i] = r;
    }
    HeapA* h = HeapAlloc(heap, 0, sizeof(HeapA));
    h->items = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)InitialCapacity * sizeof(RecordA*));
    h->count = 0;
    h->capacity = InitialCapacity;
    u64 result = drain_a(heap, h, items, Count, Rounds);
    HeapFree(heap, 0, h->items);
    HeapFree(heap, 0, h);
    for (int i = 0; i < Count; i++) HeapFree(heap, 0, items[i]);
    HeapFree(heap, 0, items);
    return result;
}

typedef struct
{
    int major;
    int minor;
    u64 value;
} RecordB;

static inline int record_b_compare(const RecordB* a, const RecordB* b)
{
    if (a->major != b->major) return a->major < b->major ? -1 : 1;
    return a->minor < b->minor ? -1 : (a->minor > b->minor ? 1 : 0);
}

static inline u64 record_b_weight(const RecordB* a, u64 acc)
{
    return acc * 6364136223846793005ull + a->value + (u64)(a->major ^ a->minor);
}

typedef struct
{
    RecordB** items;
    int count;
    int capacity;
} HeapB;

static void heap_b_push(void* heap, HeapB* h, RecordB* item)
{
    if (h->count == h->capacity)
    {
        int next = h->capacity * 2;
        RecordB** grown = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)next * sizeof(RecordB*));
        for (int k = 0; k < h->count; k++) grown[k] = h->items[k];
        HeapFree(heap, 0, h->items);
        h->items = grown;
        h->capacity = next;
    }
    int i = h->count++;
    while (i > 0)
    {
        int parent = (i - 1) >> 1;
        RecordB* parent_item = h->items[parent];
        if (record_b_compare(item, parent_item) >= 0) break;
        h->items[i] = parent_item;
        i = parent;
    }
    h->items[i] = item;
}

static RecordB* heap_b_pop(HeapB* h)
{
    RecordB* root = h->items[0];
    h->count--;
    if (h->count > 0)
    {
        RecordB* last = h->items[h->count];
        int i = 0;
        while (1)
        {
            int left = (i << 1) + 1;
            if (left >= h->count) break;
            int smallest = left;
            RecordB* best = h->items[left];
            int right = left + 1;
            if (right < h->count)
            {
                RecordB* candidate = h->items[right];
                if (record_b_compare(candidate, best) < 0)
                {
                    smallest = right;
                    best = candidate;
                }
            }
            if (record_b_compare(last, best) <= 0) break;
            h->items[i] = best;
            i = smallest;
        }
        h->items[i] = last;
    }
    return root;
}

static u64 drain_b(void* heap, HeapB* h, RecordB** items, int count, int rounds)
{
    int mask = count - 1;
    u64 total = 0;
    for (int r = 0; r < rounds; r++)
    {
        int step = ((r * 4099) | 1) & mask;
        int offset = (r * 7919) & mask;
        for (int i = 0; i < count; i++) heap_b_push(heap, h, items[(i * step + offset) & mask]);
        u64 hash = 14695981039346656037ull;
        int unordered = 0;
        RecordB* prev = heap_b_pop(h);
        hash = record_b_weight(prev, hash);
        for (int i = 1; i < count; i++)
        {
            RecordB* item = heap_b_pop(h);
            if (record_b_compare(prev, item) > 0) unordered++;
            hash = record_b_weight(item, hash);
            prev = item;
        }
        total = total * 31 + hash + (u64)unordered * 1000003;
    }
    return total;
}

static u64 run_b(void* heap, u64 seed)
{
    RecordB** items = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)Count * sizeof(RecordB*));
    u64 state = seed;
    for (int i = 0; i < Count; i++)
    {
        state = bench_next(state);
        int major = (int)(state >> 48);
        int minor = (int)((state >> 17) & 0x7FFFFFFFull);
        state = bench_next(state);
        RecordB* r = HeapAlloc(heap, 0, sizeof(RecordB));
        r->major = major;
        r->minor = minor;
        r->value = state;
        items[i] = r;
    }
    HeapB* h = HeapAlloc(heap, 0, sizeof(HeapB));
    h->items = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)InitialCapacity * sizeof(RecordB*));
    h->count = 0;
    h->capacity = InitialCapacity;
    u64 result = drain_b(heap, h, items, Count, Rounds);
    HeapFree(heap, 0, h->items);
    HeapFree(heap, 0, h);
    for (int i = 0; i < Count; i++) HeapFree(heap, 0, items[i]);
    HeapFree(heap, 0, items);
    return result;
}

typedef struct
{
    int key;
    u64 tag;
} ValueC;

static inline int value_c_compare(ValueC a, ValueC b)
{
    return a.key < b.key ? -1 : (a.key > b.key ? 1 : 0);
}

static inline u64 value_c_weight(ValueC a, u64 acc)
{
    return (acc + a.tag) * 11400714819323198485ull ^ (u64)a.key;
}

typedef struct
{
    ValueC* items;
    int count;
    int capacity;
} HeapC;

static void heap_c_push(void* heap, HeapC* h, ValueC item)
{
    if (h->count == h->capacity)
    {
        int next = h->capacity * 2;
        ValueC* grown = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)next * sizeof(ValueC));
        for (int k = 0; k < h->count; k++) grown[k] = h->items[k];
        HeapFree(heap, 0, h->items);
        h->items = grown;
        h->capacity = next;
    }
    int i = h->count++;
    while (i > 0)
    {
        int parent = (i - 1) >> 1;
        ValueC parent_item = h->items[parent];
        if (value_c_compare(item, parent_item) >= 0) break;
        h->items[i] = parent_item;
        i = parent;
    }
    h->items[i] = item;
}

static ValueC heap_c_pop(HeapC* h)
{
    ValueC root = h->items[0];
    h->count--;
    if (h->count > 0)
    {
        ValueC last = h->items[h->count];
        int i = 0;
        while (1)
        {
            int left = (i << 1) + 1;
            if (left >= h->count) break;
            int smallest = left;
            ValueC best = h->items[left];
            int right = left + 1;
            if (right < h->count)
            {
                ValueC candidate = h->items[right];
                if (value_c_compare(candidate, best) < 0)
                {
                    smallest = right;
                    best = candidate;
                }
            }
            if (value_c_compare(last, best) <= 0) break;
            h->items[i] = best;
            i = smallest;
        }
        h->items[i] = last;
    }
    return root;
}

static u64 drain_c(void* heap, HeapC* h, ValueC* items, int count, int rounds)
{
    int mask = count - 1;
    u64 total = 0;
    for (int r = 0; r < rounds; r++)
    {
        int step = ((r * 4099) | 1) & mask;
        int offset = (r * 7919) & mask;
        for (int i = 0; i < count; i++) heap_c_push(heap, h, items[(i * step + offset) & mask]);
        u64 hash = 14695981039346656037ull;
        int unordered = 0;
        ValueC prev = heap_c_pop(h);
        hash = value_c_weight(prev, hash);
        for (int i = 1; i < count; i++)
        {
            ValueC item = heap_c_pop(h);
            if (value_c_compare(prev, item) > 0) unordered++;
            hash = value_c_weight(item, hash);
            prev = item;
        }
        total = total * 31 + hash + (u64)unordered * 1000003;
    }
    return total;
}

static u64 run_c(void* heap, u64 seed)
{
    ValueC* items = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)Count * sizeof(ValueC));
    u64 state = seed;
    for (int i = 0; i < Count; i++)
    {
        state = bench_next(state);
        int key = (int)(state >> 33);
        state = bench_next(state);
        items[i].key = key;
        items[i].tag = state;
    }
    HeapC* h = HeapAlloc(heap, 0, sizeof(HeapC));
    h->items = HeapAlloc(heap, HEAP_ZERO_MEMORY, (u64)InitialCapacity * sizeof(ValueC));
    h->count = 0;
    h->capacity = InitialCapacity;
    u64 result = drain_c(heap, h, items, Count, Rounds);
    HeapFree(heap, 0, h->items);
    HeapFree(heap, 0, h);
    HeapFree(heap, 0, items);
    return result;
}

void start(void)
{
    void* heap = GetProcessHeap();
    bench_start();
    u64 checksum = run_a(heap, 1);
    checksum = checksum * 31 + run_b(heap, 2);
    checksum = checksum * 31 + run_c(heap, 3);
    bench_report(checksum);
}
