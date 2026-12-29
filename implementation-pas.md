# DevTools — Native Pascal — Implementation

What applies to the Pascal line of the Native Compiler Platform as a whole: its product, layout, decisions, conventions and known traps. It is the Pascal line's counterpart of the root `implementation.md`, which still governs everything shared (the platform, the environment, the general traps): read that first. The state of the work is in `HANDOFF-PAS.md`, the tasks in `TO-DO-PAS.md`, the finished ones in `DONE-PAS.md`; the language is `Documents\pascal\Native-Pascal-Dialect.md`.

------

# 1. Product

**Native Pascal** (the name of the Pascal branch, Plan §16, item 21) compiles **Delphi 13** (the user's decision; the dialect document) to native executables and dynamic libraries for Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`) through the shared `NativeCompiler.Platform` library shared with Native C#: HNIR, the specialization pass, the lifetime lowering, LLVM 23, and `lld-link` / `ld64.lld` (`llvm-lipo`) / `ld.lld` (Plan §8A, NC-010; Plan §16, item 14). Its compiler is **`npas.exe`** (the user's name), its parser **Aster** (the user's name, by analogy to Roslyn), written for the platform, since no Roslyn exists for Object Pascal.

The user's decisions of 2026-11-05 (TO-DO-PAS "Start the Project"):

- **The dialect:** the latest Delphi (13), without unnecessary limitations; helpers as many as C#'s extension methods. This settles Plan §16, item 17.
- **The extensions** (TO-DO-PAS "Native Pascal: Limitations Compared With C#", updated 2026-11-22 and 2026-12-17): helpers follow Delphi's nearest-helper rule (user decision, 2026-11-22); generic routines outside classes; generic interface methods and generic virtual methods; `try … except … finally … end`; exception filters (`on E: T when C do`); `case` over strings; units of one name from two modules and C# namespaces as units; and multi-file partial units, partial classes, and optional partial methods (`Documents\pascal\partial-classes-v1-draft.md`, approved 2026-12-17). Kept as Delphi has them: operators in records only, single-cast method pointers. Later, each a task of its own: generic math, and C#'s iterators, `async`, queries, interpolation, patterns, tuples, nullables and the null operators. The dialect document, sections 3 and 4, is the specification.
- **The run-time library** is written in Native Pascal in `NativePascal.Helpers` (the same answers, item 10).
- **The schedule:** now, after Native C#'s Stage 2 self-hosting (Plan §16, item 19). The Plan's preconditions hold: the frontend contract and the shared IR have executable conformance tests (`tests\FrontendContract`, `tests\IRVerifier`), and the C# bootstrap is done, so two frontends are not built during it (Plan §8A.7).
- **Aster replaces Roslyn**, not the platform: the frontend plugs into the same contract (`ILanguageFrontend`) and driver as Native C#'s.
- **Licensing:** no Free Pascal or Delphi source is copied (the dialect document, section 5).

The layout of classes and records (the user's answers of 2026-11-15, (a) to TO-DO "Native Pascal: Classes Laid Out by dcc64's Rules or the Platform's" and A7 (b) to question 7 of "Platform: Object Model Part 1, the Class Side and HNIR's Class Handle": "The platform's truth trumps language conventions"; TO-DO-PAS "Native Pascal: Classes Laid Out by the Platform's Rules"):

- **Classes by the platform's rules:** a class's fields where the platform puts them, as it puts a C# class's, in declaration order at their natural alignment, with no padding of Delphi's and no bytes for the interfaces a class lists; `InstanceSize` the bytes the platform allocates (the descriptor's word -16, its hidden COM fields included), the number Native C# reads too. npas computes neither: the run-time type information takes a field's offset from HNIR's `FieldOffset`. The dialect document, section 2, and the Language Reference, section 3.5, item 1.
- **Records, packed records and `{$A}` as Delphi lays them out**, since they meet Windows' APIs and files (but for an interface's 16 bytes, a method pointer's 8 and a counted field packing misaligns: the Language Reference, sections 3.1 and 16).
- **A method pointer the platform's delegate, 8 bytes, wherever it is** (TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type Beside Its Value's Bytes", by the same rule): `SizeOf` of its type, a record's field and a static array's element take 8, as a local and a class's field do, where Delphi's take `TMethod`'s 16; `TMethod` keeps its 16, and `TMethod(E)` and `TNotifyEvent(M)` convert one to the other. `System.Generics.Defaults` compares and hashes a method pointer by its object and code, a plain procedural value by its code. The Language Reference, sections 3.1 and 16, item 27.

------

# 2. Projects and Their Documents

In `src\frontends\pascal` (the user's layout, after `src\frontends\csharp`), each in `DevTools.slnx`:

| Folder | What | Documents |
|---|---|---|
| `NativePascal.Parser` | **Aster**: Delphi source to a full-fidelity syntax tree; references nothing of the platform | its `implementation.md` and `HANDOFF.md` |
| `NativePascal.Frontend` | The frontend: Aster's trees bound and lowered to HNIR (`PascalFrontend`, an `ILanguageFrontend`) | its `implementation.md` and `HANDOFF.md` |
| `NativePascal.Compiler` | `npas`, the command line over the driver | its `implementation.md` and `HANDOFF.md` |
| `NativePascal.Helpers` | The run-time library's units, in Native Pascal (`Units\System.pas`, …), and `RuntimeLibrary`, which finds them | its `implementation.md` and `HANDOFF.md` |
| `tests\PascalParser` | The checks of Aster: a console program that returns 1 if any check fails; its corpus and tree snapshots in `corpus` (`--update` rewrites them) | `NativePascal.Parser\implementation.md`, section Checks |
| `tests\PascalSemantics` | The checks of the frontend's semantic model: a console program that returns 1 if any check fails; its corpus of programs with their diagnostics' snapshots in `corpus` (`--update` rewrites them) | `NativePascal.Frontend\implementation.md`, section Checks |
| `tests\PascalExecution` | The checks of programs: each of `programs` built by the frontend and the driver at -O0 and -O2, run, and its output and exit code compared with its last comments; npas's command lines on `command-line`; a console program that returns 1 if any check fails | `NativePascal.Frontend\implementation.md`, section Checks |
| `tests\PascalNative` | `npas` built natively by Stage 0 from its own C# source, and checked: its imports, and a program it builds against Stage 0's build of it; `tests\PascalExecution --compiler <npas.exe>` runs the Pascal checks through it | its `implementation.md` and `HANDOFF.md` |
| `tools\AsterSyntax` | Writes Aster's node classes from `Syntax.txt` (Python); `--check` says whether they are up to date | its `README.md` |
| `tools\VclCompile` | Compiles the VCL with `npas` from a Delphi installation, into the git-ignored `tools\VclCompile\out`, and reports what `npas` says (Python; TO-DO-PAS "Compile VCL"); not among the checks, since it needs Delphi | its `README.md` |
| `tools\WinapiGenerator` | Writes Native Pascal's Windows units from Microsoft's Windows metadata (its input only, fetched on demand by its `fetch.py` under the Windows SDK's terms into its git-ignored `packages`, never committed or redistributed), with Delphi's names and choices, into the run-time library's folder `src\frontends\pascal\NativePascal.Helpers\Units`, where they are committed as plain Pascal source holding everything the builds need, so that nothing but the generator reads the metadata, and its report into the git-ignored `tools\WinapiGenerator\out`; to try a change first, `--out tools\WinapiGenerator\out` writes the units there, for its `check.py` and the VCL tool's `--winapi` (C#; TO-DO-PAS "Compile VCL: Microsoft's Windows Metadata and the Winapi Units Generated From It"); not among the checks, since it needs the metadata | its `README.md` |
| `Documents\pascal` | The dialect, npas's user manual (`NPAS-User-Manual.md`), the language reference (`Native-Pascal-Language-Reference.md`: how Native Pascal differs from Delphi 13) and the tutorial (`Native-Pascal-Getting-Started.md`); `tests\PascalExecution` builds and runs their examples | — |

------

# 3. How the Pascal Line Is Worked

- **Landing directly on `main` (user decision, 2026-12-13):** the former `pascal-frontend` branch ended after `4b8d6960e` (2026-12-04) and was deleted locally and on `origin`. Pascal tasks land on `main` like any other task: each task is done on a branch of its own off `main` (`claude/pas-…`) in a worktree under `artifacts\` (with junctions for `upstream\roslyn` and `upstream\runtime` as the root `implementation.md`, section 6, describes), fast-forwarded into `main` (`git merge --ff-only`, rebasing onto `main` first if needed), the branch deleted, and `main` pushed to `origin` (`AGENTS.md`, section 16).
- **The live to-do list** is `TO-DO-PAS.md` in the main checkout, beside `TO-DO.md`, where the user edits it; `DONE-PAS.md` sits beside it. Both are edited only in the main checkout on `main`, and the main checkout is never switched to another branch (`implementation.md`, section 7). Tasks follow `AGENTS.md`, section 19, with `TO-DO-PAS.md` for `TO-DO.md` and `DONE-PAS.md` for `DONE.md`.
- **Separate documents:** `implementation-pas.md`, `HANDOFF-PAS.md`, `TO-DO-PAS.md` and `DONE-PAS.md` at the root hold what is specific to the Pascal line; the projects' own documents are in their folders.
- **Checks after each task**, of these those the change could affect (`tools\Checks\landing-checks.ps1`; the user, 2026-12-29): `DevTools.slnx` in Release, the Pascal checks (`tests\PascalParser`, `tests\PascalSemantics`, `python tools/AsterSyntax/generate.py --check`, `tests\PascalExecution`), and where the Pascal line's C# or the platform changed, `tests\PascalNative` (with `--platform-dir` against `tests\SelfHost`'s shared platform DLL) and `tests\PascalExecution --compiler` through the native `npas`. For shared platform changes (`src\core`) or full landing verification, follow the root `implementation.md`, section 8 (the landing tiers; `ParserNative` and `SelfHost` run in a worktree as well once its `upstream\roslyn` and `upstream\runtime` junctions are in place, `implementation.md`, section 6).

------

# 4. Conventions

- **Diagnostics** keep DCC's identifiers where Delphi has one for the same error (`E2029` "'%s' expected but '%s' found", `E2003` "Undeclared identifier"), so that Delphi's users know them; Native Pascal's own are `NP` codes (`NP0001`, a construct not lowered); the platform's stay `NCP`.
- **The language's identifiers** at the contract: `native-pascal`, dialect `delphi-13`.
- **C# that `ncs` can compile.** The Pascal line's C# is written so that the platform builds `npas` natively (`tests\PascalNative`, TO-DO-PAS "npas Natively"): what `Documents\Native-CSharp-Language-Reference.md` allows and the native core provides (what the native build found missing, `tests\PascalNative\implementation.md`, "The C# the Pascal line writes"), no reflection, and no garbage in what runs per token or node (the root `implementation.md`, the trap "Garbage on the CLR is memory natively").

------

# 5. Known Traps

- **`TO-DO-PAS.md` and `DONE-PAS.md` are committed in the main checkout, on `main`**, by name only, and task branches are never checked out in the main checkout: the user's live copies would be replaced (the root `implementation.md`, section 7). Work on Pascal tasks in worktrees under `artifacts\` (removing `upstream\roslyn` and `upstream\runtime` junctions with `cmd /c rmdir` before rebasing or removing the worktree).
- **Git Bash's `sed -i` writes LF.** It turns a CRLF file's line ends into LF: edit the repository's CRLF files with a script that keeps them (Python with `newline=''`), or check the ends afterwards.
- **A brace in a `{ }` comment ends it.** Pascal's comments do not nest: `{ off by default ({$Q-}) }` ends at the `}` after `$Q-`, and what follows is source. Write a directive's name without braces in a comment (`$Q-`), or use `(* *)` around one with braces.
