using System;
using System.Diagnostics.CodeAnalysis;

[assembly: CLSCompliant(false)]
[module: SuppressMessage("Category", "Id")]

namespace Corpus.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class TagAttribute(string name) : Attribute
{
    public string Name { get; } = name;
    public int Order { get; init; }
}

public sealed class TypedAttribute<T> : Attribute { }

[Tag("first"), Tag("second", Order = 2)]
[Typed<int>]
public partial class Annotated
{
    [return: NotNullIfNotNull(nameof(input))]
    public static string? Echo([AllowNull] string? input) => input;

    [field: NonSerialized]
    public event EventHandler? Changed;

    [method: Obsolete("use the other")]
    public void Old() => Changed?.Invoke(this, EventArgs.Empty);
}
