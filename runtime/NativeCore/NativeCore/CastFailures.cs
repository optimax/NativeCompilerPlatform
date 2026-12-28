// A reference cast that fails (TO-DO "Native C#: A Failed Interface Cast's Message"): the platform calls Failed where a cast
// of an object to a class, an interface, a string or an array fails (Module.Failures' Detailed for InvalidCast, which the
// frontend names), and it throws .NET's InvalidCastException, whose message names the object's runtime type and the type it
// was cast to as the CLR's does: a nested type by its own name only, without its namespace and the types it is nested in
// (Nested, Inner[System.String], Sub[][]), measured on .NET 10; a type argument keeps its whole name (List`1[Outer+Nested]).
#nullable enable

namespace NativeCore
{
    using System;
    static class CastFailures
    {
        /// <summary>
        /// Throws .NET's InvalidCastException of an object cast to a type, by the type's runtime name: the object's type by the name
        /// in its descriptor, which every program has (a rectangular array's its own), not by its type object, which would bring
        /// the type objects' members into every program.
        /// </summary>
        public static void Failed(object value, string type)
        {
            var named = value is RectangularArray rectangular ? rectangular.TypeName() : Intrinsics.TypeNameOf(value);
            throw new InvalidCastException("Unable to cast object of type '" + Named(named) + "' to type '" + Named(type) + "'.");
        }

        /// <summary>
        /// Throws NotSupportedException where the platform refuses at run time what it cannot do natively though C# can
        /// (Module.Failures' Detailed for NotSupported; TO-DO "Native C#: Variance in Type Tests"): an array of a class's
        /// references seen as an array of an interface's, or a call through a variant interface whose values do not convert
        /// natively. The message names the object's runtime type, then the platform's reason.
        /// </summary>
        public static void Refused(object value, string reason)
        {
            var named = value is RectangularArray rectangular ? rectangular.TypeName() : Intrinsics.TypeNameOf(value);
            throw new NotSupportedException("Natively, an object of type '" + Named(named) + "' " + reason);
        }

        /// <summary>A runtime name as the CLR's cast message writes it: after the last '+' outside brackets, for a nested type.</summary>
        static string Named(string name)
        {
            int depth = 0, nested = -1;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '[') depth++;
                else if (c == ']') depth--;
                else if (c == '+' && depth == 0) nested = i;
            }
            return nested < 0 ? name : name.Substring(nested + 1);
        }
    }
}
