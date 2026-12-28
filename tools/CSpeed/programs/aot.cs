// What tools\CSpeed's Native AOT builds add to the C# programs (README.md): Native C#'s Free, which .NET has not, as a
// method that does nothing, so that on Native AOT the objects a program frees are left to its garbage collector. ncs never
// compiles this file.
static class NativeCSharpOnAot
{
    public static void Free(this object instance) { }
}
