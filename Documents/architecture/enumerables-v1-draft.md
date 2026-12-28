# Enumerables v1 — Draft

**Status:** The direction is decided (2026-10-31: the user's answer (a) in TO-DO "M9: Arrays as IEnumerable<T>": arrays implement `IEnumerable<T>` natively, as on .NET). The details below are the task's own, implemented in M9 (2026-10-31) except what section 4 leaves out of v1. Companion to the [generics draft](generics-v1-draft.md) (interfaces, section 5) and the [strings and lifetime draft](strings-and-lifetime-v1-draft.md) (counted objects).

C# code takes sequences as `IEnumerable<T>` and walks them with `foreach`. In the extracted parser, 257 arrays are converted to `IEnumerable<T>`, 250 of them by one generated line per syntax node (`newNode.WithAnnotationsGreen(annotations)`), whose callee walks the sequence with `foreach`. Until now an array converted to an interface was refused, and `IEnumerable<T>` was not a native interface.

## 1. The interfaces

- **.NET's types, native definitions.** `System.Collections.Generic.IEnumerable<T>` and `IEnumerator<T>` stay .NET's for C#, so .NET's own methods that take them keep binding. The frontend gives the native module their definitions, as it does for `IDisposable` (`NativeCore.cs`). Declaring them in the core's source would replace .NET's in every compilation, and every .NET method that takes a sequence would stop binding.
- **Flattened bases.** .NET's `IEnumerator<T>` declares only `Current`; `MoveNext` and `Reset` are the non-generic `IEnumerator`'s, and `Dispose` is `IDisposable`'s. The native `IEnumerator<T>` has the three slots that `foreach` uses: `Current`'s get accessor, `IEnumerator.MoveNext()` and `IDisposable.Dispose()`, under those members' names. A call of `MoveNext` or `Dispose` on an `IEnumerator<T>` goes through its table. `Reset` is left out. The native `IEnumerable<T>` has `GetEnumerator()`.
- **Non-generic bases stay outside.** `IEnumerable` and `IEnumerator` are not native. A class's explicit implementations of their members (`IEnumerator IEnumerable.GetEnumerator()`, `object IEnumerator.Current`) are left out of the module: natively nothing can call them. Converting to them is refused.

## 2. foreach over an interface

- `foreach (var x in e)` where `e` is an `IEnumerable<T>` gets the enumerator through the interface, then `while (en.MoveNext()) { x = en.Current; … }` in a `try` whose `finally` calls `en.Dispose()` through `IEnumerator<T>`, as C# does.
- **The loop owns the enumerator.** `GetEnumerator()` through the interface gives its caller a new enumerator, which the caller frees: the loop frees it after `Dispose`. An implementation that returns an enumerator it keeps, a field's or `this` (Roslyn's empty collections return one shared enumerator), returns a new `NativeCore.SharedEnumerator` of it instead, which forwards every member, `Dispose` included, and which the loop frees (TO-DO "M5: The Parser Natively"). Ported C# never frees enumerators (the collector does), and with this rule it does not leak. An implementation must therefore return a new object, never one it keeps; C#'s collections do. A program that calls `GetEnumerator()` through the interface itself frees what it gets.

## 3. Counted interfaces

An interface reference is a pair, the object and the table (NC-004). With arrays among the objects, a slot of an interface that arrays implement can hold a counted object.

