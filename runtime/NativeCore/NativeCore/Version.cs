// .NET's Version natively (TO-DO "M6: Binder: .NET Types the Binder Uses"): C# keeps binding .NET's Version, which
// .NET's AssemblyName takes and gives, and natively its values are objects of NativeVersion, which stands in for it
// (NativeCore.StandInName), as NativeCultureInfo does for CultureInfo; its members are the core's by the usual
// convention (StaticVersionMembers, VersionMembers), which name System.Version in full: a program's own global Version
// would hide it here. Its four parts, -1 for a build or revision not given, compared, hashed and written as .NET's,
// with its exceptions; its text parsed as .NET's (TO-DO "Native C#: Version's Parsing").
#nullable enable

namespace NativeCore
{
    using System;
    sealed class NativeVersion : IComparable<System.Version?>, IEquatable<System.Version?>, ICloneable
    {
        /// <summary>ICloneable's Clone, as .NET's Version's (TO-DO "Native C#: Arrays' Last Gaps").</summary>
        object ICloneable.Clone() => VersionMembers.Clone(Of(this));

        internal readonly int Major;
        internal readonly int Minor;
        internal readonly int Build;
        internal readonly int Revision;

        internal NativeVersion(int major, int minor, int build, int revision)
        {
            Major = major;
            Minor = minor;
            Build = build;
            Revision = revision;
        }

        /// <summary>The stand-in as the .NET type C# sees, and back.</summary>
        internal static System.Version Of(NativeVersion version) => (System.Version)(object)version;

        internal static NativeVersion Of(System.Version version) => (NativeVersion)(object)version;

        public int CompareTo(System.Version? other)
        {
            if (ReferenceEquals(other, this)) return 0;
            if (other is null) return 1;
            var value = Of(other);
            if (Major != value.Major) return Major > value.Major ? 1 : -1;
            if (Minor != value.Minor) return Minor > value.Minor ? 1 : -1;
            if (Build != value.Build) return Build > value.Build ? 1 : -1;
            if (Revision != value.Revision) return Revision > value.Revision ? 1 : -1;
            return 0;
        }

        public bool Equals(System.Version? other)
        {
            if (ReferenceEquals(other, this)) return true;
            if (other is null) return false;
            var value = Of(other);
            return Major == value.Major && Minor == value.Minor && Build == value.Build && Revision == value.Revision;
        }

        public override bool Equals(object? obj) => Equals(obj as System.Version);

        /// <summary>.NET's: the low bits of each part, packed.</summary>
        public override int GetHashCode()
        {
            int accumulator = 0;
            accumulator |= (Major & 0x0000000F) << 28;
            accumulator |= (Minor & 0x000000FF) << 20;
            accumulator |= (Build & 0x000000FF) << 12;
            accumulator |= Revision & 0x00000FFF;
            return accumulator;
        }

        /// <summary>How many parts it has, two to four.</summary>
        internal int FieldCount => Build == -1 ? 2 : Revision == -1 ? 3 : 4;

        /// <summary>The parts it has, two to four, separated by dots.</summary>
        public override string ToString() => Text(FieldCount);

        /// <summary>The first fieldCount parts' text written to the destination if it fits, else nothing written and false (TryFormat).</summary>
        internal bool TryWrite(Span<char> destination, int fieldCount, out int charsWritten)
        {
            var text = Text(fieldCount);
            charsWritten = 0;
            if (text.Length > destination.Length) return false;
            for (int i = 0; i < text.Length; i++) destination[i] = text[i];
            charsWritten = text.Length;
            return true;
        }

        /// <summary>The same as UTF-8, whose bytes are its text's, all ASCII.</summary>
        internal bool TryWrite(Span<byte> destination, int fieldCount, out int bytesWritten)
        {
            var text = Text(fieldCount);
            bytesWritten = 0;
            if (text.Length > destination.Length) return false;
            for (int i = 0; i < text.Length; i++) destination[i] = (byte)text[i];
            bytesWritten = text.Length;
            return true;
        }

