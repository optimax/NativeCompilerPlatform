// What the native core (M3, Plan WS-D) supplies as HNIR, because Native C# source cannot declare it: System.Object and
// its virtual methods, which every native class derives from; System.IDisposable, a special type that `using`
// requires, so a program's `class R : IDisposable` implements .NET's and the native module gets this definition;
// IEnumerable<T> and IEnumerator<T> likewise, which arrays implement (Documents/architecture/enumerables-v1-draft.md),
// and the collection interfaces, which they implement too; the comparison and dictionary interfaces, and the
// KeyValuePair<TKey, TValue> they name;
// IFormatProvider and IFormattable, which formatting passes (the core's one culture is a stand-in for CultureInfo); and
// the value methods, which give primitive types and strings object's Equals and GetHashCode. The rest of the core is
// Native C# source in runtime/NativeCore, which the frontend compiles with every program (CSharpFrontend.CoreSources),
// the exception classes the platform throws among it.
//
// This is interim: the native core library is to be imported through .nlib (M9).
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using NativeCompiler.Hnir;
using H = NativeCompiler.Hnir;

namespace NativeCSharp.Frontend;

static class NativeCore
{
    const string DisposableName = "System.IDisposable";
    const string EnumerableName = "System.Collections.Generic.IEnumerable<T>";
    const string EnumeratorName = "System.Collections.Generic.IEnumerator<T>";
    const string NonGenericEnumerableName = "System.Collections.IEnumerable";
    const string NonGenericEnumeratorName = "System.Collections.IEnumerator";

    /// <summary>
    /// The non-generic collection interfaces beyond IEnumerable and IEnumerator, by their metadata names (TO-DO "M6: Binder: Non-Generic Interfaces"):
    /// natively as in .NET, over objects, all of them once one is used, as each names another; IList among them (TO-DO "M6: Non-Generic Collections in the Core").
    /// </summary>
    static readonly string[] NonGenericCollections = ["System.Collections.ICollection", "System.Collections.IList", "System.Collections.IDictionary", "System.Collections.IDictionaryEnumerator"];

    /// <summary>
    /// The core's ArrayCollection functions that arrays implement the non-generic ICollection and IList with, by the
    /// interfaces' members (TO-DO "M6: Non-Generic Collections in the Core"); null for another interface.
    /// </summary>
    static string? ArrayCollectionFunction(string interfaceName, string member) => (interfaceName, member) switch
    {
        ("System.Collections.ICollection", "get_Count") => "Count",
        ("System.Collections.ICollection", "get_SyncRoot") => "SyncRoot",
        ("System.Collections.ICollection", "get_IsSynchronized") => "IsSynchronized",
        ("System.Collections.ICollection", "CopyTo") => "NonGenericCopyTo",
        ("System.Collections.IList", "get_Item") => "ItemObject",
        ("System.Collections.IList", "set_Item") => "SetItemObject",
        ("System.Collections.IList", "get_IsReadOnly") => "IsReadOnlyList",
        ("System.Collections.IList", "get_IsFixedSize") => "IsFixedSize",
        ("System.Collections.IList", "Add") => "AddObject",
        ("System.Collections.IList", "Clear") => "ClearItems",
        ("System.Collections.IList", "Contains") => "ContainsObject",
        ("System.Collections.IList", "IndexOf") => "IndexOfObject",
        ("System.Collections.IList", "Insert") => "InsertObject",
        ("System.Collections.IList", "Remove") => "RemoveObject",
        ("System.Collections.IList", "RemoveAt") => "RemoveAt",
        _ => null,
    };
    const string EquatableName = "System.IEquatable<T>";
    const string ReadOnlyCollectionName = "System.Collections.Generic.IReadOnlyCollection<T>";
    const string ReadOnlyListName = "System.Collections.Generic.IReadOnlyList<T>";
    const string CollectionName = "System.Collections.Generic.ICollection<T>";
    const string ListName = "System.Collections.Generic.IList<T>";

    /// <summary>The collection interfaces, each with the one it extends, natively as in .NET; arrays implement them all.</summary>
    static readonly (string Name, SpecialType Type, string Base)[] Collections =
    [
        (ReadOnlyCollectionName, SpecialType.System_Collections_Generic_IReadOnlyCollection_T, EnumerableName),
        (ReadOnlyListName, SpecialType.System_Collections_Generic_IReadOnlyList_T, ReadOnlyCollectionName),
        (CollectionName, SpecialType.System_Collections_Generic_ICollection_T, EnumerableName),
        (ListName, SpecialType.System_Collections_Generic_IList_T, CollectionName),
    ];

    /// <summary>
    /// The comparison interfaces, by their metadata names: natively as in .NET, without bases (TO-DO "M9: Comparers"), and
    /// IAlternateEqualityComparer, which the alternate lookups of dictionaries and sets take (TO-DO "Native C#: Dictionary, HashSet,
    /// Queue and Stack: the Rest").
    /// </summary>
    static readonly string[] Comparisons = ["System.Collections.Generic.IEqualityComparer`1", "System.Collections.Generic.IComparer`1", "System.IComparable`1", "System.Collections.Generic.IAlternateEqualityComparer`2"];

    /// <summary>A type parameter's variance as HNIR's: an interface's out or in (TO-DO "M6: Interface Variance").</summary>
    public static TypeParameterVariance VarianceOf(ITypeParameterSymbol p) => p.Variance switch
    {
        VarianceKind.Out => TypeParameterVariance.Out,
        VarianceKind.In => TypeParameterVariance.In,
        _ => TypeParameterVariance.None,
    };

    /// <summary>A .NET interface's type parameter as HNIR's, with its variance.</summary>
    static TypeParameterDef ParameterOf(ITypeParameterSymbol p) => new(p.Name) { Variance = VarianceOf(p) };

    static string MetadataName(INamedTypeSymbol n) => n.OriginalDefinition.ContainingNamespace.ToDisplayString() + "." + n.OriginalDefinition.MetadataName;

    /// <summary>The dictionary interfaces, by their metadata names (TO-DO "M9: Dictionaries"), natively as in .NET.</summary>
    static readonly string[] Dictionaries = ["System.Collections.Generic.IDictionary`2", "System.Collections.Generic.IReadOnlyDictionary`2"];

    /// <summary>The set interface, by its metadata name (TO-DO "M6: Binder: Sets and Dictionaries"), natively as in .NET.</summary>
    const string SetMetadata = "System.Collections.Generic.ISet`1";

    /// <summary>The read-only set interface (TO-DO "M6: Binder: Types II"), natively as in .NET.</summary>
    const string ReadOnlySetMetadata = "System.Collections.Generic.IReadOnlySet`1";

    const string KeyValuePairMetadata = "System.Collections.Generic.KeyValuePair`2";

    /// <summary>What OrderBy gives (TO-DO "M5: The Parser Natively"): natively an IEnumerable&lt;T&gt; without slots of its own.</summary>
    const string OrderedEnumerableMetadata = "System.Linq.IOrderedEnumerable`1";
    const string GroupingMetadata = "System.Linq.IGrouping`2";
    const string LookupMetadata = "System.Linq.ILookup`2";

    /// <summary>The core's struct that C#'s decimal is natively (TO-DO "M3: Decimal").</summary>
    public const string DecimalName = "NativeCore.DecimalValue";

    /// <summary>The core's class of the system's functions, whose extern methods are kernel32's (TO-DO "M8: Console, Files and Arguments").</summary>
    public const string Kernel32Name = "NativeCore.Kernel32";

    /// <summary>
    /// The system library whose functions a core class's extern methods are, by their names, or null: kernel32's
    /// (Kernel32), ICU's of Windows' icu.dll, the collation (Icu; TO-DO "M6: Binder: String Members"), and user32's, the
    /// keyboard's state (User32; TO-DO "Native C#: Console's Terminal Members"); the libraries of Environment's members (TO-DO
    /// "Native C#: Environment's Members"), as .NET's call them: advapi32's tokens and accounts, secur32's user name,
    /// shell32's known folders, ole32's memory they are given in, and ntdll's version of Windows; and bcrypt's, the system's
    /// random generator, which .NET's random file names draw from (Bcrypt; TO-DO "Native C#: Files, Directories and Paths: the Common Rest").
    /// </summary>
    public static string? SystemLibraryOf(INamedTypeSymbol? type) => type?.ToDisplayString() switch
    {
        Kernel32Name => "kernel32",
        "NativeCore.Icu" => "icu",
        "NativeCore.User32" => "user32",
        "NativeCore.Advapi32" => "advapi32",
        "NativeCore.Secur32" => "secur32",
        "NativeCore.Shell32" => "shell32",
        "NativeCore.Ole32" => "ole32",
        "NativeCore.NtDll" => "ntdll",
        "NativeCore.Bcrypt" => "bcrypt",
        "NativeCore.Ws2_32" => "ws2_32",
        "NativeCore.Crypt32" => "crypt32",
        "NativeCore.LibSystem" => "libSystem",
        "NativeCore.LibSecurity" => "Security.framework",
        "NativeCore.LibCoreFoundation" => "CoreFoundation.framework",
        _ => null,
    };

    /// <summary>The core's checked arithmetic (TO-DO "M6: Expressions II").</summary>
    public const string CheckedName = "NativeCore.Checked";

    /// <summary>
    /// Whether a .NET struct is one the native core defines here: KeyValuePair&lt;TKey, TValue&gt;, which stays .NET's
    /// for C#, as .NET's IDictionary&lt;TKey, TValue&gt; names it, a struct of its key and its value natively. Its
    /// members are functions made here; it is not boxed, since .NET compares it by reflection.
    /// </summary>
    public static bool DefinesStruct(ITypeSymbol? t) => t is INamedTypeSymbol { TypeKind: TypeKind.Struct } n && MetadataName(n) == KeyValuePairMetadata && IsDotNet(n);

    /// <summary>Whether arrays implement a .NET interface natively: IEnumerable&lt;T&gt; and the collection interfaces, of their element type.</summary>
    public static bool IsArrayInterface(INamedTypeSymbol t) =>
        t.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T || Collections.Any(c => c.Type == t.OriginalDefinition.SpecialType);

    const string FormatProviderName = "System.IFormatProvider";
    const string FormattableName = "System.IFormattable";
    const string ComparableName = "System.IComparable";
    /// <summary>IComparer, the non-generic comparer, which Array.Sort and BinarySearch of System.Array take (TO-DO "Native C#: Array's Forms of System.Array").</summary>
    const string NonGenericComparerName = "System.Collections.IComparer";
    /// <summary>
    /// ICloneable (TO-DO "Native C#: Arrays' Last Gaps"): native, so that arrays, rectangular arrays, strings and the classes that list it
    /// implement it as .NET's do; arrays with the core's ArrayCollection.CloneObject&lt;T&gt;.
    /// </summary>
    const string CloneableName = "System.ICloneable";
    const string SpanFormattableName = "System.ISpanFormattable";
    /// <summary>IUtf8SpanFormattable, whose TryFormat has a slot (TO-DO "Native C#: The UTF-8 Interfaces").</summary>
    const string Utf8SpanFormattableName = "System.IUtf8SpanFormattable";

    /// <summary>
    /// The core class that stands in for a .NET class C# keeps binding to, by name, or null: CultureInfo is the core's
    /// culture of ICU's data (runtime/NativeCore/NativeCore/Cultures.cs), and Type and its base MemberInfo
    /// are the core's RuntimeType, one object per runtime name (RuntimeType.cs). The core implements their members as it
    /// implements other .NET members (Implementation). Values of the .NET class are objects of the stand-in.
    /// </summary>
    public static string? StandInName(ITypeSymbol? t) =>
        t is INamedTypeSymbol { TypeKind: TypeKind.Class } n && IsDotNet(n) ? n.OriginalDefinition.ToDisplayString() switch
        {
            // Cultures and their formats, text infos and collations, of ICU's data (TO-DO "Native C#: Cultures").
            "System.Globalization.CultureInfo" => "NativeCore.NativeCultureInfo",
            "System.Globalization.TextInfo" => "NativeCore.NativeTextInfo",
            "System.Globalization.NumberFormatInfo" => "NativeCore.NativeNumberFormatInfo",
            "System.Globalization.DateTimeFormatInfo" => "NativeCore.NativeDateTimeFormatInfo",
            "System.Globalization.CompareInfo" => "NativeCore.NativeCompareInfo",
            // CompareInfo's sort keys and versions (TO-DO "Native C#: CompareInfo's Searches and Sort Keys"; SortKeys.cs).
            "System.Globalization.SortKey" => "NativeCore.NativeSortKey",
            "System.Globalization.SortVersion" => "NativeCore.NativeSortVersion",
            "System.Type" or "System.Reflection.TypeInfo" => "NativeCore.RuntimeType",
            // Reflection as TO-DO "M9: Reflection and Attributes" answers it (Reflection.cs in the core).
            "System.Reflection.MemberInfo" => "NativeCore.RuntimeMember",
            "System.Reflection.FieldInfo" => "NativeCore.RuntimeFieldInfo",
            "System.Reflection.Assembly" => "NativeCore.RuntimeAssembly",
            // An assembly's name, which System.Reflection.Metadata makes and Roslyn reads (TO-DO "M6: Binder: Types II").
            "System.Reflection.AssemblyName" => "NativeCore.NativeAssemblyName",
            // What an exception's serialization constructor takes (TO-DO "M6: Binder: Types II").
            "System.Runtime.Serialization.SerializationInfo" => "NativeCore.NativeSerializationInfo",
            "System.Attribute" => "NativeCore.NativeAttribute",
            "System.Reflection.AssemblyInformationalVersionAttribute" => "NativeCore.InformationalVersionAttribute",
            "System.Diagnostics.Tracing.EventSource" => "NativeCore.NativeEventSource",
            // .NET's AssemblyName takes and gives .NET's Version (TO-DO "M6: Binder: .NET Types the Binder Uses").
            "System.Version" => "NativeCore.NativeVersion",
            // string.GetEnumerator returns .NET's CharEnumerator, and string.Format takes .NET's CompositeFormat (TO-DO "M6: Binder: String Members").
            "System.CharEnumerator" => "NativeCore.NativeCharEnumerator",
            "System.Text.CompositeFormat" => "NativeCore.NativeCompositeFormat",
            // A composite format and its arguments, FormattableStringFactory.Create's (TO-DO "M6: Binder: .NET Members III").
            "System.FormattableString" => "NativeCore.NativeFormattableString",
            // The calendars (TO-DO "M6: Binder: DateTime Members", TO-DO "Native C#: Calendars").
            "System.Globalization.Calendar" => "NativeCore.NativeCalendar",
            "System.Globalization.GregorianCalendar" => "NativeCore.NativeGregorianCalendar",
            "System.Globalization.JapaneseCalendar" => "NativeCore.NativeJapaneseCalendar",
            "System.Globalization.TaiwanCalendar" => "NativeCore.NativeTaiwanCalendar",
            "System.Globalization.KoreanCalendar" => "NativeCore.NativeKoreanCalendar",
            "System.Globalization.ThaiBuddhistCalendar" => "NativeCore.NativeThaiBuddhistCalendar",
            "System.Globalization.JulianCalendar" => "NativeCore.NativeJulianCalendar",
            "System.Globalization.HebrewCalendar" => "NativeCore.NativeHebrewCalendar",
            "System.Globalization.HijriCalendar" => "NativeCore.NativeHijriCalendar",
            "System.Globalization.UmAlQuraCalendar" => "NativeCore.NativeUmAlQuraCalendar",
            "System.Globalization.PersianCalendar" => "NativeCore.NativePersianCalendar",
            "System.Globalization.EastAsianLunisolarCalendar" => "NativeCore.NativeEastAsianLunisolarCalendar",
            "System.Globalization.ChineseLunisolarCalendar" => "NativeCore.NativeChineseLunisolarCalendar",
            "System.Globalization.JapaneseLunisolarCalendar" => "NativeCore.NativeJapaneseLunisolarCalendar",
            "System.Globalization.KoreanLunisolarCalendar" => "NativeCore.NativeKoreanLunisolarCalendar",
            "System.Globalization.TaiwanLunisolarCalendar" => "NativeCore.NativeTaiwanLunisolarCalendar",
            // Environment.OSVersion's, and GetEnvironmentVariables' table (TO-DO "Native C#: Environment's Members").
            "System.OperatingSystem" => "NativeCore.NativeOperatingSystem",
            "System.Collections.Hashtable" => "NativeCore.NativeHashtable",
            // DBNull.Value and Convert.DBNull (TO-DO "Native C#: The Surface Report's Rest").
            "System.DBNull" => "NativeCore.NativeDBNull",
            _ => null,
        } : null;

    /// <summary>
    /// The runtime name of the .NET type a core type stands in for, by the core type's name: what .NET's objects of the
    /// type report as their type (CultureInfo for NativeCultureInfo, RuntimeType for Type's stand-in; TO-DO "M6: Binder: Type Reflection"); null for another.
    /// </summary>
    public static string? StandInRuntimeName(string coreName) => coreName switch
    {
        "NativeCore.NativeCultureInfo" => "System.Globalization.CultureInfo",
        // C#'s decimal is the core's struct natively (TO-DO "Native C#: Gaps in Everyday C#", item 9).
        "NativeCore.DecimalValue" => "System.Decimal",
        "NativeCore.NativeTextInfo" => "System.Globalization.TextInfo",
        "NativeCore.NativeNumberFormatInfo" => "System.Globalization.NumberFormatInfo",
        "NativeCore.NativeDateTimeFormatInfo" => "System.Globalization.DateTimeFormatInfo",
        "NativeCore.NativeCompareInfo" => "System.Globalization.CompareInfo",
        "NativeCore.NativeSortKey" => "System.Globalization.SortKey",
        "NativeCore.NativeSortVersion" => "System.Globalization.SortVersion",
        "NativeCore.RuntimeType" => "System.RuntimeType",
        "NativeCore.RuntimeFieldInfo" => "System.Reflection.RtFieldInfo",
        "NativeCore.RuntimeAssembly" => "System.Reflection.RuntimeAssembly",
        "NativeCore.NativeAttribute" => "System.Attribute",
        "NativeCore.InformationalVersionAttribute" => "System.Reflection.AssemblyInformationalVersionAttribute",
        "NativeCore.NativeEventSource" => "System.Diagnostics.Tracing.EventSource",
        "NativeCore.NativeVersion" => "System.Version",
        "NativeCore.NativeDBNull" => "System.DBNull",
        "NativeCore.NativeCharEnumerator" => "System.CharEnumerator",
        "NativeCore.NativeCompositeFormat" => "System.Text.CompositeFormat",
        "NativeCore.NativeCalendar" => "System.Globalization.Calendar",
        "NativeCore.NativeGregorianCalendar" => "System.Globalization.GregorianCalendar",
        "NativeCore.NativeJapaneseCalendar" => "System.Globalization.JapaneseCalendar",
        "NativeCore.NativeTaiwanCalendar" => "System.Globalization.TaiwanCalendar",
        "NativeCore.NativeKoreanCalendar" => "System.Globalization.KoreanCalendar",
        "NativeCore.NativeThaiBuddhistCalendar" => "System.Globalization.ThaiBuddhistCalendar",
        "NativeCore.NativeJulianCalendar" => "System.Globalization.JulianCalendar",
        "NativeCore.NativeHebrewCalendar" => "System.Globalization.HebrewCalendar",
        "NativeCore.NativeHijriCalendar" => "System.Globalization.HijriCalendar",
        "NativeCore.NativeUmAlQuraCalendar" => "System.Globalization.UmAlQuraCalendar",
        "NativeCore.NativePersianCalendar" => "System.Globalization.PersianCalendar",
        "NativeCore.NativeEastAsianLunisolarCalendar" => "System.Globalization.EastAsianLunisolarCalendar",
        "NativeCore.NativeChineseLunisolarCalendar" => "System.Globalization.ChineseLunisolarCalendar",
        "NativeCore.NativeJapaneseLunisolarCalendar" => "System.Globalization.JapaneseLunisolarCalendar",
        "NativeCore.NativeKoreanLunisolarCalendar" => "System.Globalization.KoreanLunisolarCalendar",
        "NativeCore.NativeTaiwanLunisolarCalendar" => "System.Globalization.TaiwanLunisolarCalendar",
        "NativeCore.NativeFormattableString" => "System.Runtime.CompilerServices.FormattableStringFactory+ConcreteFormattableString",
        "NativeCore.NativeRune" => "System.Text.Rune",
        "NativeCore.NativeDictionaryEntry" => "System.Collections.DictionaryEntry",
        "NativeCore.NativeStringRuneEnumerator" => "System.Text.StringRuneEnumerator",
        "NativeCore.NativeDateTime" => "System.DateTime",
        "NativeCore.NativeTimeSpan" => "System.TimeSpan",
        "NativeCore.NativeInt128" => "System.Int128",
        "NativeCore.NativeUInt128" => "System.UInt128",
        "NativeCore.NativeHalf" => "System.Half",
        "NativeCore.NativeDateOnly" => "System.DateOnly",
        "NativeCore.NativeTimeOnly" => "System.TimeOnly",
        "NativeCore.NativeDateTimeOffset" => "System.DateTimeOffset",
        "NativeCore.NativeGCHandle" => "System.Runtime.InteropServices.GCHandle",
        "NativeCore.NativeOperatingSystem" => "System.OperatingSystem",
        "NativeCore.NativeHashtable" => "System.Collections.Hashtable",
        "NativeCore.NativeProcessCpuUsage" => "System.Environment+ProcessCpuUsage",
        // A rectangular array's struct is named as the array, a pattern of its element type's name and its rank's (RuntimeNames.Instance),
        // and a rank's type by its commas (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters").
        "NativeCore.Array2D<T>" => "{0}[,]",
        "NativeCore.ArrayND<T, TRank>" => "{0}[{1}]",
        _ when coreName.StartsWith("NativeCore.Rank", StringComparison.Ordinal) && int.TryParse(coreName["NativeCore.Rank".Length..], out var rank) && rank is >= 3 and <= 32
            => new string(',', rank - 1),
        _ => null,
    };