- **Only those interfaces are counted.** The module marks an interface that arrays implement as counted (`InterfaceDef.Counted`, `IEnumerable<T>` here), and the lifetime lowering retains and releases its references. Other interfaces stay uncounted, so programs that use only their own interfaces are unchanged.
- **The table decides, not the object.** The runtime's release reads an object's descriptor to see whether it is counted. A class object in an interface slot may already be freed by the program (`Object.Free((Square)shape)`), so reading it at the slot's release would read freed memory. Every interface table therefore begins with a word that says whether its objects are counted: set in the tables of arrays, zero in those of classes. (A class whose objects count themselves, as Delphi's do through `_AddRef` and `_Release`, has a third kind, odd: the address plus one of its two counting functions, which the reference's retain and release call; TO-DO-PAS "Native Pascal: Interfaces".) A counted interface reference is retained or released only when its table says so, and then the object is an array. Tables are constants, so this never touches a freed object.
- **Not in v1:** arrays of a counted interface type (an array's destroy function releases pointer-sized elements); they are refused.

## 4. Arrays

- **Converting** a `T[]` to `IEnumerable<T>` gives the pair of the array itself and the table of `T[]` for `IEnumerable<T>`: no wrapper, so the identity holds (`ReferenceEquals`, casts back).
- **The table** is generic in the element type: the module declares that arrays implement `IEnumerable<T>` with the core's functions, which take the array as their receiver (`NativeCore.ArrayEnumerable.GetEnumerator<T>(T[])`). The specialization pass makes the functions and the table for each element type converted, and the backend builds the pair.
- **The enumerator** is a box of the core's struct `NativeCore.ArrayEnumerator<T>`, which holds the array (counted) and an index, and implements `IEnumerator<T>`: counted, so it is freed with its last reference, also where a program calls `GetEnumerator()` itself and never frees it, and the loop's free of it does nothing (TO-DO "Native C#: An Array's Enumerator and LINQ's Cast Freed").
- **Casting back.** `(T[])e`, `e as T[]` and `e is T[]` for an `IEnumerable<T>` test the pair's table: the object is a `T[]` exactly when the table is the one of `T[]` for `IEnumerable<T>`, since array covariance is refused.
- **The collection interfaces.** Since TO-DO "M9: Collection Interfaces" (2026-10-31), arrays implement `IReadOnlyCollection<T>`, `IReadOnlyList<T>`, `ICollection<T>` and `IList<T>` the same way, with the core's `NativeCore.ArrayCollection`: fixed in size (adding or removing throws `NotSupportedException`) and read-only as a collection, as .NET's arrays are. Each interface extends the one it extends in .NET, and an array's table for it holds its tables for those bases.
- **Not in v1:** covariance (`string[]` as `IEnumerable<object>`), strings as `IEnumerable<char>`, and LINQ.

## 5. Classes and structs

- A program's class that implements `IEnumerable<T>` or `IEnumerator<T>` gets their tables from its implementations, Roslyn's `FindImplementationForInterfaceMember` for each slot, as for its own interfaces.
- A struct enumerator returned through `IEnumerable<T>.GetEnumerator()` would be boxed, which is refused.

## 6. Iterators

Implemented in TO-DO "M7: Iterators" (2026-10-31).

- An iterator method returns an object of a class the frontend makes for it, which implements `IEnumerator<T>`, and `IEnumerable<T>` when the method returns one. By section 2's rule its `GetEnumerator` returns a new object each time, never itself: C# hands out the iterator itself as its first enumerator, so a program that frees both the iterator and that enumerator frees one object twice on the CLR, and two natively.
- The object the method returns belongs to its caller. `foreach` over a call of a nonvirtual iterator method of the program owns it as well as the enumerator, since nothing else can hold it, and frees both; an iterator the program keeps, it frees itself (`Object.Free` through `IEnumerable<T>`). `Free` through a counted interface frees only a class object, never an array. The core's LINQ iterators are counted classes instead (TO-DO "Native C#: LINQ's Other Stages Freed"; the core's `[Counted]`): their objects and enumerators are freed with their last reference, and that `Free` leaves them to their count.
- `MoveNext` runs the body as a state machine, its locals saved in the object at each `yield return`; `Dispose` runs the `finally` blocks around the `yield return` the iterator is suspended at. The frontend's `implementation.md` ("Iterators") has the lowering.

## 7. Open points

- Arrays' non-generic interfaces (`IList`, `ICollection`) are done (TO-DO "M6: Non-Generic Collections in the Core"), and arrays are found by type tests and casts against the interfaces they implement.
