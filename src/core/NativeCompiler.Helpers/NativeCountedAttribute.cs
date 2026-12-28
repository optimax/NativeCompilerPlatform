// Marks a class as reference-counted in Native C# (Documents/architecture/gui-framework-v1.md, sections 2, 3.4, 15.2 Q3).
// A counted class is freed deterministically when its last reference is released, never by Object.Free; it may derive
// only from System.Object or another counted class, and every class derived from it is counted. On Stage 0 (CLR) the
// attribute is a no-op metadata marker.
namespace System;

[AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = false)]
public sealed class NativeCountedAttribute : Attribute
{
}
