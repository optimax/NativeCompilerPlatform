// The core's mark of the classes and iterators whose objects are counted (TO-DO "Native C#: LINQ's Other Stages Freed"): the
// C# frontend makes a class of the core so marked a counted class, as .NET's Task is (CSharpFrontend.IsCountedClass, HNIR's
// ClassDef.Counted), and so is what derives from it; and it makes an iterator counted where its method, or the type that
// declares it, is so marked, or that type is a counted class (CSharpFrontend.IsCountedIterator): the sequence an iterator
// method returns and each enumerator its GetEnumerator makes. A counted object is freed with its last reference, as a
// struct's box is, a program's Free of it does nothing, and NativeDiagnostics.LiveObjects counts it. On a static class the
// mark is its iterators' only: LINQ's lazy operators (StaticEnumerableMembers, NativeCoreCollectionLinq). The frontend
// reads it in the core's source only; a program's class or method that names it is not counted.
#nullable enable

namespace NativeCore
{
    using System;
    sealed class CountedAttribute : Attribute
    {
    }
}
