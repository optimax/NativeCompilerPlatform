# UnicodeData

Writes the native core's Unicode tables, `runtime\NativeCore\NativeCore\UnicodeData.cs`, from the CLR's own answers (TO-DO "M3: Unicode Data"), so that native programs and the CLR agree by construction:

```bash
dotnet run -c Release --project tools/UnicodeData
```

Run it again when the .NET the checks compare with moves to another Unicode version, and commit the file it writes.

## The tables

String constants of fixed-width hexadecimal records, which `NativeCore.Unicode` searches by halving: a constant is an immortal literal, so no program allocates for the tables and none keeps them alive.

- **Categories:** the runs of code points of one `UnicodeCategory` over all of Unicode (`CharUnicodeInfo.GetUnicodeCategory(int)`): 6 digits of a run's first code point, 2 of its category.
- **Lower and Upper:** the simple case mappings of code points: `char.ToLowerInvariant` and `char.ToUpperInvariant` of a char, `ToLowerInvariant` and `ToUpperInvariant` of a surrogate pair's string outside the BMP. Runs of code points mapped by one delta: 6 digits of the first, 6 of the last, 1 of the stride (1, or 2 where the ones between are left alone), 6 of the delta modulo 0x1000000. Every record of a table has the same width, which the tool checks.
- **Numeric and NumericValues** (TO-DO "Char Members"): the numeric values of code points (`CharUnicodeInfo.GetNumericValue`, `GetDigitValue` and `GetDecimalDigitValue` of a code point's string), as runs: 6 digits of the first code point, 6 of the last, 1 of the kind (0 a number, 1 a digit, 2 a decimal digit), 1 of the step (0, one value for the run, or 1, each code point one more than the one before, as digits are), 2 of the index of the first's value in `NumericValues`, whose records are 16 digits of a double's bits.

## What it checks first

It writes nothing if the CLR disagrees with what the core assumes:

- A char's category is its code point's, and a string's case is its chars' and pairs' cases.
- A char's numeric, digit and decimal digit values are its code point's, `char.GetNumericValue`'s too; a digit's value is its number, and a decimal digit's its digit; the distinct values fit a record's index.
- The `en` culture's `TextInfo`, which the parser uses for its case-insensitive comparisons, maps as the invariant culture does, except for the Turkish dotted and dotless i (U+0130's lower case, U+0131's upper case), which the invariant culture leaves alone and the parser maps itself.
- `StringComparer.OrdinalIgnoreCase` finds two chars equal exactly when their invariant upper cases are, except that it never folds a char outside ASCII to one inside it (U+017F, the long s, is not `S`); pairs outside the BMP are equal to their cases.
