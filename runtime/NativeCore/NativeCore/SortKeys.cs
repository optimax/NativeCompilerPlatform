// .NET's SortKey and SortVersion natively (TO-DO "Native C#: CompareInfo's Searches and Sort Keys"): C# keeps binding
// .NET's classes, which CompareInfo's GetSortKey and Version give, and natively their values are objects of NativeSortKey
// and NativeSortVersion, which stand in for them (NativeCore.StandInName), as NativeCompareInfo does for CompareInfo;
// their members are the core's by the usual convention. A sort key is ICU's (ucol_getSortKey of the collator .NET makes
// for the options, its terminating zero included), compared byte by byte and hashed by the compare info, as .NET's; a sort
// version is the collator's ICU version and the culture's LCID, as .NET's GetSortVersion makes it.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Globalization;

    /// <summary>.NET's SortKey natively: the string, the compare info and options it was made with, and its key's bytes.</summary>
    sealed class NativeSortKey
    {
        internal readonly NativeCompareInfo CompareInfo;
        internal readonly string Text;
        internal readonly CompareOptions Options;
        internal readonly byte[] KeyData;

        internal NativeSortKey(NativeCompareInfo compareInfo, string text, CompareOptions options, byte[] keyData)
        {
            CompareInfo = compareInfo;
            Text = text;
            Options = options;
            KeyData = keyData;
        }

        internal static SortKey Of(NativeSortKey key) => (SortKey)(object)key;

        internal static NativeSortKey Of(SortKey key) => (NativeSortKey)(object)key;

        /// <summary>.NET's: another sort key of the same bytes.</summary>
        public override bool Equals(object? value)
        {
            if (value is not NativeSortKey other || other.KeyData.Length != KeyData.Length) return false;
            for (int i = 0; i < KeyData.Length; i++)
                if (KeyData[i] != other.KeyData[i]) return false;
            return true;
        }

        /// <summary>.NET's: the compare info's hash of the string with the options (the core's, of its sort key: CompareInfoMembers.GetHashCode).</summary>
        public override int GetHashCode() => CompareInfoMembers.GetHashCode(NativeCompareInfo.Of(CompareInfo), Text, Options);

        public override string ToString() => "SortKey - " + CompareInfo.Name + ", " + Options.ToString() + ", " + Text;

        /// <summary>.NET's SequenceCompareTo of the keys: the difference of the first bytes that differ, else of the lengths.</summary>
        internal static int Compare(byte[] first, byte[] second)
        {
            int common = first.Length < second.Length ? first.Length : second.Length;
            for (int i = 0; i < common; i++)
                if (first[i] != second[i]) return first[i] - second[i];
            return first.Length - second.Length;
        }
    }

    static class StaticSortKeyMembers
    {
        public static int Compare(SortKey sortkey1, SortKey sortkey2)
        {
            ArgumentNullException.ThrowIfNull(sortkey1, nameof(sortkey1));
            ArgumentNullException.ThrowIfNull(sortkey2, nameof(sortkey2));
            return NativeSortKey.Compare(NativeSortKey.Of(sortkey1).KeyData, NativeSortKey.Of(sortkey2).KeyData);
        }
    }

    /// <summary>SortKey's instance members; Equals, GetHashCode and ToString are NativeSortKey's overrides.</summary>
    static class SortKeyMembers
    {
        public static string get_OriginalString(this SortKey key) => NativeSortKey.Of(key).Text;

        /// <summary>A copy of the key's bytes, as .NET's.</summary>
        public static byte[] get_KeyData(this SortKey key)
        {
            var data = NativeSortKey.Of(key).KeyData;
            var copy = new byte[data.Length];
            for (int i = 0; i < data.Length; i++) copy[i] = data[i];
            return copy;
        }
    }

    /// <summary>.NET's SortVersion natively: a full version and a sort id; its ToString is object's, the class's name.</summary>
    sealed class NativeSortVersion : IEquatable<SortVersion?>
    {
        internal readonly int FullVersion;
        internal readonly Guid SortId;

        internal NativeSortVersion(int fullVersion, Guid sortId)
        {
            FullVersion = fullVersion;
            SortId = sortId;
        }

        /// <summary>.NET's internal constructor: the sort id the effective LCID's bytes where none is given.</summary>
        internal NativeSortVersion(int nlsVersion, int effectiveId, Guid customVersion)
        {
            FullVersion = nlsVersion;
            if (customVersion == Guid.Empty)
                customVersion = new Guid(0, 0, 0, 0, 0, 0, 0, (byte)(effectiveId >> 24), (byte)((effectiveId & 0x00FF0000) >> 16), (byte)((effectiveId & 0x0000FF00) >> 8), (byte)(effectiveId & 0xFF));
            SortId = customVersion;
        }

        internal static SortVersion Of(NativeSortVersion version) => (SortVersion)(object)version;

        internal static NativeSortVersion Of(SortVersion version) => (NativeSortVersion)(object)version;

        public override bool Equals(object? obj) => obj is NativeSortVersion other && Equals(Of(other));

        public bool Equals(SortVersion? other)
        {
            if (other is null) return false;
            var version = Of(other);
            return FullVersion == version.FullVersion && SortId == version.SortId;
        }

        public override int GetHashCode() => FullVersion * 7 | SortId.GetHashCode();
    }

    /// <summary>SortVersion's constructor and operators.</summary>
    static class StaticSortVersionMembers
    {
        public static SortVersion New(int fullVersion, Guid sortId) => NativeSortVersion.Of(new NativeSortVersion(fullVersion, sortId));

        public static bool op_Equality(SortVersion? left, SortVersion? right)
        {
            if (right is null) return left is null;
            return NativeSortVersion.Of(right).Equals(left);
        }

        public static bool op_Inequality(SortVersion? left, SortVersion? right) => !op_Equality(left, right);
    }

    /// <summary>SortVersion's instance members; Equals of an object and GetHashCode are NativeSortVersion's overrides.</summary>
    static class SortVersionMembers
    {
        public static int get_FullVersion(this SortVersion version) => NativeSortVersion.Of(version).FullVersion;

        public static Guid get_SortId(this SortVersion version) => NativeSortVersion.Of(version).SortId;

        public static bool Equals(this SortVersion version, SortVersion? other) => NativeSortVersion.Of(version).Equals(other);
    }
}
