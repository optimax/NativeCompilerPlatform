// UnicodeData (TO-DO "M3: Unicode Data"): writes runtime\NativeCore\NativeCore\UnicodeData.cs, the tables behind the
// native core's CharUnicodeInfo and case mappings, from the CLR's own answers, so that native programs and the CLR
// agree by construction. Run it again when the .NET the checks compare with moves to another Unicode version.
//
// The tables are string constants of fixed-width hexadecimal records, which the core searches (NativeCore.Unicode):
// a constant is an immortal literal, so no program allocates for them and none keeps them alive.
// - Categories: the runs of code points of one UnicodeCategory, over all of Unicode: 6 digits of a run's first code
//   point, 2 of its category.
// - Lower and Upper: the simple case mappings of code points (char.ToLowerInvariant and char.ToUpperInvariant of a
//   char, ToLowerInvariant and ToUpperInvariant of a surrogate pair's string), as runs of code points mapped by one
//   delta: 6 digits of the first, 6 of the last, 1 of the stride (1, or 2 where the ones between are left alone), 6
//   of the delta modulo 0x1000000. Every record of a table has the same width, which the generator checks. A string's case is its chars' and pairs' cases, as the checks confirm.
// - Numeric (TO-DO "Char Members"): the numeric values of code points (CharUnicodeInfo.GetNumericValue, GetDigitValue and
//   GetDecimalDigitValue), as runs: 6 digits of the first code point, 6 of the last, 1 of the kind (0 a number, 1 a
//   digit, 2 a decimal digit), 1 of the step (0, every code point of the value, or 1, each one more than the one
//   before), 2 of the index of the first's value in NumericValues, whose records are 16 digits of a double's bits.
// Before writing, it checks that one mapping serves every use the core has: the parser's "en" TextInfo maps as the
// invariant culture does but for the Turkish dotted and dotless i (U+0130's lower case, U+0131's upper case), which
// the invariant culture leaves alone and the parser maps itself; StringComparer.OrdinalIgnoreCase finds two chars
// equal exactly when their invariant upper cases are, except that it never folds a char outside ASCII to one in it
// (U+017F, the long s, is not 'S'), which the core's comparer does as .NET's.
using System.Globalization;
using System.Text;

var root = FindRoot(AppContext.BaseDirectory);
var output = Path.Combine(root, "runtime", "NativeCore", "NativeCore", "UnicodeData.cs");
var failures = new List<string>();

var categories = new List<(int Start, int Category)>();
for (int cp = 0; cp <= 0x10FFFF; cp++)
{
    int category = (int)CharUnicodeInfo.GetUnicodeCategory(cp);
    if (categories.Count == 0 || categories[^1].Category != category) categories.Add((cp, category));
}
for (int c = 0; c <= 0xFFFF; c++)
    if (CharUnicodeInfo.GetUnicodeCategory((char)c) != CharUnicodeInfo.GetUnicodeCategory(c)) failures.Add($"U+{c:X4}: the char's category is not its code point's");

var lower = new int[0x110000];
var upper = new int[0x110000];
var en = new CultureInfo("en").TextInfo;
for (int c = 0; c <= 0x10FFFF; c++)
{
    lower[c] = upper[c] = c;
    if (c >= 0xD800 && c <= 0xDFFF) continue;
    var text = char.ConvertFromUtf32(c);
    if (c > 0xFFFF)
    {
        // A pair's mapping, which must be another pair (a string's case keeps its length).
        lower[c] = CodePoint(text.ToLowerInvariant(), c);
        upper[c] = CodePoint(text.ToUpperInvariant(), c);
        continue;
    }
    lower[c] = char.ToLowerInvariant((char)c);
    upper[c] = char.ToUpperInvariant((char)c);
    if (text.ToLowerInvariant() != ((char)lower[c]).ToString() || text.ToUpperInvariant() != ((char)upper[c]).ToString())
        failures.Add($"U+{c:X4}: the string's case is not the char's");
    if (en.ToLower((char)c) != lower[c] && c != 0x130) failures.Add($"U+{c:X4}: \"en\" lower case U+{(int)en.ToLower((char)c):X4}, invariant U+{lower[c]:X4}");
    if (en.ToUpper((char)c) != upper[c] && c != 0x131) failures.Add($"U+{c:X4}: \"en\" upper case U+{(int)en.ToUpper((char)c):X4}, invariant U+{upper[c]:X4}");
}

