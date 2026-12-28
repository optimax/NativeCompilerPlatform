// The native core's comparers (TO-DO "M9: Comparers"): EqualityComparer<T> and Comparer<T> with their Default, and
// System.StringComparer with Ordinal, OrdinalIgnoreCase and the culture comparers. IEqualityComparer<T>, IComparer<T> and IComparable<T>
// stay .NET's for C#, and the frontend defines them natively. Each Default is made when first asked for, since a
// static initializer would run in every program. Comparer<T>.Default compares the primitive types, as their
// CompareTo does, strings by the culture, the invariant one's collation (NativeCore.Collation), and other types by
// IComparable<T>, else by IComparable. OrdinalIgnoreCase folds ASCII letters only until the core has Unicode's case
// mappings (TO-DO "M3: Numerics and Unicode").
#nullable enable
namespace System.Collections.Generic
{
    /// <summary>An equality of items for collections; Default is .NET's default equality (NativeCore.Equality).</summary>
    public abstract class EqualityComparer<T> : IEqualityComparer<T>
    {
        static EqualityComparer<T>? s_default;

        public static EqualityComparer<T> Default
        {
            get
            {
                if (s_default == null) { long outside = NativeCore.Lasting.Begin(); s_default = new NativeCore.DefaultEqualityComparer<T>(); NativeCore.Lasting.End(outside); }
                return s_default;
            }
        }

        public abstract bool Equals(T? x, T? y);

        public abstract int GetHashCode(T obj);

        /// <summary>An equality of two delegates, as .NET's (TO-DO "Native C#: The Surface Report's Rest"): without a hash, GetHashCode throws NotSupportedException.</summary>
        public static EqualityComparer<T> Create(Func<T?, T?, bool> equals, Func<T, int>? getHashCode = null)
        {
            ArgumentNullException.ThrowIfNull(equals);
            return new NativeCore.DelegateEqualityComparer<T>(equals, getHashCode);
        }
    }

    /// <summary>An order of items; Default orders the primitive types as their CompareTo does. Of objects too (IComparer), as .NET's.</summary>
    public abstract class Comparer<T> : IComparer<T>, System.Collections.IComparer
    {
        static Comparer<T>? s_default;

        public static Comparer<T> Default
        {
            get
            {
                if (s_default == null) { long outside = NativeCore.Lasting.Begin(); s_default = new NativeCore.DefaultComparer<T>(); NativeCore.Lasting.End(outside); }
                return s_default;
            }
        }

        public abstract int Compare(T? x, T? y);

        /// <summary>
        /// IComparer's Compare (TO-DO "Native C#: Array's Forms of System.Array"), as .NET's: null first, two Ts by Compare, others an
        /// ArgumentException.
        /// </summary>
        int System.Collections.IComparer.Compare(object? x, object? y)
        {
            if (x == null) return y == null ? 0 : -1;
            if (y == null) return 1;
            if (x is T left && y is T right) return Compare(left, right);
            throw new ArgumentException("Type of argument is not compatible with the generic comparer.");
        }

        /// <summary>An order by a comparison (TO-DO "M6: Binder: Spans").</summary>
        public static Comparer<T> Create(Comparison<T> comparison)
        {
            if (comparison == null) throw new ArgumentNullException(nameof(comparison));
            return new NativeCore.ComparisonComparer<T>(comparison);
        }
    }
}

namespace System
{
    /// <summary>Comparisons of strings: ordinal, ordinal ignoring case, or by culture (NativeCore.CultureComparer).</summary>
    public abstract class StringComparer : System.Collections.Generic.IComparer<string?>, System.Collections.Generic.IEqualityComparer<string?>, System.Collections.IComparer
    {
        public static StringComparer Ordinal => NativeCore.OrdinalComparer.Instance;

        public static StringComparer OrdinalIgnoreCase => NativeCore.OrdinalIgnoreCaseComparer.Instance;

        // By culture (TO-DO "Native C#: StringComparer's Culture Comparers"): the invariant culture's collation, and the current
        // culture's (TO-DO "Native C#: Cultures"), each comparer kept, where .NET's makes the current culture's each time.
        public static StringComparer InvariantCulture => NativeCore.CultureComparer.Of(System.Globalization.CompareOptions.None);

        public static StringComparer InvariantCultureIgnoreCase => NativeCore.CultureComparer.Of(System.Globalization.CompareOptions.IgnoreCase);

        public static StringComparer CurrentCulture => NativeCore.CultureComparer.Current(false);

