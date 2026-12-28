# FrameworkAssemblies

Writes `src\frontends\csharp\NativeCSharp.Frontend\FrameworkAssemblies.cs`: the .NET assembly that defines each of the native core's public top-level System types outside System.Private.CoreLib (`System.Collections.Generic.Stack`1` is System.Collections'), and System.Private.CoreLib's display name, from the shared framework of the .NET running it (TO-DO "Self-Hosting: Roslyn for the Compiler, Extracted"):

```bash
dotnet run -c Release --project tools/FrameworkAssemblies
dotnet run -c Release --project tools/FrameworkAssemblies -- --check
```

The frontend's `AssemblyOf` intrinsic answers from the table (`Type.Assembly`, `AssemblyQualifiedName`), so that what a program is compiled to does not depend on the runtime the compiler runs on: a trimmed `ncs` has only the framework assemblies ILLink kept, and a native one has none. Run it again when the .NET the checks compare with moves to another major version, or the core gains a System type that .NET defines outside System.Private.CoreLib, and commit the file it writes. `--check` writes nothing and returns 1 if the file is not what it would write.

## How

- **The core's types:** each top-level type and delegate declared under `System` or a namespace in it, in `runtime\NativeCore`, by its metadata name (`` `1 `` for one type parameter), from the syntax alone.
- **.NET's:** the public top-level types of System.Private.CoreLib and of each `System.*.dll` beside it, in the shared framework of the .NET running the tool; the first assembly that defines a name keeps it, System.Private.CoreLib's first.
- **The table** lists the core's types that .NET defines outside System.Private.CoreLib, each assembly's display name once.