// OrdinalIgnoreCase: every char equal to its upper case, and chars that hash alike equal exactly when their upper
// cases are (chars that compare equal hash alike, so this covers every pair that is equal); outside ASCII, an upper
// case in ASCII does not count.
var ignoreCase = StringComparer.OrdinalIgnoreCase;
int Folded(int c) => c >= 0x80 && upper[c] < 0x80 ? c : upper[c];
var byHash = new Dictionary<int, List<int>>();
for (int c = 0; c <= 0xFFFF; c++)
{
    var text = ((char)c).ToString();
    if (!ignoreCase.Equals(text, ((char)Folded(c)).ToString())) failures.Add($"U+{c:X4}: OrdinalIgnoreCase does not find it equal to its upper case");
    int hash = ignoreCase.GetHashCode(text);
    if (!byHash.TryGetValue(hash, out var chars)) byHash[hash] = chars = [];
    chars.Add(c);
}
foreach (var chars in byHash.Values)
    for (int i = 0; i < chars.Count; i++)
        for (int j = i + 1; j < chars.Count; j++)
            if (ignoreCase.Equals(((char)chars[i]).ToString(), ((char)chars[j]).ToString()) != (Folded(chars[i]) == Folded(chars[j])))
                failures.Add($"U+{chars[i]:X4} and U+{chars[j]:X4}: OrdinalIgnoreCase disagrees with their upper cases");
// Outside the BMP, a pair equal to its upper and lower cases' pairs.
for (int c = 0x10000; c <= 0x10FFFF; c++)
    if (upper[c] != c || lower[c] != c)
        if (!ignoreCase.Equals(char.ConvertFromUtf32(c), char.ConvertFromUtf32(upper[c])) || !ignoreCase.Equals(char.ConvertFromUtf32(c), char.ConvertFromUtf32(lower[c])))
            failures.Add($"U+{c:X5}: OrdinalIgnoreCase does not find it equal to its cases");

// Numeric values: a digit's value is its number, a decimal digit's its digit, and a char's is its code point's.
var numeric = new List<(int First, int Last, int Kind, int Step, double Value)>();
for (int cp = 0; cp <= 0x10FFFF; cp++)
{
    if (cp >= 0xD800 && cp <= 0xDFFF) continue;
    var text = char.ConvertFromUtf32(cp);
    double value = CharUnicodeInfo.GetNumericValue(text, 0);
    int digit = CharUnicodeInfo.GetDigitValue(text, 0), decimalDigit = CharUnicodeInfo.GetDecimalDigitValue(text, 0);
    if (cp <= 0xFFFF && (CharUnicodeInfo.GetNumericValue((char)cp) != value || CharUnicodeInfo.GetDigitValue((char)cp) != digit
        || CharUnicodeInfo.GetDecimalDigitValue((char)cp) != decimalDigit || char.GetNumericValue((char)cp) != value))
        failures.Add($"U+{cp:X4}: the char's numeric value is not its code point's");
    if (digit != -1 && digit != value || decimalDigit != -1 && decimalDigit != digit) failures.Add($"U+{cp:X4}: a digit's value is not its number");
    if (value == -1) continue;
    int kind = decimalDigit != -1 ? 2 : digit != -1 ? 1 : 0;
    if (numeric.Count > 0 && numeric[^1] is var last && last.Last == cp - 1 && last.Kind == kind)
    {
        // A run of one becomes a run of steps where the value is one more; a run goes on with its step.
        if (last.Step == 0 && last.First == last.Last && value == last.Value + 1) { numeric[^1] = (last.First, cp, kind, 1, last.Value); continue; }
        if (last.Step == 1 ? value == last.Value + (cp - last.First) : value == last.Value) { numeric[^1] = (last.First, cp, kind, last.Step, last.Value); continue; }
    }
    numeric.Add((cp, cp, kind, 0, value));
}
var values = numeric.Select(r => r.Value).Distinct().ToList();
if (values.Count > 0xFF) failures.Add($"{values.Count} numeric values, more than a record's index holds");

if (failures.Count > 0)
{
    foreach (var f in failures.Take(40)) Console.Error.WriteLine(f);
    Console.Error.WriteLine($"FAIL: {failures.Count} disagreements; {output} not written");
    return 1;
}