        public static StringComparer CurrentCultureIgnoreCase => NativeCore.CultureComparer.Current(true);

        /// <summary>The comparer of a StringComparison, as .NET's gives it; another value is an ArgumentException.</summary>
        public static StringComparer FromComparison(StringComparison comparisonType) => comparisonType switch
        {
            StringComparison.CurrentCulture => CurrentCulture,
            StringComparison.CurrentCultureIgnoreCase => CurrentCultureIgnoreCase,
            StringComparison.InvariantCulture => InvariantCulture,
            StringComparison.InvariantCultureIgnoreCase => InvariantCultureIgnoreCase,
            StringComparison.Ordinal => Ordinal,
            StringComparison.OrdinalIgnoreCase => OrdinalIgnoreCase,
            _ => throw new ArgumentException("The string comparison type passed in is currently not supported.", nameof(comparisonType)),
        };

        /// <summary>A new comparer of a culture's collation, as .NET's makes one.</summary>
        public static StringComparer Create(System.Globalization.CultureInfo culture, bool ignoreCase)
        {
            ArgumentNullException.ThrowIfNull(culture);
            var options = ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;
            return NativeCore.CultureComparer.New(options, NativeCore.NativeCultureInfo.Of(culture).Compare);
        }

        /// <summary>A new comparer of a culture's collation with options, the linguistic ones only (.NET's ArgumentException for others).</summary>
        public static StringComparer Create(System.Globalization.CultureInfo culture, System.Globalization.CompareOptions options)
        {
            ArgumentNullException.ThrowIfNull(culture);
            return NativeCore.CultureComparer.New(options, NativeCore.NativeCultureInfo.Of(culture).Compare);
        }

        public abstract int Compare(string? x, string? y);

        public abstract bool Equals(string? x, string? y);

        public abstract int GetHashCode(string obj);

        // The members of objects, as .NET's (TO-DO "Native C#: The Surface Report's Rest"): two strings by the comparer, other
        // objects by their own IComparable, Equals and GetHashCode.
        public int Compare(object? x, object? y)
        {
            if (x == y) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            if (x is string sa && y is string sb) return Compare(sa, sb);
            if (x is IComparable ia) return ia.CompareTo(y);
            throw new ArgumentException("At least one object must implement IComparable.");
        }

        public new bool Equals(object? x, object? y)
        {
            if (x == y) return true;
            if (x == null || y == null) return false;
            if (x is string sa && y is string sb) return Equals(sa, sb);
            return x.Equals(y);
        }

        public int GetHashCode(object obj)
        {
            ArgumentNullException.ThrowIfNull(obj);
            if (obj is string s) return GetHashCode(s);
            return obj.GetHashCode();
        }

        /// <summary>
        /// Whether a comparer compares ordinally, as .NET's: Ordinal and OrdinalIgnoreCase (and what gives them, FromComparison
        /// and Create of the ordinal options), and EqualityComparer&lt;string&gt;.Default, which is ordinal; with whether it ignores case.
        /// </summary>
        public static bool IsWellKnownOrdinalComparer(System.Collections.Generic.IEqualityComparer<string?>? comparer, out bool ignoreCase)
        {
            ignoreCase = comparer is NativeCore.OrdinalIgnoreCaseComparer;
            return ignoreCase || comparer is NativeCore.OrdinalComparer || comparer is NativeCore.DefaultEqualityComparer<string?>;
        }

        /// <summary>
        /// Whether a comparer compares by a culture's collation, as .NET's (its CultureAwareComparer): InvariantCulture,
        /// CurrentCulture, their IgnoreCase forms, Create's and CompareInfo.GetStringComparer's; with its compare info and options.
        /// </summary>
        public static bool IsWellKnownCultureAwareComparer(System.Collections.Generic.IEqualityComparer<string?>? comparer, out System.Globalization.CompareInfo? compareInfo, out System.Globalization.CompareOptions compareOptions)
        {
            if (comparer is NativeCore.CultureComparer culture)
            {
                compareInfo = NativeCore.NativeCompareInfo.Of(culture.Info);
                compareOptions = culture.Options;
                return true;
            }
            compareInfo = null;
            compareOptions = System.Globalization.CompareOptions.None;
            return false;
        }
    }
}

namespace System.Collections
{
    /// <summary>
    /// .NET's comparer of objects (TO-DO "Native C#: Array's Forms of System.Array"), which Array.Sort and BinarySearch of System.Array
    /// use without one: Default and DefaultInvariant, each made when first asked for, and a culture's, all the invariant culture's,
    /// the one there is natively. Null first, two strings by the culture, then the first object's IComparable, or the second's reversed.
    /// </summary>
    public sealed class Comparer : IComparer
    {
        static Comparer? s_default, s_invariant;

