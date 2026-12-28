// .NET's CriticalFinalizerObject in the native core (TO-DO "M6: Binder: Refusals V"): the base of a class whose
// finalizer .NET guarantees to run. Natively a class's finalizer is its destructor, which runs when the object is
// freed, so the base adds nothing: System.Reflection.Metadata's CriticalDisposableObject derives from it.
#nullable enable
namespace System.Runtime.ConstrainedExecution
{
    public abstract class CriticalFinalizerObject
    {
        protected CriticalFinalizerObject() { }
    }
}
