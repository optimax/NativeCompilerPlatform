# Where Stage 2's Time Goes

TO-DO "Self-Hosting: Where Stage 2's Time Goes" (2026-11-12, ATLAS). `tests\SelfHost --stage2` took 3,693 s on an idle machine and 8,913 s under the load of four agents' builds, and it runs after every landing that changes the compiler. This report measures where that time goes. It compares Stage 1, the native `ncs`, with Stage 0's `ncs` on the CLR, both building the same compiler sources at the same time. It is a measurement of that date: the backend has since split a module into parts in its own process, without `llvm-split`, and several of the ratios below have improved (`--stage2` took 1,170 s on 2026-11-17); `--stage-times` measures them again.

## 1. How it was measured

```bash
dotnet run -c Release --project tests/SelfHost -- --stage-times
```

`--stage-times` (`tests\SelfHost\implementation.md`, "Where Stage 2's time goes"):

- It builds Stage 1 as the check does.
- Instead of Stage 1's checks and Stage 2, Stage 0's `ncs` on the CLR and Stage 1 then both build the compiler in Stage 2's four modules. They use the same response files.
- The two builds of each module start together, and the next module starts when both have ended. Whatever else loads the machine therefore loads both builds, so the ratio of their times does not depend on the load.
- Each build runs with `ncs --progress`, which prints a line as each stage begins and ends. The check reads each process's working set and commit every quarter second.
- `ncs --timings` adds the steps within the stages:
  - the C# frontend's steps: the core, parsing, binding, lowering, and the join or the module written;
  - the listings written;
  - each backend part's time.

What was measured:

- **The code:** 037cdce7, plus the measurement's commit (6d10a105).
- **Why not the tip:** at the tip, acbdbca6 ("The Core's Math at Speed"), Stage 1 does not build. It reads `IMethodSymbol.MethodImplementationFlags`, which the compiler's extraction will have only after `run-compiler-audit.sh` runs in the main checkout.
- **Where:** a worktree, `artifacts\s2t`, with both `upstream` junctions.
- **When and under what load:** 06:57 to 07:57. Main's SelfHost `--stage2`, the batch's worktree checks and another worktree's SelfHost were running at the same time (the processors 65 to 76% busy).
- **The output:** the listings of the compiler from Stage 0 (whole and in modules) and Stage 1 (in modules) were equal byte for byte, 113,869,504 bytes, and 408,349,174 after specialization. So the measurement code changes nothing the compiler writes.

## 2. Stage 2 as a whole

These are the parts `--stage2` runs, in order. All were measured during this hour of load except two, marked below.

