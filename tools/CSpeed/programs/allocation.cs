// The allocation of many small objects (tools\CSpeed, README.md), as allocation.c: binary trees of depths MinDepth to
// MaxDepth by twos, 2^(MaxDepth - depth + MinDepth) of each, each node a class object made after its children, counted,
// and freed children first (Native C# frees class objects explicitly: the Language Reference, section 4).
#nullable enable
using System;

sealed class Node
{
    public Node? Left, Right;

    public Node(Node? left, Node? right)
    {
        Left = left;
        Right = right;
    }
}

static class Program
{
    const int MinDepth = 4, MaxDepth = 14;

    static Node Make(int depth)
    {
        Node? left = null, right = null;
        if (depth > 0)
        {
            left = Make(depth - 1);
            right = Make(depth - 1);
        }
        return new Node(left, right);
    }

    static int Check(Node node) => node.Left == null ? 1 : 1 + Check(node.Left) + Check(node.Right!);

    static void Release(Node node)
    {
        if (node.Left != null)
        {
            Release(node.Left);
            Release(node.Right!);
        }
        node.Free();
    }

    static int Main()
    {
        Bench.Start();
        ulong checksum = 0;
        for (int depth = MinDepth; depth <= MaxDepth; depth += 2)
        {
            int trees = 1 << (MaxDepth - depth + MinDepth);
            for (int i = 0; i < trees; i++)
            {
                Node tree = Make(depth);
                checksum += (ulong)Check(tree);
                Release(tree);
            }
        }
        Bench.Report(checksum);
        return 0;
    }
}