        public Comparer(System.Globalization.CultureInfo culture)
        {
            ArgumentNullException.ThrowIfNull(culture);
        }

        Comparer() { }

        public static Comparer Default
        {
            get
            {
                if (s_default == null) { long outside = NativeCore.Lasting.Begin(); s_default = new Comparer(); NativeCore.Lasting.End(outside); }
                return s_default;
            }
        }

        public static Comparer DefaultInvariant
        {
            get
            {
                if (s_invariant == null) { long outside = NativeCore.Lasting.Begin(); s_invariant = new Comparer(); NativeCore.Lasting.End(outside); }
                return s_invariant;
            }
        }

        public int Compare(object? a, object? b)
        {
            if (a == b) return 0;
            if (a == null) return -1;
            if (b == null) return 1;
            if (a is string sa && b is string sb) return NativeCore.StaticStringMembers.Compare(sa, sb, StringComparison.CurrentCulture);
            if (a is IComparable ia) return ia.CompareTo(b);
            if (b is IComparable ib) return -ib.CompareTo(a);
            throw new ArgumentException("At least one object must implement IComparable.");
        }
    }
}

namespace NativeCore
{
    /// <summary>EqualityComparer&lt;T&gt;.Create's: equality by one delegate and hashes by the other, or NotSupportedException without one.</summary>
    sealed class DelegateEqualityComparer<T> : System.Collections.Generic.EqualityComparer<T>
    {
        readonly System.Func<T?, T?, bool> _equals;
        readonly System.Func<T, int>? _getHashCode;

        public DelegateEqualityComparer(System.Func<T?, T?, bool> equals, System.Func<T, int>? getHashCode)
        {
            _equals = equals;
            _getHashCode = getHashCode;
        }

        public override bool Equals(T? x, T? y) => _equals(x, y);

        public override int GetHashCode(T obj)
        {
            if (_getHashCode == null) throw new System.NotSupportedException();
            return _getHashCode(obj);
        }
    }

    sealed class DefaultEqualityComparer<T> : System.Collections.Generic.EqualityComparer<T>
    {
        public override bool Equals(T? x, T? y) => Equality.Same(x, y);

        public override int GetHashCode(T obj) => Equality.Hash(obj);
    }

    /// <summary>
    /// Comparer&lt;T&gt;.Default: null first, then the primitive types as their CompareTo compares them (the narrow ones by
    /// their difference, as .NET's do), then IComparable&lt;T&gt;'s CompareTo, then an enum's value by its underlying value, then
    /// as .NET's ObjectComparer&lt;T&gt;, by System.Collections.Comparer.Default: the non-generic IComparable of either, an
    /// enum's box's among them.
    /// </summary>
    sealed class DefaultComparer<T> : System.Collections.Generic.Comparer<T>
    {
        public override int Compare(T? x, T? y)
        {
            if (x == null) return y == null ? 0 : -1;
            if (y == null) return 1;
            if (x is int i && y is int j) return i < j ? -1 : i > j ? 1 : 0;
            if (x is long l && y is long m) return l < m ? -1 : l > m ? 1 : 0;
            if (x is uint ui && y is uint uj) return ui < uj ? -1 : ui > uj ? 1 : 0;
            if (x is ulong ul && y is ulong um) return ul < um ? -1 : ul > um ? 1 : 0;
            if (x is char c && y is char d) return c - d;
            if (x is short s && y is short t) return s - t;
            if (x is ushort us && y is ushort ut) return us - ut;
            if (x is byte b && y is byte e) return b - e;
            if (x is sbyte sb && y is sbyte se) return sb - se;
            if (x is bool p && y is bool q) return p == q ? 0 : p ? 1 : -1;
            // A string orders by the culture, the invariant one's collation (TO-DO "M6: Binder: String Members").
            if (x is string sx && y is string sy) return NativeCore.StaticStringMembers.Compare(sx, sy, System.StringComparison.CurrentCulture);
            // A type that orders itself: a class's object, or a struct's box (TO-DO "M9: Core Library II"), tested as an
            // object, which is a test of its runtime type for any T.
            if ((object?)x is System.IComparable<T> comparable) return comparable.CompareTo(y!);
            // An enum's value by its underlying value, as .NET's EnumComparer (TO-DO "M6: Binder: .NET Members III"): its box's name is in
            // the module's table of enums, which tells its underlying type. Where T holds references (an object, an interface, Enum), x is
            // an enum's box, whose bits are the reference's: it orders itself below by its IComparable, as .NET's ObjectComparer<T> compares
            // it through Enum.CompareTo (TO-DO "Native C#: Comparer<object>.Default Orders Enum Boxes by Their References").
            if (!Intrinsics.ContainsReferences<T>() && Intrinsics.EnumUnderlying(Intrinsics.TypeNameOf(x)) is { } underlying) return EnumOrder(x, y, underlying);
            // Any other type as .NET's ObjectComparer<T> compares it (TO-DO "Native C#: Array.Sort Misses an IComparable a Base Class
            // Implements"): by the objects' non-generic IComparable, the first's, else the second's reversed, else .NET's ArgumentException;
            // a class that implements only IComparable, itself or through a base, is ordered so.
            return System.Collections.Comparer.Default.Compare(x, y);
        }

