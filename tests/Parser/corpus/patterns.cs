namespace Corpus.Patterns;

public record Point(int X, int Y);

public static class Patterns
{
    public static string Classify(object? o) => o switch
    {
        null => "null",
        int i when i < 0 => "negative",
        int and >= 0 and < 10 => "digit",
        int => "number",
        string { Length: 0 } => "empty",
        string s => $"text of {s.Length}",
        Point(0, 0) => "origin",
        Point { X: var x, Y: > 0 } => $"above at {x}",
        int[] and [] => "empty array",
        int[] and [1, .., var last] => $"starts with 1, ends with {last}",
        not null => "something",
    };

    public static bool IsLetter(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z';

    public static int Sum((int, int)? pair) => pair is (var a, var b) ? a + b : 0;
}
