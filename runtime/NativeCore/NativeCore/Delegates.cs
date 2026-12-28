// A delegate of a class's instance method made on null (TO-DO "Native C#: Method Groups by Variance and Delegates on a Null
// Receiver"): where C# binds the method without the object's VMT (ldftn: a method neither virtual, abstract nor an override, one
// that implements an interface's method too), the CLR's constructor of the delegate throws ArgumentException, which the frontend
// throws, made by NullThis, before the delegate is made; a virtual method's ldvirtftn, and an interface's, throw
// NullReferenceException, as the platform's check of a delegate's target does.
#nullable enable

namespace NativeCore
{
    using System;
    static class Delegates
    {
        /// <summary>.NET's ArgumentException of a delegate of an instance method made on null, with the CLR's message.</summary>
        public static ArgumentException NullThis() => new ArgumentException("Delegate to an instance method cannot have null 'this'.");
    }
}