        /// <summary>
        /// Two values of an enum in the order of their underlying values, as .NET's EnumComparer gives it, by the underlying type's
        /// CompareTo: their bits read as the underlying type, signed or not; the narrow types' difference, the others' -1, 0 or 1.
        /// </summary>
        static unsafe int EnumOrder(T x, T y, string underlying)
        {
            T left = x, right = y;
            void* a = System.Runtime.CompilerServices.Unsafe.AsPointer(ref left), b = System.Runtime.CompilerServices.Unsafe.AsPointer(ref right);
            switch (underlying)
            {
                case "System.SByte": return *(sbyte*)a - *(sbyte*)b;
                case "System.Byte": return *(byte*)a - *(byte*)b;
                case "System.Int16": return *(short*)a - *(short*)b;
                case "System.UInt16": return *(ushort*)a - *(ushort*)b;
                case "System.Int32": return Order(*(int*)a, *(int*)b);
                case "System.UInt32": return Order(*(uint*)a, *(uint*)b);
                case "System.Int64": return Order(*(long*)a, *(long*)b);
                default:
                    ulong ua = *(ulong*)a, ub = *(ulong*)b;
                    return ua < ub ? -1 : ua > ub ? 1 : 0;
            }
        }

        static int Order(long a, long b) => a < b ? -1 : a > b ? 1 : 0;
    }

    /// <summary>
    /// StringComparer.Ordinal: null first, then the first differing char's difference. Where one string is the other's
    /// start, .NET compares on through the shorter one's terminating zero: the longer one's next char, positive for
    /// the first string and negative for the second, or the lengths' difference where that char is zero.
    /// </summary>
    sealed class OrdinalComparer : System.StringComparer, System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>
    {
        static OrdinalComparer? s_instance;

        public static OrdinalComparer Instance
        {
            get
            {
                if (s_instance == null) { long outside = NativeCore.Lasting.Begin(); s_instance = new OrdinalComparer(); NativeCore.Lasting.End(outside); }
                return s_instance;
            }
        }

        public override int Compare(string? x, string? y)
        {
            if (x == null) return y == null ? 0 : -1;
            if (y == null) return 1;
            int length = x.Length < y.Length ? x.Length : y.Length;
            for (int i = 0; i < length; i++)
                if (x[i] != y[i]) return x[i] - y[i];
            if (x.Length == y.Length) return 0;
            int next = x.Length > y.Length ? x[length] : -y[length];
            return next != 0 ? next : x.Length - y.Length;
        }

        public override bool Equals(string? x, string? y) => x == y;

        public override int GetHashCode(string obj)
        {
            if (obj == null) throw new System.ArgumentNullException(nameof(obj));
            return obj.GetHashCode();
        }

        // A span of chars for the string it spells, as .NET's ordinal comparer has it (the alternate lookups of dictionaries
        // and sets of strings; TO-DO "Native C#: Dictionary, HashSet, Queue and Stack: the Rest"): hashed as the equal string.
        bool System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.Equals(System.ReadOnlySpan<char> alternate, string? other)
        {
            if (other == null || other.Length != alternate.Length) return false;
            for (int i = 0; i < alternate.Length; i++)
                if (alternate[i] != other[i]) return false;
            return true;
        }

        int System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.GetHashCode(System.ReadOnlySpan<char> alternate) => StaticStringMembers.GetHashCode(alternate);

        string? System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.Create(System.ReadOnlySpan<char> alternate) => new string(alternate);
    }