        /// <summary>
        /// A version's text parsed as .NET's Version.ParseVersion: two to four parts separated by dots, each an int as int.Parse
        /// reads one with NumberStyles.Integer (white space around it and a sign allowed) and not negative. Null where it fails
        /// and throwOnFailure is false; else .NET's exceptions in its order, each part's under its parameter's name: the major
        /// and minor parts the input's, the build and the revision their own.
        /// </summary>
        internal static System.Version? Parse(string text, bool throwOnFailure)
        {
            int majorEnd = text.IndexOf('.');
            int minorEnd = majorEnd < 0 ? -1 : text.IndexOf('.', majorEnd + 1);
            int buildEnd = minorEnd < 0 ? -1 : text.IndexOf('.', minorEnd + 1);
            if (majorEnd < 0 || buildEnd >= 0 && text.IndexOf('.', buildEnd + 1) >= 0)
            {
                if (throwOnFailure) throw new ArgumentException("Version string portion was too short or too long.", "input");
                return null;
            }
            if (!Part(text, 0, majorEnd, "input", throwOnFailure, out int major)) return null;
            if (minorEnd < 0)
                return Part(text, majorEnd + 1, text.Length, "input", throwOnFailure, out int lastMinor) ? Of(new NativeVersion(major, lastMinor, -1, -1)) : null;
            if (!Part(text, majorEnd + 1, minorEnd, "input", throwOnFailure, out int minor)) return null;
            if (buildEnd < 0)
                return Part(text, minorEnd + 1, text.Length, "build", throwOnFailure, out int lastBuild) ? Of(new NativeVersion(major, minor, lastBuild, -1)) : null;
            return Part(text, minorEnd + 1, buildEnd, "build", throwOnFailure, out int build) && Part(text, buildEnd + 1, text.Length, "revision", throwOnFailure, out int revision)
                ? Of(new NativeVersion(major, minor, build, revision)) : null;
        }

        // A part of a version's text, from start to end: an int that is not negative; int.Parse's exceptions quote the part.
        static bool Part(string text, int start, int end, string name, bool throwOnFailure, out int part)
        {
            var digits = text.Substring(start, end - start);
            int result = Parsing.Integer(digits, System.Globalization.NumberStyles.Integer, 32, true, out var value);
            part = unchecked((int)value);
            if (!throwOnFailure) return result == 0 && part >= 0;
            if (result != 0) throw Parsing.Failure(result, digits, "an Int32");
            ArgumentOutOfRangeException.ThrowIfNegative(part, name);
            return true;
        }

        /// <summary>The first parts, as many as asked for: zero to as many as it has, else .NET's ArgumentException.</summary>
        internal string Text(int fieldCount)
        {
            if ((uint)fieldCount > 4) throw new ArgumentException("Argument must be between 0 and 4.", nameof(fieldCount));
            if (fieldCount >= 3 && Build == -1) throw new ArgumentException("Argument must be between 0 and 2.", nameof(fieldCount));
            if (fieldCount == 4 && Revision == -1) throw new ArgumentException("Argument must be between 0 and 3.", nameof(fieldCount));
            switch (fieldCount)
            {
                case 0: return "";
                case 1: return Major.ToString();
                case 2: return Major + "." + Minor;
                case 3: return Major + "." + Minor + "." + Build;
                default: return Major + "." + Minor + "." + Build + "." + Revision;
            }
        }
    }

    /// <summary>Version's constructors, operators and static members.</summary>
    static class StaticVersionMembers
    {
        public static System.Version New(int major, int minor, int build, int revision)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(major, nameof(major));
            ArgumentOutOfRangeException.ThrowIfNegative(minor, nameof(minor));
            ArgumentOutOfRangeException.ThrowIfNegative(build, nameof(build));
            ArgumentOutOfRangeException.ThrowIfNegative(revision, nameof(revision));
            return NativeVersion.Of(new NativeVersion(major, minor, build, revision));
        }

