/* Memory (C17 7.22.3), of the process's heap, whose blocks are aligned to 16 bytes on 64-bit Windows and to 8 on 32-bit.
   Defines: malloc calloc realloc free aligned_alloc. */
#include <stdlib.h>
#include <errno.h>

[[nc::import("kernel32")]] void *GetProcessHeap(void);
[[nc::import("kernel32")]] void *HeapAlloc(void *heap, unsigned int flags, size_t size);
[[nc::import("kernel32")]] void *HeapReAlloc(void *heap, unsigned int flags, void *memory, size_t size);
[[nc::import("kernel32")]] int HeapFree(void *heap, unsigned int flags, void *memory);

static void *checked(void *memory)
{
    if (!memory) errno = ENOMEM;
    return memory;
}

void *malloc(size_t size) { return checked(HeapAlloc(GetProcessHeap(), 0, size)); }

void *calloc(size_t count, size_t size)
{
    if (size && count > (size_t)-1 / size) return checked(NULL);
    return checked(HeapAlloc(GetProcessHeap(), 8 /* zeroed */, count * size));
}

void *realloc(void *memory, size_t size) { return memory ? checked(HeapReAlloc(GetProcessHeap(), 0, memory, size)) : malloc(size); }

/* An alignment beyond the heap's own is not supported, which C lets a library say by a null pointer. */
void *aligned_alloc(size_t alignment, size_t size)
{
    if (!alignment || alignment & (alignment - 1) || alignment > 2 * sizeof(void *)) { errno = EINVAL; return NULL; }
    return malloc(size);
}

void free(void *memory) { if (memory) HeapFree(GetProcessHeap(), 0, memory); }