    /// <summary>
    /// Whether a struct is the core's of a rectangular array (Array2D, ArrayND), which carries its object, Self (StructDef.ObjectField), its
    /// FromObject and IsObject its object's cast and test (TO-DO "Native C#: Rectangular Arrays as Values of Type Parameters").
    /// </summary>
    public static bool IsRectangularStruct(INamedTypeSymbol t) =>
        t.OriginalDefinition.ToDisplayString() is "NativeCore.Array2D<T>" or "NativeCore.ArrayND<T, TRank>" && IsCore(t);

    /// <summary>
    /// The core struct that stands in for a .NET struct C# keeps binding to, by name, or null (TO-DO "M6: Binder: String
    /// Members"): Rune, and StringRuneEnumerator, which string.EnumerateRunes gives. Values of the .NET struct are values
    /// of the stand-in natively; the core implements the struct's members by the usual convention (Implementation),
    /// taking and giving the stand-in where .NET takes and gives the struct (Same).
    /// </summary>
    public static string? StandInStructName(ITypeSymbol? t) =>
        t is INamedTypeSymbol { TypeKind: TypeKind.Struct } n && IsDotNet(n) ? n.OriginalDefinition.ToDisplayString() switch
        {
            "System.Text.Rune" => "NativeCore.NativeRune",
            "System.Text.StringRuneEnumerator" => "NativeCore.NativeStringRuneEnumerator",
            // DateTime and the structs its members take and give (TO-DO "M6: Binder: DateTime Members").
            "System.DateTime" => "NativeCore.NativeDateTime",
            "System.TimeSpan" => "NativeCore.NativeTimeSpan",
            "System.DateOnly" => "NativeCore.NativeDateOnly",
            "System.TimeOnly" => "NativeCore.NativeTimeOnly",
            // The UTC time and an offset (TO-DO "Native C#: DateTimeOffset").
            "System.DateTimeOffset" => "NativeCore.NativeDateTimeOffset",
            // A handle that keeps an object alive and pins it (TO-DO "M6: Binder: .NET Members III").
            "System.Runtime.InteropServices.GCHandle" => "NativeCore.NativeGCHandle",
            "System.Runtime.Serialization.StreamingContext" => "NativeCore.NativeStreamingContext",
            // The 128-bit integers, two ulongs each (TO-DO "Native C#: Int128 and UInt128").
            "System.Int128" => "NativeCore.NativeInt128",
            "System.UInt128" => "NativeCore.NativeUInt128",
            // A binary16 value in its 16 bits (TO-DO "Native C#: Half").
            "System.Half" => "NativeCore.NativeHalf",
            // An IDictionary's entry, which its enumerator gives (TO-DO "M6: Binder: Non-Generic Interfaces").
            "System.Collections.DictionaryEntry" => "NativeCore.NativeDictionaryEntry",
            // Environment.CpuUsage's (TO-DO "Native C#: Environment's Members").
            "System.Environment.ProcessCpuUsage" => "NativeCore.NativeProcessCpuUsage",
            // A handler of $"..." that the program makes itself and passes to string.Create (TO-DO "Native C#: The Surface Report's Rest").
            "System.Runtime.CompilerServices.DefaultInterpolatedStringHandler" => "NativeCore.NativeDefaultInterpolatedStringHandler",
            _ => null,
        } : null;

    /// <summary>Whether a type is .NET's: from the implementation assembly, or the reference assembly that a build against the reference pack sees.</summary>
    static bool IsDotNet(INamedTypeSymbol n) => n.ContainingAssembly?.Name is "System.Private.CoreLib" or "System.Runtime" or "System.Diagnostics.Tracing" or "System.Linq";

    /// <summary>
    /// Whether a native interface's method has a slot: IFormatProvider's GetFormat has none, since Native C# has one
    /// culture and no System.Type to ask it for; calls of it are refused. Of the generic math interfaces, only
    /// IBinaryInteger&lt;T&gt;'s and IFloatingPoint&lt;T&gt;'s have slots (HasSlots).
    /// </summary>
    public static bool HasSlot(IMethodSymbol method) =>
        method.ContainingType.OriginalDefinition.ToDisplayString() is not (FormatProviderName or SpanFormattableName) && !method.IsGenericMethod
        && (!IsGenericMath(method.ContainingType) || HasSlots(method.ContainingType));

    /// <summary>
    /// Whether a generic math interface's instance members have slots: IBinaryInteger&lt;T&gt;'s (GetByteCount, the bytes in
    /// either order; TO-DO "Native C#: Generic Math Over Bytes") and IFloatingPoint&lt;T&gt;'s (the exponent and the
    /// significand, their sizes and their bytes; TO-DO "Native C#: The Floating-Point Types' Exponents and Significands"),
    /// which every type that implements them natively implements, the core's types by the usual convention
    /// (GenericMathBytes.cs, GenericMathFloatBytes.cs) and BigInteger itself. The others have no instance members.
    /// </summary>
    static bool HasSlots(INamedTypeSymbol n) => MetadataName(n) is "System.Numerics.IBinaryInteger`1" or "System.Numerics.IFloatingPoint`1";

    /// <summary>
    /// Whether a .NET interface is one of the generic math interfaces (TO-DO "Native C#: Generic Math"): those of
    /// System.Numerics, IParsable&lt;TSelf&gt; and ISpanParsable&lt;TSelf&gt;. The core defines those a module uses, with their bases (For); their static
    /// members are static functions (DefinesStatic), and only IBinaryInteger&lt;T&gt;'s instance members have slots natively (HasSlot).
    /// </summary>
    static bool IsGenericMath(INamedTypeSymbol n) =>
        n.TypeKind == TypeKind.Interface && n.IsGenericType && IsDotNet(n.OriginalDefinition)
        && (n.ContainingNamespace.ToDisplayString() == "System.Numerics" || MetadataName(n) is "System.IParsable`1" or "System.ISpanParsable`1" or "System.IUtf8SpanParsable`1");

    /// <summary>
    /// Whether the core defines a .NET interface's static abstract or virtual member (TO-DO "Native C#: Generic Math"): a
    /// public one of a generic math interface, generic ones too (CreateChecked&lt;TOther&gt; and its kin; TO-DO "Native C#:
    /// Generic Math's Conversions"), whose parameters and result are types the core has here (TypeOf). Its static function
    /// has no body: a static constrained call reaches the type argument's implementation.
    /// </summary>
    public static bool DefinesStatic(IMethodSymbol m) =>
        m is { IsStatic: true, DeclaredAccessibility: Accessibility.Public } && (m.IsAbstract || m.IsVirtual) && IsGenericMath(m.ContainingType)
        && (m.ReturnsVoid || TypeOf(m.ReturnType) is not VoidType) && m.Parameters.All(p => TypeOf(p.Type) is not VoidType);

    /// <summary>
    /// System.Object's HNIR name: C#'s display of it, as ClassName and NameOf write it. It is the root of the native
    /// classes (NC-007 Rev. 2), and its VMT starts with ToString, Equals and GetHashCode.
    /// </summary>
    public const string ObjectName = "object";

    /// <summary>What a switch expression throws when no arm matches.</summary>
    public const string SwitchExpressionExceptionName = "System.Runtime.CompilerServices.SwitchExpressionException";

    /// <summary>Whether a method is one of System.Object's virtual methods, which the core defines.</summary>
    public static bool IsObjectMethod(IMethodSymbol m) =>
        m.ContainingType.SpecialType == SpecialType.System_Object && m.IsVirtual
        && (m.Name, m.Parameters.Length) is ("ToString", 0) or ("Equals", 1) or ("GetHashCode", 0);

    /// <summary>The System.Object method that an override overrides, through System.ValueType for a struct; null for any other.</summary>
    public static IMethodSymbol? ObjectMethodOf(IMethodSymbol m)
    {
        for (var o = m.OverriddenMethod; o is not null; o = o.OverriddenMethod)
            if (IsObjectMethod(o)) return o;
        return null;
    }

    /// <summary>The core's classes with their bases, as in .NET: no fields, and a parameterless constructor each.</summary>
    static readonly (string Name, string? Base)[] Classes = [(ObjectName, null)];

    /// <summary>The classes C# throws where an operation fails, which the platform throws for the module (Module.Failures); the core's source defines them.</summary>
    public static readonly ImmutableDictionary<Failure, FailureClass> Failures = new Dictionary<Failure, string>
    {
        [Failure.NullReference] = "System.NullReferenceException",
        [Failure.DivideByZero] = "System.DivideByZeroException",
        [Failure.Overflow] = "System.OverflowException",
        [Failure.IndexOutOfRange] = "System.IndexOutOfRangeException",
        [Failure.InvalidCast] = "System.InvalidCastException",
        [Failure.NoValue] = "System.InvalidOperationException",
        [Failure.ArgumentOutOfRange] = "System.ArgumentOutOfRangeException",
        [Failure.ArrayTypeMismatch] = "System.ArrayTypeMismatchException",
        [Failure.NotSupported] = "System.NotSupportedException",
    }.ToImmutableDictionary(f => f.Key, f => new FailureClass(f.Value, ConstructorOf(f.Value)));

    /// <summary>
    /// System.Object's virtual methods with .NET's defaults: ToString is the runtime class's name, Equals is reference
    /// equality, and GetHashCode hashes the object's identity. Named by NameOf from their symbols, as calls name them.
    /// </summary>
    static IEnumerable<Function> ObjectMethods(Compilation compilation)
    {
        var root = new ClassType(ObjectName);
        var receiver = new Parameter("this", root);
        var self = new ParamRef("this");
        foreach (var m in compilation.GetSpecialType(SpecialType.System_Object).GetMembers().OfType<IMethodSymbol>().Where(IsObjectMethod))
        {
            var (parameters, result, body) = m.Name switch
            {
                "ToString" => (ImmutableArray.Create(receiver), HType.String, (Expr)new TypeNameOf(self)),
                "Equals" => ([receiver, new Parameter("obj", HType.Object)], HType.Bool, new Binary(BinaryOp.Eq, self, new ParamRef("obj"))),
                _ => (ImmutableArray.Create(receiver), HType.I32, new IdentityHash(self)),
            };
            yield return new Function(CSharpFrontend.NameOf(m), FunctionKind.Virtual, ObjectName, parameters, result, [], H.Block.Of(new H.Return(body)));
        }
    }

    /// <summary>
    /// System.Object's root methods ("Across" slice 5, Documents/architecture/pascal-csharp-across-draft.md, section 7.2): its
    /// ToString, Equals and GetHashCode by their roles, which a rebased root's override; and its Caught role (the across draft's 8.8),
    /// ExceptionLifetime.CaughtElsewhere, which another language's catch of any object runs on what it takes; those among the
    /// functions defined.
    /// </summary>
    public static ImmutableArray<RootMethod> ObjectRootMethods(Compilation compilation, IReadOnlySet<string> defined)
    {
        var caught = compilation.GetTypeByMetadataName("NativeCore.ExceptionLifetime")?.GetMembers("CaughtElsewhere") ?? [];
        return [.. compilation.GetSpecialType(SpecialType.System_Object).GetMembers().OfType<IMethodSymbol>().Where(IsObjectMethod)
            .Select(m => new RootMethod(ObjectName, m.Name, CSharpFrontend.NameOf(m)))
            .Concat(caught.OfType<IMethodSymbol>().Select(m => new RootMethod(ObjectName, RootRoles.Caught, CSharpFrontend.NameOf(m))))
            .Where(r => defined.Contains(r.Function))];
    }

    static readonly (string Role, string Class)[] SharedExceptionClasses =
    [
        ("Argument", "System.ArgumentException"),
        ("ArgumentNull", "System.ArgumentNullException"),
        ("OutOfMemory", "System.OutOfMemoryException"),
        ("InvalidOperation", "System.InvalidOperationException"),
        ("NotSupported", "System.NotSupportedException"),
        ("NotImplemented", "System.NotImplementedException"),
        ("ObjectDisposed", "System.ObjectDisposedException"),
        ("OperationCanceled", "System.OperationCanceledException"),
    ];

