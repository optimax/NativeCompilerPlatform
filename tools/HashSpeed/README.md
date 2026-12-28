# HashSpeed

The time of strings' hashing and of the lookups of dictionaries and sets of strings natively against the CLR's, side by side in one run, as ratios (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").

```bash
dotnet run -c Release --project tools/HashSpeed
```

`Bench.cs` is the benchmark. The tool runs it on the CLR, in its own process, and compiles it with `NativeMain.cs` by `ncs` at `-O2` to run it natively. It alternates the two for three rounds and keeps each row's least time on each side. Then it prints a Markdown table of each row's nanoseconds an operation, natively and on the CLR, and their ratio, and the geometric mean of the ratios.

- The keys are names as the compiler's are: locals (`$t123`), fields (`_field123`), types (`NativeCompiler.Hnir.Node123Type`) and specialized functions (about 100 characters), 4,096 of each kind; `mixed` is a quarter of each.
- A row is a pass over the 4,096, repeated to about 20 ms, five times over; its time is the least of the five.
- `GetHashCode` rows hash strings by `string.GetHashCode`, `Ordinal.GetHashCode` by `StringComparer.Ordinal`; `string.Equals mixed copies` compares each name with an equal copy that is another object.
- The lookups are `Dictionary<string, int>` with `StringComparer.Ordinal` and with the default comparer, and `HashSet<string>`: `TryGetValue` of keys there (copies, not the same objects) and not there, `Contains`, the indexer setting a key there, and `TryAdd` and `Add` filling a new table.

The options:

- `--ncs <ncs.exe>`: the compiler, by default the Release build of `src\frontends\csharp\NativeCSharp.Compiler`. `ncs` reads the core's sources from its own repository's `runtime\NativeCore`, so another worktree's `ncs` measures that worktree's core.
- `--rounds <n>`: the rounds, by default 3.

The times depend on the machine and on what else runs on it; the ratios much less. The tool always exits 0 when the benchmark compiles and runs, since its ratios are a measure, not a check. `runtime\NativeCore\README.md` records the ratios before and after the work on the core's hash tables.
