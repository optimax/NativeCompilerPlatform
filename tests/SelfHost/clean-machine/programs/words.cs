// The program tests\SelfHost builds with each stage: a record, LINQ and string formatting.
using System;
using System.Collections.Generic;
using System.Linq;
static class Program
{
    record Word(string Text, int Weight);
    static int Main()
    {
        var words = new List<Word> { new("native", 3), new("compiler", 5), new("stage", 1) };
        var ordered = words.OrderByDescending(w => w.Weight).Select(w => w.Text.ToUpperInvariant());
        Console.WriteLine(string.Join(" ", ordered) + " " + words.Sum(w => w.Weight) + " " + words[0]);
        return 42;
    }
}
