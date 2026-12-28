using System;
using System.Collections.Generic;

namespace Corpus.Modern;

public record Person(string Name, int Age)
{
    public required string Email { get; init; }
}

public readonly record struct Money(decimal Amount, string Currency);

public class Counter(int start)
{
    private int _count = start;

    // C# 14: the `field` keyword in a property accessor.
    public string Label
    {
        get => field ?? "unnamed";
        set => field = value.Trim();
    }

    public int Next() => ++_count;
}

public static class Collections
{
    public static int[] Combine(int[] a, IEnumerable<int> b) => [0, .. a, .. b, 99];

    public static List<string> Empty() => [];
}

// C# 14: extension members.
public static class StringExtensions
{
    extension(string s)
    {
        public bool IsBlank => string.IsNullOrWhiteSpace(s);
        public static string Repeat(string text, int n) => string.Concat(System.Linq.Enumerable.Repeat(text, n));
    }
}

public class Node
{
    public Node? Next { get; set; }
    public int Value { get; set; }

    // C# 14: null-conditional assignment.
    public static void Bump(Node? n) => n?.Value = n.Value + 1;
}