    /// <summary>
    /// StringComparer.InvariantCulture, CurrentCulture, their IgnoreCase forms and Create's (TO-DO "Native C#: StringComparer's
    /// Culture Comparers"), as .NET's CultureAwareComparer: null first, then ICU's collation with the options, as string.Compare
    /// orders by culture (NativeCore.Collation); equal where it finds them so, and hashed by their sort keys (Collation.Hash), so
    /// that strings it finds equal hash alike. The properties' instances are kept for the program's life; Create makes a new
    /// one each time, as .NET's does, which the program owns.
    /// </summary>
    sealed class CultureComparer : System.StringComparer, System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>
    {
        // The linguistic options .NET's CultureAwareComparer takes (its ValidCompareMaskOffFlags).
        const System.Globalization.CompareOptions Valid = System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace
            | System.Globalization.CompareOptions.IgnoreSymbols | System.Globalization.CompareOptions.IgnoreKanaType | System.Globalization.CompareOptions.IgnoreWidth
            | System.Globalization.CompareOptions.NumericOrdering | System.Globalization.CompareOptions.StringSort;

        static CultureComparer? s_invariant, s_invariantIgnoreCase, s_user, s_userIgnoreCase;

        readonly System.Globalization.CompareOptions _options;
        /// <summary>The locale of the collation, as Collation takes it: null for the invariant culture's root.</summary>
        readonly string? _locale;
        /// <summary>
        /// The compare info whose collation it is (.NET's CultureAwareComparer's): null for the invariant culture's (a null
        /// locale) and the user's culture's (Collation.UserLocale), which Info makes only when asked for.
        /// </summary>
        readonly NativeCompareInfo? _info;

        CultureComparer(System.Globalization.CompareOptions options) : this(options, null, null) { }

        CultureComparer(System.Globalization.CompareOptions options, string? locale, NativeCompareInfo? info)
        {
            _options = options;
            _locale = locale;
            _info = info;
        }

        internal System.Globalization.CompareOptions Options => _options;

        /// <summary>Its compare info (StringComparer.IsWellKnownCultureAwareComparer's): its culture's, the invariant culture's, or the user's culture's.</summary>
        internal NativeCompareInfo Info => _info ?? (_locale == null ? Cultures.Invariant.Compare : Cultures.User.Compare);

        /// <summary>
        /// The current culture's comparer of no options or of IgnoreCase (StringComparer.CurrentCulture's), kept where .NET's makes
        /// one each time: the invariant culture's kept ones, the user's culture's, or those of a culture set as the current one,
        /// which it keeps.
        /// </summary>
        public static CultureComparer Current(bool ignoreCase)
        {
            var options = ignoreCase ? System.Globalization.CompareOptions.IgnoreCase : System.Globalization.CompareOptions.None;
            var set = Cultures.CurrentSet;
            string? locale = set != null ? set.Compare.Locale : Cultures.CurrentSortLocale;
            if (locale == null) return Of(options);
            long outside;
            if (set == null)
            {
                if (ignoreCase)
                {
                    if (s_userIgnoreCase == null) { outside = Lasting.Begin(); s_userIgnoreCase = new CultureComparer(options, locale, null); Lasting.End(outside); }
                    return s_userIgnoreCase;
                }
                if (s_user == null) { outside = Lasting.Begin(); s_user = new CultureComparer(options, locale, null); Lasting.End(outside); }
                return s_user;
            }
            var info = set.Compare;
            if (ignoreCase)
            {
                if (info.ComparerIgnoreCase == null) { outside = Lasting.Begin(); info.ComparerIgnoreCase = new CultureComparer(options, locale, info); Lasting.End(outside); }
                return info.ComparerIgnoreCase;
            }
            if (info.Comparer == null) { outside = Lasting.Begin(); info.Comparer = new CultureComparer(options, locale, info); Lasting.End(outside); }
            return info.Comparer;
        }

        /// <summary>The kept instance of no options or of IgnoreCase, made when first asked for.</summary>
        public static CultureComparer Of(System.Globalization.CompareOptions options)
        {
            if (options == System.Globalization.CompareOptions.None)
            {
                if (s_invariant == null) { long outside = NativeCore.Lasting.Begin(); s_invariant = new CultureComparer(options); NativeCore.Lasting.End(outside); }
                return s_invariant;
            }
            if (s_invariantIgnoreCase == null) { long outside = NativeCore.Lasting.Begin(); s_invariantIgnoreCase = new CultureComparer(options); NativeCore.Lasting.End(outside); }
            return s_invariantIgnoreCase;
        }

