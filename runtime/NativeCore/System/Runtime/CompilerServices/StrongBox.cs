// .NET's StrongBox<T> in the native core (TO-DO "M6: Binder: .NET Types the Binder Uses"): a class object holding a
// value in its public field, which Roslyn shares among the users of a lazily made value; and IStrongBox, its value as
// an object.
#nullable enable
namespace System.Runtime.CompilerServices
{
    public interface IStrongBox
    {
        object? Value { get; set; }
    }

    public class StrongBox<T> : IStrongBox
    {
        [System.Diagnostics.CodeAnalysis.MaybeNull]
        public T Value;

        public StrongBox() { }

        public StrongBox(T value) { Value = value; }

        object? IStrongBox.Value
        {
            get => Value;
            set => Value = (T)value!;
        }
    }
}
