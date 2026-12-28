// String building (tools\CSpeed, README.md), as strings.cs: a text of Pieces pieces ("item", the piece's number in decimal,
// a comma) appended to a builder of UTF-16 characters that doubles its capacity from 16, then copied into a string of its
// own length, and the string's characters hashed (FNV-1a), Rounds times.
#include "bench.h"

enum { Pieces = 200000, Rounds = 25 };

typedef struct
{
    u16* chars;
    u64 length;
    u64 capacity;
} Builder;

static void* heap;

static void reserve(Builder* builder, u64 needed)
{
    if (needed <= builder->capacity) return;
    u64 capacity = builder->capacity;
    while (capacity < needed) capacity *= 2;
    builder->chars = HeapReAlloc(heap, 0, builder->chars, capacity * sizeof(u16));
    builder->capacity = capacity;
}

static void append_text(Builder* builder, const u16* text, u64 count)
{
    reserve(builder, builder->length + count);
    memcpy(builder->chars + builder->length, text, count * sizeof(u16));
    builder->length += count;
}

static void append_number(Builder* builder, int value)
{
    u16 digits[10];
    int count = 0;
    do
    {
        digits[9 - count++] = (u16)('0' + value % 10);
        value /= 10;
    } while (value != 0);
    append_text(builder, digits + 10 - count, (u64)count);
}

static void append_char(Builder* builder, u16 c)
{
    reserve(builder, builder->length + 1);
    builder->chars[builder->length++] = c;
}

static u64 build(int pieces)
{
    Builder builder = { HeapAlloc(heap, 0, 16 * sizeof(u16)), 0, 16 };
    const u16* item = (const u16*)L"item";
    for (int i = 0; i < pieces; i++)
    {
        append_text(&builder, item, 4);
        append_number(&builder, i);
        append_char(&builder, ',');
    }
    u64 length = builder.length;
    u16* text = HeapAlloc(heap, 0, length * sizeof(u16));
    memcpy(text, builder.chars, length * sizeof(u16));
    HeapFree(heap, 0, builder.chars);
    u64 hash = 14695981039346656037ull;
    for (u64 i = 0; i < length; i++) hash = (hash ^ text[i]) * 1099511628211ull;
    HeapFree(heap, 0, text);
    return hash;
}

void start(void)
{
    heap = GetProcessHeap();
    bench_start();
    u64 checksum = 0;
    for (int round = 0; round < Rounds; round++) checksum = checksum * 31 + build(Pieces);
    bench_report(checksum);
}