var categoryRecords = categories.Select(r => $"{r.Start:X6}{r.Category:X2}").ToList();
var lowerRecords = Runs(lower).Select(Record).ToList();
var upperRecords = Runs(upper).Select(Record).ToList();
var numericRecords = numeric.Select(r => $"{r.First:X6}{r.Last:X6}{r.Kind:X1}{r.Step:X1}{values.IndexOf(r.Value):X2}").ToList();
var valueRecords = values.Select(v => $"{BitConverter.DoubleToInt64Bits(v):X16}").ToList();
if (categoryRecords.Any(r => r.Length != 8) || lowerRecords.Concat(upperRecords).Any(r => r.Length != 19) || numericRecords.Any(r => r.Length != 16)
    || valueRecords.Any(r => r.Length != 16))
    throw new InvalidOperationException("a record of another width");
var source = new StringBuilder();
source.Append($$"""
    // <auto-generated> by tools\UnicodeData from the CLR's CharUnicodeInfo, ToLowerInvariant and ToUpperInvariant
    // (.NET {{Environment.Version}}): do not edit. The records are described there; NativeCore.Unicode
    // searches them.
    namespace NativeCore
    {
        static class UnicodeData
        {
            /// <summary>The runs of code points of one category: 6 hex digits of the first, 2 of its UnicodeCategory ({{categoryRecords.Count}} runs).</summary>
            internal const string Categories =

    """);
Lines(categoryRecords, 10);
source.Append($$"""

            /// <summary>The simple lower case mappings: 6 hex digits of the first code point, 6 of the last, 1 of the stride, 6 of the delta ({{lowerRecords.Count}} runs).</summary>
            internal const string Lower =

    """);
Lines(lowerRecords, 4);
source.Append($$"""

            /// <summary>The simple upper case mappings of chars, as Lower's ({{upperRecords.Count}} runs).</summary>
            internal const string Upper =

    """);
Lines(upperRecords, 4);
source.Append($$"""

            /// <summary>The numeric values of code points: 6 hex digits of the first, 6 of the last, 1 of the kind, 1 of the step, 2 of the value's index ({{numericRecords.Count}} runs).</summary>
            internal const string Numeric =

    """);
Lines(numericRecords, 5);
source.Append($$"""

            /// <summary>The numeric values the runs index: 16 hex digits of a double's bits ({{valueRecords.Count}} values).</summary>
            internal const string NumericValues =

    """);
Lines(valueRecords, 5);
source.Append("""

        }
    }

    """);
File.WriteAllText(output, source.ToString().Replace("\r\n", "\n"));
Console.WriteLine($"wrote {output}: {categoryRecords.Count} category runs, {lowerRecords.Count} lower case runs, {upperRecords.Count} upper case runs, {numericRecords.Count} numeric runs of {valueRecords.Count} values");
return 0;

// The records, so many to a line, as one constant: the compiler folds the concatenation.
void Lines(List<string> records, int perLine)
{
    for (int i = 0; i < records.Count; i += perLine)
    {
        source.Append("            \"").Append(string.Concat(records.Skip(i).Take(perLine))).Append('"');
        source.Append(i + perLine < records.Count ? " +\n" : ";");
    }
}

static string Record((int First, int Last, int Stride, int Delta) run) => $"{run.First:X6}{run.Last:X6}{run.Stride:X1}{run.Delta & 0xFFFFFF:X6}";

// The code point of a string of one pair; the code point itself, with a failure, otherwise.
int CodePoint(string text, int of)
{
    if (text.Length == 2 && char.IsSurrogatePair(text[0], text[1])) return char.ConvertToUtf32(text, 0);
    failures.Add($"U+{of:X5}: its case is not one code point outside the BMP");
    return of;
}

// The mapped chars as runs of one delta: consecutive chars, or every other char where the ones between map to
// themselves, so that the runs do not overlap and a search by first char finds the only one that can hold a char.
static List<(int First, int Last, int Stride, int Delta)> Runs(int[] map)
{
    var runs = new List<(int, int, int, int)>();
    int c = 0;
    while (c < map.Length)
    {
        if (map[c] == c) { c++; continue; }
        int delta = map[c] - c, last = c;
        while (last + 1 < map.Length && map[last + 1] - (last + 1) == delta) last++;
        if (last > c)
        {
            runs.Add((c, last, 1, delta));
            c = last + 1;
            continue;
        }
        while (last + 2 < map.Length && map[last + 1] == last + 1 && map[last + 2] - (last + 2) == delta) last += 2;
        runs.Add((c, last, last > c ? 2 : 1, delta));
        c = last + 1;
    }
    return runs;
}

static string FindRoot(string start)
{
    for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "DevTools.slnx"))) return dir.FullName;
    throw new DirectoryNotFoundException("DevTools.slnx not found above " + start);
}
