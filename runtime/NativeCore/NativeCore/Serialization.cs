// .NET's formatter serialization's types natively (TO-DO "M6: Binder: Types II"): an exception's serialization
// constructor names SerializationInfo and StreamingContext, which C# keeps binding as .NET's and natively are these
// stand-ins (NativeCore.StandInName, StandInStructName). Formatter serialization is not native: a SerializationInfo
// cannot be made, and their members are .NET's, refused where a program calls them.
#nullable enable

namespace NativeCore
{
    sealed class NativeSerializationInfo
    {
    }

    struct NativeStreamingContext
    {
        internal int State;
    }
}
