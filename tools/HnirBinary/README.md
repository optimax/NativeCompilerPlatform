# HnirBinary

TO-DO "Precompiled Core": writes `src\core\NativeCompiler.HNIR\HnirBinary.Generated.cs`, the reading and writing of each record of the HNIR model as bytes, from the model itself by reflection.

```bash
dotnet run -c Release --project tools/HnirBinary
```

Run it after the model changes (a record added, a property added or reordered), raise `HnirBinary.FormatVersion` in `HnirBinary.cs` (a `.nlib` of the old bytes is then refused, not misread), then build again: the generated file is part of the HNIR project it reflects over, so the tool needs the project built first, with the generated file as it was.

## What it writes

- The records reachable from `Module`: through the types of their members, the elements of their arrays, and each abstract record's concrete ones (`HType`'s, `Expr`'s, `Stmt`'s); 143 today.
- For each, in `Writer.Node`, a tag of its own and its values: its constructor's parameters in their order, then its public init properties in declaration order; in `Reader.Node`, the record made again from them, its constructor called with the values and its init properties set.
- A record with values is written by a method of its own (`Write<Record>`) and made by one (`Make<Record>`), both `NoInlining`, which `Node` calls: natively one switch of every record had the stack of all of them, 8 KB in the reader, and each call that may throw stored the counted locals of every record's case, slots of the whole function (the LNIR implementation.md, "Temporaries shared") (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed"). `Writer.Node` tests the records most frequent first, as counted in the compiler's own module, joined, pruned and specialized, then the others by name: natively each test walks the class's bases. A member of a sealed record's type is written by that record's method without a test (`Write<Record>` writes 0 for null), a member of an abstract record's type by a switch of that record's kinds only (`Write<Abstract>Node`, most frequent first), and an array of records by a loop of its element type's (`Write<Record>Array`); `Node` remains for the module and a failure's class. The tags stay those of the records by name, so the bytes do not change; the tool refuses a concrete record derived from another, which a case before it would take.
- A record of no values that `HType` holds one of (`VoidType`, `NullType`, `StringType`, `ObjectType`) is read as `HType`'s, and a `PrimitiveType` as `HType.Primitive(kind)`'s, one per kind, not made again (TO-DO "Self-Hosting: The Compiler's Own Allocations"); the bytes are the same.
- The values themselves are `HnirBinary.cs`'s, written by hand: variable-length numbers, strings once and then by their place (their UTF-16 units, so any string goes through), spans, constants with their types, arrays that keep whether they are the default one (an array of numbers by `IntArray`, as a source file's line lengths; an array of bytes by `ByteArray`, its length and the bytes as they are, as a global's data), the module's capabilities and failures.

## Checks

`tests\IRVerifier` makes an instance of every record with each value set, writes it, reads it back and compares it field by field, and writes it again for the same bytes; a module of its samples goes through whole, its listing the same. A record the generated file was not made for throws, so a model changed without running the tool fails there.
