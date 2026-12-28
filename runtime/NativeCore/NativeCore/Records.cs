// What C# synthesizes for a record struct, as the frontend lowers it (TO-DO "M6: Binder: Record Structs"): its Equals
// compares each field by EqualityComparer<T>.Default, its GetHashCode combines theirs, and its ToString writes its name
// and its public fields and properties, as Roslyn's synthesized members do; the frontend calls these with each
// field's or property's type.
#nullable enable

namespace NativeCore
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    static class Records
    {
        /// <summary>Whether two values of a field are equal, as a record's Equals compares them.</summary>
        public static bool FieldEquals<T>(T left, T right) => EqualityComparer<T>.Default.Equals(left, right);

        /// <summary>A field's hash, as a record's GetHashCode combines them.</summary>
        public static int FieldHash<T>(T value) => EqualityComparer<T>.Default.GetHashCode(value!);

        /// <summary>The builder of a record's ToString, with its name and the brace written.</summary>
        public static StringBuilder Start(string name)
        {
            var builder = new StringBuilder();
            builder.Append(name);
            builder.Append(" { ");
            return builder;
        }

        /// <summary>One member of PrintMembers: its header ("A = ", or ", B = " after the first), then its value's text, nothing for null.</summary>
        public static void Member<T>(StringBuilder builder, string header, T value)
        {
            builder.Append(header);
            if (value != null) builder.Append(value.ToString());
        }

        /// <summary>A derived record's PrintMembers after its base record's: a comma where that wrote something (TO-DO "Self-Hosting: Record Classes").</summary>
        public static void Separator(StringBuilder builder, bool printed)
        {
            if (printed) builder.Append(", ");
        }

        /// <summary>The end of a record's ToString: a space if PrintMembers wrote something, the closing brace, the text; the builder freed.</summary>
        public static string End(StringBuilder builder, bool printed)
        {
            if (printed) builder.Append(' ');
            builder.Append('}');
            var text = builder.ToString();
            Object.Free(builder);
            return text;
        }
    }
}
