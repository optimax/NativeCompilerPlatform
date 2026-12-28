// Formatting as Native C# has it (TO-DO "M3: String Formatting and Culture"): composite formatting for string.Format, the
// holes of interpolated strings, the integers' standard formats (G, D and X or x, with a minimum of digits) and custom formats
// (FloatingFormat.Custom; TO-DO "Native C#: Custom Numeric Formats"), with the provider's culture, the current culture's
// where none is given (TO-DO "Native C#: Cultures"; the cultures are Cultures.cs's). A format the core does not implement throws NotSupportedException rather than format
// otherwise than .NET.
#nullable enable

namespace NativeCore
{
    using System;
    static class Formatting
    {
        const string BadFormat = "Input string was not in a correct format.";

        /// <summary>Composite formatting: "{index[,alignment][:format]}" items among the text, "{{" and "}}" for braces.</summary>
        public static string Composite(string format, object?[] args) => Composite(null, format, args);

        /// <summary>Composite formatting with a provider, the current culture for none (TO-DO "Native C#: Cultures").</summary>
        public static string Composite(IFormatProvider? provider, string format, object?[] args)
        {
            if (format == null) throw new ArgumentNullException("format");
            // The builder is a class object of the core's, freed here, after a format's error too.
            var text = new System.Text.StringBuilder();
            try
            {
                Append(text, format, args, null, provider);
                return text.ToString();
            }
            finally
            {
                Object.Free(text);
            }
        }

        /// <summary>
        /// Composite formatting, with where each hole's text starts and ends in the result (MemoryExtensions' TryWrite writes
        /// it part by part; TO-DO "Native C#: Span Members of MemoryExtensions").
        /// </summary>
        public static string Composite(string format, object?[] args, System.Collections.Generic.List<int> ends)
        {
            var text = new System.Text.StringBuilder();
            try
            {
                Append(text, format, args, ends);
                return text.ToString();
            }
            finally
            {
                Object.Free(text);
            }
        }

        /// <summary>The arguments a composite format needs, one more than its largest index; FormatException where it is not one (CompositeFormat.Parse).</summary>
        public static int ArgumentCount(string format) => Append(null, format, null);

        /// <summary>
        /// The format's text with its holes filled into text, and where each hole starts and ends in it into ends; without
        /// arguments, only checked: the arguments it needs.
        /// </summary>
        static int Append(System.Text.StringBuilder? text, string format, object?[]? args, System.Collections.Generic.List<int>? ends = null, IFormatProvider? provider = null)
        {
            int needed = 0;
            int i = 0;
            while (i < format.Length)
            {
                char c = format[i];
                if (c == '}')
                {
                    if (i + 1 < format.Length && format[i + 1] == '}') { text?.Append('}'); i += 2; continue; }
                    throw new FormatException(BadFormat);
                }
                if (c != '{')
                {
                    text?.Append(c);
                    i++;
                    continue;
                }
                if (i + 1 < format.Length && format[i + 1] == '{') { text?.Append('{'); i += 2; continue; }
                i++;
                int index = Digits(format, ref i);
                int alignment = 0;
                Spaces(format, ref i);
                if (i < format.Length && format[i] == ',')
                {
                    i++;
                    Spaces(format, ref i);
                    bool left = i < format.Length && format[i] == '-';
                    if (left) i++;
                    int width = Digits(format, ref i);
                    alignment = left ? -width : width;
                    Spaces(format, ref i);
                }
                string? itemFormat = null;
                if (i < format.Length && format[i] == ':')
                {
                    int start = ++i;
                    while (i < format.Length && format[i] != '}') i++;
                    itemFormat = format.Substring(start, i - start);
                }
                if (i >= format.Length || format[i] != '}') throw new FormatException(BadFormat);
                i++;
                if (index >= needed) needed = index + 1;
                if (args == null) continue;
                if (index >= args.Length) throw new FormatException("Index (zero based) must be greater than or equal to zero and less than the size of the argument list.");
                ends?.Add(text!.Length);
                text!.Append(HoleIn(args[index], alignment, itemFormat, provider));
                ends?.Add(text.Length);
            }
            return needed;
        }

        static int Digits(string format, ref int i)
        {
            if (i >= format.Length || format[i] < '0' || format[i] > '9') throw new FormatException(BadFormat);
            int value = 0;
            while (i < format.Length && format[i] >= '0' && format[i] <= '9') value = value * 10 + (format[i++] - '0');
            return value;
        }

        static void Spaces(string format, ref int i)
        {
            while (i < format.Length && format[i] == ' ') i++;
        }

        /// <summary>
        /// A hole's text, as string.Format and interpolated strings write an argument: empty for null, an integer in its
        /// format, else the value's ToString; padded to the alignment's width, on the left when it is positive.
        /// </summary>
        public static string Hole(object? value, int alignment, string? format) => HoleIn(value, alignment, format, null);

        /// <summary>
        /// A hole's text with a provider, the current culture for none (TO-DO "Native C#: Cultures"): string.Format's and
        /// AppendFormat's, and the frontend's for the holes of string.Create(provider, $"...") and FormattableString.Invariant.
        /// A provider of the program's own is refused, since .NET would ask it for an ICustomFormatter (GetFormat).
        /// </summary>
        public static string HoleIn(object? value, int alignment, string? format, IFormatProvider? provider)
        {
            if (provider != null && provider is not NativeCultureInfo && provider is not NativeNumberFormatInfo && provider is not NativeDateTimeFormatInfo)
                throw NativeNumberFormatInfo.ProgramsProvider();
            var text = Text(value, format, provider);
            int width = alignment < 0 ? -alignment : alignment;
            if (text.Length >= width) return text;
            var padding = new string(' ', width - text.Length);
            return alignment < 0 ? text + padding : padding + text;
        }

        static string Text(object? value, string? format, IFormatProvider? provider)
        {
            if (value == null) return "";
            // A box's ToString would be the type's name: a double's and a float's are formatted here (TO-DO "M6: Binder: .NET
            // Members III"), and the integers', with the provider's number format (TO-DO "Native C#: Cultures").
            if (value is double d) return FloatingFormat.Format(d, format, NativeNumberFormatInfo.Of(provider));
            if (value is float f) return FloatingFormat.Format(f, format, NativeNumberFormatInfo.Of(provider));
            if (value is int i) return Number.Text(i, format, 32, provider);
            if (value is long l) return Number.Text(l, format, 64, provider);
            if (value is short s) return Number.Text(s, format, 16, provider);
            if (value is sbyte sb) return Number.Text(sb, format, 8, provider);
            if (value is uint ui) return Number.TextUnsigned(ui, format, provider);
            if (value is ulong ul) return Number.TextUnsigned(ul, format, provider);
            if (value is ushort us) return Number.TextUnsigned(us, format, provider);
            if (value is byte b) return Number.TextUnsigned(b, format, provider);
            if (value is DecimalValue m) return FloatingFormat.Decimal(m, format, NativeNumberFormatInfo.Of(provider));
            // A value that formats itself (a date, a time span; TO-DO "M6: Binder: DateTime Members"), with the format or the provider.
            if ((format != null && format.Length > 0 || provider != null) && value is IFormattable formattable) return formattable.ToString(format, provider);
            return value.ToString() ?? "";
        }
    }
}
