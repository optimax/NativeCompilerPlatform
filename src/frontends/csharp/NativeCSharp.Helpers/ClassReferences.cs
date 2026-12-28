// Class references and virtual constructors in Native C# (Documents/csharp-virtual-constructors.md, section 5; the object model's
// part 4, Documents/architecture/object-model-v1-draft.md, sections 4.4 to 4.6). Natively, the frontend lowers ClassRef<T> to HNIR's
// class handle class(T), the handle Pascal's `class of T` is: ClassRef.Of<T>() and ClassRef<T>.Of<U>() to ClassHandle, Create to
// NewThrough with the virtual constructor its arguments' types match, refused where none matches, Type to the class's Type, and ==
// and != to a comparison of the handles; [VirtualConstructor] makes a constructor's Constructs function with a VMT slot, which each
// descendant's constructor of the same parameters overrides. On .NET, the same members work by reflection, so a program's output
// agrees in both stages.
namespace System;

using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;

/// <summary>
/// Marks a public constructor of a class as a virtual constructor: ClassRef&lt;T&gt;.Create of its parameters' types makes an object of
/// the class a reference holds by that class's constructor of the same parameters, as Pascal's `TShapeClass(Kind).Create(5)` does.
/// </summary>
[AttributeUsage(AttributeTargets.Constructor, Inherited = false)]
public sealed class VirtualConstructorAttribute : Attribute { }

/// <summary>A class reference of a class: ClassRef.Of&lt;Robot&gt;() is a ClassRef&lt;Robot&gt;.</summary>
public static class ClassRef
{
    /// <summary>The reference of a class.</summary>
    public static ClassRef<T> Of<T>() where T : class => new(typeof(T));
}

