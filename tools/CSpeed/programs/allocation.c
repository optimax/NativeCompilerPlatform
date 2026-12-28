// The allocation of many small objects (tools\CSpeed, README.md), as allocation.cs: binary trees of depths MinDepth to
// MaxDepth by twos, 2^(MaxDepth - depth + MinDepth) of each, each node allocated on the process heap after its children,
// counted, and freed children first.
#include "bench.h"

enum { MinDepth = 4, MaxDepth = 14 };

typedef struct Node
{
    struct Node* left;
    struct Node* right;
} Node;

static void* heap;

static Node* make(int depth)
{
    Node* left = 0;
    Node* right = 0;
    if (depth > 0)
    {
        left = make(depth - 1);
        right = make(depth - 1);
    }
    Node* node = HeapAlloc(heap, 0, sizeof(Node));
    node->left = left;
    node->right = right;
    return node;
}

static int check(Node* node) { return node->left == 0 ? 1 : 1 + check(node->left) + check(node->right); }

static void release(Node* node)
{
    if (node->left != 0)
    {
        release(node->left);
        release(node->right);
    }
    HeapFree(heap, 0, node);
}

void start(void)
{
    heap = GetProcessHeap();
    bench_start();
    u64 checksum = 0;
    for (int depth = MinDepth; depth <= MaxDepth; depth += 2)
    {
        int trees = 1 << (MaxDepth - depth + MinDepth);
        for (int i = 0; i < trees; i++)
        {
            Node* tree = make(depth);
            checksum += (u64)check(tree);
            release(tree);
        }
    }
    bench_report(checksum);
}