        /// <summary>A new instance of linguistic options of a compare info's collation (Create's and CompareInfo.GetStringComparer's).</summary>
        public static CultureComparer New(System.Globalization.CompareOptions options, NativeCompareInfo info)
        {
            if ((options & ~Valid) != 0) throw new System.ArgumentException("Value of flags is invalid.", nameof(options));
            return new CultureComparer(options, info.Locale, info);
        }

        public override int Compare(string? x, string? y)
        {
            if ((object?)x == y) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            return Collation.Compare(x, 0, x.Length, y, 0, y.Length, _options, _locale);
        }

        public override bool Equals(string? x, string? y)
        {
            if ((object?)x == y) return true;
            if (x == null || y == null) return false;
            return Collation.Compare(x, 0, x.Length, y, 0, y.Length, _options, _locale) == 0;
        }

        public override int GetHashCode(string obj)
        {
            if (obj == null) throw new System.ArgumentNullException(nameof(obj));
            return Collation.Hash(obj, _options, _locale);
        }

        // A span of chars for the string it spells, compared and hashed as that string, as .NET's culture comparer has it.
        bool System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.Equals(System.ReadOnlySpan<char> alternate, string? other) =>
            other != null && Equals(new string(alternate), other);

        int System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.GetHashCode(System.ReadOnlySpan<char> alternate) => GetHashCode(new string(alternate));

        string? System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.Create(System.ReadOnlySpan<char> alternate) => new string(alternate);
    }

    /// <summary>
    /// StringComparer.OrdinalIgnoreCase: null first, then the first difference of the chars' ordinal upper cases
    /// (NativeCore.Unicode.CompareIgnoreCase), or the lengths' difference, as .NET gives it.
    /// </summary>
    sealed class OrdinalIgnoreCaseComparer : System.StringComparer, System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>
    {
        static OrdinalIgnoreCaseComparer? s_instance;

        public static OrdinalIgnoreCaseComparer Instance
        {
            get
            {
                if (s_instance == null) { long outside = NativeCore.Lasting.Begin(); s_instance = new OrdinalIgnoreCaseComparer(); NativeCore.Lasting.End(outside); }
                return s_instance;
            }
        }

        public override int Compare(string? x, string? y)
        {
            if (x == null) return y == null ? 0 : -1;
            if (y == null) return 1;
            int length = x.Length < y.Length ? x.Length : y.Length;
            int difference = Unicode.CompareIgnoreCase(x, 0, y, 0, length);
            return difference != 0 ? difference : x.Length - y.Length;
        }

        public override bool Equals(string? x, string? y)
        {
            if (x == null || y == null) return x == y;
            return x.Length == y.Length && Unicode.CompareIgnoreCase(x, 0, y, 0, x.Length) == 0;
        }

        /// <summary>FNV-1a of the code points' ordinal upper cases, so that strings equal ignoring case hash alike.</summary>
        public override int GetHashCode(string obj)
        {
            if (obj == null) throw new System.ArgumentNullException(nameof(obj));
            return Unicode.HashIgnoreCase(obj);
        }

        // A span of chars for the string it spells, compared and hashed as that string, as .NET's ordinal comparer ignoring case has it.
        bool System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.Equals(System.ReadOnlySpan<char> alternate, string? other) =>
            other != null && other.Length == alternate.Length && Equals(new string(alternate), other);

        int System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.GetHashCode(System.ReadOnlySpan<char> alternate) => Unicode.HashIgnoreCase(new string(alternate));

        string? System.Collections.Generic.IAlternateEqualityComparer<System.ReadOnlySpan<char>, string?>.Create(System.ReadOnlySpan<char> alternate) => new string(alternate);
    }
}

namespace System.Collections.Generic
{
    /// <summary>
    /// .NET's equality of objects by identity (TO-DO "M6: Binder: .NET Types the Binder Uses"), whatever Equals their
    /// types override, and the identity's hash; the one instance, made when first asked for.
    /// </summary>
    public sealed class ReferenceEqualityComparer : IEqualityComparer<object?>
    {
        static ReferenceEqualityComparer? s_instance;

        ReferenceEqualityComparer() { }

        public static ReferenceEqualityComparer Instance
        {
            get
            {
                if (s_instance == null) { long outside = NativeCore.Lasting.Begin(); s_instance = new ReferenceEqualityComparer(); NativeCore.Lasting.End(outside); }
                return s_instance;
            }
        }

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object? obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj!);
    }
}