| Part | Seconds | Share |
|---|---|---|
| Stage 0 builds Stage 1 (in SelfHost's process, the CLR, `-O2`, the whole compiler, 16 parts) | 915 | 11% |
| Stage 1's checks (its imports, the program, the builds in one process) | 592 ¹ | 7% |
| Stage 0's `ncs` builds the compiler in modules (the CLR) | 676 | 8% |
| Stage 1 builds the compiler in modules (natively): Stage 2 | 2,650 | 33% |
| Stage 2's checks | 592 ² | 7% |
| Stage 2 builds the compiler in modules (natively): Stage 3 | 2,650 ² | 33% |
| The listings compared (four pairs) | 1 | 0% |
| All | about 8,080 | |

¹ Measured in `artifacts\initthrow` the hour before, on the code of `claude/worktree-tools`.
² Taken to be the same as the line above: Stage 2 is the same compiler as Stage 1, built natively again.

The total is close to main's 8,913 s under load. The two native builds of the compiler take two thirds of Stage 2, and making the native compiler faster is what shortens it.

In the native build of the modules (stage times from `--progress`, the steps from `--timings`):
- **The backend: 48%.** Of it, the IR is 1,104 s.
- **The frontend: 26%.**
- **Specialization: 14%.**
- **Pruning: 6%.**

## 3. The four modules

| Module | CLR s | native s | native/CLR | CLR peak working set GB | native peak working set GB |
|---|---|---|---|---|---|
| Microsoft.CodeAnalysis | 41.4 | 197.2 | 4.8 | 0.7 | 4.3 |
| Microsoft.CodeAnalysis.CSharp | 78.6 | 336.7 | 4.3 | 1.5 | 8.3 |
| System.Reflection.Metadata | 25.6 | 46.0 | 1.8 | 0.7 | 1.3 |
| compiler (joins the others) | 530.4 | 2,070.1 | 3.9 | 12.4 | 20.5 |
| all | 676.1 | 2,650.1 | 3.9 | | |

## 4. The stages

The four modules are summed, and each peak is the greatest of the four.

The row names:
- **"start"** is the time from the process's start to the frontend's beginning.
- **"regions freed"** is the time between one stage's end and the next stage's beginning. Natively, that is the stage's region being freed.
- **"module's end"** is the same freeing after the frontend of a module that is written and not linked.
- **"linking"** is the time from the backend's end to the build's end.

| Stage | CLR s | share | native s | share | native/CLR | native − CLR s | CLR peak working set GB | native peak working set GB | CLR peak commit GB | native peak commit GB |
|---|---|---|---|---|---|---|---|---|---|---|
| start | 2.4 | 0.4% | 2.5 | 0.1% | 1.0 | 0.1 | 0.1 | 0.1 | 0.1 | 0.1 |
| frontend | 184.2 | 27.2% | 700.1 | 26.4% | 3.8 | 515.9 | 1.5 | 8.3 | 1.4 | 8.5 |
| module's end | 0.0 | 0.0% | 13.3 | 0.5% | – | 13.3 | – | 8.3 | 1.4 | 8.5 |
| regions freed | 0.0 | 0.0% | 8.5 | 0.3% | – | 8.5 | 2.3 | 5.7 | 2.3 | 5.9 |
| pruning | 12.4 | 1.8% | 167.2 | 6.3% | 13.5 | 154.8 | 1.6 | 0.9 | 1.6 | 1.0 |
| specialization | 51.5 | 7.6% | 381.5 | 14.4% | 7.4 | 329.9 | 2.1 | 7.8 | 2.3 | 8.5 |
| lifetime lowering | 24.1 | 3.6% | 84.9 | 3.2% | 3.5 | 60.8 | 3.4 | 5.2 | 3.4 | 5.5 |
| backend | 398.9 | 59.0% | 1,284.1 | 48.5% | 3.2 | 885.2 | 12.4 | 20.5 | 12.7 | 21.0 |
| linking | 1.0 | 0.1% | 6.6 | 0.2% | 6.7 | 5.6 | 10.0 | 18.2 | 10.2 | 18.5 |
| exit | 1.6 | 0.2% | 1.4 | 0.1% | 0.9 | −0.2 | 9.5 | 8.2 | 9.6 | 8.3 |

Each stage's time runs from its beginning to its end, so it includes what the stage does besides its own pass:
- reading the module from the stage before (HNIR's binary form);
- writing its listing;
- writing the module for the next stage.

The steps below separate the passes from the rest.

| Step (`ncs --timings`) | CLR s | native s | native/CLR | native − CLR s |
|---|---|---|---|---|
| frontend: core | 3.1 | 96.1 | 31.0 | 93.0 |
| frontend: parse | 21.7 | 63.6 | 2.9 | 41.9 |
| frontend: bind | 63.0 | 104.0 | 1.7 | 41.0 |
| frontend: lower | 85.7 | 379.7 | 4.4 | 294.0 |
| frontend: module written | 1.0 | 6.7 | 6.7 | 5.7 |
| frontend: join | 3.5 | 7.5 | 2.1 | 4.0 |
| frontend (the driver's, all of the above and the HNIR verified) | 181.5 | 668.1 | 3.7 | 486.6 |
| HNIR listing | 2.0 | 25.1 | 12.6 | 23.1 |
| pruning (with the frontend's module written and its region freed) | 13.1 | 176.6 | 13.5 | 163.5 |
| specialization (with its verification) | 46.1 | 283.7 | 6.2 | 237.6 |
| specialized listing | 3.6 | 81.8 | 22.7 | 78.2 |
| lifetime lowering (with its verification) | 24.4 | 86.2 | 3.5 | 61.8 |
| backend: IR | 250.6 | 1,103.8 | 4.4 | 853.2 |
| backend: LLVM verifies | 3.0 | 3.1 | 1.0 | 0.1 |
| backend: bitcode written | 12.1 | 11.2 | 0.9 | −0.9 |
| backend: llvm-split | 93.7 | 88.7 | 0.9 | −5.0 |
| backend: parts optimized and compiled (8 parts at once, `-O0`) | 15.6 | 17.7 | 1.1 | 2.1 |
| backend: each part | 14.0 to 15.4 | 15.6 to 17.1 | 1.1 to 1.2 | |
| linking | 0.9 | 6.5 | 7.2 | 5.6 |

## 5. What the ratios say

These ratios do not depend on the machine's load, because the two builds ran together. As a whole, the native compiler takes 3.9 times the CLR's time.

**LLVM's own work takes the same time natively.** The verifier, the bitcode, `llvm-split` and the parts run at 0.9 to 1.2 times the CLR's. That work is native code in `LLVM-C.dll` and `llvm-split.exe` for both compilers. The parts run at once natively too, each in about the CLR's time: SelfHost's old note that natively they were compiled one after another no longer holds, and has been corrected.

**The compiler's own code runs 3.5 to 7.4 times slower natively.** That is the C# frontend's lowering (4.4), the backend's IR (4.4), the lifetime lowering (3.5) and specialization (6.2). Roslyn's parsing (2.9) and binding (1.7) come off better. Natively, Roslyn binds on one thread (`concurrentBuild: !Native`), and the CLR on several, so binding's ratio includes that.

**What writes HNIR's listings is 12 to 23 times slower natively.** The listings' text writer runs at 12.6 and 22.7. Pruning's stage runs at 13.5. Besides pruning, it reads and writes the module's binary form between stages, and the measurement does not split the two; the CLR does all of it in 12 s.

**The core.** Stage 1 is a new compiler, so it made the core's `.nlib` in its first build: the cache's file was written at 07:14, about 70 s into the first module's build. After that it read the `.nlib` in about 8 s per build, against 0.8 s for Stage 0, whose `.nlib` the in-process build had made. Stage 2 makes the core once more.

**Memory.** The native joining build peaks at 20.5 GB working set and 21.0 GB commit, in the backend. The CLR's peaks at 12.4 GB.

## 6. The three costliest stages, and their tasks

Ranked by how much more time the native build spends than the CLR's at the same time (native − CLR):
1. the backend (+885 s, nearly all of it `backend: IR`);
2. the frontend (+516 s, most of it the lowering and the core);
3. specialization (+330 s, with its listing).

Pruning comes next (+155 s); the third task takes in its handoff.

Each task below is written for `TO-DO.md`.

### Self-Hosting: The Backend's IR Natively at Speed

Found on 2026-11-12 (TO-DO "Self-Hosting: Where Stage 2's Time Goes"; `Documents\Self-Hosting-Stage-2-Time.md`): Stage 1, building Stage 2's modules, spends 1,104 s in `backend: IR` against 251 s for Stage 0's `ncs` on the CLR building the same modules at the same time (`tests\SelfHost --stage-times`). That is 4.4 times, 853 s more, and a third of the native build's 2,650 s. LLVM's own steps take the same time natively (`LLVM verifies`, `bitcode written`, `llvm-split` and the parts, 0.9 to 1.2 times). So the time is the backend's own code, `Lowering` in `src\core\NativeCompiler.LLVM\Lowering`, run natively, with its calls into LLVM-C. Done when:
- the cause is measured: where the native backend's time goes, whether retains and releases, first-use checks, the names and strings it makes for LLVM, its dictionaries' lookups, or something else;
- `backend: IR` natively takes at most twice the CLR's time in `--stage-times`;
- nothing the compiler writes changes: Stage 0's and Stage 1's listings of the compiler equal, NativeExecution as before.

### Self-Hosting: The C# Frontend's Lowering and the Core Natively at Speed

Found on 2026-11-12 (TO-DO "Self-Hosting: Where Stage 2's Time Goes"; `Documents\Self-Hosting-Stage-2-Time.md`): Stage 1's frontend takes 700 s against 184 s for Stage 0's `ncs` on the CLR building Stage 2's modules at the same time (3.8 times, 516 s more). Of it:
- `frontend: lower` is 380 s against 86 s (4.4 times, 294 s more);
- `frontend: core` is 96 s against 3 s: the new compiler made the core's `.nlib` once, in about 70 s, then read it in about 8 s per build against 0.8 s;
- parsing is 64 s against 22 s (2.9 times);
- binding is 104 s against 63 s (1.7 times, on one thread natively).

Done when:
- the cause of the lowering's time is measured: the C# frontend's own code run natively (`Lowering`, in the frontend's `Lowering` folder), or the Roslyn semantic queries it makes;
- `frontend: lower` natively takes at most twice the CLR's time in `--stage-times`;
- reading a core's `.nlib` natively takes at most twice the CLR's time;
- nothing the compiler writes changes.

### Self-Hosting: Specialization and HNIR's Forms Natively at Speed

Found on 2026-11-12 (TO-DO "Self-Hosting: Where Stage 2's Time Goes"; `Documents\Self-Hosting-Stage-2-Time.md`): Stage 1's specialization stage takes 382 s against 52 s for Stage 0's `ncs` on the CLR building Stage 2's modules at the same time (7.4 times, 330 s more). Of it:
- the specializer with its verification is 284 s against 46 s (6.2 times);
- its listing (`specialized listing`, `HnirText`) is 82 s against 3.6 s (22.7 times).

The same text writer takes 25 s against 2 s for the frontend's listing (12.6 times). Pruning's stage takes 167 s against 12 s (13.5 times); it reads the module in HNIR's binary form, prunes, and writes it for the next stage (`DriverOptions.Stage`, `HnirBinary`). Done when:
- the causes are measured;
- specialization natively takes at most twice the CLR's time in `--stage-times`;
- the listings and the binary form's reading and writing take at most three times the CLR's;
- nothing the compiler writes changes: the listings are byte for byte the same.

## 7. Other findings

- **Stage 0's build in modules waits for nothing.** `--stage2` runs Stage 0's build in modules (676 s here) before Stage 1's, only to compare its listing with Stage 0's of the whole. Run beside Stage 1's, as `--stage-times` runs it, it would take none of Stage 2's wall time. Since TO-DO "Self-Hosting: Stage 2's Steps Side by Side", `--stage2` runs it beside Stage 0's build of Stage 1, with the other steps that do not depend on each other (`tests\SelfHost\implementation.md`, "Stage 2"): under the same load, Stage 1's build of Stage 2 ended 1,719 s sooner (`tests\SelfHost\HANDOFF.md`, Validation).
- **Stage 0's build of Stage 1.** This is the CLR, the whole compiler at `-O2` in 16 parts, 915 s. It spends:
  - 335 s in `backend: IR`;
  - 177 s in `llvm-split`, one process over the whole module;
  - 168 s in the parts, whose time is that of the slowest part: part 15 took 168 s, the others 49 to 102 s.

  One part came out of `llvm-split` taking much longer than the others; the measurement does not say why.
- **A new native compiler makes the core once.** About 70 s, for Stage 1 and again for Stage 2.

## 8. Running it again

To profile a native compiler as well, link it with the linker's map, which names the sampled addresses: `tests\SelfHost --map` (with `--stage-times` or alone) writes `work\ncs.map` beside Stage 1, and `ncs --map` does so for any build (TO-DO "Platform: A Linker Map Without --trace"). The map changes nothing in the compiler; a `--trace` build, which writes one too, checks its frees in every retain and release and keeps freed objects, so its profile is not the plain compiler's.

Build the solution, then run `dotnet run -c Release --project tests/SelfHost -- --stage-times`. In a worktree, keep `upstream\roslyn` and `upstream\runtime` as junctions (the root `implementation.md`'s trap "The Roslyn extraction belongs to the checkout that made it"). The report is printed and written to `tests\SelfHost\bin\Release\net10.0\work\stage-times.md`. It takes about an hour under load: Stage 0's build of Stage 1, then the four modules.

## 9. The backend's IR after its task

TO-DO "Self-Hosting: The Backend's IR Natively at Speed" and TO-DO "Backend: One Verification of a Module the Driver Has Just Verified" (2026-11-12, ATLAS, on `claude/backend-ir-next`). The measurements were made before the branch was rebased onto main, on its commits' earlier hashes (f91fb8f8, c5926d8d, b3fb8444, 92b9ee14 and 11650e48), with "Native C#: typeof Without a Walk" under them; the hashes below are those of the branch stacked on `claude/specialize-speed` (81db76ca).

**How the causes were found.** A sampling profiler (a scratch tool, not in the repository) was attached to Stage 1 building the joining module, and the linker's map of that Stage 1 named the addresses. Each round fixed the largest share and profiled again.

**The causes**, in the order the profiles found them:
1. `DeclareClasses` scanned the module's functions for each class, looking for its virtual functions and destructor. That was quadratic and took most of `backend: IR` natively (8f09143b).
2. `VariantSources` scanned every interface of the module for each interface it was asked about (13% after the first). Now it looks among the specializations of the interface's own definition, kept by depth (05869f41).
3. `AllStatements` walked each function's statements in nested iterators, so each statement cost a step per level of nesting (9%). Now its statements wait on a stack of their own (05869f41).
4. Each allocation asked again for each class's COM interfaces, and the bodies were walked again for regions, tries and the processor versions. Now one survey of the bodies (`BodySurvey`) answers these, and the interfaces are kept (05869f41, 4b78f0e4).
5. `Backend.Run` verified the module again after the driver had verified it. That was 29% of the backend's stage in a profile, outside `backend: IR`, which starts after it. Now the driver tells the backend that the module is verified (5070cc75).
6. The core's `ImportMarshalling.Utf8` copies each string that a `[LibraryImport]` call passes. It copied every name the backend gives LLVM-C, nearly all of them empty, through `Encoding.UTF8`'s char array and byte array into a block of `LocalAlloc`'s, freed after the call. Now an ASCII string goes char by char into the thread's buffer. Alongside it, `Counting`'s `CountedParts` walked a struct's fields in LINQ at every copy, retain and release; now they are kept per type (b35d1daa). The profile charged 7% to the first and 6% to the second. The first's heap calls were not charged to it, since the profiler walks no stack through `ntdll`, and the measured gain was much larger than 7%.

Each of the first four was as slow on the CLR, relative to the rest. Stage 0 building the compiler module at the same time with the backend as of the first commit alone and with the second's too, took 36.7 s and 18.2 s in `backend: IR`.

**Output unchanged.** Stage 0 with the backend as of the first commit alone and with the whole task's builds Stage 2's compiler module to the same listings and objects, and to an executable that is the same apart from its time stamp. A program with the whole core builds to the same objects at `-O0` and `-O2`.

**At the same moment, natively.** Two Stage 1s built Stage 2's compiler module from the same response file at the same time, from 16:18 to 16:32 under the load of other agents' checks. One had the backend as of the task's first commit alone, the other the whole task's. Both also had specialization's work in progress (25a318f9) and the default equality's (`claude/equality-default`).

| | the first commit's backend | the whole task's |
|---|---|---|
| `backend: IR` | 168.1 s | 43.2 s |
| the backend's stage | 408 s | 266 s |
| the backend's stage outside its timed steps (the verification, among others) | 47 s | 22 s |
| the backend's peak commit | 19.0 GB | 14.6 GB |
| the build | 793 s | 656 s |

**Against the CLR.** `--stage-times` ran on the same code (b969283c), from 16:33 to 16:50 under load. Compared with this report's sections 3 and 4:

| | this morning: CLR s | native s | native/CLR | after the task: CLR s | native s | native/CLR |
|---|---|---|---|---|---|---|
| `backend: IR` | 250.6 | 1,103.8 | 4.4 | 17.6 | 49.1 | 2.8 |
| the backend's stage | 398.9 | 1,284.1 | 3.2 | 260.6 | 246.0 | 0.9 |
| the compiler module | 530.4 | 2,070.1 | 3.9 | 352.3 | 523.5 | 1.5 |
| the four modules | 676.1 | 2,650.1 | 3.9 | 487.3 | 1,003.9 | 2.1 |

The native peak working set of the compiler module went from 20.5 GB to 13.1 GB. The CLR's times are those of the same run, not this morning's. `llvm-split` took 179.6 s for the CLR and 113.9 s natively in that run, so the backend's stage came out faster natively. The listings of Stage 0 and Stage 1 in modules were equal.

The task's bar is `backend: IR` at most twice the CLR's, which would be 35 s natively; it took 49.1 s. That bar is not met.

**What remains.** A Stage 1 of the same code, linked with a map, was sampled while it built the compiler module at 17:05. Its lowering took 31.5 s in that run, and 1,938 samples fell in it. By the function the time was spent in, they give:
- **retain and release, 40%**: `__nc_release` 22%, `__nc_retain` 18%, and the interfaces' under 1%. Each is a call, a read of the object's descriptor and an atomic add. A quarter of them come from the lookups of dictionaries keyed by strings (`HashTable<T>.Find`), which retain and release the key.
- **LLVM-C, 18%.**
- **the heap (`ntdll`), 10%.**
- **strings' hashing, 8%**: `OrdinalComparer.GetHashCode` and `HashTable<T>.Find` itself.
- **type tests (`__nc_is_instance`), 5%**, a third of them from `Nodes.AddChildren`.
- **the backend's own code and the rest, 17%.** Among it, a `FailFast`'s constant message is made one byte constant at a time (`TraceWrite`, 5% with what it calls). The task "Backend: A FailFast's Constant Message as One Constant" made it one constant by one call; two Stage 1 compilers, without it and with it, building the compiler module side by side under load took 251.1 s and 259.2 s, then 238.3 s and 241.1 s, in `backend: IR`, so the gain is within those runs' noise rather than 5%.

LLVM-C's calls are the same for both compilers. At the run's 49.1 s natively they are about 9 s, so they are also about 9 s of the CLR's 17.6 s. That leaves about 9 s of its own code on the CLR against about 40 s natively. Twice the CLR's is 35 s: with retain and release halved, `backend: IR` would still take about 39 s. What would reach the bar lies in the runtime, the lifetime lowering and the core rather than in the backend's algorithms: retains and releases that a borrowed reference does not need, such as a dictionary's key during a lookup, cheaper counts, and the core's hashing of strings.
