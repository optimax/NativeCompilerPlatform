// String building (tools\CSpeed, README.md), as strings.c: a text of Pieces pieces ("item", the piece's number in decimal,
// a comma) appended to a StringBuilder, made a string, and the string's characters hashed (FNV-1a), Rounds times.
using System;
using System.Text;

static class Program
{
    const int Pieces = 200000, Rounds = 25;

    static ulong Build(int pieces)
    {
        var builder = new StringBuilder();
        for (int i = 0; i < pieces; i++)
        {
            builder.Append("item");
            builder.Append(i);
            builder.Append(',');
        }
        string text = builder.ToString();
        builder.Free();
        ulong hash = 14695981039346656037UL;
        for (int i = 0; i < text.Length; i++) hash = (hash ^ text[i]) * 1099511628211UL;
        return hash;
    }

    static int Main()
    {
        Bench.Start();
        ulong checksum = 0;
        for (int round = 0; round < Rounds; round++) checksum = checksum * 31 + Build(Pieces);
        Bench.Report(checksum);
        return 0;
    }
}
