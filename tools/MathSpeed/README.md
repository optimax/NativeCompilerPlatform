# MathSpeed

The time of each of `Math`'s and `MathF`'s functions natively against the CLR's, side by side in one run, as ratios (TO-DO "Native C#: The Core's Math at Speed").

```bash
dotnet run -c Release --project tools/MathSpeed
```

`Bench.cs` is the benchmark. The tool runs it on the CLR, in its own process, and compiles it with `NativeMain.cs` by `ncs` at `-O2` to run it natively. It alternates the two for three rounds and keeps each function's least time on each side. Then it prints a Markdown table of each function's nanoseconds a call, natively and on the CLR, and their ratio, and the geometric mean of the ratios.

- Each function is called on 4,096 inputs of its usual domain, as many times as fill about 20 ms, five times over. A pass gets its arrays as parameters: natively, an array read through a closure's field or a static field costs as much as a fast function (about 18 ns a read through a closure, where the CLR takes 0.4), which would hide the functions' own times.
- `Loop` is the loop alone: the time of a pass that adds up the inputs.
- `Sin wide` takes inputs up to 1,000, past the reduction of the small ones.
- `double.MultiplyAddEstimate`, `double.Lerp` and their `float` twins are the estimate, fused where the processor has FMA on both sides (TO-DO "Native C#: The Core's Math at Speed", question 1).
- `PersianCalendar.GetYear` is a date's year, which takes a few hundred sines: what found the core's math slow (TO-DO "Native C#: Calendars").

The options:

- `--ncs <ncs.exe>`: the compiler, by default the Release build of `src\frontends\csharp\NativeCSharp.Compiler`. `ncs` reads the core's sources from its own repository's `runtime\NativeCore`, so another worktree's `ncs` measures that worktree's core.
- `--rounds <n>`: the rounds, by default 3.

The times depend on the machine and on what else runs on it; the ratios much less. The tool always exits 0 when the benchmark compiles and runs, since its ratios are a measure, not a check. `runtime\NativeCore\README.md` records the ratios before and after the work on the core's speed.