/// <summary>
/// A reference of class T or of a class derived from it, Pascal's `class of T`: natively the class's handle, which a Pascal unit's
/// `class of` holds too. Its default value holds no class; Type and Create fail on it as on a null reference.
/// </summary>
public readonly struct ClassRef<T> : IEquatable<ClassRef<T>> where T : class
{
    readonly Type? _type;

    internal ClassRef(Type type) => _type = type;

    /// <summary>The reference of class U, T or one derived from it.</summary>
    public static ClassRef<T> Of<U>() where U : class, T => new(typeof(U));

    /// <summary>A reference of a class derived from T as a reference of T: the same class.</summary>
    public static ClassRef<T> Of<U>(ClassRef<U> reference) where U : class, T => new(reference.Type);

    /// <summary>The class the reference holds.</summary>
    public Type Type => _type ?? throw new NullReferenceException();

    /// <summary>A new object of the class, made by its virtual constructor of no parameters.</summary>
    public T Create() => Make([], []);

    /// <summary>A new object of the class, made by its virtual constructor of the arguments' types.</summary>
    public T Create<A1>(A1 a1) => Make([typeof(A1)], [a1]);

    /// <summary>A new object of the class, made by its virtual constructor of the arguments' types.</summary>
    public T Create<A1, A2>(A1 a1, A2 a2) => Make([typeof(A1), typeof(A2)], [a1, a2]);

    /// <summary>A new object of the class, made by its virtual constructor of the arguments' types.</summary>
    public T Create<A1, A2, A3>(A1 a1, A2 a2, A3 a3) => Make([typeof(A1), typeof(A2), typeof(A3)], [a1, a2, a3]);

    /// <summary>A new object of the class, made by its virtual constructor of the arguments' types.</summary>
    public T Create<A1, A2, A3, A4>(A1 a1, A2 a2, A3 a3, A4 a4) => Make([typeof(A1), typeof(A2), typeof(A3), typeof(A4)], [a1, a2, a3, a4]);

    /// <summary>A new object of the class, made by its virtual constructor of the arguments' types.</summary>
    public T Create<A1, A2, A3, A4, A5>(A1 a1, A2 a2, A3 a3, A4 a4, A5 a5) =>
        Make([typeof(A1), typeof(A2), typeof(A3), typeof(A4), typeof(A5)], [a1, a2, a3, a4, a5]);

    /// <summary>A new object of the class, made by its virtual constructor of the arguments' types.</summary>
    public T Create<A1, A2, A3, A4, A5, A6>(A1 a1, A2 a2, A3 a3, A4 a4, A5 a5, A6 a6) =>
        Make([typeof(A1), typeof(A2), typeof(A3), typeof(A4), typeof(A5), typeof(A6)], [a1, a2, a3, a4, a5, a6]);

    public static bool operator ==(ClassRef<T> left, ClassRef<T> right) => left._type == right._type;

    public static bool operator !=(ClassRef<T> left, ClassRef<T> right) => left._type != right._type;

    public bool Equals(ClassRef<T> other) => _type == other._type;

    public override bool Equals(object? obj) => obj is ClassRef<T> other && Equals(other);

    public override int GetHashCode() => _type?.GetHashCode() ?? 0;

    /// <summary>
    /// What Create does natively, by reflection: the virtual constructor of T of the types given, a [VirtualConstructor] constructor of T
    /// or of a base, which natively is a compile-time refusal where there is none; then the held class's public constructor of the
    /// same parameters, run on a new object, or NotSupportedException naming the class, the virtual constructor and why, as the class's
    /// override of the virtual constructor throws natively where the class is abstract or has no such constructor.
    /// </summary>
    T Make(Type[] types, object?[] arguments)
    {
        var made = Type;
        // The slot's introducing constructor: the [VirtualConstructor] one of those types farthest from T, as natively it names the slot.
        ConstructorInfo? slot = null;
        for (var b = typeof(T); b is not null; b = b.BaseType)
            if (b.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .FirstOrDefault(k => k.IsDefined(typeof(VirtualConstructorAttribute), false) && Takes(k, types)) is { } introduced)
                slot = introduced;
        if (slot is null)
            throw new NotSupportedException($"'{Display(typeof(T))}' has no virtual constructor of ({string.Join(", ", types.Select(Display))})");
        var constructor = made.IsAbstract ? null : made.GetConstructors(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(k => Takes(k, types));
        if (constructor is null)
        {
            var why = made.IsAbstract ? "it is abstract" : "it has no public constructor of its parameters";
            var display = $"{Display(slot.DeclaringType!)}.{slot.DeclaringType!.Name.Split('`')[0]}({string.Join(", ", types.Select(Display))})";
            throw new NotSupportedException($"'{Display(made)}' cannot be made by the virtual constructor '{display}': {why}");
        }
        try
        {
            return (T)constructor.Invoke(arguments);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Whether a constructor's parameters are of the types given, each passed by value.</summary>
    static bool Takes(ConstructorInfo constructor, Type[] types)
    {
        var parameters = constructor.GetParameters();
        return parameters.Length == types.Length && parameters.Zip(types).All(p => p.First.ParameterType == p.Second);
    }

    /// <summary>A type as C# displays it in a message, as the frontend's messages name it natively (ToDisplayString).</summary>
    static string Display(Type type)
    {
        if (type.IsArray) return Display(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
        if (Nullable.GetUnderlyingType(type) is { } underlying) return Display(underlying) + "?";
        var keyword = Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => "bool", TypeCode.Byte => "byte", TypeCode.SByte => "sbyte", TypeCode.Char => "char",
            TypeCode.Int16 => "short", TypeCode.UInt16 => "ushort", TypeCode.Int32 => "int", TypeCode.UInt32 => "uint",
            TypeCode.Int64 => "long", TypeCode.UInt64 => "ulong", TypeCode.Single => "float", TypeCode.Double => "double",
            TypeCode.Decimal => "decimal", TypeCode.String => "string", _ => null,
        };
        if (keyword is not null && !type.IsEnum) return keyword;
        if (type == typeof(object)) return "object";
        if (type == typeof(nint)) return "nint";
        if (type == typeof(nuint)) return "nuint";
        var text = new StringBuilder();
        if (type.DeclaringType is { } outer && !type.IsGenericParameter) text.Append(Display(outer.IsGenericTypeDefinition && type.IsConstructedGenericType
            ? outer.MakeGenericType([.. type.GenericTypeArguments.Take(outer.GetGenericArguments().Length)]) : outer)).Append('.');
        else if (!string.IsNullOrEmpty(type.Namespace) && !type.IsGenericParameter) text.Append(type.Namespace).Append('.');
        text.Append(type.Name.Split('`')[0]);
        var own = type.IsGenericType ? type.GetGenericArguments().Skip(type.DeclaringType?.GetGenericArguments().Length ?? 0).ToArray() : [];
        if (own.Length > 0) text.Append('<').Append(string.Join(", ", own.Select(Display))).Append('>');
        return text.ToString();
    }
}