    /// <summary>
    /// System.Exception's cross-language unification model ("Across" slice 8, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 10): its fields, virtual methods, and shared exception classes among the definitions of this module.
    /// </summary>
    public static ExceptionModel? ExceptionModelOf(Compilation compilation, IReadOnlySet<string> definedClasses, IReadOnlySet<string> definedFunctions)
    {
        if (!definedClasses.Contains("System.Exception") || compilation.GetTypeByMetadataName("System.Exception") is not { } ex)
            return null;
        string? Method(string name) => ex.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.IsEmpty) is { } m
            && CSharpFrontend.NameOf(m) is var n && definedFunctions.Contains(n) ? n : null;
        string? Getter(string name) => ex.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault()?.GetMethod is { } m
            && CSharpFrontend.NameOf(m) is var n && definedFunctions.Contains(n) ? n : null;
        var shared = SharedExceptionClasses.Where(s => definedClasses.Contains(s.Class))
            .Select(s => new SharedExceptionClass(s.Role, s.Class)).ToImmutableArray();
        return new ExceptionModel("System.Exception")
        {
            MessageField = "_message",
            MessageGetter = Getter("Message"),
            InnerField = "_innerException",
            ToStringMethod = Method("ToString"),
            GetBaseExceptionMethod = Method("GetBaseException"),
            StackTraceGetter = Getter("StackTrace"),
            SharedClasses = shared,
        };
    }

    /// <summary>
    /// NativeCore.ExceptionLifetime's cross-language exception lifetime hooks ("Across" slice 8): Thrown, Caught, Released,
    /// AcquireObject, UnacquireObject, and NotifyCaught among the functions of this module.
    /// </summary>
    public static ExceptionHooks? ExceptionHooksOf(Compilation compilation, IReadOnlySet<string> definedFunctions)
    {
        if (compilation.GetTypeByMetadataName("NativeCore.ExceptionLifetime") is not { } lifetime) return null;
        string? Hook(string name) => lifetime.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault() is { } m
            && CSharpFrontend.NameOf(m) is var n && definedFunctions.Contains(n) ? n : null;
        var thrown = Hook("Thrown");
        var caught = Hook("Caught");
        var released = Hook("Released");
        var acquired = Hook("AcquireObject");
        var unacquired = Hook("UnacquireObject");
        var clearRaised = Hook("NotifyCaught");
        if (thrown is null && caught is null && released is null && acquired is null && unacquired is null && clearRaised is null)
            return null;
        return new ExceptionHooks
        {
            Thrown = thrown,
            Caught = caught,
            Released = released,
            Acquired = acquired,
            Unacquired = unacquired,
            ClearRaised = clearRaised,
        };
    }

    /// <summary>
    /// Whether a symbol is declared in the platform's source: the native core's (runtime/NativeCore, CSharpFrontend.CoreSources), or
    /// the correctly rounded math library's (runtime/CoreMath, CSharpFrontend.MathSources; Documents/architecture/
    /// core-math-library-v1-draft.md, section 4.3), whose extern methods are the platform's operations as the core's are.
    /// </summary>
    public static bool IsCore(ISymbol symbol) =>
        symbol.Locations.Any(l => l.SourceTree?.FilePath is { } path && (path.StartsWith("NativeCore/", StringComparison.Ordinal) || path.StartsWith("CoreMath/", StringComparison.Ordinal)));

    /// <summary>
    /// Why a call of an extern member the core declares is refused: for a member that natively cannot be, the reason the
    /// language reference gives (TO-DO "Native C#: The Surface Report's Rest"); for any other, that the core does not
    /// implement it yet.
    /// </summary>
    public static string RefusalOfExtern(IMethodSymbol target) => target.ToDisplayString() switch
    {
        "System.Exception.TargetSite.get" => "which needs reflection, which native programs do not have,",
        _ => "which the native core does not implement yet,",
    };

    /// <summary>
    /// The operations of `NativeCore.Intrinsics` that the correctly rounded math library's `CoreMath.Intrinsics` declares too
    /// (runtime\CoreMath\Intrinsics.cs; Documents/architecture/core-math-library-v1-draft.md, section 6): numbers' bits, the
    /// square root, the FMA and the processor's features, the 128-bit product and the leading zeros. ReadElement and
    /// ConstantData, which it declares too, are lowered as calls of the platform's source are (Lowering.CallOn).
    /// </summary>
    static readonly ImmutableHashSet<string> MathIntrinsics =
        ["BitsOf", "DoubleOf", "SingleOf", "SquareRoot", "FusedMultiplyAdd", "MultiplyHigh", "LeadingZeroCount", "ProcessorFeatures"];

    /// <summary>
    /// A platform operation that core source calls as an extern method of `NativeCore.Intrinsics`, or the correctly rounded math
    /// library's source as one of `CoreMath.Intrinsics` (MathIntrinsics), with its arguments lowered; null for any other method.
    /// </summary>
    public static Expr? Intrinsic(IMethodSymbol method, ImmutableArray<Expr> arguments) =>
        method.ContainingType.ToDisplayString() is "NativeCore.Intrinsics" || method.ContainingType.ToDisplayString() == "CoreMath.Intrinsics" && MathIntrinsics.Contains(method.Name) ? method.Name switch
        {
            "StringOf" => new StringOf(arguments[0], arguments[1], arguments[2]),
            "TypeNameOf" => new TypeNameOf(arguments[0]),
            "IdentityHash" => new IdentityHash(arguments[0]),
            "ResourceString" => new Call(CSharpFrontend.NameOf(method), arguments),
            "BitsOf" => new BitCast(arguments[0], method.ReturnType.SpecialType == SpecialType.System_Int64 ? HType.I64 : HType.I32),
            "DoubleOf" => new BitCast(arguments[0], HType.F64),
            "SingleOf" => new BitCast(arguments[0], HType.F32),
            "SquareRoot" => new SquareRoot(arguments[0]),
            // The processor's FMA, where ProcessorFeatures has it (TO-DO "Native C#: The Core's Math at Speed").
            "FusedMultiplyAdd" => new FusedMultiplyAdd(arguments[0], arguments[1], arguments[2]),
            "MultiplyHigh" => new MultiplyHigh(arguments[0], arguments[1]),
            "LeadingZeroCount" => new LeadingZeroCount(arguments[0]),
            "ProcessorFeatures" => new SystemValue(SystemValueKind.ProcessorFeatures),
            // A decimal and the core's DecimalValue are one HNIR struct: the value itself.
            "Decimal" => arguments[0],
            // A span as .NET's, which natively it is (TO-DO "Native C#: A Program's Spans as .NET's Span Arguments").
            "DotNetSpan" or "DotNetReadOnlySpan" => arguments[0],
            // A Guid as .NET's, and back, which natively are one (TO-DO "Native C#: CompareInfo's Searches and Sort Keys").
            "DotNetGuid" or "CoreGuid" => arguments[0],
            "TickCount" => new SystemValue(SystemValueKind.TickCount),
            // An array's length, of an object that is one (System.Array).
            "LengthOf" => new ArrayLength(arguments[0]),
            "ProcessorCount" => new SystemValue(SystemValueKind.ProcessorCount),
            "StackAvailable" => new SystemValue(SystemValueKind.StackAvailable),
            "ModulePath" => new SystemValue(SystemValueKind.ModulePath),
            "AssemblyAttributes" => new Call(CSharpFrontend.NameOf(method), arguments),
            "EnumUnderlying" or "EnumBits" or "TypeParameterNames" or "AssemblyOf" => new Call(CSharpFrontend.NameOf(method), arguments),
            // Atomic operations on the place the first argument is (TO-DO "Async and Await").
            "AtomicRead" => new Atomic(AtomicOp.Read, arguments[0], null, null),
            "AtomicWrite" => new Atomic(AtomicOp.Write, arguments[0], arguments[1], null),
            "AtomicExchange" => new Atomic(AtomicOp.Exchange, arguments[0], arguments[1], null),
            "AtomicCompareExchange" => new Atomic(AtomicOp.CompareExchange, arguments[0], arguments[1], arguments[2]),
            "AtomicAdd" => new Atomic(AtomicOp.Add, arguments[0], arguments[1], null),
            "AtomicAnd" => new Atomic(AtomicOp.And, arguments[0], arguments[1], null),
            "AtomicOr" => new Atomic(AtomicOp.Or, arguments[0], arguments[1], null),
            "AtomicFence" => new Atomic(AtomicOp.Fence, null, null, null),
            // An array resized in place where nothing else holds it (Array.Resize; TO-DO "Platform: An Unshared Array Resized in Place").
            "ArrayIsUnique" => new ArrayIsUnique(arguments[0]),
            "ResizeArray" => new ResizeArray(arguments[0], arguments[1]),
            // An array's element type at run time (TO-DO "Native C#: Array's Forms of System.Array"); ArrayTypeNamed is a program function.
            "ElementTypeOf" => new ElementTypeCall(ElementTypeOp.Of, arguments),
            "ElementKind" => new ElementTypeCall(ElementTypeOp.Kind, arguments),
            "NewArrayOf" => new ElementTypeCall(ElementTypeOp.NewArray, arguments),
            "IsElement" => new ElementTypeCall(ElementTypeOp.IsInstance, arguments),
            "ElementConverts" => new ElementTypeCall(ElementTypeOp.Converts, arguments),
            "ArrayTypeNamed" => new Call(CSharpFrontend.NameOf(method), arguments),
            // A class's handle as a word (the object model's part 4, Documents/architecture/object-model-v1-draft.md, section 4.6): an
            // object's, where it is an object of a class, its descriptor's name and base; CreateInstance and TypeKind are program functions.
            "ClassHandleOf" => new Conditional(new IsInstance(arguments[0], ObjectName),
                Word(new ClassOf(new H.Convert(arguments[0], new ClassType(ObjectName)))), new Const(0L, new PrimitiveType(PrimitiveKind.NInt))),
            "HandleName" => new ClassHandleCall(ClassHandleOp.Name, [new H.Convert(arguments[0], ClassHandleCall.Address)]),
            "HandleParent" => new H.Convert(new ClassHandleCall(ClassHandleOp.Parent, [new H.Convert(arguments[0], ClassHandleCall.Address)]), new PrimitiveType(PrimitiveKind.NInt)),
            "CreateInstance" or "TypeKind" => new Call(CSharpFrontend.NameOf(method), arguments),
            _ => null,
        } : null;

    /// <summary>A class handle as a word: its descriptor's address, a void*, as an nint (RuntimeType's _handle and OfHandle's argument).</summary>
    public static Expr Word(Expr handle) => new H.Convert(new H.Convert(handle, ClassHandleCall.Address), new PrimitiveType(PrimitiveKind.NInt));

    /// <summary>
    /// The core's implementation of a .NET member, by name and parameters: for a type T, an instance member is an
    /// extension method of `NativeCore.{T}Members` (the receiver first), and a static member, or a constructor (named
    /// `New`), a static method of `NativeCore.Static{T}Members`. A generic member's implementation has as many type
    /// parameters, constructed with the member's type arguments. Where .NET takes any `System.Array`, the core takes
    /// `T[]`, and T is the element type of the argument there (`argumentType`, by parameter; -1 is the receiver). An
    /// extern implementation is not implemented yet, and calls of it are refused. Null when the core has none.
    /// </summary>
    public static IMethodSymbol? Implementation(IMethodSymbol member, Compilation compilation, Func<int, ITypeSymbol?>? argumentType = null) =>
        OwnImplementation(member, compilation, argumentType)
        // An override in a .NET class the core stands in for is the core's member it overrides, whose stand-in's own virtual
        // method dispatches (JapaneseCalendar's GetYear is Calendar's; TO-DO "Native C#: Calendars").
        ?? (member is { IsStatic: false, MethodKind: not MethodKind.Constructor, OverriddenMethod: { } overridden }
            && StandInName(member.ContainingType) is not null && StandInName(overridden.ContainingType) is not null
            ? Implementation(overridden, compilation, argumentType) : null);

    static IMethodSymbol? OwnImplementation(IMethodSymbol member, Compilation compilation, Func<int, ITypeSymbol?>? argumentType)
    {
        var type = member.ContainingType.OriginalDefinition;
        if (member.ContainingType.IsGenericType) return null;
        var isStatic = member.IsStatic || member.MethodKind == MethodKind.Constructor;
        var holder = compilation.GetTypeByMetadataName((isStatic ? "NativeCore.Static" : "NativeCore.") + type.Name + "Members");
        // A conversion operator of a .NET struct the core stands in for may be the stand-in's own, as C# overloads them by
        // their results, which static methods cannot be (Int128's op_Explicit; TO-DO "Native C#: Int128 and UInt128").
        var standIn = member.MethodKind == MethodKind.Conversion && StandInStructName(type) is { } standInName ? compilation.GetTypeByMetadataName(standInName) : null;
        if ((holder is null || !IsCore(holder)) && (standIn is null || !IsCore(standIn))) return null;
        // An explicit implementation of an interface's member is the core's of the member's own name (Dispose).
        var name = member.MethodKind == MethodKind.Constructor ? "New"
            : member.MethodKind == MethodKind.ExplicitInterfaceImplementation && member.ExplicitInterfaceImplementations is [var implemented] ? implemented.Name : member.Name;
        var receiver = isStatic ? 0 : 1;
        IEnumerable<ISymbol> candidates = [.. holder is not null && IsCore(holder) ? holder.GetMembers(name) : [], .. standIn is not null && IsCore(standIn) ? standIn.GetMembers(name) : []];
        foreach (var candidate in candidates.OfType<IMethodSymbol>())
            if (candidate.IsStatic && candidate.IsExtensionMethod == (receiver == 1) && candidate.Parameters.Length == member.Parameters.Length + receiver
                && Constructed(candidate, member, receiver, argumentType) is { } method && Fits(method, member, receiver, type, argumentType)
                // A conversion operator by its result too, which C# overloads them by (Int128's op_Explicit; TO-DO "Native C#: Int128 and UInt128").
                && (member.MethodKind != MethodKind.Conversion || Same(method.ReturnType, member.ReturnType)))
                return method;
        return null;
    }

    /// <summary>
    /// A candidate with its type arguments: a generic member's, or for each type parameter of one that takes an array of
    /// it where .NET takes `System.Array`, the element type of the first such argument (Buffer.BlockCopy's two; TO-DO
    /// "M6: Binder: .NET Members III"). Null when they cannot be had.
    /// </summary>
    static IMethodSymbol? Constructed(IMethodSymbol candidate, IMethodSymbol member, int receiver, Func<int, ITypeSymbol?>? argumentType)
    {
        if (!candidate.IsGenericMethod) return member.IsGenericMethod ? null : candidate;
        if (member.IsGenericMethod) return candidate.TypeParameters.Length == member.TypeArguments.Length ? candidate.Construct([.. member.TypeArguments]) : null;
        if (argumentType is null) return null;
        var elements = new ITypeSymbol?[candidate.TypeParameters.Length];
        for (int i = -receiver; i < member.Parameters.Length; i++)
        {
            if ((i < 0 ? member.ContainingType : member.Parameters[i].Type).SpecialType == SpecialType.System_Array
                && candidate.Parameters[i + receiver].Type is IArrayTypeSymbol { ElementType: ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method } parameter }
                && argumentType(i) is IArrayTypeSymbol { Rank: 1 } array)
                elements[parameter.Ordinal] ??= array.ElementType;
            // Where .NET takes a Type and the argument is typeof(E) of an enum (CSharpFrontend.ArgumentTypes), the core's one type
            // parameter is E, and its Type parameter takes the typeof as it is (Enum.GetNames(typeof(E)); TO-DO "Native C#: Enum's
            // Members by Type and Format"); an unconstrained one takes typeof(X) of any type (Convert.ChangeType(value,
            // typeof(X)); TO-DO "Native C#: The Surface Report's Rest").
            // Not typeof(void) or of an open generic type, which no type parameter can be (Array.CreateInstance refuses them at run time).
            if (i >= 0 && candidate.TypeParameters.Length == 1 && IsSystemType(member.Parameters[i].Type) && IsSystemType(candidate.Parameters[i + receiver].Type)
                && argumentType(i) is { } operand && !IsSystemType(operand) && operand.SpecialType != SpecialType.System_Void && operand is not INamedTypeSymbol { IsUnboundGenericType: true }
                && (Unconstrained(candidate.TypeParameters[0]) || operand.TypeKind == TypeKind.Enum
                    || operand is ITypeParameterSymbol { ConstraintTypes: var constraints } && constraints.Any(t => t.SpecialType == SpecialType.System_Enum)))
                elements[0] ??= operand;
        }
        return elements.All(e => e is not null) ? candidate.Construct([.. elements!]) : null;
    }

    /// <summary>Whether a type parameter has no constraints, so that any type argument fits it.</summary>
    static bool Unconstrained(ITypeParameterSymbol parameter) =>
        parameter is { HasReferenceTypeConstraint: false, HasValueTypeConstraint: false, HasUnmanagedTypeConstraint: false, HasNotNullConstraint: false, HasConstructorConstraint: false, ConstraintTypes.IsEmpty: true };

    /// <summary>Whether a type is System.Type.</summary>
    public static bool IsSystemType(ITypeSymbol type) => type is INamedTypeSymbol { Name: "Type", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true }, IsGenericType: false };

    /// <summary>Whether a constructed candidate takes what the member takes, an array argument where .NET takes `System.Array`.</summary>
    static bool Fits(IMethodSymbol method, IMethodSymbol member, int receiver, ITypeSymbol type, Func<int, ITypeSymbol?>? argumentType)
    {
        if (receiver == 1 && !Fits(method.Parameters[0].Type, type, argumentType?.Invoke(-1))) return false;
        for (int i = 0; i < member.Parameters.Length; i++)
            if (method.Parameters[i + receiver].RefKind != member.Parameters[i].RefKind
                || !Fits(method.Parameters[i + receiver].Type, member.Parameters[i].Type, argumentType?.Invoke(i)))
                return false;
        return true;
    }

    static bool Fits(ITypeSymbol core, ITypeSymbol dotNet, ITypeSymbol? argument) =>
        Same(core, dotNet) || dotNet.SpecialType == SpecialType.System_Array && argument is not null && Same(core, argument);

    static bool Same(ITypeSymbol a, ITypeSymbol b) =>
        SymbolEqualityComparer.Default.Equals(a.WithNullableAnnotation(NullableAnnotation.None), b.WithNullableAnnotation(NullableAnnotation.None))
        // A core struct that stands in for a .NET struct (Rune) is that struct.
        || b is INamedTypeSymbol standing && StandInStructName(standing) is { } standIn && IsCore(a) && a.OriginalDefinition.ToDisplayString() == standIn
        // A core type that replaces .NET's of its name (ReadOnlySpan<T> in .NET's signatures) is that type.
        || a is INamedTypeSymbol na && b is INamedTypeSymbol nb && IsCore(na.OriginalDefinition) != IsCore(nb.OriginalDefinition)
            && na.OriginalDefinition.ToDisplayString() == nb.OriginalDefinition.ToDisplayString() && na.TypeArguments.Length == nb.TypeArguments.Length
            && na.TypeArguments.Zip(nb.TypeArguments).All(p => Same(p.First, p.Second));

    /// <summary>
    /// The core's method for a static field of a .NET type that is not a constant (DateTime.MinValue, TimeSpan.Zero), by
    /// the convention of properties: Static{T}Members.get_{Name}() (TO-DO "M6: Binder: DateTime Members"); or null.
    /// </summary>
    public static IMethodSymbol? StaticFieldImplementation(IFieldSymbol field, Compilation compilation)
    {
        if (!field.IsStatic || field.ContainingType.IsGenericType) return null;
        var holder = compilation.GetTypeByMetadataName("NativeCore.Static" + field.ContainingType.OriginalDefinition.Name + "Members");
        if (holder is null || !IsCore(holder)) return null;
        return holder.GetMembers("get_" + field.Name).OfType<IMethodSymbol>().FirstOrDefault(m => m.IsStatic && !m.IsExtern && m.Parameters.IsEmpty);
    }

    /// <summary>Whether the core has a method for a .NET member, by name and number of parameters, that is not extern: for the gap report.</summary>
    public static bool Implements(IMethodSymbol member, Compilation compilation)
    {
        var isStatic = member.IsStatic || member.MethodKind == MethodKind.Constructor;
        var holder = compilation.GetTypeByMetadataName((isStatic ? "NativeCore.Static" : "NativeCore.") + member.ContainingType.OriginalDefinition.Name + "Members");
        var name = member.MethodKind == MethodKind.Constructor ? "New" : member.Name;
        return holder is not null && IsCore(holder) && holder.GetMembers(name).OfType<IMethodSymbol>()
            .Any(m => !m.IsExtern && m.Parameters.Length == member.Parameters.Length + (isStatic ? 0 : 1));
    }

    /// <summary>The primitive types and string, by their C# keywords, which name their value methods (`int.GetHashCode()`).</summary>
    static readonly (HType Type, string Keyword)[] ValueTypes =
    [
        (HType.I32, "int"), (HType.I64, "long"), (HType.Bool, "bool"), (HType.Char, "char"), (HType.F64, "double"), (HType.F32, "float"),
        (HType.I8, "sbyte"), (HType.U8, "byte"), (HType.I16, "short"), (HType.U16, "ushort"), (HType.U32, "uint"), (HType.U64, "ulong"),
        // A pointer-sized integer (a dictionary's key of nint; TO-DO "Self-Hosting: The Gaps").
        (new PrimitiveType(PrimitiveKind.NInt), "nint"), (new PrimitiveType(PrimitiveKind.NUInt), "nuint"),
        (HType.String, "string"),
    ];

    /// <summary>
    /// The name of the value method that gives a primitive type or string .NET's behavior for one of object's methods,
    /// or null where the core has none. A floating-point value's GetHashCode, which hashes its bits, and ToString, which
    /// formats it, are the core's (TO-DO "M6: Binder: .NET Members III").
    /// </summary>
    public static string? ValueMethodName(HType type, IMethodSymbol objectMethod)
    {
        if (!IsObjectMethod(objectMethod) || ValueTypes.FirstOrDefault(v => v.Type == type).Keyword is not { } keyword) return null;
        return objectMethod.Name switch
        {
            "Equals" => keyword + ".Equals(object)",
            "GetHashCode" when !type.IsFloating => keyword + ".GetHashCode()",
            "GetHashCode" => $"NativeCore.{(type == HType.F64 ? "Double" : "Single")}Members.GetHashCode({keyword})",
            "ToString" when type is StringType => keyword + ".ToString()",
            // The numbers', bool's and char's are the core's source (runtime/NativeCore/NativeCore/Number.cs and
            // StringMembers.cs), as NameOf names them.
            "ToString" when type is PrimitiveType p => $"NativeCore.{p.Kind switch
            {
                PrimitiveKind.I32 => "Int32", PrimitiveKind.I64 => "Int64", PrimitiveKind.U32 => "UInt32", PrimitiveKind.U64 => "UInt64",
                PrimitiveKind.I16 => "Int16", PrimitiveKind.U16 => "UInt16", PrimitiveKind.U8 => "Byte", PrimitiveKind.I8 => "SByte",
                PrimitiveKind.Bool => "Boolean", PrimitiveKind.F64 => "Double", PrimitiveKind.F32 => "Single",
                PrimitiveKind.NInt => "IntPtr", PrimitiveKind.NUInt => "UIntPtr", _ => "Char",
            }}Members.ToString({keyword})",
            _ => null,
        };
    }

    /// <summary>The HNIR type of a primitive type or string, which have value methods; null for any other type, enums included.</summary>
    public static HType? ValueTypeOf(ITypeSymbol? t) => t is { TypeKind: not TypeKind.Enum } ? t.SpecialType switch
    {
        SpecialType.System_Int32 => HType.I32, SpecialType.System_Int64 => HType.I64, SpecialType.System_Boolean => HType.Bool,
        SpecialType.System_Char => HType.Char, SpecialType.System_Double => HType.F64, SpecialType.System_Single => HType.F32,
        SpecialType.System_SByte => HType.I8, SpecialType.System_Byte => HType.U8, SpecialType.System_Int16 => HType.I16,
        SpecialType.System_UInt16 => HType.U16, SpecialType.System_UInt32 => HType.U32, SpecialType.System_UInt64 => HType.U64,
        SpecialType.System_String => HType.String,
        _ => null,
    } : null;

    /// <summary>The value methods of one of object's methods for every type that has one: what a constrained call of it may need.</summary>
    public static IEnumerable<string> ValueMethodNames(IMethodSymbol objectMethod) =>
        ValueTypes.Select(v => ValueMethodName(v.Type, objectMethod)).OfType<string>();

    /// <summary>The seed of a string's hash (FNV-1a's 64-bit offset basis), with its length mixed in; the core's span hash has it too.</summary>
    public const ulong StringHashSeed = 0xCBF29CE484222325;

    /// <summary>The odd multiplier of a string's hash, 2^64 over the golden ratio; the core's span hash has it too.</summary>
    public const ulong StringHashMultiplier = 0x9E3779B97F4A7C15;

    /// <summary>
    /// A value method: .NET's Equals (the same type and value; NaN equals NaN), GetHashCode (each type's formula, and
    /// for a string a hash of its chars four at a time, since .NET's is randomized per process) and string's ToString. On a
    /// null string each fails as a call on null does.
    /// </summary>
    static Function ValueMethod(string name, HType type, IMethodSymbol objectMethod)
    {
        var self = new ParamRef("this");
        var receiver = new Parameter("this", type);
        Expr Checked(Expr e) => type is StringType ? new Sequence([new ExprStmt(new StringLength(self))], e) : e;
        Expr Int(Expr e) => new H.Convert(e, HType.I32);
        Expr Bin(BinaryOp op, Expr l, Expr r) => new Binary(op, l, r);
        Expr Const32(int n) => new Const(n, HType.I32);
        if (objectMethod.Name == "Equals")
        {
            var obj = new ParamRef("obj");
            Expr other = type is StringType ? new H.Convert(obj, HType.String) : new Unbox(obj, type);
            var same = Bin(BinaryOp.Eq, self, other);
            if (type.IsFloating) same = Bin(BinaryOp.LogicalOr, same, Bin(BinaryOp.LogicalAnd, Bin(BinaryOp.Ne, self, self), Bin(BinaryOp.Ne, other, other)));
            return new Function(name, FunctionKind.Static, null, [receiver, new Parameter("obj", HType.Object)], HType.Bool, [],
                H.Block.Of(new H.Return(Checked(Bin(BinaryOp.LogicalAnd, new TypeTest(obj, type), same)))));
        }
        if (objectMethod.Name == "ToString")
            return new Function(name, FunctionKind.Static, null, [receiver], HType.String, [], H.Block.Of(new H.Return(Checked(self))));
        if (type is StringType)
        {
            // The chars four at a time, a 64-bit word each time, as the core's StaticStringMembers.GetHashCode(ReadOnlySpan<char>)
            // hashes a span (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed": FNV-1a a char at a time was
            // a multiplication's latency for each char):
            //   n = length; h = StringHashSeed ^ n; while (i < n - 3) { h = rotl((h ^ word at i) * StringHashMultiplier, 31); i += 4 }
            //   while (i < n) { w |= c[i] << s; s += 16; i++ }  h = (h ^ w) * StringHashMultiplier; return (int)(h ^ h >> 32)
            var h = new LocalRef("h");
            var i = new LocalRef("i");
            var n = new LocalRef("n");
            var w = new LocalRef("w");
            var s = new LocalRef("s");
            Expr Const64(ulong v) => new Const(v, HType.U64);
            Expr Char64(Expr at) => new H.Convert(new StringChar(self, at), HType.U64);
            Expr Shifted(int k) => Bin(BinaryOp.Shl, Char64(Bin(BinaryOp.Add, i, Const32(k))), Const32(16 * k));
            var word = Bin(BinaryOp.Or, Bin(BinaryOp.Or, Char64(i), Shifted(1)), Bin(BinaryOp.Or, Shifted(2), Shifted(3)));
            return new Function(name, FunctionKind.Static, null, [receiver], HType.I32,
                [new Local("h", HType.U64), new Local("i", HType.I32), new Local("n", HType.I32), new Local("w", HType.U64), new Local("s", HType.I32)],
                H.Block.Of(
                    new Assign(n, new StringLength(self)),
                    new Assign(h, Bin(BinaryOp.Xor, Const64(StringHashSeed), new H.Convert(n, HType.U64))),
                    new H.While(Bin(BinaryOp.Lt, i, Bin(BinaryOp.Sub, n, Const32(3))), H.Block.Of(
                        new Assign(h, Bin(BinaryOp.Mul, Bin(BinaryOp.Xor, h, word), Const64(StringHashMultiplier))),
                        new Assign(h, Bin(BinaryOp.Or, Bin(BinaryOp.Shl, h, Const32(31)), Bin(BinaryOp.Shr, h, Const32(33)))),
                        new Assign(i, Bin(BinaryOp.Add, i, Const32(4))))),
                    new H.While(Bin(BinaryOp.Lt, i, n), H.Block.Of(
                        new Assign(w, Bin(BinaryOp.Or, w, Bin(BinaryOp.Shl, Char64(i), s))),
                        new Assign(s, Bin(BinaryOp.Add, s, Const32(16))),
                        new Assign(i, Bin(BinaryOp.Add, i, Const32(1))))),
                    new Assign(h, Bin(BinaryOp.Mul, Bin(BinaryOp.Xor, h, w), Const64(StringHashMultiplier))),
                    new H.Return(Int(Bin(BinaryOp.Xor, h, Bin(BinaryOp.Shr, h, Const32(32)))))));
        }
        Expr hash = ((PrimitiveType)type).Kind switch
        {
            PrimitiveKind.I32 => self,
            PrimitiveKind.I64 or PrimitiveKind.U64 => Bin(BinaryOp.Xor, Int(self), Int(Bin(BinaryOp.Shr, self, Const32(32)))),
            // A pointer-sized integer's as a long's or a ulong's, which HNIR shifts.
            PrimitiveKind.NInt or PrimitiveKind.NUInt when new H.Convert(self, type.IsUnsigned ? HType.U64 : HType.I64) is var wide =>
                Bin(BinaryOp.Xor, Int(wide), Int(Bin(BinaryOp.Shr, wide, Const32(32)))),
            PrimitiveKind.Bool => new Conditional(self, Const32(1), Const32(0)),
            PrimitiveKind.Char => Bin(BinaryOp.Or, Int(self), Bin(BinaryOp.Shl, Int(self), Const32(16))),
            _ => Int(self),   // the value itself, sign-extended for sbyte and short (.NET 10)
        };
        return new Function(name, FunctionKind.Static, null, [receiver], HType.I32, [], H.Block.Of(new H.Return(hash)));
    }

    /// <summary>
    /// The name of an enum's ToString value method, which a direct call of ToString on the enum calls too; for an enum of a C# library
    /// the build names the module of, as that library's code names it (CSharpFrontend.LibraryName).
    /// </summary>
    public static string EnumToStringName(ITypeSymbol e) => CSharpFrontend.LibraryName(e.OriginalDefinition, e.OriginalDefinition.ToDisplayString()) + ".ToString()";

    /// <summary>The name of an enum's ToString(string), which formats it as .NET's Enum.ToString(format) does (EnumFormatted).</summary>
    public static string EnumFormatName(ITypeSymbol e) => e.OriginalDefinition.ToDisplayString() + ".ToString(string)";

    /// <summary>An enum's ToString, as .NET's Enum.ToString() gives it: its ToString(string) without a format (EnumFormatted).</summary>
    static Function? EnumToString(INamedTypeSymbol e)
    {
        if (e.EnumUnderlyingType is not { } underlyingSymbol || ValueTypeOf(underlyingSymbol) is not PrimitiveType underlying) return null;
        return new Function(EnumToStringName(e), FunctionKind.Static, null, [new Parameter("this", underlying)], HType.String, [],
            H.Block.Of(new H.Return(new Call(EnumFormatName(e), [new ParamRef("this"), new Const(null, HType.String)]))));
    }

    /// <summary>
    /// An enum's ToString(string), as .NET's Enum.ToString(format) gives it: its members' names and values (as long bits),
    /// whether it is [Flags], and its size, passed to the core's NativeCore.EnumFormat.Format with the value and the format
    /// ("G", "D", "X", "F" and their lower case; TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
    /// </summary>
    static Function? EnumFormatted(INamedTypeSymbol e, IMethodSymbol format)
    {
        if (e.EnumUnderlyingType is not { } underlyingSymbol || ValueTypeOf(underlyingSymbol) is not PrimitiveType underlying) return null;
        var members = e.GetMembers().OfType<IFieldSymbol>().Where(f => f.HasConstantValue).ToList();
        var names = new LocalRef("names");
        var values = new LocalRef("values");
        var body = new List<Stmt>
        {
            new Assign(names, new NewArray(HType.String, new Const(members.Count, HType.I32))),
            new Assign(values, new NewArray(HType.I64, new Const(members.Count, HType.I32))),
        };
        for (int i = 0; i < members.Count; i++)
        {
            long bits = members[i].ConstantValue switch
            {
                ulong u => unchecked((long)u), long l => l, uint u => u, int n => n, ushort u => u, short n => n, byte b => b, sbyte n => n,
                _ => 0,
            };
            body.Add(new Assign(new ArrayElement(names, new Const(i, HType.I32)), new Const(members[i].Name, HType.String)));
            body.Add(new Assign(new ArrayElement(values, new Const(i, HType.I32)), new Const(bits, HType.I64)));
        }
        var flags = e.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.FlagsAttribute");
        var signed = underlying.Kind is PrimitiveKind.I8 or PrimitiveKind.I16 or PrimitiveKind.I32 or PrimitiveKind.I64;
        var size = underlying.Kind switch { PrimitiveKind.I8 or PrimitiveKind.U8 => 1, PrimitiveKind.I16 or PrimitiveKind.U16 => 2, PrimitiveKind.I32 or PrimitiveKind.U32 => 4, _ => 8 };
        body.Add(new H.Return(new Call(CSharpFrontend.NameOf(format),
            [new H.Convert(new ParamRef("this"), HType.I64), new Const(signed, HType.Bool), names, values, new Const(flags, HType.Bool), new ParamRef("format"), new Const(size, HType.I32)])));
        return new Function(EnumFormatName(e), FunctionKind.Static, null, [new Parameter("this", underlying), new Parameter("format", HType.String)], HType.String,
            [new Local("names", new ArrayType(HType.String)), new Local("values", new ArrayType(HType.I64))], new H.Block([.. body]));
    }

    /// <summary>
    /// The functions by which an enum's boxes implement .NET's IComparable and IFormattable (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"): CompareTo(object),
    /// which compares another box of the enum by value, takes null as less and throws for anything else (the core's
    /// EnumFormat.Compare and NotSameType), and ToString(format, provider), its ToString(string). Each takes the value as
    /// its underlying type first, as its value methods do. ISpanFormattable has no slots of its own natively.
    /// </summary>
    static IEnumerable<(string Interface, Implementation Implementation, Function Function)> EnumInterfaceFunctions(INamedTypeSymbol e, IReadOnlyCollection<InterfaceDef> interfaces,
        IReadOnlyCollection<Function> slots, Compilation compilation)
    {
        if (e.EnumUnderlyingType is not { } underlyingSymbol || ValueTypeOf(underlyingSymbol) is not PrimitiveType underlying) yield break;
        var enumType = new EnumType(Lowering.RuntimeName(e), underlying);
        var enumFormat = compilation.GetTypeByMetadataName("NativeCore.EnumFormat");
        var self = new ParamRef("this");
        if (interfaces.FirstOrDefault(i => i.Name == ComparableName) is { Methods: [var compareSlot] }
            && enumFormat?.GetMembers("Compare").OfType<IMethodSymbol>().FirstOrDefault() is { } compare
            && enumFormat.GetMembers("NotSameType").OfType<IMethodSymbol>().FirstOrDefault() is { } notSameType)
        {
            var compareParameters = slots.First(f => f.Name == compareSlot).Parameters;
            var other = new ParamRef(compareParameters[1].Name);
            var signed = underlying.Kind is PrimitiveKind.I8 or PrimitiveKind.I16 or PrimitiveKind.I32 or PrimitiveKind.I64;
            var name = e.OriginalDefinition.ToDisplayString() + ".CompareTo(object)";
            var body = H.Block.Of(
                new If(new H.Binary(BinaryOp.Eq, other, new Const(null, HType.Null)), H.Block.Of(new H.Return(new Const(1, HType.I32))), null),
                new If(new H.Unary(UnaryOp.Not, new TypeTest(other, enumType)),
                    H.Block.Of(new ExprStmt(new Call(CSharpFrontend.NameOf(notSameType), [other, new Const(enumType.Name, HType.String)]))), null),
                new H.Return(new Call(CSharpFrontend.NameOf(compare), [new H.Convert(self, HType.I64), new H.Convert(new Unbox(other, underlying), HType.I64), new Const(signed, HType.Bool),
                    new Const(underlying.Kind switch { PrimitiveKind.I8 or PrimitiveKind.U8 => 1, PrimitiveKind.I16 or PrimitiveKind.U16 => 2, PrimitiveKind.I32 or PrimitiveKind.U32 => 4, _ => 8 }, HType.I32)])));
            yield return (ComparableName, new Implementation(compareSlot, name),
                new Function(name, FunctionKind.Static, null, [new Parameter("this", underlying), .. compareParameters.Skip(1)], HType.I32, [], body));
        }
        if (interfaces.FirstOrDefault(i => i.Name == FormattableName) is { Methods: [var formatSlot] })
        {
            var name = e.OriginalDefinition.ToDisplayString() + ".ToString(string, System.IFormatProvider)";
            var parameters = slots.First(f => f.Name == formatSlot).Parameters;
            yield return (FormattableName, new Implementation(formatSlot, name),
                new Function(name, FunctionKind.Static, null, [new Parameter("this", underlying), .. parameters.Skip(1)], HType.String, [],
                    H.Block.Of(new H.Return(new Call(EnumFormatName(e), [self, new ParamRef(parameters[1].Name)])))));
        }
    }

    /// <summary>
    /// The functions by which an enum implements the core's IEnumValue&lt;TSelf&gt;, which a type parameter constrained to
    /// System.Enum is constrained to natively (TO-DO "Native C#: The Enum Constraint"), each taking the value as its underlying type:
    /// Info, its members' names and values (as long bits, an unsigned type's zero-extended) in the order of their values read
    /// as unsigned, as .NET gives them, passed to the core's EnumInfo.Of with its runtime name, whether it is [Flags] and signed,
    /// and its size; Bits, the value as a long; OfBits, a long's low bits. Null without the core's IEnumValue.
    /// </summary>
    static (ValueInterface Interface, ImmutableArray<Function> Functions)? EnumValueFunctions(INamedTypeSymbol e, Compilation compilation)
    {
        if (e.EnumUnderlyingType is not { } underlyingSymbol || ValueTypeOf(underlyingSymbol) is not PrimitiveType underlying
            || compilation.GetTypeByMetadataName("NativeCore.IEnumValue`1") is not { } enumValue
            || compilation.GetTypeByMetadataName("NativeCore.EnumInfo")?.GetMembers("Of").OfType<IMethodSymbol>().FirstOrDefault() is not { } of)
            return null;
        static long Bits(object? value) => value switch
        {
            ulong u => unchecked((long)u), long l => l, uint u => u, int n => n, ushort u => u, short n => n, byte b => b, sbyte n => n,
            _ => 0,
        };
        var enumType = new EnumType(Lowering.RuntimeName(e), underlying);
        var display = e.OriginalDefinition.ToDisplayString();
        var members = e.GetMembers().OfType<IFieldSymbol>().Where(f => f.HasConstantValue).OrderBy(f => unchecked((ulong)Bits(f.ConstantValue))).ToList();
        var names = new LocalRef("names");
        var values = new LocalRef("values");
        var body = new List<Stmt>
        {
            new Assign(names, new NewArray(HType.String, new Const(members.Count, HType.I32))),
            new Assign(values, new NewArray(HType.I64, new Const(members.Count, HType.I32))),
        };
        for (int i = 0; i < members.Count; i++)
        {
            body.Add(new Assign(new ArrayElement(names, new Const(i, HType.I32)), new Const(members[i].Name, HType.String)));
            body.Add(new Assign(new ArrayElement(values, new Const(i, HType.I32)), new Const(Bits(members[i].ConstantValue), HType.I64)));
        }
        var flags = e.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.FlagsAttribute");
        var signed = underlying.Kind is PrimitiveKind.I8 or PrimitiveKind.I16 or PrimitiveKind.I32 or PrimitiveKind.I64;
        var size = underlying.Kind switch { PrimitiveKind.I8 or PrimitiveKind.U8 => 1, PrimitiveKind.I16 or PrimitiveKind.U16 => 2, PrimitiveKind.I32 or PrimitiveKind.U32 => 4, _ => 8 };
        body.Add(new H.Return(new Call(CSharpFrontend.NameOf(of),
            [new Const(enumType.Name, HType.String), names, values, new Const(flags, HType.Bool), new Const(signed, HType.Bool), new Const(size, HType.I32)])));
        var info = new Function(display + ".IEnumValue.Info()", FunctionKind.Static, null, [], new ClassType(Lowering.ClassName(of.ContainingType)),
            [new Local("names", new ArrayType(HType.String)), new Local("values", new ArrayType(HType.I64))], new H.Block([.. body]));
        var bits = new Function(display + ".IEnumValue.Bits()", FunctionKind.Static, null, [new Parameter("value", underlying)], HType.I64, [],
            H.Block.Of(new H.Return(new H.Convert(new ParamRef("value"), HType.I64))));
        var ofBits = new Function(display + ".IEnumValue.OfBits(long)", FunctionKind.Static, null, [new Parameter("bits", HType.I64)], underlying, [],
            H.Block.Of(new H.Return(new H.Convert(new ParamRef("bits"), underlying))));
        string Member(string name) => CSharpFrontend.NameOf(enumValue.GetMembers(name).OfType<IMethodSymbol>().First());
        var implemented = new InterfaceType(Lowering.ClassName(enumValue)) { TypeArguments = [enumType] };
        return (new ValueInterface(enumType, implemented,
            [new Implementation(Member("Info"), info.Name), new Implementation(Member("Bits"), bits.Name), new Implementation(Member("OfBits"), ofBits.Name)]), [info, bits, ofBits]);
    }

    /// <summary>The .NET enum of a display name (Environment.SpecialFolder's nested in its class), or null.</summary>
    static INamedTypeSymbol? DotNetEnum(Compilation compilation, string displayName)
    {
        for (var metadataName = displayName; ; )
        {
            if (compilation.GetTypeByMetadataName(metadataName) is { TypeKind: TypeKind.Enum } e && IsDotNet(e)) return e;
            int dot = metadataName.LastIndexOf('.');
            if (dot < 0) return null;
            metadataName = metadataName[..dot] + "+" + metadataName[(dot + 1)..];
        }
    }

    /// <summary>
    /// An enum the module writes or boxes by its display name that is a .NET enum (DotNetEnum), or one of a view generated from a
    /// library's declarations (CSharpFrontend.t_declaredNames; "Across" slice 4, Documents/architecture/pascal-csharp-across-draft.md,
    /// section 6.2), whose names its own module, of another language, does not give: null for another.
    /// </summary>
    static INamedTypeSymbol? WrittenEnum(Compilation compilation, string displayName)
    {
        if (DotNetEnum(compilation, displayName) is { } dotNetEnum) return dotNetEnum;
        if (CSharpFrontend.t_declaredNames is not { } declared) return null;
        for (var metadataName = displayName; ; )
        {
            if (compilation.GetTypeByMetadataName(metadataName) is { TypeKind: TypeKind.Enum } e && declared.ContainsKey(e.OriginalDefinition)) return e;
            int dot = metadataName.LastIndexOf('.');
            if (dot < 0) return null;
            metadataName = metadataName[..dot] + "+" + metadataName[(dot + 1)..];
        }
    }

    /// <summary>
    /// A distinct type of a view generated from a library's declarations that the module writes or boxes by its display name
    /// (CSharpFrontend.t_declaredDistinct; the across draft's section 6.14), with the integer its values are and its implicit
    /// conversion to a primitive (Lowering.DistinctTruth); null for another name.
    /// </summary>
    static (INamedTypeSymbol Type, PrimitiveType Underlying, IMethodSymbol Truth)? WrittenDistinct(Compilation compilation, string displayName)
    {
        if (CSharpFrontend.t_declaredDistinct is not { } distinct) return null;
        for (var metadataName = displayName; ; )
        {
            if (compilation.GetTypeByMetadataName(metadataName) is { TypeKind: TypeKind.Struct } s && distinct.TryGetValue(s.OriginalDefinition, out var underlying)
                && Lowering.DistinctTruth(s) is { } truth)
                return (s, underlying, truth);
            int dot = metadataName.LastIndexOf('.');
            if (dot < 0) return null;
            metadataName = metadataName[..dot] + "+" + metadataName[(dot + 1)..];
        }
    }

    /// <summary>The HNIR name of a core class's parameterless constructor, as CSharpFrontend.NameOf writes it.</summary>
    public static string ConstructorOf(string className) => className + "..ctor()";

    /// <summary>
    /// Whether a .NET type is one the native core defines here: IDisposable, IEnumerable&lt;T&gt;, IEnumerator&lt;T&gt;, the
    /// collection and comparison interfaces, IComparable, IEquatable&lt;T&gt;, IFormatProvider and IFormattable (the core's
    /// source types are the program's).
    /// </summary>
    public static bool Defines(ITypeSymbol? t) =>
        t is INamedTypeSymbol n && (n.OriginalDefinition.SpecialType is SpecialType.System_IDisposable or SpecialType.System_Collections_Generic_IEnumerable_T
            or SpecialType.System_Collections_Generic_IEnumerator_T or SpecialType.System_Collections_IEnumerable or SpecialType.System_Collections_IEnumerator
            || NonGenericCollections.Contains(MetadataName(n)) || Collections.Any(c => c.Type == n.OriginalDefinition.SpecialType)
            || Comparisons.Contains(MetadataName(n)) || Dictionaries.Contains(MetadataName(n)) || MetadataName(n) is OrderedEnumerableMetadata or SetMetadata or ReadOnlySetMetadata or GroupingMetadata or LookupMetadata
            || n.OriginalDefinition.ToDisplayString() is EquatableName or FormatProviderName or FormattableName or SpanFormattableName or Utf8SpanFormattableName or ComparableName
                or NonGenericComparerName or CloneableName
            || IsGenericMath(n))
        && IsDotNet(n);

    /// <summary>
    /// The .NET interfaces the native core defines here (Defines) that the core's declarations declare where its code defines them
    /// (Lowering.ImplementedDeclarations; Documents/architecture/pascal-csharp-across-draft.md, 8.10, "The core's declarations of the
    /// .NET types its code implements"): IDisposable, IEnumerable and IEnumerator, generic and not, the collection, comparison,
    /// dictionary and set interfaces, LINQ's, IEquatable&lt;T&gt;, IComparable, IComparer, IFormatProvider, IFormattable and its span
    /// kin, and ICloneable; not generic math's, whose static members only constraints reach.
    /// </summary>
    public static IEnumerable<INamedTypeSymbol> DeclaredInterfaces(Compilation compilation)
    {
        SpecialType[] special = [SpecialType.System_IDisposable, SpecialType.System_Collections_IEnumerable, SpecialType.System_Collections_IEnumerator,
            SpecialType.System_Collections_Generic_IEnumerable_T, SpecialType.System_Collections_Generic_IEnumerator_T, .. Collections.Select(c => c.Type)];
        string[] named = [.. NonGenericCollections, .. Comparisons, .. Dictionaries, SetMetadata, ReadOnlySetMetadata, OrderedEnumerableMetadata, GroupingMetadata,
            LookupMetadata, "System.IEquatable`1", ComparableName, NonGenericComparerName, FormatProviderName, FormattableName, SpanFormattableName,
            Utf8SpanFormattableName, CloneableName];
        foreach (var type in special.Select(compilation.GetSpecialType).Concat(named.Select(compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>()))
            if (Defines(type)) yield return type;
    }

    /// <summary>
    /// The abstract slot functions of a generic .NET interface, made from its own members (properties as their
    /// accessors), whose types are those TypeOf knows; a ref or out parameter is by reference.
    /// </summary>
    static List<Function> SlotsOf(INamedTypeSymbol definition, string name)
    {
        var self = new InterfaceType(name) { TypeArguments = [.. definition.TypeParameters.Select(p => (HType)new TypeParameterType(p.Name))] };
        return [.. definition.GetMembers().OfType<IMethodSymbol>().Where(m => !m.IsStatic).Select(m => new Function(CSharpFrontend.NameOf(m), FunctionKind.Virtual, name,
            [new Parameter("this", self), .. m.Parameters.Select(p => new Parameter(p.Name, TypeOf(p.Type)) { ByRef = p.RefKind != RefKind.None })], TypeOf(m.ReturnType),
            [], H.Block.Of()) { IsAbstract = true })];
    }

    /// <summary>
    /// The HNIR type of a type in the signature of a .NET member the core defines here: a type parameter, an array,
    /// int, bool, string, byte (TO-DO "Native C#: Generic Math Over Bytes"), an interface or struct defined here; void for any other.
    /// </summary>
    static HType TypeOf(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol p => new TypeParameterType(p.Name),
        IArrayTypeSymbol { Rank: 1 } a => new ArrayType(TypeOf(a.ElementType)),
        { SpecialType: SpecialType.System_Int32 } => HType.I32,
        { SpecialType: SpecialType.System_Byte } => HType.U8,
        { SpecialType: SpecialType.System_Boolean } => HType.Bool,
        { SpecialType: SpecialType.System_String } => HType.String,
        // The non-generic interfaces' objects and arrays (ICollection.CopyTo's), and the structs the core stands in for (DictionaryEntry).
        { SpecialType: SpecialType.System_Object or SpecialType.System_Array } => HType.Object,
        INamedTypeSymbol s when StandInStructName(s) is { } standIn => new StructType(standIn),
        INamedTypeSymbol { TypeKind: TypeKind.Interface } n when Defines(n) =>
            new InterfaceType(n.OriginalDefinition.ToDisplayString(CSharpFrontend.Names)) { TypeArguments = [.. n.TypeArguments.Select(TypeOf)] },
        INamedTypeSymbol n when DefinesStruct(n) => new StructType(n.OriginalDefinition.ToDisplayString(CSharpFrontend.Names)) { TypeArguments = [.. n.TypeArguments.Select(TypeOf)] },
        // An enum is its underlying type, as natively everywhere (NumberStyles, MidpointRounding; TO-DO "Native C#: INumberBase's Parse With NumberStyles").
        INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying } => TypeOf(underlying),
        { SpecialType: SpecialType.System_Char } => HType.Char,
        // A struct of the core's source, as the frontend types it: ReadOnlySpan<char> of ISpanParsable<T>'s and INumberBase<T>'s Parse.
        // .NET's spans in its signatures are the core's, of the same name.
        INamedTypeSymbol { ContainingType: null } s when (Lowering.IsProgramStruct(s) || MetadataName(s) is "System.ReadOnlySpan`1" or "System.Span`1")
            && s.TypeArguments.All(a => TypeOf(a) is not VoidType) => new StructType(Lowering.ClassName(s)) { TypeArguments = [.. s.TypeArguments.Select(TypeOf)] },
        _ => HType.Void,
    };

    /// <summary>
    /// KeyValuePair&lt;TKey, TValue&gt;: a struct of its key and value, its constructor, Key, Value, Deconstruct, and
    /// ToString (NativeCore.PairText), which is its override of object's for constrained calls; and object's Equals and
    /// GetHashCode as .NET's ValueType has them for a box (NativeCore.PairEquality; TO-DO "M6: Binder: Non-Generic Interfaces").
    /// </summary>
    static (StructDef, List<Function>) KeyValuePair(Compilation compilation)
    {
        var pair = compilation.GetTypeByMetadataName(KeyValuePairMetadata)!;
        var name = pair.ToDisplayString(CSharpFrontend.Names);
        HType key = new TypeParameterType(pair.TypeParameters[0].Name), value = new TypeParameterType(pair.TypeParameters[1].Name);
        var self = new StructType(name) { TypeArguments = [key, value] };
        var receiver = new Parameter("this", self) { ByRef = true };
        Expr Field(string field) => new FieldRef(new ParamRef("this"), name, field);
        var functions = new List<Function>();
        string? toString = null;
        foreach (var m in pair.GetMembers().OfType<IMethodSymbol>().Where(m => !m.IsStatic))
        {
            var function = m switch
            {
                { MethodKind: MethodKind.Constructor, Parameters.Length: 2 } => new Function(CSharpFrontend.NameOf(m), FunctionKind.Constructor, name,
                    [receiver, new Parameter("key", key), new Parameter("value", value)], HType.Void, [],
                    H.Block.Of(new Assign(Field("key"), new ParamRef("key")), new Assign(Field("value"), new ParamRef("value")))),
                { Name: "get_Key" } => new Function(CSharpFrontend.NameOf(m), FunctionKind.Instance, name, [receiver], key, [], H.Block.Of(new H.Return(Field("key")))),
                { Name: "get_Value" } => new Function(CSharpFrontend.NameOf(m), FunctionKind.Instance, name, [receiver], value, [], H.Block.Of(new H.Return(Field("value")))),
                { Name: "Deconstruct", Parameters.Length: 2 } => new Function(CSharpFrontend.NameOf(m), FunctionKind.Instance, name,
                    [receiver, new Parameter("key", key) { ByRef = true }, new Parameter("value", value) { ByRef = true }], HType.Void, [],
                    H.Block.Of(new Assign(new ParamRef("key"), Field("key")), new Assign(new ParamRef("value"), Field("value")))),
                { Name: "ToString", Parameters.IsEmpty: true } when compilation.GetTypeByMetadataName("NativeCore.PairText")?.GetMembers("Of").OfType<IMethodSymbol>().FirstOrDefault() is { } text =>
                    new Function(CSharpFrontend.NameOf(m), FunctionKind.Instance, name, [receiver], HType.String, [],
                        H.Block.Of(new H.Return(new Call(CSharpFrontend.NameOf(text), [Field("key"), Field("value")]) { TypeArguments = [key, value] }))),
                _ => null,
            };
            if (function is null) continue;
            functions.Add(function);
            if (m.Name == "ToString") toString = function.Name;
        }
        var objectMethods = compilation.GetSpecialType(SpecialType.System_Object).GetMembers().OfType<IMethodSymbol>().Where(IsObjectMethod).ToList();
        var implementations = new List<Implementation>();
        if (toString is not null) implementations.Add(new Implementation(CSharpFrontend.NameOf(objectMethods.First(m => m.Name == "ToString")), toString));
        if (compilation.GetTypeByMetadataName("NativeCore.PairEquality") is { } equality)
        {
            var same = equality.GetMembers("Same").OfType<IMethodSymbol>().First();
            var hash = equality.GetMembers("HashOf").OfType<IMethodSymbol>().First();
            var equals = new Function($"{name}.Equals(object)", FunctionKind.Instance, name, [receiver, new Parameter("obj", HType.Object)], HType.Bool, [],
                H.Block.Of(new H.Return(new Call(CSharpFrontend.NameOf(same), [Field("key"), Field("value"), new ParamRef("obj")]) { TypeArguments = [key, value] })));
            var hashCode = new Function($"{name}.GetHashCode()", FunctionKind.Instance, name, [receiver], HType.I32, [],
                H.Block.Of(new H.Return(new Call(CSharpFrontend.NameOf(hash), [Field("key"), Field("value")]) { TypeArguments = [key, value] })));
            functions.AddRange([equals, hashCode]);
            implementations.Add(new Implementation(CSharpFrontend.NameOf(objectMethods.First(m => m.Name == "Equals")), equals.Name));
            implementations.Add(new Implementation(CSharpFrontend.NameOf(objectMethods.First(m => m.Name == "GetHashCode")), hashCode.Name));
        }
        var definition = new StructDef(name, [new Field("key", key), new Field("value", value)])
        {
            RuntimeName = "System.Collections.Generic.KeyValuePair`2",
            TypeParameters = [new TypeParameterDef(pair.TypeParameters[0].Name), new TypeParameterDef(pair.TypeParameters[1].Name)],
            Implementations = [.. implementations],
        };
        return (definition, functions);
    }

    /// <summary>Whether the native core defines this constructor here: none, since IDisposable is an interface.</summary>
    public static bool Defines(IMethodSymbol constructor) =>
        Defines(constructor.ContainingType) && constructor.Parameters.IsEmpty;

    /// <summary>
    /// The body of the core's AssemblyAttributes intrinsic (TO-DO "M9: Reflection and Attributes", the user's answer (a)):
    /// the program's assembly attributes of native classes (its own, and .NET's the core stands in for), each made as
    /// written, from its constructor's constant arguments and, for the program's, its named ones, in an array of objects.
    /// An attribute of another class, or with an argument that is not a primitive constant, is left out. A library's and
    /// the core's are empty: they are the program's assembly's, which the join takes as the longer.
    /// </summary>
    static Function AssemblyAttributes(IMethodSymbol intrinsic, Compilation compilation, bool program)
    {
        var locals = new List<Local> { new("$attributes", new ArrayType(HType.Object)) };
        var made = new List<Stmt>();
        foreach (var attribute in program ? compilation.Assembly.GetAttributes() : [])
        {
            if (attribute.AttributeClass is not { IsAbstract: false } type || attribute.AttributeConstructor is not { } constructor) continue;
            var own = type.Locations.Any(l => l.IsInSource);
            var standIn = StandInName(type) is { } standInName ? compilation.GetTypeByMetadataName(standInName) : null;
            var made0 = own ? constructor : standIn?.InstanceConstructors.FirstOrDefault(k => k.Parameters.Length == constructor.Parameters.Length);
            if (made0 is null || !own && !attribute.NamedArguments.IsEmpty) continue;
            var arguments = attribute.ConstructorArguments.Select(Constant).ToList();
            var named = attribute.NamedArguments.Select(a => (a.Key, Value: Constant(a.Value))).ToList();
            if (arguments.Any(a => a is null) || named.Any(a => a.Value is null)) continue;
            var className = Lowering.ClassName(type);
            var local = "$attribute" + locals.Count;
            locals.Add(new Local(local, new ClassType(className)));
            made.Add(new Assign(new LocalRef(local), new New(className, CSharpFrontend.NameOf(made0), [.. arguments!])));
            foreach (var (name, value) in named)
                switch (type.GetMembers(name).FirstOrDefault())
                {
                    case IPropertySymbol { SetMethod: { } setter }:
                        made.Add(new ExprStmt(new Call(CSharpFrontend.NameOf(setter), [new LocalRef(local), value!])));
                        break;
                    case IFieldSymbol field:
                        made.Add(new Assign(new FieldRef(new LocalRef(local), Lowering.ClassName(field.ContainingType), field.Name), value!));
                        break;
                }
            made.Add(new Assign(new ArrayElement(new LocalRef("$attributes"), new Const(locals.Count - 2, HType.I32)), new H.Convert(new LocalRef(local), HType.Object)));
        }
        Stmt[] body = [new Assign(new LocalRef("$attributes"), new NewArray(HType.Object, new Const(locals.Count - 1, HType.I32))), .. made, new Return(new LocalRef("$attributes"))];
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [], new ArrayType(HType.Object), [.. locals], new H.Block([.. body]));

        // A primitive or string constant, an enum's as its underlying value; null for others (types, arrays).
        static Expr? Constant(TypedConstant c) => c.Kind is TypedConstantKind.Primitive or TypedConstantKind.Enum && c.Type is { } t
            ? (c.Kind == TypedConstantKind.Enum ? ((INamedTypeSymbol)t).EnumUnderlyingType!.SpecialType : t.SpecialType) switch
            {
                SpecialType.System_String => new Const(c.Value, HType.String),
                SpecialType.System_Boolean => new Const(c.Value, HType.Bool),
                SpecialType.System_Char => new Const(c.Value, HType.Char),
                SpecialType.System_Int32 => new Const(c.Value, HType.I32),
                SpecialType.System_Int64 => new Const(c.Value, HType.I64),
                SpecialType.System_UInt32 => new Const(c.Value, HType.U32),
                SpecialType.System_UInt64 => new Const(c.Value, HType.U64),
                SpecialType.System_Byte => new Const(c.Value, HType.U8),
                SpecialType.System_Int16 => new Const(c.Value, HType.I16),
                SpecialType.System_Double => new Const(c.Value, HType.F64),
                _ => null,
            }
            : null;
    }

    /// <summary>
    /// The core's intrinsics whose bodies For makes from the whole program, each answering null for what it does not know but
    /// AssemblyAttributes (each module's code's Module.WholeProgram, which a client of the core's DLL keeps; TO-DO "Modules: The Core as a DLL").
    /// </summary>
    public static ImmutableArray<string> ProgramFunctions(Compilation compilation)
    {
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics") is not { } intrinsics) return [];
        var names = ImmutableArray.CreateBuilder<string>();
        foreach (var name in new[] { "ResourceString", "AssemblyAttributes", "EnumUnderlying", "EnumBits", "TypeParameterNames", "AssemblyOf", "ArrayTypeNamed", "CreateInstance", "TypeKind" })
            if (intrinsics.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault() is { } method) names.Add(CSharpFrontend.NameOf(method));
        return names.ToImmutable();
    }

    /// <summary>
    /// The body of the core's ResourceString intrinsic: the module's resource sets compiled in (TO-DO "M3: Resources and
    /// Encodings"). For each base name, the names grouped by their length, so a lookup compares a few strings; null for
    /// a name or a base name the module has not.
    /// </summary>
    static Function ResourceStrings(IMethodSymbol intrinsic, ImmutableArray<NativeCompiler.FrontendContract.SourceResource> resources)
    {
        Expr baseName = new ParamRef(intrinsic.Parameters[0].Name), name = new ParamRef(intrinsic.Parameters[1].Name);
        Expr Text(string value) => new Const(value, HType.String);
        var body = new List<Stmt>();
        foreach (var set in resources.GroupBy(r => r.BaseName, StringComparer.Ordinal))
        {
            var lengths = new List<Stmt>();
            foreach (var group in set.SelectMany(r => r.Strings).DistinctBy(s => s.Name).GroupBy(s => s.Name.Length).OrderBy(g => g.Key))
                lengths.Add(new If(new Binary(BinaryOp.Eq, new StringLength(name), new Const(group.Key, HType.I32)),
                    new H.Block([.. group.Select(s => (Stmt)new If(new Binary(BinaryOp.Eq, name, Text(s.Name)), H.Block.Of(new H.Return(Text(s.Value))), null))]), null));
            body.Add(new If(new Binary(BinaryOp.Eq, baseName, Text(set.Key)), new H.Block([.. lengths]), null));
        }
        body.Add(new H.Return(new Const(null, HType.Null)));
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null,
            [new Parameter(intrinsic.Parameters[0].Name, HType.String), new Parameter(intrinsic.Parameters[1].Name, HType.String)], HType.String, [], new H.Block([.. body]));
    }

    /// <summary>
    /// The body of the core's EnumUnderlying intrinsic (TO-DO "M6: Binder: .NET Members III"): for each enum the module may box, its
    /// own and the .NET ones it writes (as for their names, EnumToString), by the name its boxes carry (its runtime name,
    /// Lowering.RuntimeName), the runtime name of its underlying type; null for another name. The join merges the modules' tests.
    /// </summary>
    static Function EnumUnderlying(IMethodSymbol intrinsic, Compilation compilation, IReadOnlySet<string> used, IReadOnlySet<SyntaxTree> own)
    {
        Expr name = new ParamRef(intrinsic.Parameters[0].Name);
        var body = new List<Stmt>();
        foreach (var e in BoxedEnums(compilation, used, own))
            body.Add(new If(new Binary(BinaryOp.Eq, name, new Const(Lowering.RuntimeName(e), HType.String)),
                H.Block.Of(new H.Return(new Const("System." + e.EnumUnderlyingType!.MetadataName, HType.String))), null));
        body.Add(new H.Return(new Const(null, HType.Null)));
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [new Parameter(intrinsic.Parameters[0].Name, HType.String)], HType.String, [], new H.Block([.. body]));
    }

    /// <summary>
    /// The body of the core's EnumBits intrinsic (TO-DO "Native C#: Convert of an Enum's Box, and ChangeType to Enum"): for each
    /// enum EnumUnderlying knows, a box of it unboxed as its underlying type and converted to a long, a signed type's
    /// sign-extended and an unsigned type's zero-extended, as Convert's conversions of an enum's box take its value; 0 for
    /// another object.
    /// </summary>
    static Function EnumBits(IMethodSymbol intrinsic, Compilation compilation, IReadOnlySet<string> used, IReadOnlySet<SyntaxTree> own)
    {
        Expr value = new ParamRef(intrinsic.Parameters[0].Name);
        var body = new List<Stmt>();
        foreach (var e in BoxedEnums(compilation, used, own))
            if (e.EnumUnderlyingType is { } underlyingSymbol && ValueTypeOf(underlyingSymbol) is PrimitiveType underlying)
                body.Add(new If(new TypeTest(value, new EnumType(Lowering.RuntimeName(e), underlying)),
                    H.Block.Of(new H.Return(new H.Convert(new Unbox(value, underlying), HType.I64))), null));
        body.Add(new H.Return(new Const(0L, HType.I64)));
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [new Parameter(intrinsic.Parameters[0].Name, HType.Object)], HType.I64, [], new H.Block([.. body]));
    }

    /// <summary>
    /// The body of the core's ArrayTypeNamed intrinsic (TO-DO "Native C#: Array's Forms of System.Array"): HNIR's ElementTypeCall
    /// Named of the name, which the backend makes a search of the image's arrays by their runtime names; a program function, so
    /// that a client of the core's DLL searches its own arrays, then the core's.
    /// </summary>
    static Function ArrayTypeNamed(IMethodSymbol intrinsic) =>
        new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [new Parameter(intrinsic.Parameters[0].Name, HType.String)], ElementTypeCall.Handle, [],
            H.Block.Of(new H.Return(new ElementTypeCall(ElementTypeOp.Named, [new ParamRef(intrinsic.Parameters[0].Name)]))));

    /// <summary>
    /// The body of the core's CreateInstance intrinsic (the object model's part 4, Documents/architecture/object-model-v1-draft.md,
    /// section 4.6; Activator.CreateInstance(Type)): for each class the module declares that is neither abstract nor generic and has a
    /// public constructor of no parameters, a test of the handle against the class's, which makes the object by that constructor; null
    /// for another handle. A program that never calls it prunes it, and the classes it names stay unmade there. The join merges the
    /// modules' tests.
    /// </summary>
    static Function CreateInstance(IMethodSymbol intrinsic, Compilation compilation, IReadOnlySet<SyntaxTree> own)
    {
        Expr handle = new ParamRef(intrinsic.Parameters[0].Name);
        var body = new List<Stmt>();
        static bool Generic(INamedTypeSymbol t) => t.IsGenericType || t.ContainingType is { } outer && Generic(outer);
        // A class a declaration declares, which the module lowers: not top-level statements' Program, which has no class.
        static bool Declared(INamedTypeSymbol t) => t.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax);
        foreach (var t in OwnTypes(compilation, own).Where(t => t is { TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false } && !Generic(t) && Declared(t))
            .OrderBy(Lowering.ClassName, StringComparer.Ordinal))
            if (t.InstanceConstructors.FirstOrDefault(k => k.Parameters.IsEmpty && k.DeclaredAccessibility == Accessibility.Public) is { } constructor)
            {
                var name = Lowering.ClassName(t);
                body.Add(new If(new Binary(BinaryOp.Eq, handle, Word(new ClassHandle(name))),
                    H.Block.Of(new H.Return(new H.Convert(new New(name, CSharpFrontend.NameOf(constructor), []), HType.Object))), null));
            }
        body.Add(new H.Return(new Const(null, HType.Null)));
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [new Parameter(intrinsic.Parameters[0].Name, new PrimitiveType(PrimitiveKind.NInt))],
            HType.Object, [], new H.Block([.. body]));
    }

    /// <summary>
    /// The body of the core's TypeKind intrinsic (the object model's part 4): for each struct, interface and abstract class the module
    /// declares, and the .NET structs and interfaces defined here (structs, interfaces), by its runtime name (a generic one's its
    /// definition's, Box`1), "struct", "interface" or "abstract", which RuntimeType's BaseType and IsAssignableFrom and
    /// Activator.CreateInstance read; null for another name, so that a program linked against the core's DLL asks the core's table then.
    /// The join merges the modules' tests.
    /// </summary>
    static Function TypeKinds(IMethodSymbol intrinsic, Compilation compilation, IReadOnlySet<SyntaxTree> own, ImmutableArray<string> structs, ImmutableArray<string> interfaces)
    {
        Expr name = new ParamRef(intrinsic.Parameters[0].Name);
        var kinds = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var t in OwnTypes(compilation, own))
        {
            var kind = t switch
            {
                { TypeKind: TypeKind.Struct } => "struct",
                { TypeKind: TypeKind.Interface } => "interface",
                { TypeKind: TypeKind.Class, IsAbstract: true, IsStatic: false } => "abstract",
                _ => null,
            };
            if (kind is not null) kinds.TryAdd(Lowering.RuntimeName(t), kind);
        }
        foreach (var s in structs) kinds.TryAdd(s, "struct");
        foreach (var i in interfaces) kinds.TryAdd(i, "interface");
        var body = new List<Stmt>();
        foreach (var (runtimeName, kind) in kinds)
            body.Add(new If(new Binary(BinaryOp.Eq, name, new Const(runtimeName, HType.String)), H.Block.Of(new H.Return(new Const(kind, HType.String))), null));
        body.Add(new H.Return(new Const(null, HType.Null)));
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [new Parameter(intrinsic.Parameters[0].Name, HType.String)], HType.String, [], new H.Block([.. body]));
    }

    /// <summary>
    /// The enums the module may box, its own and the .NET ones it writes (as for their names, EnumToString), each once by its
    /// definition, in the order of their names (TO-DO "Self-Hosting: Stage 2").
    /// </summary>
    static IEnumerable<INamedTypeSymbol> BoxedEnums(Compilation compilation, IReadOnlySet<string> used, IReadOnlySet<SyntaxTree> own)
    {
        var enums = OwnTypes(compilation, own).Where(t => t.TypeKind == TypeKind.Enum).ToList();
        foreach (var written in used.Where(n => n.EndsWith(".ToString()", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
            if (WrittenEnum(compilation, written[..^".ToString()".Length]) is { } dotNetEnum) enums.Add(dotNetEnum);
        return enums.Select(e => e.OriginalDefinition).Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
    }

    /// <summary>
    /// The types of the compilation the module declares in its own trees (For's own): not those of the libraries' and the core's
    /// views it binds against, which their own modules' code has (the driver draft's slice 7, Documents/architecture/
    /// native-compiler-platform-driver-draft.md, section 4).
    /// </summary>
    static IEnumerable<INamedTypeSymbol> OwnTypes(Compilation compilation, IReadOnlySet<SyntaxTree> own) =>
        compilation.GetSymbolsWithName(_ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>().Where(t => t.DeclaringSyntaxReferences.Any(r => own.Contains(r.SyntaxTree)));

    /// <summary>
    /// The body of the core's TypeParameterNames intrinsic (TO-DO "M6: Binder: Type Reflection"): for each generic type the module
    /// defines in source, by its runtime name (Box`1), its type parameters' names, its enclosing types' first, joined by commas,
    /// as .NET's GenericTypeParameters names them; so for the .NET structs and interfaces defined here (KeyValuePair`2,
    /// IEnumerable`1), whose definitions are given, and Nullable`1; null for another name. The join merges the modules' tests.
    /// </summary>
    static Function TypeParameterNames(IMethodSymbol intrinsic, Compilation compilation, IEnumerable<(string RuntimeName, ImmutableArray<TypeParameterDef> Parameters)> defined,
        IReadOnlySet<SyntaxTree> own)
    {
        Expr name = new ParamRef(intrinsic.Parameters[0].Name);
        var body = new List<Stmt>();
        var named = new HashSet<string>(StringComparer.Ordinal);
        void Name(string runtimeName, IEnumerable<string> parameters)
        {
            if (named.Add(runtimeName))
                body.Add(new If(new Binary(BinaryOp.Eq, name, new Const(runtimeName, HType.String)),
                    H.Block.Of(new H.Return(new Const(string.Join(",", parameters), HType.String))), null));
        }
        foreach (var t in OwnTypes(compilation, own))
        {
            var parameters = new List<string>();
            for (var outer = t; outer is not null; outer = outer.ContainingType) parameters.InsertRange(0, outer.TypeParameters.Select(p => p.Name));
            if (parameters.Count > 0) Name(Lowering.RuntimeName(t), parameters);
        }
        foreach (var (runtimeName, parameters) in defined)
            if (!parameters.IsEmpty) Name(runtimeName, parameters.Select(p => p.Name));
        Name("System.Nullable`1", ["T"]);
        body.Add(new H.Return(new Const(null, HType.Null)));
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [new Parameter(intrinsic.Parameters[0].Name, HType.String)], HType.String, [], new H.Block([.. body]));
    }

    /// <summary>
    /// The body of the core's AssemblyOf intrinsic (TO-DO "M6: Binder: Type Reflection"): the display name of the assembly that
    /// defines a type, by its definition's runtime name. The program's types are the program's assembly's, whose name is
    /// the compilation's; a .NET type is the .NET assembly's that defines it at run time, which the shared framework tells
    /// for the core's types under .NET's names (Stack`1 is System.Collections', List`1 System.Private.CoreLib's;
    /// FrameworkAssemblies): the table lists those not in System.Private.CoreLib, and the module's own types under System, by
    /// their outermost types' names, a library's under its name; the program's "!program" gives the program's assembly, and
    /// every module's "!corelib" System.Private.CoreLib. Null for another name, which RuntimeType takes as
    /// System.Private.CoreLib's under System and the program's otherwise. The join merges the modules' tests.
    /// </summary>
    static Function AssemblyOf(IMethodSymbol intrinsic, Compilation compilation, IReadOnlySet<SyntaxTree> own, bool isProgram)
    {
        var program = compilation.Assembly.Identity.GetDisplayName();
        var coreLibrary = FrameworkAssemblies.CoreLibrary;
        Expr name = new ParamRef(intrinsic.Parameters[0].Name);
        Expr Text(string value) => new Const(value, HType.String);
        var body = new List<Stmt>();
        foreach (var t in OwnTypes(compilation, own))
        {
            var runtimeName = Lowering.RuntimeName(t);
            if (!runtimeName.StartsWith("System.", StringComparison.Ordinal) || t.ContainingType is not null) continue;
            var assembly = IsCore(t) ? HostAssemblyOf(t) : program;
            if (assembly is not null && assembly != coreLibrary)
                body.Add(new If(new Binary(BinaryOp.Eq, name, Text(runtimeName)), H.Block.Of(new H.Return(Text(assembly))), null));
        }
        // The program's assembly and System.Private.CoreLib by names no type has.
        if (isProgram) body.Add(new If(new Binary(BinaryOp.Eq, name, Text("!program")), H.Block.Of(new H.Return(Text(program))), null));
        body.Add(new If(new Binary(BinaryOp.Eq, name, Text("!corelib")), H.Block.Of(new H.Return(Text(coreLibrary))), null));
        body.Add(new H.Return(new Const(null, HType.Null)));
        return new Function(CSharpFrontend.NameOf(intrinsic), FunctionKind.Static, null, [new Parameter(intrinsic.Parameters[0].Name, HType.String)], HType.String, [], new H.Block([.. body]));
    }

    /// <summary>
    /// The display name of the .NET assembly that defines a core type's .NET namesake at run time, outside
    /// System.Private.CoreLib: the shared framework's, as tools\FrameworkAssemblies read it (FrameworkAssemblies.cs), not
    /// the host's, so that the program does not depend on the runtime the compiler runs on; null for none.
    /// </summary>
    static string? HostAssemblyOf(INamedTypeSymbol t) =>
        FrameworkAssemblies.Types.TryGetValue(t.ContainingNamespace.ToDisplayString() + "." + t.MetadataName, out var assembly) ? assembly : null;

    /// <summary>
    /// The names a module uses where it is the core whole (CSharpFrontend.WholeCore; TO-DO "Modules: The Core as a DLL"): every
    /// name For asks about, so that every core type, value method and interface it defines is defined; enumerated, the names
    /// the core's lowering uses.
    /// </summary>
    public sealed class EveryName(IReadOnlySet<string> listed) : IReadOnlySet<string>
    {
        public int Count => listed.Count;
        public bool Contains(string item) => true;
        public IEnumerator<string> GetEnumerator() => listed.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => listed.GetEnumerator();
        public bool IsProperSubsetOf(IEnumerable<string> other) => false;
        public bool IsProperSupersetOf(IEnumerable<string> other) => true;
        public bool IsSubsetOf(IEnumerable<string> other) => false;
        public bool IsSupersetOf(IEnumerable<string> other) => true;
        public bool Overlaps(IEnumerable<string> other) => other.Any();
        public bool SetEquals(IEnumerable<string> other) => false;
    }

    /// <summary>
    /// The definitions of the core types a module uses, the value methods it calls, the interfaces arrays implement, and
    /// those the primitive types implement; its own enums' names and interfaces (own: the trees it declares); and the bodies
    /// of the core's program functions (ProgramFunctions) for what it defines, which the join merges with the other modules'
    /// (the driver draft's slice 7, Documents/architecture/native-compiler-platform-driver-draft.md, section 4). Each module's
    /// code has its own (CSharpFrontend.Completed): the join keeps one of a definition two modules make alike. Only the
    /// program's has its resources, its assembly's attributes and its "!program" (program).
    /// </summary>
    public static (ImmutableArray<ClassDef> Classes, ImmutableArray<StructDef> Structs, ImmutableArray<InterfaceDef> Interfaces, ImmutableArray<Function> Functions,
        ImmutableArray<H.ValueMethod> ValueMethods, ImmutableArray<ArrayInterface> ArrayInterfaces, ImmutableArray<ValueInterface> ValueInterfaces) For(IReadOnlySet<string> used, Compilation compilation,
        ImmutableArray<NativeCompiler.FrontendContract.SourceResource> resources, IReadOnlySet<SyntaxTree> own, bool program)
    {
        var structs = ImmutableArray.CreateBuilder<StructDef>();
        var classes = ImmutableArray.CreateBuilder<ClassDef>();
        var interfaces = ImmutableArray.CreateBuilder<InterfaceDef>();
        var functions = ImmutableArray.CreateBuilder<Function>();
        var valueMethods = ImmutableArray.CreateBuilder<H.ValueMethod>();
        // The generic math interfaces the module uses, and their bases, which the other interfaces defined here are among.
        var math = GenericMathUsed(used, compilation);
        if (math.Count > 0 && used is not EveryName)
        {
            var all = new HashSet<string>(used, StringComparer.Ordinal);
            foreach (var m in math)
                foreach (var b in m.AllInterfaces)
                    if (Defines(b)) all.Add(b.OriginalDefinition.ToDisplayString(CSharpFrontend.Names));
            used = all;
        }
        // A class the module uses brings its bases.
        var needed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, _) in Classes.Where(c => used.Contains(c.Name)))
            for (string? c = name; c is not null; c = Classes.First(k => k.Name == c).Base) needed.Add(c);
        foreach (var (name, baseName) in Classes.Where(c => needed.Contains(c.Name)))
        {
            classes.Add(new ClassDef(name, baseName, [], []) { RuntimeName = name == ObjectName ? "System.Object" : null });
            functions.Add(new Function(ConstructorOf(name), FunctionKind.Constructor, name,
                [new Parameter("this", new ClassType(name))], HType.Void, [], H.Block.Of()));
        }
        if (needed.Contains(ObjectName)) functions.AddRange(ObjectMethods(compilation));
        foreach (var m in compilation.GetSpecialType(SpecialType.System_Object).GetMembers().OfType<IMethodSymbol>().Where(IsObjectMethod))
            foreach (var (type, _) in ValueTypes)
                if (ValueMethodName(type, m) is { } name && used.Contains(name))
                {
                    // One the core's source defines is lowered with it; the others are made here.
                    if (!name.StartsWith("NativeCore.", StringComparison.Ordinal)) functions.Add(ValueMethod(name, type, m));
                    valueMethods.Add(new H.ValueMethod(type, CSharpFrontend.NameOf(m), name));
                }
        // Each enum of the source gives ToString its members' names (EnumToString, EnumFormatted), for constrained calls on it.
        var toString = compilation.GetSpecialType(SpecialType.System_Object).GetMembers("ToString").OfType<IMethodSymbol>().First(IsObjectMethod);
        var formattedEnums = new List<INamedTypeSymbol>();
        if (compilation.GetTypeByMetadataName("NativeCore.EnumFormat")?.GetMembers("Format").OfType<IMethodSymbol>().FirstOrDefault() is { } format)
        {
            // A .NET enum the module writes or boxes gives it its members' names too (TO-DO "M6: Binder: String Members"), in
            // the order of their names: the set of names used comes in another order from a build in modules (TO-DO
            // "Self-Hosting: Stage 2").
            IEnumerable<INamedTypeSymbol> enums = [.. OwnTypes(compilation, own).Where(t => t.TypeKind == TypeKind.Enum),
                .. used.Where(n => n.EndsWith(".ToString()", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(n => WrittenEnum(compilation, n[..^".ToString()".Length])).OfType<INamedTypeSymbol>()];
            foreach (var e in enums)
                if (EnumToString(e) is { } function && EnumFormatted(e, format) is { } formatted)
                {
                    functions.Add(function);
                    functions.Add(formatted);
                    formattedEnums.Add(e);
                    valueMethods.Add(new H.ValueMethod(new EnumType(Lowering.RuntimeName(e), (PrimitiveType)function.Parameters[0].Type), CSharpFrontend.NameOf(toString), function.Name));
                }
        }
        // A view's distinct type the module writes or boxes gives ToString the text of its conversion to a primitive, that primitive's
        // value method of it (Lowering.DistinctText; the across draft's section 6.14): True or False for Pascal's ByteBool.
        foreach (var written in used.Where(n => n.EndsWith(".ToString()", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
            if (WrittenDistinct(compilation, written[..^".ToString()".Length]) is var (distinct, underlying, truth)
                && ValueTypeOf(truth.ReturnType) is { } truthType && ValueMethodName(truthType, toString) is { } truthText)
            {
                functions.Add(new Function(written, FunctionKind.Static, null, [new Parameter("this", underlying)], HType.String, [],
                    H.Block.Of(new H.Return(new Call(truthText, [new Call(CSharpFrontend.NameOf(truth), [new ParamRef("this")])])))));
                valueMethods.Add(new H.ValueMethod(new EnumType(Lowering.RuntimeName(distinct), underlying), CSharpFrontend.NameOf(toString), written));
            }
        // The interfaces an enum's boxes implement natively (EnumImplements), defined with the enums of the module that has
        // them, whether it uses them or not: another module's code, the core's, boxes the enums as these (the driver draft's
        // slice 7, Documents/architecture/native-compiler-platform-driver-draft.md, section 4).
        if (formattedEnums.Count > 0 && used is not EveryName) used = new HashSet<string>(used, StringComparer.Ordinal) { ComparableName, FormattableName, SpanFormattableName };
        if (used.Contains(DisposableName))
        {
            // IDisposable.Dispose(): an abstract slot that each implementing class's Dispose fills. Counted: tasks implement
            // it, whose objects are counted (TO-DO "Async and Await", the user's answer (b) to question 1).
            const string dispose = DisposableName + ".Dispose()";
            interfaces.Add(new InterfaceDef(DisposableName, [dispose]) { Counted = true });
            functions.Add(new Function(dispose, FunctionKind.Virtual, DisposableName,
                [new Parameter("this", new InterfaceType(DisposableName))], HType.Void, [], H.Block.Of()) { IsAbstract = true });
        }
        if (used.Contains(EquatableName) && compilation.GetTypeByMetadataName("System.IEquatable`1")?.GetMembers("Equals").OfType<IMethodSymbol>().FirstOrDefault() is { } typed)
        {
            // IEquatable<T>: Equals(T), C#'s typed equality, which EqualityComparer<T> prefers to object's Equals.
            HType t = new TypeParameterType("T");
            var equals = new Function(CSharpFrontend.NameOf(typed), FunctionKind.Virtual, EquatableName,
                [new Parameter("this", new InterfaceType(EquatableName) { TypeArguments = [t] }), new Parameter("other", t)], HType.Bool, [], H.Block.Of()) { IsAbstract = true };
            // Counted, as the comparisons are: a struct converted to it is a box.
            interfaces.Add(new InterfaceDef(EquatableName, [equals.Name]) { TypeParameters = [new TypeParameterDef("T")], Counted = true });
            functions.Add(equals);
        }
        foreach (var metadata in Comparisons)
            if (compilation.GetTypeByMetadataName(metadata) is { } comparison && comparison.ToDisplayString(CSharpFrontend.Names) is var comparisonName && used.Contains(comparisonName))
            {
                // IEqualityComparer<T>, IComparer<T> and IComparable<T>: their own members, as in .NET.
                var slots = SlotsOf(comparison, comparisonName);
                interfaces.Add(new InterfaceDef(comparisonName, [.. slots.Select(f => f.Name)]) { TypeParameters = [.. comparison.TypeParameters.Select(ParameterOf)], Counted = true });
                functions.AddRange(slots);
            }
        // IComparable, the non-generic comparison: CompareTo(object), which the boxes of primitive types, strings and enums
        // implement natively, as .NET's types do (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"); counted, as they are.
        if (used.Contains(ComparableName) && compilation.GetTypeByMetadataName(ComparableName) is { } comparable)
        {
            var slots = SlotsOf(comparable, ComparableName);
            interfaces.Add(new InterfaceDef(ComparableName, [.. slots.Select(f => f.Name)]) { Counted = true });
            functions.AddRange(slots);
        }
        // IComparer, the non-generic comparer: Compare(object, object), which the core's Comparer, Comparer<T> and StringComparer
        // implement, as .NET's do (TO-DO "Native C#: Array's Forms of System.Array"); counted, as the generic one is.
        if (used.Contains(NonGenericComparerName) && compilation.GetTypeByMetadataName(NonGenericComparerName) is { } nonGenericComparer)
        {
            var slots = SlotsOf(nonGenericComparer, NonGenericComparerName);
            interfaces.Add(new InterfaceDef(NonGenericComparerName, [.. slots.Select(f => f.Name)]) { Counted = true });
            functions.AddRange(slots);
        }
        var spanFormattable = used.Contains(SpanFormattableName);
        if (used.Contains(FormatProviderName) || used.Contains(FormattableName) || spanFormattable)
        {
            // IFormatProvider: no slots (HasSlot), only the identity of the providers passed around. IFormattable:
            // ToString(format, provider), which formatting calls with the format of a hole. ISpanFormattable: an
            // IFormattable without slots of its own, since its TryFormat takes .NET's span; the core's TryFormat over its
            // own span calls ToString (TO-DO "M6: Binder: The Primitive Types' Interfaces").
            interfaces.Add(new InterfaceDef(FormatProviderName, []));
            // Counted: the boxes of primitive types and enums implement them (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
            if (spanFormattable) interfaces.Add(new InterfaceDef(SpanFormattableName, []) { Bases = [new InterfaceType(FormattableName)], Counted = true });
            if ((used.Contains(FormattableName) || spanFormattable) && compilation.GetTypeByMetadataName(FormattableName)?.GetMembers("ToString").OfType<IMethodSymbol>().FirstOrDefault() is { } formatted)
            {
                var toFormat = new Function(CSharpFrontend.NameOf(formatted), FunctionKind.Virtual, FormattableName,
                    [new Parameter("this", new InterfaceType(FormattableName)), new Parameter("format", HType.String), new Parameter("formatProvider", new InterfaceType(FormatProviderName))],
                    HType.String, [], H.Block.Of()) { IsAbstract = true };
                interfaces.Add(new InterfaceDef(FormattableName, [toFormat.Name]) { Counted = true });
                functions.Add(toFormat);
            }
        }
        // IUtf8SpanFormattable: its TryFormat into UTF-8 bytes, a slot that every number implements natively, the core's
        // members by the usual convention (Utf8Numbers.cs) and BigInteger itself; counted, as the boxes of the numbers implement
        // it, and a base of INumberBase<T>, so a generic math interface brings it (TO-DO "Native C#: The UTF-8 Interfaces").
        if (used.Contains(Utf8SpanFormattableName) && compilation.GetTypeByMetadataName(Utf8SpanFormattableName) is { } utf8Formattable)
        {
            var slots = SlotsOf(utf8Formattable, Utf8SpanFormattableName);
            interfaces.Add(new InterfaceDef(Utf8SpanFormattableName, [.. slots.Select(f => f.Name)]) { Counted = true });
            functions.AddRange(slots);
        }
        var arrayInterfaces = ImmutableArray.CreateBuilder<ArrayInterface>();
        // ICloneable: Clone(), which arrays implement with the core's ArrayCollection.CloneObject<T>, a rectangular array's object, strings
        // (StringMembers.Clone) and the classes that list it, as .NET's do (TO-DO "Native C#: Arrays' Last Gaps"); counted, as arrays and
        // strings may be behind it.
        if (used.Contains(CloneableName) && compilation.GetTypeByMetadataName(CloneableName) is { } cloneable)
        {
            var slots = SlotsOf(cloneable, CloneableName);
            interfaces.Add(new InterfaceDef(CloneableName, [.. slots.Select(f => f.Name)]) { Counted = true });
            functions.AddRange(slots);
            if (compilation.GetTypeByMetadataName("NativeCore.ArrayCollection")?.GetMembers("CloneObject").OfType<IMethodSymbol>().FirstOrDefault() is { } arrayClone)
                arrayInterfaces.Add(new ArrayInterface(CloneableName, [new Implementation(slots[0].Name, CSharpFrontend.NameOf(arrayClone))]));
        }
        // The dictionary interfaces, both once one is used, and with them the collection interfaces they extend.
        var dictionaries = Dictionaries.Select(compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>().ToList();
        var dictionariesUsed = dictionaries.Any(d => used.Contains(d.ToDisplayString(CSharpFrontend.Names)));
        if (dictionariesUsed)
            foreach (var d in dictionaries)
            {
                var name = d.ToDisplayString(CSharpFrontend.Names);
                var slots = SlotsOf(d, name);
                // Counted, as the collection interfaces they extend: a struct converted to one is a box (TO-DO "M6: Binder: the Platform's Stages").
                interfaces.Add(new InterfaceDef(name, [.. slots.Select(f => f.Name)])
                {
                    TypeParameters = [.. d.TypeParameters.Select(ParameterOf)],
                    Bases = [.. d.Interfaces.Where(Defines).Select(b => (InterfaceType)TypeOf(b))],
                    Counted = true,
                });
                functions.AddRange(slots);
            }
        if ((dictionariesUsed || compilation.GetTypeByMetadataName(KeyValuePairMetadata) is { } pairType && used.Contains(pairType.ToDisplayString(CSharpFrontend.Names))))
        {
            var (pair, pairFunctions) = KeyValuePair(compilation);
            structs.Add(pair);
            functions.AddRange(pairFunctions);
        }
        // ISet<T> and IReadOnlySet<T>, each once used, with the collection interfaces they extend; their slots are their
        // own members.
        var setUsed = false;
        foreach (var metadata in new[] { SetMetadata, ReadOnlySetMetadata })
        {
            if (compilation.GetTypeByMetadataName(metadata) is not { } set || !used.Contains(set.ToDisplayString(CSharpFrontend.Names))) continue;
            setUsed = true;
            var name = set.ToDisplayString(CSharpFrontend.Names);
            var slots = SlotsOf(set, name);
            interfaces.Add(new InterfaceDef(name, [.. slots.Select(f => f.Name)])
            {
                TypeParameters = [.. set.TypeParameters.Select(ParameterOf)],
                Bases = [.. set.Interfaces.Where(Defines).Select(b => (InterfaceType)TypeOf(b))],
                Counted = true,
            });
            functions.AddRange(slots);
        }
        var collections = dictionariesUsed || setUsed || Collections.Any(c => used.Contains(c.Name));
        var ordered = compilation.GetTypeByMetadataName(OrderedEnumerableMetadata) is { } orderedType && used.Contains(orderedType.ToDisplayString(CSharpFrontend.Names)) ? orderedType : null;
        if (ordered is not null)
        {
            // IOrderedEnumerable<T>: an IEnumerable<T>, counted as that is; its one member, CreateOrderedEnumerable, is a
            // generic method, which has no slot (HasSlot).
            var element = ordered.TypeParameters[0].Name;
            interfaces.Add(new InterfaceDef(ordered.ToDisplayString(CSharpFrontend.Names), [])
                { TypeParameters = [ParameterOf(ordered.TypeParameters[0])], Counted = true, Bases = [new InterfaceType(EnumerableName) { TypeArguments = [new TypeParameterType(element)] }] });
        }
        var lookup = compilation.GetTypeByMetadataName(LookupMetadata) is { } lookupType && used.Contains(lookupType.ToDisplayString(CSharpFrontend.Names)) ? lookupType : null;
        var grouping = compilation.GetTypeByMetadataName(GroupingMetadata) is { } groupingType && (lookup is not null || used.Contains(groupingType.ToDisplayString(CSharpFrontend.Names)))
            ? groupingType : null;
        if (grouping is not null)
        {
            // IGrouping<TKey, TElement> (TO-DO "M6: Binder: LINQ's GroupBy"): an IEnumerable<TElement>, counted as that
            // is, whose one member, Key, is its slot; both type parameters out, as in .NET.
            var name = grouping.ToDisplayString(CSharpFrontend.Names);
            var slots = SlotsOf(grouping, name);
            interfaces.Add(new InterfaceDef(name, [.. slots.Select(f => f.Name)])
            {
                TypeParameters = [.. grouping.TypeParameters.Select(ParameterOf)],
                Counted = true,
                Bases = [new InterfaceType(EnumerableName) { TypeArguments = [new TypeParameterType(grouping.TypeParameters[1].Name)] }],
            });
            functions.AddRange(slots);
        }
        if (lookup is not null)
        {
            // ILookup<TKey, TElement> (TO-DO "Native C#: LINQ's Other Operators"): an IEnumerable<IGrouping<TKey, TElement>>,
            // counted as that is, whose members, Count, the indexer and Contains, are its slots.
            var name = lookup.ToDisplayString(CSharpFrontend.Names);
            var slots = SlotsOf(lookup, name);
            interfaces.Add(new InterfaceDef(name, [.. slots.Select(f => f.Name)])
            {
                TypeParameters = [.. lookup.TypeParameters.Select(ParameterOf)],
                Counted = true,
                Bases = [.. lookup.Interfaces.Where(Defines).Select(b => (InterfaceType)TypeOf(b))],
            });
            functions.AddRange(slots);
        }
        var nonGenericCollections = NonGenericCollections.Select(compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>().ToList();
        var nonGenericCollectionsUsed = nonGenericCollections.Any(c => used.Contains(c.ToDisplayString(CSharpFrontend.Names)));
        if (used.Contains(EnumerableName) || used.Contains(EnumeratorName) || collections || ordered is not null || grouping is not null
            || used.Contains(NonGenericEnumerableName) || used.Contains(NonGenericEnumeratorName) || nonGenericCollectionsUsed)
        {
            // IEnumerable and IEnumerator, as in .NET over objects (TO-DO "M6: Binder: Non-Generic Interfaces"): their own members as slots, the
            // bases of the generic ones, which arrays implement with the core's ArrayEnumerable.GetNonGenericEnumerator<T>;
            // counted, as the generic ones are.
            foreach (var (special, name) in new[] { (SpecialType.System_Collections_IEnumerator, NonGenericEnumeratorName), (SpecialType.System_Collections_IEnumerable, NonGenericEnumerableName) })
            {
                var nonGenericSlots = SlotsOf(compilation.GetSpecialType(special), name);
                interfaces.Add(new InterfaceDef(name, [.. nonGenericSlots.Select(f => f.Name)]) { Counted = true });
                functions.AddRange(nonGenericSlots);
                if (special == SpecialType.System_Collections_IEnumerable
                    && compilation.GetTypeByMetadataName("NativeCore.ArrayEnumerable")?.GetMembers("GetNonGenericEnumerator").OfType<IMethodSymbol>().FirstOrDefault() is { } nonGenericArrays)
                    arrayInterfaces.Add(new ArrayInterface(name, [new Implementation(nonGenericSlots[0].Name, CSharpFrontend.NameOf(nonGenericArrays))]));
            }
            // IEnumerator<T>: Current and the members of its bases that foreach calls, flattened into it under its name
            // (CSharpFrontend's SlotName). IEnumerable<T>: GetEnumerator, which arrays implement with the core's
            // ArrayEnumerable.GetEnumerator<T>; its references are counted, since they may hold arrays.
            HType t = new TypeParameterType("T");
            var enumerator = new InterfaceType(EnumeratorName) { TypeArguments = [t] };
            var enumerable = new InterfaceType(EnumerableName) { TypeArguments = [t] };
            Function Slot(string owner, HType self, string name, HType result) =>
                new(owner + "." + name + "()", FunctionKind.Virtual, owner, [new Parameter("this", self)], result, [], H.Block.Of()) { IsAbstract = true };
            var slots = new[] { Slot(EnumeratorName, enumerator, "get_Current", t), Slot(EnumeratorName, enumerator, "MoveNext", HType.Bool), Slot(EnumeratorName, enumerator, "Dispose", HType.Void) };
            // Counted: a struct enumerator converted to it is a box (TO-DO "M3: Structs in Interface References").
            interfaces.Add(new InterfaceDef(EnumeratorName, [.. slots.Select(f => f.Name)])
            {
                TypeParameters = [ParameterOf(compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerator_T).TypeParameters[0])],
                Counted = true,
                Bases = [new InterfaceType(NonGenericEnumeratorName)],
            });
            functions.AddRange(slots);
            var getEnumerator = Slot(EnumerableName, enumerable, "GetEnumerator", enumerator);
            interfaces.Add(new InterfaceDef(EnumerableName, [getEnumerator.Name])
            {
                TypeParameters = [ParameterOf(compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T).TypeParameters[0])],
                Counted = true,
                Bases = [new InterfaceType(NonGenericEnumerableName)],
            });
            functions.Add(getEnumerator);
            if (compilation.GetTypeByMetadataName("NativeCore.ArrayEnumerable")?.GetMembers("GetEnumerator").OfType<IMethodSymbol>().FirstOrDefault() is { } arrays)
                arrayInterfaces.Add(new ArrayInterface(EnumerableName, [new Implementation(getEnumerator.Name, CSharpFrontend.NameOf(arrays))]));
        }
        if (nonGenericCollectionsUsed)
        {
            // ICollection, IList, IDictionary and IDictionaryEnumerator: their own members as slots, over objects, with the
            // non-generic bases they extend; counted, as the bases are. Arrays implement ICollection and IList with the
            // core's ArrayCollection, as .NET's arrays do (TO-DO "M6: Non-Generic Collections in the Core").
            var arrayFunctions = compilation.GetTypeByMetadataName("NativeCore.ArrayCollection");
            foreach (var c in nonGenericCollections)
            {
                var name = c.ToDisplayString(CSharpFrontend.Names);
                var slots = SlotsOf(c, name);
                interfaces.Add(new InterfaceDef(name, [.. slots.Select(f => f.Name)]) { Counted = true, Bases = [.. c.Interfaces.Where(Defines).Select(b => (InterfaceType)TypeOf(b))] });
                functions.AddRange(slots);
                var members = c.GetMembers().OfType<IMethodSymbol>().Where(m => !m.IsStatic).ToList();
                if (arrayFunctions is not null && members.All(m => ArrayCollectionFunction(name, m.Name) is not null))
                    arrayInterfaces.Add(new ArrayInterface(name, [.. members.Select(m =>
                        new Implementation(CSharpFrontend.NameOf(m), CSharpFrontend.NameOf(arrayFunctions.GetMembers(ArrayCollectionFunction(name, m.Name)!).OfType<IMethodSymbol>().Single())))]));
            }
        }
        if (collections)
        {
            // The collection interfaces, all of them once one is used, as each extends another: their slots are their
            // own members (properties as their accessors), and arrays implement them with the core's ArrayCollection.
            // Their references are counted, since they may hold arrays.
            HType t = new TypeParameterType("T");
            var arrayCollection = compilation.GetTypeByMetadataName("NativeCore.ArrayCollection");
            foreach (var (name, special, baseName) in Collections)
            {
                var members = compilation.GetSpecialType(special).GetMembers().OfType<IMethodSymbol>().Where(m => !m.IsStatic).ToList();
                var slots = SlotsOf(compilation.GetSpecialType(special), name);
                interfaces.Add(new InterfaceDef(name, [.. slots.Select(f => f.Name)])
                    { TypeParameters = [ParameterOf(compilation.GetSpecialType(special).TypeParameters[0])], Counted = true, Bases = [new InterfaceType(baseName) { TypeArguments = [t] }] });
                functions.AddRange(slots);
                // Each member's function among the core's: an accessor's by its property's name (get_Count is Count).
                string CoreName(string member) => member switch { "get_Item" => "Item", "set_Item" => "SetItem", _ => member.StartsWith("get_", StringComparison.Ordinal) ? member[4..] : member };
                if (arrayCollection is not null)
                    arrayInterfaces.Add(new ArrayInterface(name, [.. members.Select(m =>
                        new Implementation(CSharpFrontend.NameOf(m), CSharpFrontend.NameOf(arrayCollection.GetMembers(CoreName(m.Name)).OfType<IMethodSymbol>().Single())))]));
            }
        }
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("ResourceString").OfType<IMethodSymbol>().FirstOrDefault() is { } resourceString)
            functions.Add(ResourceStrings(resourceString, resources));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("AssemblyAttributes").OfType<IMethodSymbol>().FirstOrDefault() is { } assemblyAttributes)
            functions.Add(AssemblyAttributes(assemblyAttributes, compilation, program));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("EnumUnderlying").OfType<IMethodSymbol>().FirstOrDefault() is { } enumUnderlying)
            functions.Add(EnumUnderlying(enumUnderlying, compilation, used, own));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("EnumBits").OfType<IMethodSymbol>().FirstOrDefault() is { } enumBits)
            functions.Add(EnumBits(enumBits, compilation, used, own));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("TypeParameterNames").OfType<IMethodSymbol>().FirstOrDefault() is { } typeParameterNames)
            functions.Add(TypeParameterNames(typeParameterNames, compilation, [.. structs.Select(s => (s.RuntimeName ?? RuntimeNames.Default(s.Name), s.TypeParameters)),
                .. interfaces.Select(i => (i.RuntimeName ?? RuntimeNames.Default(i.Name), i.TypeParameters))], own));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("AssemblyOf").OfType<IMethodSymbol>().FirstOrDefault() is { } assemblyOf)
            functions.Add(AssemblyOf(assemblyOf, compilation, own, program));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("ArrayTypeNamed").OfType<IMethodSymbol>().FirstOrDefault() is { } arrayTypeNamed)
            functions.Add(ArrayTypeNamed(arrayTypeNamed));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("CreateInstance").OfType<IMethodSymbol>().FirstOrDefault() is { } createInstance)
            functions.Add(CreateInstance(createInstance, compilation, own));
        if (compilation.GetTypeByMetadataName("NativeCore.Intrinsics")?.GetMembers("TypeKind").OfType<IMethodSymbol>().FirstOrDefault() is { } typeKind)
            functions.Add(TypeKinds(typeKind, compilation, own, [.. structs.Select(s => s.RuntimeName ?? RuntimeNames.Default(s.Name))],
                [.. interfaces.Select(i => i.RuntimeName ?? RuntimeNames.Default(i.Name))]));
        // The generic math interfaces (TO-DO "Native C#: Generic Math"): without slots but IBinaryInteger<T>'s and IFloatingPoint<T>'s (HasSlots),
        // counted as the boxes of the primitive types that implement them are; each static member the core defines, a static
        // function without a body.
        var statics = new Dictionary<string, List<IMethodSymbol>>(StringComparer.Ordinal);
        foreach (var m in math)
        {
            var name = m.ToDisplayString(CSharpFrontend.Names);
            var slots = HasSlots(m) ? SlotsOf(m, name) : [];
            functions.AddRange(slots);
            interfaces.Add(new InterfaceDef(name, [.. slots.Select(s => s.Name)])
            {
                TypeParameters = [.. m.TypeParameters.Select(ParameterOf)],
                Bases = [.. m.Interfaces.Where(Defines).Select(b => (InterfaceType)TypeOf(b))],
                Counted = true,
            });
            statics[name] = [.. m.GetMembers().OfType<IMethodSymbol>().Where(DefinesStatic)];
            foreach (var member in statics[name])
                functions.Add(new Function(CSharpFrontend.NameOf(member), FunctionKind.Static, name,
                    [.. member.Parameters.Select(p => new Parameter(p.Name, TypeOf(p.Type)) { ByRef = p.RefKind != RefKind.None })], TypeOf(member.ReturnType), [], H.Block.Of())
                    { IsAbstract = true, TypeParameters = [.. member.TypeParameters.Select(ParameterOf)] });
        }
        // The enums' boxes implement IComparable, IFormattable and ISpanFormattable where the module defines them (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
        var valueInterfaces = ValueInterfaces(interfaces, statics, compilation).ToList();
        foreach (var e in formattedEnums)
        {
            var enumType = new EnumType(Lowering.RuntimeName(e), (PrimitiveType)ValueTypeOf(e.EnumUnderlyingType!)!);
            foreach (var (implemented, implementation, function) in EnumInterfaceFunctions(e, interfaces, functions, compilation).ToList())
            {
                functions.Add(function);
                valueInterfaces.Add(new ValueInterface(enumType, new InterfaceType(implemented), [implementation]));
            }
            if (interfaces.Any(i => i.Name == SpanFormattableName) && valueInterfaces.Any(v => v.Type == enumType && v.Interface.Name == FormattableName))
                valueInterfaces.Add(new ValueInterface(enumType, new InterfaceType(SpanFormattableName), []));
            if (EnumValueFunctions(e, compilation) is var (enumValue, enumValueFunctions))
            {
                functions.AddRange(enumValueFunctions);
                valueInterfaces.Add(enumValue);
            }
        }
        return (classes.ToImmutable(), structs.ToImmutable(), interfaces.ToImmutable(), functions.ToImmutable(), valueMethods.ToImmutable(), arrayInterfaces.ToImmutable(),
            [.. valueInterfaces]);
    }

    /// <summary>
    /// Whether an enum's boxes implement a .NET interface natively: IComparable, IFormattable and ISpanFormattable, as
    /// .NET's Enum does (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
    /// </summary>
    public static bool EnumImplements(INamedTypeSymbol i) => i.OriginalDefinition.ToDisplayString() is ComparableName or FormattableName or SpanFormattableName;

    /// <summary>
    /// Whether a string implements a .NET interface natively (TO-DO "Native C#: Interfaces of Strings and Enum Boxes"): IEnumerable&lt;char&gt; and IEnumerable by the
    /// core's enumerator over the string (StringChars), and an interface constructed with string, or none, whose every
    /// method the core's string member of its signature implements (IComparable&lt;string&gt;, IEquatable&lt;string&gt;, IComparable).
    /// </summary>
    public static bool StringImplements(INamedTypeSymbol i, Compilation compilation)
    {
        if (StringEnumeration(i, compilation) is not null) return true;
        var type = compilation.GetSpecialType(SpecialType.System_String);
        var members = compilation.GetTypeByMetadataName("NativeCore.StringMembers");
        return i.TypeArguments.All(a => SymbolEqualityComparer.Default.Equals(a, type))
            && i.GetMembers().OfType<IMethodSymbol>().Where(m => !m.IsStatic).All(m => ValueMember(members, type, m) is not null);
    }

    /// <summary>For IEnumerable&lt;char&gt; and IEnumerable: the core's function that enumerates a string's chars as the interface's GetEnumerator does.</summary>
    static IMethodSymbol? StringEnumeration(INamedTypeSymbol i, Compilation compilation)
    {
        var name = i.OriginalDefinition.SpecialType switch
        {
            SpecialType.System_Collections_Generic_IEnumerable_T when i.TypeArguments is [{ SpecialType: SpecialType.System_Char }] => "GetEnumerator",
            SpecialType.System_Collections_IEnumerable => "GetNonGenericEnumerator",
            _ => null,
        };
        return name is null ? null : compilation.GetTypeByMetadataName("NativeCore.StringChars")?.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault();
    }

    /// <summary>
    /// The core's member of a value type that implements an interface's method by the usual convention: an extension of
    /// the type of the method's name, parameters and result (NativeCore.Int32Members.CompareTo for IComparable&lt;int&gt;.CompareTo).
    /// </summary>
    static IMethodSymbol? ValueMember(INamedTypeSymbol? members, ITypeSymbol type, IMethodSymbol method) =>
        members?.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(c => c.IsExtensionMethod
            && c.Parameters.Length == method.Parameters.Length + 1 && SameValueType(c.Parameters[0].Type, type)
            && c.Parameters.Skip(1).Zip(method.Parameters).All(p => SameValueType(p.First.Type, p.Second.Type))
            && SameValueType(c.ReturnType, method.ReturnType));

    /// <summary>
    /// A type of the core's member where .NET's has it, or the core's stand-in for it (TO-DO "Native C#: Int128 and UInt128"),
    /// or the core's span of the same name and elements (IBinaryInteger&lt;T&gt;'s TryWriteBigEndian; TO-DO "Native C#: Generic Math Over Bytes").
    /// </summary>
    static bool SameValueType(ITypeSymbol core, ITypeSymbol dotnet) => SymbolEqualityComparer.Default.Equals(core, dotnet)
        || IsCore(core) && StandInStructName(dotnet) is { } standIn && core.OriginalDefinition.ToDisplayString() == standIn
        || core is INamedTypeSymbol { IsGenericType: true } c && dotnet is INamedTypeSymbol { IsGenericType: true } d && c.ToDisplayString() == d.ToDisplayString()
            && MetadataName(d) is "System.ReadOnlySpan`1" or "System.Span`1";

    /// <summary>
    /// The core's static member of a value type that implements a generic math interface's static member, as the type
    /// constructs it (TO-DO "Native C#: Generic Math"): a static method of `NativeCore.Static{T}Members` of the member's name
    /// (`op_Addition`, `get_Zero`), parameters and result; a generic member's by a method of as many type parameters, its
    /// own in their places (`CreateChecked&lt;TOther&gt;`; TO-DO "Native C#: Generic Math's Conversions").
    /// </summary>
    internal static IMethodSymbol? StaticValueMember(INamedTypeSymbol? members, IMethodSymbol member) =>
        members?.GetMembers(member.Name).OfType<IMethodSymbol>().FirstOrDefault(c => c.IsStatic && !c.IsExtensionMethod && !c.IsExtern
            && c.Arity == member.Arity && c.Parameters.Length == member.Parameters.Length
            && c.Parameters.Zip(member.Parameters).All(p => p.First.RefKind == p.Second.RefKind && SameStaticType(p.First.Type, p.Second.Type))
            && SameStaticType(c.ReturnType, member.ReturnType));

    /// <summary>The same type in two methods' signatures, a type parameter of each method the same by its position.</summary>
    static bool SameStaticType(ITypeSymbol a, ITypeSymbol b) =>
        a is ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method } x && b is ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method } y
            ? x.Ordinal == y.Ordinal
            // The core's span of its source and .NET's of the same name, in .NET's signatures, are one type natively.
            : SymbolEqualityComparer.Default.Equals(a, b) || a is INamedTypeSymbol { IsGenericType: true } && b is INamedTypeSymbol { IsGenericType: true }
                && a.ToDisplayString() == b.ToDisplayString() && MetadataName((INamedTypeSymbol)a) is "System.ReadOnlySpan`1" or "System.Span`1"
            // So are the core's ValueTuple and .NET's, whatever their elements' names (DivRem's; TO-DO "Native C#: DivRem in Generic Math").
            || a is INamedTypeSymbol { IsTupleType: true } ta && b is INamedTypeSymbol { IsTupleType: true } tb && ta.TypeArguments.Length == tb.TypeArguments.Length
                && ta.TypeArguments.Zip(tb.TypeArguments).All(p => SameStaticType(p.First, p.Second))
            // So is a core struct that stands in for a .NET struct and that struct (Int128; TO-DO "Native C#: Int128 and UInt128").
            || IsCore(a) && StandInStructName(b) is { } standIn && a.OriginalDefinition.ToDisplayString() == standIn;

    /// <summary>
    /// The generic math interfaces a module uses (TO-DO "Native C#: Generic Math"), by name, and their generic math bases, in
    /// the order of their names: each is defined here, with its static members.
    /// </summary>
    static List<INamedTypeSymbol> GenericMathUsed(IReadOnlySet<string> used, Compilation compilation)
    {
        var found = new Dictionary<string, INamedTypeSymbol>(StringComparer.Ordinal);
        if (compilation.GetTypeByMetadataName("System.Numerics.INumber`1") is not { } number) return [];
        var candidates = number.ContainingNamespace.GetTypeMembers().ToList();
        if (compilation.GetTypeByMetadataName("System.IParsable`1") is { } parsable) candidates.Add(parsable);
        if (compilation.GetTypeByMetadataName("System.ISpanParsable`1") is { } spanParsable) candidates.Add(spanParsable);
        if (compilation.GetTypeByMetadataName("System.IUtf8SpanParsable`1") is { } utf8Parsable) candidates.Add(utf8Parsable);
        foreach (var i in candidates.Where(IsGenericMath))
            if (used.Contains(i.ToDisplayString(CSharpFrontend.Names)))
                foreach (var m in (IEnumerable<INamedTypeSymbol>)[i, .. i.AllInterfaces.Select(b => b.OriginalDefinition).Where(IsGenericMath)])
                    found.TryAdd(m.ToDisplayString(CSharpFrontend.Names), m);
        return [.. found.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => f.Value)];
    }

    /// <summary>The value types whose .NET interfaces the core implements natively, with their HNIR types; decimal is the core's struct.</summary>
    static readonly (SpecialType Type, HType Value)[] InterfaceValueTypes =
    [
        (SpecialType.System_Boolean, HType.Bool), (SpecialType.System_Char, HType.Char), (SpecialType.System_SByte, HType.I8), (SpecialType.System_Byte, HType.U8),
        (SpecialType.System_Int16, HType.I16), (SpecialType.System_UInt16, HType.U16), (SpecialType.System_Int32, HType.I32), (SpecialType.System_UInt32, HType.U32),
        (SpecialType.System_Int64, HType.I64), (SpecialType.System_UInt64, HType.U64), (SpecialType.System_Single, HType.F32), (SpecialType.System_Double, HType.F64),
        (SpecialType.System_IntPtr, new PrimitiveType(PrimitiveKind.NInt)), (SpecialType.System_UIntPtr, new PrimitiveType(PrimitiveKind.NUInt)),
        (SpecialType.System_Decimal, new StructType(DecimalName)),
        // A string implements those whose type arguments are string, and IEnumerable<char> (TO-DO "Native C#: Interfaces of Strings and Enum Boxes").
        (SpecialType.System_String, HType.String),
    ];

    /// <summary>The .NET structs whose interfaces the core implements natively through its stand-ins, by metadata name (TO-DO "Native C#: Int128 and UInt128", "Native C#: Half").</summary>
    static readonly (string Metadata, HType Value)[] InterfaceStandIns =
        [("System.Int128", new StructType("NativeCore.NativeInt128")), ("System.UInt128", new StructType("NativeCore.NativeUInt128")), ("System.Half", new StructType("NativeCore.NativeHalf"))];

    /// <summary>The value types of InterfaceValueTypes and InterfaceStandIns, as the compilation has them.</summary>
    static IEnumerable<(INamedTypeSymbol Type, HType Value)> InterfaceTypes(Compilation compilation)
    {
        foreach (var (special, value) in InterfaceValueTypes) yield return (compilation.GetSpecialType(special), value);
        foreach (var (metadata, value) in InterfaceStandIns)
            if (compilation.GetTypeByMetadataName(metadata) is { } type) yield return (type, value);
    }

    /// <summary>
    /// For each value type, the interfaces the module defines that .NET's type implements with itself as their type
    /// arguments (int's IComparable&lt;int&gt;, IEquatable&lt;int&gt;, IFormattable and ISpanFormattable), each of their methods
    /// by the core's member of the type, by the usual convention (NativeCore.Int32Members.CompareTo for
    /// IComparable&lt;int&gt;.CompareTo; TO-DO "M6: Binder: The Primitive Types' Interfaces"). A type for which the core
    /// lacks one does not implement the interface natively, nor those that extend it (a double has no IFormattable, so no
    /// ISpanFormattable).
    /// </summary>
    static IEnumerable<ValueInterface> ValueInterfaces(IReadOnlyCollection<InterfaceDef> interfaces, IReadOnlyDictionary<string, List<IMethodSymbol>> statics, Compilation compilation)
    {
        foreach (var (type, value) in InterfaceTypes(compilation))
        {
            var members = compilation.GetTypeByMetadataName("NativeCore." + type.MetadataName + "Members");
            var staticMembers = compilation.GetTypeByMetadataName("NativeCore.Static" + type.MetadataName + "Members");
            var implemented = new List<ValueInterface>();
            // A generic math interface may take other value types too (IComparisonOperators<int, int, bool>).
            foreach (var constructed in type.AllInterfaces.Where(i => i.TypeArguments.All(a => SymbolEqualityComparer.Default.Equals(a, type))
                || value is StringType && StringEnumeration(i, compilation) is not null
                || IsGenericMath(i) && i.TypeArguments.All(a => SymbolEqualityComparer.Default.Equals(a, type) || ValueTypeOf(a) is not null)))
            {
                var name = constructed.OriginalDefinition.ToDisplayString(CSharpFrontend.Names);
                if (interfaces.FirstOrDefault(i => i.Name == name) is not { } definition) continue;
                var implementations = new List<Implementation>();
                foreach (var slot in definition.Methods)
                {
                    // The interface's method as the type constructs it, whose parameters then have the type's types; a
                    // string's chars by the core's enumerator over it.
                    var method = constructed.GetMembers().OfType<IMethodSymbol>().FirstOrDefault(m => CSharpFrontend.NameOf(m.OriginalDefinition) == slot);
                    var own = method is null ? null : value is StringType && StringEnumeration(constructed, compilation) is { } enumeration ? enumeration : ValueMember(members, type, method);
                    if (own is null) break;
                    implementations.Add(new Implementation(slot, CSharpFrontend.NameOf(own)));
                }
                if (implementations.Count != definition.Methods.Length) continue;
                // A generic math interface's static members, each by the core's static member of its name and signature
                // (GenericMath.cs); one the core lacks is left out, and a call of it on the type refused by the specialization pass.
                foreach (var member in statics.GetValueOrDefault(name) ?? [])
                    if (constructed.GetMembers(member.Name).OfType<IMethodSymbol>().FirstOrDefault(c => SymbolEqualityComparer.Default.Equals(c.OriginalDefinition, member)) is { } own
                        && StaticValueMember(staticMembers, own) is { } function)
                        implementations.Add(new Implementation(CSharpFrontend.NameOf(member), CSharpFrontend.NameOf(function)));
                implemented.Add(new ValueInterface(value, new InterfaceType(name) { TypeArguments = [.. constructed.TypeArguments.Select(a => SymbolEqualityComparer.Default.Equals(a, type) ? value : ValueTypeOf(a)!)] }, [.. implementations]));
            }
            // An interface whose bases the type does not implement natively is not implemented either.
            foreach (var v in implemented)
                if (interfaces.First(i => i.Name == v.Interface.Name).Bases.All(b => implemented.Any(o => o.Interface.Name == b.Name))) yield return v;
        }
    }
}
