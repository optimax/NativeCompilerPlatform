// The native-only operations on object that the compiler's own source and Native C# programs call, in both stages
// (Plan §16, item 22, decided; §4.7, §9.3). C# 14 extension members supply Object.Free(o), the null-safe o.Free()
// and Object.FreeAndNil(ref v) without changing System.Object. They are in namespace System, so they bind wherever
// System is imported, as NC-002 writes them.
//
// In Stage 0, on .NET, the garbage collector reclaims objects, and Free is a debug check (§9.3): it rejects what
// the native stages cannot free (strings, arrays, delegates, boxes; NC-002) and a second Free of one object
// (NC-003.1). An array reached through an interface or object is left alone, as natively, where its count frees it
// (TO-DO "Native C#: LINQ's Empty Arrays", the user's answer (b)): .NET's LINQ returns [] where the core returns an
// iterator, so a program frees every lazy result on both. A statically typed array binds to the Array overloads,
// which reject it, as the frontend does. The Native C# frontend lowers calls to these members to HNIR Free, and
// never compiles their bodies.
using System.Runtime.CompilerServices;

namespace System;

public static class NativeObjectLifetime
{
    static readonly ConditionalWeakTable<object, object> _freed = new();
    static readonly object _mark = new();

    extension(object)
    {
        /// <summary>
        /// Destroys a native class object (NC-002); <c>Object.Free(null)</c> does nothing, and neither does an array
        /// reached through an interface or <c>object</c>, which natively its count frees.
        /// </summary>
        public static void Free(object? instance)
        {
            if (instance is null or Array) return;
            if (instance is string or Delegate || instance.GetType().IsValueType)
                throw new InvalidOperationException($"Free applies to native class objects only, not to {instance.GetType()} (NC-002).");
            if (!_freed.TryAdd(instance, _mark))
                throw new InvalidOperationException($"This {instance.GetType()} was freed before (NC-003.1).");
        }

        /// <summary>A statically typed array, which the frontend refuses (NC-002): rejected unless null.</summary>
        public static void Free(Array? instance)
        {
            if (instance is not null)
                throw new InvalidOperationException($"Free applies to native class objects only, not to {instance.GetType()} (NC-002).");
        }

        /// <summary>
        /// Clears the variable, then frees the object it held (NC-002 as amended): Delphi's order, so the destructor
        /// never reaches the object through that variable. Generic because ref parameters are invariant. A variable
        /// typed as an array, which the frontend refuses, is rejected as Free rejects one.
        /// </summary>
        public static void FreeAndNil<T>(ref T? instance) where T : class
        {
            var held = instance;
            instance = null;
            if (held is Array array && typeof(Array).IsAssignableFrom(typeof(T))) object.Free(array);
            else object.Free(held);
        }

        /// <summary>
        /// Keeps a caught exception past its handling (NC-006): natively the runtime then does not free it, and the
        /// program frees it with Free, or throws it again. On .NET it returns the exception. T is constrained to a
        /// class, not to Exception, since natively System.Exception is the native core's; the frontend checks it.
        /// </summary>
        public static T AcquireException<T>(T exception) where T : class => exception;
    }
}

public static class NativeObjectLifetimeInstance
{
    extension(object? instance)
    {
        /// <summary>The instance form of <c>Object.Free</c>; null-safe, so <c>o.Free()</c> works on a null reference.</summary>
        public void Free() => object.Free(instance);
    }

    extension(Array? instance)
    {
        /// <summary>The instance form on a statically typed array, which the frontend refuses: rejected unless null.</summary>
        public void Free() => object.Free(instance);
    }
}
