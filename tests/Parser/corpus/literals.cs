namespace Corpus.Literals;

public static class Literals
{
    public const int Decimal = 1_000_000;
    public const int Hex = 0x7FFF_FFFF;
    public const int Binary = 0b1010_0101;
    public const long Long = 42L;
    public const ulong Unsigned = 42UL;
    public const float Float = 1.5e-3f;
    public const double Double = .25d;
    public const decimal Money = 19.99m;
    public const char Tab = '\t';
    public const char Unicode = '\u00E9';
    public const string Escapes = "line\nquote\"backslash\\";
    public const string Verbatim = @"C:\path\""quoted""";
    public static readonly System.ReadOnlyMemory<byte> Utf8 = "UTF-8 bytes"u8.ToArray();

    public const string Raw = """
        A raw string with "quotes" and \backslashes\,
          keeping relative indentation.
        """;

    public static string InterpolatedRaw(int x) => $$"""
        {"value": {{x}}, "braces": "{}"}
        """;

    public const string SingleLineRaw = """She said "hi".""";
}
