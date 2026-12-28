// .NET's StackHelper as the regular expressions use it (TO-DO "M6: Binder: Regular Expressions"): whether there is stack enough
// to recur deeper, RuntimeHelpers' test; a native program has one thread, so a deep tree is not handed to another.
#nullable enable

namespace System.Text.RegularExpressions
{
    internal static class StackHelper
    {
        public static bool TryEnsureSufficientExecutionStack() => System.Runtime.CompilerServices.RuntimeHelpers.TryEnsureSufficientExecutionStack();
    }
}
