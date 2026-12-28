// What the parser asks of reflection, answered as the user's answer (a) to TO-DO "M9: Reflection and Attributes" has
// it: attribute classes are ordinary classes (NativeAttribute stands in for .NET's Attribute, NativeEventSource for
// EventSource, which does nothing natively); typeof(X).Assembly is the program's one assembly, whose Location is the
// executable's path and whose GetCustomAttribute<T>() gives the assembly attributes the program declares, made as written
// (the frontend makes the AssemblyAttributes intrinsic's body); typeof(X).GetFields(flags) gives X's fields, which the
// frontend makes where X is known (RuntimeFieldInfo); IsPrimitive comes from a type's runtime name.
#nullable enable

namespace NativeCore
{
    using System;
    /// <summary>.NET's MemberInfo natively: a type (RuntimeType) or a field (RuntimeFieldInfo), with its name.</summary>
    abstract class RuntimeMember
    {
        public abstract string Name { get; }
    }

    /// <summary>.NET's Attribute natively: the base of the program's attribute classes.</summary>
    abstract class NativeAttribute
    {
        protected NativeAttribute() { }
    }

    /// <summary>.NET's EventSource natively: a source of no events.</summary>
    class NativeEventSource
    {
        protected NativeEventSource() { }
    }

    /// <summary>.NET's AssemblyInformationalVersionAttribute natively.</summary>
    sealed class InformationalVersionAttribute : NativeAttribute
    {
        public readonly string InformationalVersion;

        public InformationalVersionAttribute(string informationalVersion) { InformationalVersion = informationalVersion; }
    }

    /// <summary>.NET's Assembly natively: the program's one assembly.</summary>
    sealed class RuntimeAssembly
    {
        static RuntimeAssembly? s_program;

        /// <summary>Made when first asked for: a static initializer that allocates would run in every program.</summary>
        public static RuntimeAssembly Program
        {
            get
            {
                if (s_program == null) { long outside = NativeCore.Lasting.Begin(); s_program = new RuntimeAssembly(); NativeCore.Lasting.End(outside); }
                return s_program;
            }
        }
    }

    /// <summary>.NET's FieldInfo natively: a field the frontend describes where GetFields asks of a type it knows.</summary>
    sealed class RuntimeFieldInfo : RuntimeMember
    {
        readonly string _name;
        public readonly RuntimeType FieldType;
        public readonly bool IsLiteral;
        public readonly bool IsStatic;
        readonly object? _value;

        public RuntimeFieldInfo(string name, RuntimeType fieldType, bool isLiteral, bool isStatic, object? value)
        {
            _name = name;
            FieldType = fieldType;
            IsLiteral = isLiteral;
            IsStatic = isStatic;
            _value = value;
        }

        public override string Name => _name;

        /// <summary>A constant's value; a field that is not one fails, as .NET's GetRawConstantValue does.</summary>
        public object? RawConstantValue => IsLiteral ? _value : throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
    }

    static class AssemblyMembers
    {
        public static string get_Location(this System.Reflection.Assembly assembly) => Intrinsics.ModulePath();

        /// <summary>
        /// The program's identity, as .NET gives an assembly's (TO-DO "M6: Binder: Types II"): its name, version and culture, an
        /// empty public key for an unsigned one, and the flags .NET sets for one of IL.
        /// </summary>
        public static System.Reflection.AssemblyName GetName(this System.Reflection.Assembly assembly)
        {
            var name = NativeAssemblyName.FromDisplayName(Intrinsics.AssemblyOf("!program")!);
            if (name.PublicKey == null)
            {
                name.PublicKey = name.PublicKeyToken is { Length: 0 } ? name.PublicKeyToken : new byte[0];
                name.PublicKeyToken = null;
            }
            name.Flags = System.Reflection.AssemblyNameFlags.PublicKey | (System.Reflection.AssemblyNameFlags)0x10;
            name.HashAlgorithm = System.Configuration.Assemblies.AssemblyHashAlgorithm.SHA1;
            return NativeAssemblyName.Of(name);
        }

        public static System.Reflection.AssemblyName GetName(this System.Reflection.Assembly assembly, bool copiedName) => GetName(assembly);
    }

    /// <summary>Assembly's == and !=: one object for the one assembly.</summary>
    static class StaticAssemblyMembers
    {
        public static bool op_Equality(System.Reflection.Assembly? left, System.Reflection.Assembly? right) => (object?)left == (object?)right;

        public static bool op_Inequality(System.Reflection.Assembly? left, System.Reflection.Assembly? right) => (object?)left != (object?)right;
    }

    static class StaticCustomAttributeExtensionsMembers
    {
        /// <summary>
        /// The program's first assembly attribute of type T, made anew; the others made with it are freed. Each is taken out of the
        /// array into a slot of its class before it is freed, so that no object slot holds an attribute freed already (the root
        /// implementation.md's trap "An object slot must not outlive the class object in it").
        /// </summary>
        public static T? GetCustomAttribute<T>(System.Reflection.Assembly element) where T : System.Attribute
        {
            T? found = null;
            object[] attributes = Intrinsics.AssemblyAttributes();
            for (int i = 0; i < attributes.Length; i++)
            {
                var attribute = (NativeAttribute)attributes[i];
                attributes[i] = null!;
                if (found == null && attribute is T match) found = match;
                else Object.Free(attribute);
            }
            return found;
        }
    }

    static class AssemblyInformationalVersionAttributeMembers
    {
        public static string get_InformationalVersion(this System.Reflection.AssemblyInformationalVersionAttribute attribute) =>
            ((InformationalVersionAttribute)(object)attribute).InformationalVersion;
    }

    static class StaticIntrospectionExtensionsMembers
    {
        /// <summary>A type's TypeInfo: the type itself, as .NET's runtime types are.</summary>
        public static System.Reflection.TypeInfo GetTypeInfo(System.Type type) => (System.Reflection.TypeInfo)(object)type;
    }

    static class FieldInfoMembers
    {
        public static System.Type get_FieldType(this System.Reflection.FieldInfo field) => (System.Type)(object)((RuntimeFieldInfo)(object)field).FieldType;

        public static bool get_IsLiteral(this System.Reflection.FieldInfo field) => ((RuntimeFieldInfo)(object)field).IsLiteral;

        public static bool get_IsStatic(this System.Reflection.FieldInfo field) => ((RuntimeFieldInfo)(object)field).IsStatic;

        public static object? GetRawConstantValue(this System.Reflection.FieldInfo field) => ((RuntimeFieldInfo)(object)field).RawConstantValue;
    }
}
