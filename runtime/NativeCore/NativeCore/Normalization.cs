// .NET's StringNormalizationExtensions natively (TO-DO "M6: Binder: String Members"): those of strings by the core's
// convention (StaticStringNormalizationExtensionsMembers), string's own Normalize and IsNormalized; those of spans as
// extension methods over the core's spans (NativeCoreNormalizationExtensions), which C# finds where .NET's, of .NET's
// spans, do not apply. The normalization is Windows' own, as string's is.
#nullable enable
using System;
using System.Text;

namespace NativeCore
{
    using System;
    using System.Text;
    /// <summary>The static members of .NET's StringNormalizationExtensions.</summary>
    static class StaticStringNormalizationExtensionsMembers
    {
        public static bool IsNormalized(string strInput) => StringMembers.IsNormalized(strInput);

        public static bool IsNormalized(string strInput, NormalizationForm normalizationForm) => StringMembers.IsNormalized(strInput, normalizationForm);

        public static string Normalize(string strInput) => StringMembers.Normalize(strInput);

        public static string Normalize(string strInput, NormalizationForm normalizationForm) => StringMembers.Normalize(strInput, normalizationForm);
    }
}

/// <summary>The span members of .NET's StringNormalizationExtensions over the core's spans.</summary>
public static class NativeCoreNormalizationExtensions
{
    public static bool IsNormalized(this System.ReadOnlySpan<char> source, System.Text.NormalizationForm normalizationForm = System.Text.NormalizationForm.FormC) =>
        NativeCore.StringMembers.IsNormalized(source.ToString(), normalizationForm);

    public static int GetNormalizedLength(this System.ReadOnlySpan<char> source, System.Text.NormalizationForm normalizationForm = System.Text.NormalizationForm.FormC) =>
        NativeCore.StringMembers.Normalize(source.ToString(), normalizationForm).Length;

    /// <summary>The span normalized into the destination; false, and nothing written, where it does not fit.</summary>
    public static bool TryNormalize(this System.ReadOnlySpan<char> source, System.Span<char> destination, out int charsWritten, System.Text.NormalizationForm normalizationForm = System.Text.NormalizationForm.FormC)
    {
        var normalized = NativeCore.StringMembers.Normalize(source.ToString(), normalizationForm);
        if (normalized.Length > destination.Length)
        {
            charsWritten = 0;
            return false;
        }
        for (int i = 0; i < normalized.Length; i++) destination[i] = normalized[i];
        charsWritten = normalized.Length;
        return true;
    }
}
