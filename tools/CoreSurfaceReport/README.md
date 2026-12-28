# CoreSurfaceReport

Which public members of .NET's everyday types a native program cannot call (TO-DO "Native C#: The Core's Surface Against .NET's"). Each public member of each type in a list gets a probe that calls it. The tool compiles the probes with the Native C# frontend and the native core, and reports the members whose probes do not get through.

```bash
dotnet run -c Release --project tools/CoreSurfaceReport
```

It writes two files to `tools/RoslynDependencyAudit/reports`:

- `core-surface.md`: a table of each type's counts, then the members that are missing, refused or that fail, by type, each with its first error.
- `core-surface.json`: the same counts, plus every probed member and its verdict.

It also writes the probe program beside the tool, as `probes.cs` in its output folder. It runs in about a minute and always exits 0, since its counts are a measure, not a check.

## Inputs

- **.NET's surface.** The tool reads .NET's reference pack (`packs\Microsoft.NETCore.App.Ref`): the newest version for the major version of the runtime the tool runs on. The report names that version.
- **The types.** A fixed list in `Program.cs`. It covers strings and text, numbers, collections, LINQ, spans, files and the streams beneath them (TO-DO "Tools: The Surface Report's Streams and Files": `Stream` and its classes, the binary reader and writer, `RandomAccess`, the file system's infos and watcher, and compression's streams), the console, time and tasks, and cultures with their formats, casing and collation (`CultureInfo`, `NumberFormatInfo`, `DateTimeFormatInfo`, `TextInfo`, `CompareInfo`) and calendars (`Calendar`, each of .NET's calendars, `ISOWeek`; TO-DO "Native C#: Calendars"): the types a program is most likely to use.
  - Some of the types are the core's own (`List<T>`, `string`, `Math`).
  - The core stands in for some others (`Console`, `File`).
  - A native program has neither for the rest. Their members all count as missing.

## How it measures

- **Which members it probes.** Each public method, constructor, operator, conversion, property, indexer, field and event that the type declares. Inherited members are probed under the type that declares them (`object`'s under `Object`).
- **Which members it skips:**
  - members that are obsolete, experimental (C# reports a use of one as an error) or hidden from IntelliSense (`EditorBrowsableState.Never`);
  - members whose signatures have pointers, function pointers or types like `TypedReference`;
  - constructors of abstract and static types;
  - init-only setters.
- **The probes.** Each probe is a static method that calls one member with the default of each parameter's type (`Surface.cs`). Types are written in full (`global::...`), so a probe means the same thing against .NET and against the core.
  - A `ref`, `in` or `ref readonly` argument goes through a local; an `out` argument is a typed discard.
  - An instance member is called on a local holding the type's default. `Enum`'s instance members are called on a `DayOfWeek`, an `Enum` argument is a `DayOfWeek` too, and the `Type` of `Enum`'s static members is `typeof(DayOfWeek)`, as programs pass it and as the core needs it (TO-DO "Native C#: Enum's Members by Type and Format").
  - An extension method is called as an extension, on its first argument, as programs call one. The core may answer it with an extension method of its own: `NativeCoreCollectionLinq`, in the global namespace, has `ToList`, `ToHashSet` and `ToDictionary` returning the core's collections. The probe program imports the namespaces of the listed types for their extension methods.
  - A property or indexer gets one probe for its getter and one for its setter. A mutable field gets one for reading and one for writing; an event gets one for `+=`.
  - Operators and conversions are written as C# writes them, checked ones in a `checked` context.
  - Generic types and generic methods are probed at `int`. A parameter constrained to a class gets `string` (`object` with `new()`), one constrained to `Enum` or named `TEnum` gets `DayOfWeek`, and one constrained to `Delegate` gets `Action`.
- **Limits.** The tool first compiles the probes against .NET's reference pack. A probe that does not compile there is one the tool cannot write correctly (a `required` member, for example). It is counted as a limit and not compiled natively.
- **Verdicts.** The frontend compiles the other probes as a library with the native core (`LowerDespiteErrors`, so that every probe is lowered even when others have errors). Each probe gets its first error, a C# error ahead of a refusal ahead of anything else:
  - *Missing*: a C# error. Either the core's type lacks the member or an overload with its signature, or the type is neither the core's nor in a native program's references.
  - *Refused*: the frontend's NC0001. Most refusals are calls of a method outside the program. That is a .NET type that C# binds in a native program's references, because the core has no type of that name. The core implements some of its members by its stand-in convention (`Static<Type>Members`, `<Type>Members`, as for `Math`, `Convert` and `Path`), and the frontend refuses a call of any member it has no implementation for.
  - *Other*: the frontend's other errors (NC0002, a failure, is a bug), and the platform's stages' errors.
- **The stages.** The probes the frontend lowers go through the platform's stages, as the driver runs them on its large stack: the join, the probes' own code joined with the native core's code the frontend hands over (`FrontendResult.Join`; the driver draft's slices 5 and 7, `Documents\architecture\native-compiler-platform-driver-draft.md`, section 4), a conflict worded by C#; the verifier, the specialization pass and the verifier on its result, and the lifetime lowering and the verifier on its result.
  - A stage's error is blamed on the probe it is in, by its place or its function's name (`Probes.P<number>`). The compile then runs again without that probe, up to four rounds.
  - Errors the tool cannot blame on a probe are listed under "Outside the probes".
  - The backend does not run, so a member whose core body the backend cannot compile still counts as native.
- **Native**: a probe with no error at all.

A probe tests only that a member compiles and lowers, not that it behaves as .NET's does. The member's behavior is what `tests\NativeExecution` checks, with programs whose output must match the CLR's.
