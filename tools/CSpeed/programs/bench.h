// What tools\CSpeed's C programs share, as bench.cs for the C# programs (README.md). They use no C runtime and no Windows
// SDK, only the pinned toolchain: clang-cl compiles them, and the tool links them as ncs links its own programs
// (NativeCompiler.Linker), with kernel32's functions and ntdll's memcpy, memmove and memset through import libraries that
// llvm-dlltool makes. So this header declares the few Windows functions they call. Each program's entry point is start,
// which calls bench_start before its work and bench_report after it.
#pragma once

typedef unsigned long long u64;
typedef long long i64;
typedef unsigned int u32;
typedef unsigned short u16;

__declspec(dllimport) void* __stdcall GetStdHandle(u32 which);
__declspec(dllimport) int __stdcall WriteFile(void* file, const void* buffer, u32 count, u32* written, void* overlapped);
__declspec(dllimport) int __stdcall QueryPerformanceCounter(i64* count);
__declspec(dllimport) int __stdcall QueryPerformanceFrequency(i64* frequency);
__declspec(dllimport) void* __stdcall GetCurrentThread(void);
__declspec(dllimport) int __stdcall QueryThreadCycleTime(void* thread, u64* cycles);
__declspec(dllimport) void* __stdcall GetProcessHeap(void);
__declspec(dllimport) void* __stdcall HeapAlloc(void* heap, u32 flags, u64 bytes);
__declspec(dllimport) void* __stdcall HeapReAlloc(void* heap, u32 flags, void* memory, u64 bytes);
__declspec(dllimport) int __stdcall HeapFree(void* heap, u32 flags, void* memory);
__declspec(dllimport) __declspec(noreturn) void __stdcall ExitProcess(u32 code);

void* memcpy(void* to, const void* from, u64 count);

#define HEAP_ZERO_MEMORY 0x00000008u

// The symbol a program that uses floating point refers to, which the C runtime would define.
int _fltused = 0;

// The pseudo-random numbers both sides of a pair draw: Knuth's MMIX linear congruential generator.
static inline u64 bench_next(u64 state) { return state * 6364136223846793005ull + 1442695040888963407ull; }

static i64 bench_started;
static u64 bench_start_cycles;

// Marks the work's start.
static void bench_start(void)
{
    QueryThreadCycleTime(GetCurrentThread(), &bench_start_cycles);
    QueryPerformanceCounter(&bench_started);
}

static void bench_line(const char* name, u64 value)
{
    char line[64];
    u32 length = 0;
    while (name[length] != 0)
    {
        line[length] = name[length];
        length++;
    }
    line[length++] = ' ';
    char digits[20];
    u32 count = 0;
    do
    {
        digits[count++] = (char)('0' + value % 10);
        value /= 10;
    } while (value != 0);
    while (count > 0) line[length++] = digits[--count];
    line[length++] = '\r';
    line[length++] = '\n';
    u32 written;
    WriteFile(GetStdHandle((u32)-11), line, length, &written, 0);
}

// Marks the work's end, writes the checksum, the microseconds and the thread's cycles since bench_start, which tools\CSpeed
// reads, and ends the program.
__declspec(noreturn) static void bench_report(u64 checksum)
{
    i64 ended, frequency;
    u64 cycles;
    QueryPerformanceCounter(&ended);
    QueryThreadCycleTime(GetCurrentThread(), &cycles);
    QueryPerformanceFrequency(&frequency);
    bench_line("checksum", checksum);
    bench_line("microseconds", (u64)((ended - bench_started) * 1000000 / frequency));
    bench_line("cycles", cycles - bench_start_cycles);
    ExitProcess(0);
}
