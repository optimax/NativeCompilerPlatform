#define FEATURE_A
#undef FEATURE_B
#nullable enable
using System;

namespace Corpus.Directives;

#region Conditional compilation
public static class Directives
{
#if FEATURE_A && !FEATURE_B
    public const string Mode = "A";
#elif FEATURE_B
    public const string Mode = "B";
#else
#error This branch is inactive, so the error is not reported.
    public const string Mode = "none";
#endif

#pragma warning disable CS0168
    public static void Unused()
    {
        int unused;
#pragma warning restore CS0168
#line 200 "virtual.cs"
        Console.WriteLine(Mode);
#line default
#line hidden
        Console.WriteLine("hidden");
#line default
    }

#nullable disable
    public static string Oblivious(string s) => s;
#nullable restore
}
#endregion
