using System;

namespace Corpus.Interpolation;

public static class Interpolation
{
    public static string Format(string name, double value, DateTime when, int[] items) =>
        $"{name,-10}|{value,8:F2}|{when:yyyy-MM-dd}|{items.Length}|{(value > 0 ? "positive" : "other")}";

    public static string Nested(int a, int b) => $"outer {$"inner {a + b}"} {{escaped}}";

    public static string Verbatim(string path) => $@"path: ""{path}""" + @$"{path}\file";

    public static string Multiline(int x) => $"value: {x switch
    {
        0 => "zero",
        > 0 => "positive",
        _ => "negative",
    }}";
}