        public static System.Version New(int major, int minor, int build)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(major, nameof(major));
            ArgumentOutOfRangeException.ThrowIfNegative(minor, nameof(minor));
            ArgumentOutOfRangeException.ThrowIfNegative(build, nameof(build));
            return NativeVersion.Of(new NativeVersion(major, minor, build, -1));
        }

        public static System.Version New(int major, int minor)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(major, nameof(major));
            ArgumentOutOfRangeException.ThrowIfNegative(minor, nameof(minor));
            return NativeVersion.Of(new NativeVersion(major, minor, -1, -1));
        }

        public static System.Version New() => NativeVersion.Of(new NativeVersion(0, 0, -1, -1));

        /// <summary>A version of its text, as Parse reads it.</summary>
        public static System.Version New(string version) => Parse(version);

        public static System.Version Parse(string input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return NativeVersion.Parse(input, true)!;
        }

        public static System.Version Parse(ReadOnlySpan<char> input) => NativeVersion.Parse(input.ToString(), true)!;

        /// <summary>UTF-8 text, decoded and parsed as a string (Parsing.Utf8).</summary>
        public static System.Version Parse(ReadOnlySpan<byte> utf8Text) => NativeVersion.Parse(Parsing.Utf8(utf8Text), true)!;

        public static bool TryParse(string? input, out System.Version? result)
        {
            result = input == null ? null : NativeVersion.Parse(input, false);
            return result is not null;
        }

        public static bool TryParse(ReadOnlySpan<char> input, out System.Version? result)
        {
            result = NativeVersion.Parse(input.ToString(), false);
            return result is not null;
        }

        public static bool TryParse(ReadOnlySpan<byte> utf8Text, out System.Version? result)
        {
            result = NativeVersion.Parse(Parsing.Utf8(utf8Text), false);
            return result is not null;
        }

        public static bool op_Equality(System.Version? v1, System.Version? v2)
        {
            if (v2 is null) return v1 is null;
            return ReferenceEquals(v2, v1) || NativeVersion.Of(v2).Equals(v1);
        }

        public static bool op_Inequality(System.Version? v1, System.Version? v2) => !op_Equality(v1, v2);

        public static bool op_LessThan(System.Version? v1, System.Version? v2)
        {
            if (v1 is null) return !(v2 is null);
            return NativeVersion.Of(v1).CompareTo(v2) < 0;
        }

        public static bool op_LessThanOrEqual(System.Version? v1, System.Version? v2)
        {
            if (v1 is null) return true;
            return NativeVersion.Of(v1).CompareTo(v2) <= 0;
        }

        public static bool op_GreaterThan(System.Version? v1, System.Version? v2) => op_LessThan(v2, v1);

        public static bool op_GreaterThanOrEqual(System.Version? v1, System.Version? v2) => op_LessThanOrEqual(v2, v1);
    }

    /// <summary>Version's instance members; Equals of an object, GetHashCode and ToString are NativeVersion's overrides.</summary>
    static class VersionMembers
    {
        public static int get_Major(this System.Version version) => NativeVersion.Of(version).Major;

        public static int get_Minor(this System.Version version) => NativeVersion.Of(version).Minor;

        public static int get_Build(this System.Version version) => NativeVersion.Of(version).Build;

        public static int get_Revision(this System.Version version) => NativeVersion.Of(version).Revision;

        public static short get_MajorRevision(this System.Version version) => (short)(NativeVersion.Of(version).Revision >> 16);

        public static short get_MinorRevision(this System.Version version) => (short)(NativeVersion.Of(version).Revision & 0xFFFF);

        public static object Clone(this System.Version version)
        {
            var own = NativeVersion.Of(version);
            return NativeVersion.Of(new NativeVersion(own.Major, own.Minor, own.Build, own.Revision));
        }

        public static int CompareTo(this System.Version version, System.Version? value) => NativeVersion.Of(version).CompareTo(value);

        /// <summary>IComparable's: null is less, and anything but a version is .NET's ArgumentException, of the parameter .NET names version.</summary>
        public static int CompareTo(this System.Version version, object? version2)
        {
            if (version2 == null) return 1;
            if (version2 as System.Version is { } other) return NativeVersion.Of(version).CompareTo(other);
            throw new ArgumentException("Object must be of type Version.", "version");
        }

        public static bool TryFormat(this System.Version version, Span<char> destination, out int charsWritten) =>
            NativeVersion.Of(version).TryWrite(destination, NativeVersion.Of(version).FieldCount, out charsWritten);

        public static bool TryFormat(this System.Version version, Span<char> destination, int fieldCount, out int charsWritten) =>
            NativeVersion.Of(version).TryWrite(destination, fieldCount, out charsWritten);

        public static bool TryFormat(this System.Version version, Span<byte> utf8Destination, out int bytesWritten) =>
            NativeVersion.Of(version).TryWrite(utf8Destination, NativeVersion.Of(version).FieldCount, out bytesWritten);

        public static bool TryFormat(this System.Version version, Span<byte> utf8Destination, int fieldCount, out int bytesWritten) =>
            NativeVersion.Of(version).TryWrite(utf8Destination, fieldCount, out bytesWritten);

        public static bool Equals(this System.Version version, System.Version? obj) => NativeVersion.Of(version).Equals(obj);

        public static string ToString(this System.Version version, int fieldCount) => NativeVersion.Of(version).Text(fieldCount);
    }
}
