# Audit of the Project's Current State, 2026-12-12

An audit of the DevTools repository as it stands on 2026-12-12, at `main` 8252eb47b (`origin/main` the same), against the rules in `AGENTS.md`, `TO-DO-INSTRUCTIONS.md`, `implementation.md` and `implementation-pas.md`. It covers four areas, one section each: git and the workspace (section 1), the documents against the source tree (section 2), task tracking and the handoffs (section 3), and the build, main's checks, licensing and the code rules (section 4).

The audit changed nothing in the repository except adding this file. Its one write besides this file was a Release build of `DevTools.slnx`, which rewrote `bin` and `obj`. Every finding has its evidence beside it: paths, commands or commit hashes. Where something could not be confirmed, it is listed under "Not verified" in its section. Machine names appear without their digits, as `AGENTS.md` section 16 asks, and the personal and network details that one finding is about are not repeated here.

## Summary

| Section | High | Medium | Low |
|---|---:|---:|---:|
| 1. Git and workspace hygiene | 1 | 6 | 3 |
| 2. Documents against the source tree | 1 | 9 | 7 |
| 3. Task tracking and handoffs | 1 | 9 | 2 |
| 4. Build, checks, licensing and code rules | 2 | 3 | 3 |
| All | 5 | 27 | 15 |

Some findings are the same problem seen from two areas. They keep both numbers, so each section reads on its own.

The Release build is clean: 0 warnings and 0 errors, incremental and after a full rebuild (4). The pins all match their submodules and packages: Roslyn, dotnet/runtime, CORE-MATH, runtime pack 10.0.12, WiX 5.0.2 and the toolchain hashes (2). `decision_inventory --check` passes (2). Every commit since 2026-12-02 has the committer the new section 16 names (1). `AGENTS.md` and `TO-DO-INSTRUCTIONS.md` are identical to their masters (2).

### What matters most

1. **`main`'s code is unverified, and its record says otherwise.**
   - Main's checks last ran on 4ee31c93b, on 2026-12-07. Since then, 26 commits under `src`, `runtime`, `tests`, `tools` and `libraries` have landed and been pushed. They include win-arm64 Parts 1 to 5, the GUI's prerequisites and the compilers' new banner (4.1, 3.1).
   - NativeExecution has failed in every run of main's checks since 2026-12-04, on `directory-infos` and once on 3 checks. No task exists for it, and `HANDOFF.md` reports the run as passed (4.2, 3.2).
   - `Native.UI.Windows` is built into the packages, but neither check script builds it or runs its suites (4.5).
   - Tasks were marked done on targeted suites only, and two were marked done with questions still open (3.1, 3.5).
2. **The workspace holds a trap that could delete the main checkout's submodules.**
   - 355 leftover worktrees under `artifacts\` still have junctions into the main checkout's `upstream\roslyn` and `upstream\runtime`, 710 junctions in all. Deleting such a worktree the ordinary way deletes through them (1.2).
   - `artifacts\` holds 1,070 GB: 359 worktrees from November, and 92 GB of scratch folders (1.1).
   - 382 `claude/` branches remain. 26 of them hold 40 commits that are not found in `main`, which the user should see before anything is deleted (1.4).
3. **The goals and the design documents no longer describe the project.**
   - The goals still say Windows x64 only for now, and that the GUI and IDE wait. `main` now has macOS, win-arm64, and `Native.UI.Windows` with a form designer, all built from the user's own tasks. The goals win over every other document by `implementation.md` section 4, and only the user changes them (2.1).
   - `implementation.md`, `implementation-pas.md`, `README.md` and the Plan repeat the old scope (2.2, 2.3).
   - GUI v2's approval is recorded only in the commit that built it (2.12).
   - The new two-line banner of `ncs`, `npas` and `ncp` changes their output, a contract by `AGENTS.md` section 5, and no approval of it is recorded (4.4, 3.9).
4. **The records lose what the next agent needs.**
   - Since 2026-12-04, tasks were moved to `DONE.md` and `DONE-PAS.md` as rewritten summaries. 19 tasks lost about 77 KB of done conditions, dated history and the user's answers (3.3).
   - The root `HANDOFF.md` is stale: it names a sync point 102 commits back. It has become a diary, and it holds an SSH login with a LAN address (3.6).
   - The projects' `HANDOFF.md` files are diaries of 70 to 117 KB that name deleted branches (3.7).
   - LLVM 23.1.4's AArch64 workarounds are recorded in no `implementation.md` (3.8).
   - The Pascal line's workflow documents still describe the `pascal-frontend` branch, which stopped on 2026-11-30 (2.10, 1.6, 3.10).
   - The tiers of main's checks are written only in `HANDOFF.md`, `implementation-pas.md` and an agent's memory, not in `implementation.md` section 8, where `TO-DO-INSTRUCTIONS.md` looks. Their "Stage 2 before a push" clashes with the new rule to push after every landing (2.9).
5. **One notice is inaccurate.** The macOS packages ship a `libLLVM.dylib` that `tools\fetch-toolchains.sh` links itself, with whatever `libzstd.a` Homebrew has, or a stub. `THIRD-PARTY-NOTICES.md` calls it LLVM's unaltered release, and the archive's SHA-256 is not pinned (4.3).

### What to do, in order

1. **Verification.**
   - Run main's checks with `--stage2` on `main` as it is.
   - Make `directory-infos` a task. The finding puts the failure down to a Windows update, so the task should confirm that and fix or adapt the test.
   - Correct `HANDOFF.md`'s "passed".
   - Add the `Native.UI.Windows` build and suites to `tools\Checks`.
2. **The user's decisions.** None of these can be made by an agent:
   - the goals' scope, against macOS, win-arm64 and the GUI;
   - the banner on the compilers' output: keep it or remove it;
   - recording GUI v2's approval;
   - win-arm64's two open questions;
   - which of the 26 branches with commits not in `main` to keep.
3. **The workspace.** Remove the leftover worktrees with a script that removes each worktree's junctions first (`cmd /c rmdir`), checks that none is left, and only then removes the worktree. Do not delete `artifacts\` folders directly. Then delete the branches already in `main`.
4. **The records.**
   - Restore the lost parts of the 19 done tasks from git history.
   - Rewrite the root `HANDOFF.md` as the current state only, without the login and address.
   - Trim the projects' handoffs.
   - Move the AArch64 traps into the LLVM backend's `implementation.md`.
   - Bring `implementation-pas.md` section 3 to how Pascal work lands now.
   - Write the check tiers into `implementation.md` section 8, reconciled with pushing after each landing.
   - Write `DONE.md`'s machine names without their digits (1.7).
5. **The macOS notice.** Pin the archive's hash, record how the dylib is linked and with what, and correct the notice (4.3).

Section 3 also reports that the three tasks this conversation left open on 2026-11-30 landed later:
- the named-module dependency, in 76060aa31;
- the uncounted store, in fc96a3c52;
- CSpeed's generics program, in e741b97a4.

"Access Violation" Part 1 landed rebased (f14cee2f5 to 6eb070896). But the check it failed, `debug-information-same-code`, was loosened to ignore `nop`s, which its task said to settle with the user (3.4).

## 1. Git and workspace hygiene

Measured on 2026-12-12 in `D:\PROJECTS\DevTools` (main checkout on `main` at 8252eb47b), read-only. The raw lists behind the counts are in `D:\Temp\Andrew\claude\d13a423d2e3aeb3b\39b25adb-9361-4381-b7ef-a7634a2d72db\scratchpad\audit\a1` (`worktrees.txt`, `branches.csv`, `junctions.txt`, `sizes.csv`, `log300.txt`, `pushdelay.txt`, `atlas-grep.txt`).

### 1.1 `artifacts\` holds 1,070 GB in 4.1 million files: 359 leftover worktrees and 46 scratch folders (Medium)

`git worktree list --porcelain` lists 360 worktrees: the main checkout and 359 under `D:\PROJECTS\DevTools\artifacts` (none prunable, none locked). `artifacts` has 405 subfolders; summed without following junctions (`a1\sizes.ps1`, .NET enumeration skipping reparse points), they hold 1,070.1 GB in 4,075,063 files: 978 GB in the 359 worktrees (most of the `pascal-stack*` worktrees are 5.4 to 5.5 GB each, `m10` 7.0 GB) and 92 GB in the 46 folders that are not worktrees. Drive D: has 2,338 GB used and 1,388 GB free (`Get-PSDrive D`), so this one folder is close to half of the drive's use. Every worktree's branch tip is dated 2026-11-09 to 2026-11-30 (`branches.csv`), so none of them holds work of December: they are the Pascal line's and the C# line's task worktrees of November, never removed when their tasks landed.

`AGENTS.md` section 14 asks that the scratch folders and temporary outputs made for a task be deleted before the task ends, and section 16 that a task's branch be deleted once it lands; a worktree keeps its branch checked out, so neither was done for these. It matters: the disk use is about a terabyte, each worktree carries junctions into the main checkout (1.2), and a git command that walks all worktrees, or a tool that scans `artifacts`, is slowed by them (`implementation.md` section 6, "The Roslyn extraction belongs to the checkout that made it", notes an 18-minute rebase in one such worktree).

None of them holds uncommitted work worth keeping (`a1\wtstatus.ps1` and `a1\dirty.ps1`: `git -c diff.ignoreSubmodules=all status --porcelain --ignore-submodules=all` in each, with `GIT_OPTIONAL_LOCKS=0`): 314 are clean, none has an untracked file that is not ignored, 43 (`pascal-stackai` to `pascal-stackdm`, `pascal-com3`, `pascal-gap1`) have only the four gap reports under `tools\RoslynDependencyAudit\reports` rewritten by a gap-report run (33 to 50 lines each, which `implementation.md` section 6 says to restore), and `pascal-overloads2` (227 corpus `.diagnostics` files) and `pascal-decls5` (`Parser.Units.cs` and 7 corpus files) show as modified with an empty `git diff --shortstat`, line endings only.

What to do: have the user approve a cleanup, then for each worktree whose branch is in `main` (1.4) remove its two junctions with `cmd /c rmdir`, then `git worktree remove`, then `git branch -d`; keep `artifacts\m10-measure` (main's checks write there) and anything the user names. The biggest scratch folders are `artifacts\split-compare` (71.6 GB, 2026-11-16; by its file names, `ne-before.txt`, `ne-after.txt`, `build-before.txt`, a before/after comparison of NativeExecution), `artifacts\m10-measure` (17.6 GB, holds main's checks' logs, in use), `memory-run`, `memory-stage1`, `memory-native` (2.2 GB together, 2026-11-05), `pascal-modes` (0.9 GB), `ncp-dist`, `ncp-dist-package`, `ncs-layout`, `ncs-layout-package` (1.6 GB, packaging sandboxes of 2026-11-19 and 2026-12-10); 22 of the 46 hold no file at all (`answers`, `gendecimal`, `landing19`, `objbase2`, `nlib2`, `bisect6c` and others, named like task worktrees), and a 23rd, `avpart1`, holds only a junction (1.3). Nine loose report files sit in `artifacts` itself (`avdesign-report.md`, `finalreturn-report.md`, `mathdesign-report.md`, `flaky-report.md`, `given-results-report.md`, `coremath1-report.md`, `gapfail-test.log`, two `.wsb` sandbox files).

### 1.2 355 worktrees keep junctions into the main checkout's `upstream\roslyn` and `upstream\runtime` (High)

Of the 359 worktrees, 355 have both `upstream\roslyn` and `upstream\runtime` as junctions to `D:\PROJECTS\DevTools\upstream\roslyn` and `D:\PROJECTS\DevTools\upstream\runtime`: 710 junctions (`a1\junctions.txt`, from `Get-Item` on each folder's `upstream\roslyn`, `upstream\runtime`, `upstream\core-math` and `toolchains`; for example `artifacts\pascal-across1\upstream\roslyn` is `Junction D:\PROJECTS\DevTools\upstream\roslyn`). Only `m10`, `pascal-objcast`, `pascal-setalign` and `pascal-sizeof` have plain folders there. `implementation.md` section 6 ("The Roslyn extraction belongs to the checkout that made it") makes such junctions for a worktree's checks, and says to remove them with `cmd /c rmdir` before `git worktree remove`, "so that it cannot reach into them", and never by deleting their contents, "which are the main checkout's".

Left in place 355 times, they turn any careless cleanup of `artifacts` (a recursive delete that follows junctions, or a `git worktree remove` of a worktree whose junctions are still there, which `implementation.md` warns against) into a deletion of the main checkout's Roslyn submodule, with its build products and extraction, and of the runtime submodule's checkout. Restoring them takes a re-checkout of the submodules and long audit runs (`run-parser-audit.sh`, `run-compiler-audit.sh`), and the SDK that Roslyn's build installs into `upstream\roslyn\.dotnet` needs the network. It is a standing risk to work, and the cleanup of 1.1 has to pass through it 355 times, hence High. What to do: remove the junctions first, worktree by worktree, with `cmd /c rmdir artifacts\<name>\upstream\roslyn` and `...\upstream\runtime`, then the worktrees (1.1). A small script that does exactly that, and refuses a folder that is not a junction, would make the cleanup safe; `tools\Checks\README.md` (line 31) says how to make the junctions by hand, and nothing in `tools\Checks` removes them.

### 1.3 `artifacts\avpart1` is a husk holding only a junction to the main checkout's `toolchains` (Medium)

`artifacts\avpart1` is not a registered worktree (no `.git` file, no `.git\worktrees\avpart1`; `git worktree list` does not name it), and its only entry is `toolchains`, a junction to `D:\PROJECTS\DevTools\toolchains` (`Get-ChildItem artifacts\avpart1 -Force`: `l---- toolchains Junction D:\PROJECTS\DevTools\toolchains`, dated 2026-11-30). Its branch `claude/av-part1` is gone, locally and on `origin` (`git branch --list 'claude/av-part1*'`, `git branch -r --list '*av-part1*'`: empty). Its work landed in `main` rebased, on 2026-12-04, as f14cee2f5 to 6eb070896 (authored 2026-11-30); the branch's own commit 1a4ec746a is not in `main` (`git merge-base --is-ancestor 1a4ec746a main`: exit 1). So the worktree was removed with its junction to `toolchains` still in its folder, which `git worktree remove` left behind.

Deleting `artifacts\avpart1` with anything that follows junctions would delete the pinned LLVM and CMake (`toolchains`), which only a download restores (`tools\fetch-toolchains.sh`, needs the network). What to do: `cmd /c rmdir D:\PROJECTS\DevTools\artifacts\avpart1\toolchains`, then remove the empty folder. Related stale references for area 3: `src\core\NativeCompiler.HNIR\HANDOFF.md` line 8 and `src\core\NativeCompiler.Linker\HANDOFF.md` line 8 still say the work is "on `claude/av-part1`, for review and landing" (the HNIR one names 1a4ec746a), though it landed on 2026-12-04; `src\core\NativeCompiler.LLVM\HANDOFF.md` and `src\frontends\csharp\NativeCSharp.Frontend\HANDOFF.md` have the same kind of line.

### 1.4 382 task branches are left, nearly all of them already in `main` (Medium)

`git branch --list` gives 384 local branches: `main`, `pascal-frontend` and 382 `claude/*` branches, every one with its tip in November (2026-11-09 to 2026-11-30), 359 of them checked out in a worktree (`a1\branches.csv`, made by `a1\branches.ps1`). Against `main`:

- 146 `claude/*` branches, and `pascal-frontend`, are ancestors of `main` (`git merge-base --is-ancestor`);
- 8 more have every commit in `main` by patch (`git cherry main <branch>`: no `+` line);
- 202 more have every commit that `git cherry` marks `+` matched by a commit of the same subject in `main`: work rebased or re-stacked with changes before it landed (`a1\subjects.ps1`, `a1\subjects.csv`);
- 26 branches hold 40 commits with no commit of the same subject in `main`. Most are snapshots of work later done another way: `claude/pas-call-errors`, `claude/pas-interface-is-as`, `claude/pas-olevariant-kinds` and `claude/pas-e2036-method-address` end in commits titled "WIP, paused at the user's request" (2026-11-14), whose tasks `DONE-PAS.md` records as done (for example "## [DONE] Native Pascal: OleVariant's Kinds as dcc64's", `DONE-PAS.md` line 3204), and `claude/pas-errs24-wip-1130` ends in "WIP, not built: four diagnostics tasks as left at the weekly usage limit". `claude/roslyn-rehearsal` (worktree `artifacts\m10`, also on `origin`) is the M14 Roslyn upgrade rehearsal, kept apart on purpose (`DONE.md` line 3029, "## Self-Hosting: A Roslyn Upgrade Rehearsal (M14) [DONE]").

`AGENTS.md` section 16 says to delete a task's branch when it lands. 356 of the 382 can go with `git branch -d` or, where a rebase changed their commits, `-D` after the worktree is removed (1.1). The 26 in the last group should be listed for the user before deletion, since some hold unfinished work and none of it is in `main` as such.

### 1.5 17 task branches are on `origin`, against the rule to push `main` only (Low)

`git branch -r` lists 17 `origin/claude/*` branches besides `origin/main` and `origin/pascal-frontend`, as of the last fetch with `--prune` (`origin/main`'s reflog: `pull --ff-only --prune`, 2026-12-12 04:40). Seven are ancestors of `main` (`claude/counted-tasks`, `claude/linq-operators`, `claude/m2-parser`, `claude/pas-stack-diag15`, `claude/self-hosting-stage2-modules`, `claude/string-enum-interfaces`, and `pascal-frontend`); `claude/debug-fail-no-finally`, `claude/landing6`, `claude/pas-binder-diag20`, `claude/pas-binder-diag21` and `claude/pas-stack-diag18` are in `main` by patch; `claude/immutable-trace` (2 commits), `claude/imports-never-call-back` (2), `claude/pas-binder-diag17` (6), `claude/pas-binder-diag19` (4), `claude/timing-checks-under-load` (1) and `claude/roslyn-rehearsal` (1) have commits `git cherry` does not find in `main`. All were pushed between 2026-10-30 and 2026-11-15, under the earlier rules. `AGENTS.md` section 16 now says "Push the main branch only, never a task branch." Deleting them on `origin` needs a push, so it is the user's call; the six with unmatched commits want a look first.

### 1.6 `pascal-frontend` is frozen and its worktree gone, but `implementation-pas.md` still says the Pascal line is worked there (Medium)

`pascal-frontend` (local and `origin`) is at 3cfb994f3 of 2026-11-30, an ancestor of `main` since the merge 4b8d6960e ("Merge the Pascal line (pascal-frontend at 3cfb994f3)", 2026-12-04, Gemini 4 Neon High); `git rev-list --count 3cfb994f3..pascal-frontend` is 0. Since then the Pascal line's work lands directly on `main`: 39 first-parent commits of `main` after 4b8d6960e touch `src/frontends/pascal` (`git rev-list --first-parent --count 4b8d6960e..main -- src/frontends/pascal`), and `artifacts\pascal`, the branch's worktree, no longer exists (`Test-Path artifacts\pascal`: False). Yet `implementation-pas.md` section 3 (last changed 2026-11-30, cd2bdec2e) still says the branch is `pascal-frontend`, held in the worktree `artifacts\pascal`, that each Pascal task lands on `pascal-frontend` and is pushed there, and that "Nothing of the Pascal line is merged into `main` without the user"; `HANDOFF-PAS.md` ("Updated: 2026-11-17") describes `pascal-frontend` at f06396b4. The next agent on the Pascal line would follow a workflow that is no longer used. What to do: ask the user whether the separate Pascal line has ended; if so, rewrite `implementation-pas.md` section 3 and `HANDOFF-PAS.md` to say that Pascal work lands on `main` like any other task, and retire `pascal-frontend`.

### 1.7 Machine name in full: 358 lines of `DONE.md` and one line of a project handoff (Medium)

`git grep -n -I -E 'ATLAS[0-9]+' main -- . ':!upstream'` finds 359 lines, all naming `ATLAS<digits>`: 358 in `DONE.md` (for example line 2564, "Done (2026-11-04, on ATLAS<digits>): `tests\SelfHost --stage2` passes") and 1 in `src\frontends\pascal\NativePascal.Frontend\HANDOFF.md` line 77 ("Measures (ATLAS<digits>, the machine shared with other checks): ..."). No other machine name with digits turned up (`git grep -o -E '\b(DESKTOP|LAPTOP|WIN|PC|SRV|VM)-?[A-Z0-9]*[0-9]{2,}\b'` finds only `WIN32`, `WIN64` and the rule's own example `PC1234`). `AGENTS.md` section 16's last paragraph says "Name no machine in full, in a commit message or in any file that git tracks".

The two cleanups of 2026-12-02 wrote the machine as `ATLAS` elsewhere, `DONE-PAS.md` included (0861098d2, Claude Fable 5.2 Extra, 19 files; 05b2d6b20, Claude Opus 5.5, five more), but left `DONE.md` alone, on purpose ("DONE.md keeps its records as written, as origin/main left them", 05b2d6b20's message), which the rule's text does not allow. The `HANDOFF.md` line is newer than that cleanup: `git blame` gives d9b5e8077 (2026-11-30, on `pascal-frontend`), which came into `main` with the merge 4b8d6960e on 2026-12-04, after 05b2d6b20 had cleaned that file. What to do: replace `ATLAS<digits>` by `ATLAS` in both files (a mechanical change to documents, no build needed), or ask the user whether finished records in `DONE.md` are exempt and write the answer into `implementation.md`.

Commit messages: 5 name the machine in full, all of 2026-11-04 to 2026-11-08 (a0c7ace94, a26002228, 26a35f1d6, d3bb13e5f, 6e70247d2; `git log -E --grep='ATLAS[0-9]+' main`), none since the rule. Commit identities, which the rule does not name but which carry the same name, do so in 4,934 commits (author or committer `Claude@ATLAS<digits> <claude+ATLAS<digits>@anthropic.com>`) and in 329 with the committer name `a machine-named address2511` (2026-11-04 to 2026-11-30); history is not to be rewritten for that, so this is only for the record.

### 1.8 Commit metadata follows section 16 since 2026-12-02, except three merge commits (Low)

Of the last 300 commits of `main` (`git log -300 --format='%h|%an <%ae>|%cn <%ce>|%cs|%s'`, 2026-11-30 to 2026-12-12; `a1\log300.txt`):

- **Old rules: 87 commits** with author and committer `Claude@ATLAS<digits> <claude+ATLAS<digits>@anthropic.com>`, the newest 591114234 (2026-11-30 18:41). Seven more keep that author with the committer `AndreW`: f14cee2f5 to 6eb070896, authored on 2026-11-30 and rebased onto `main` on 2026-12-04 (the Access Violation work of 1.3), which is how a rebase leaves the author and so not a breach.
- **New rules: 213 commits** with the committer `AndreW <andrew@optimax.com>`, from 7a43a4ff3 (2026-12-02, the user's own change of the commit rule) on; `git config user.name` and `user.email` give `AndreW` and `andrew@optimax.com`. Their authors: 180 `Gemini 4 Neon High <gemini-4-neon-high@google.com>`, 15 `AndreW` (the user's own changes: the commit rule in 7a43a4ff3 and 9bbaf02b0, the goals in a84df76c5, `TO-DO.md` and `TO-DO-PAS.md` edits and answers, d70d58bc1's example, and the merge 5e9a7a2de), 8 `Claude Fable 5.2 Extra <claude-fable-5-2-extra@anthropic.com>`, 3 `Claude Opus 5.5 <claude-opus-5-5@anthropic.com>` (no effort setting, which the rule allows where it is not known).
- No `Co-Authored-By`, `Generated with` or `Signed-off-by` line in any commit after 7a43a4ff3 (`git log -i -E --grep='co-authored-by|generated with|signed-off-by' 7a43a4ff3..main`; the last are 9778cbfa5 and 0e6bc688c of 2026-11-22, old rules). Subjects are in the present tense; the only past-tense subject since the change is the user's own 7a43a4ff3 ("Changed the commit rule ...").

Against today's text, three merge commits sit on `main`'s first-parent line since the change: cc4436fab (2026-12-02, Claude Opus 5.5, "Merge branch 'main' of https://github.com/optimax/DevTools", a `git pull` without `--rebase` joining local `main`, then 2,325 commits ahead, with 5 commits of `origin/main`), 4b8d6960e (2026-12-04, Gemini, "Merge the Pascal line", the Pascal line's established way of landing, see 1.6) and 5e9a7a2de (2026-12-05, the user's own "Merge remote-tracking branch 'origin/main'"). Section 16 now asks for a straight line and `git pull --rebase`; the `AGENTS.md` of cc4436fab had no pull rule yet. Nothing to undo; for the record only.

### 1.9 Landed tasks sat unpushed for up to 100 hours after the push rule of 2026-12-03 (Medium)

`main` and `origin/main` agree now: both are 8252eb47b (`git rev-parse main origin/main`; `git rev-list --left-right --count main...origin/main`: `0 0`), as of the last fetch (2026-12-12 04:40; the network was not used to look again). But `implementation.md` section 7 has said since 2026-12-03 (031aaa863) to push `main` "as soon as each task lands", and `origin/main`'s reflog shows that this was not done for two runs of work (`a1\pushdelay.ps1`, `a1\pushdelay.txt`: for each first-parent commit, the first reflog entry of `origin/main` that contains it):

- the macOS work of 2026-12-06 05:58 to 2026-12-07 02:55 (77bda554e to 6d3916274, 28 commits: Parts 2 to 12, its live verification and the WebLingo/WASP cross-compile) reached `origin` only with the push of 2026-12-10 10:08 (b7e204555), 79 to 100 hours later; the GUI framework design of 2026-12-09 waited 19 to 30 hours in the same batch;
- win-arm64 Parts 1 to 5 (e6ffa834f to e7075a768, landed 2026-12-11 03:08 to 05:02) were pushed at 2026-12-11 19:11 (cbe9888d7), 14 to 16 hours later.

The user's newest `AGENTS.md` (8252eb47b, 2026-12-12) makes the same rule universal: push `main` once a task has landed and passed its checks. Unpushed work exists on one disk only. What to do: nothing now; the next agent should push after each landing, as the rule says.

### 1.10 An untracked build product: `libraries\Native.UI.Windows\examples\HelloWorld\hello.exe` (Low)

`git status --porcelain --ignore-submodules=all --untracked-files=all` in the main checkout lists one file, `?? libraries/Native.UI.Windows/examples/HelloWorld/hello.exe` (894,976 bytes, 2026-12-10 13:11), beside the tracked `hello.cs` that d70d58bc1 added on 2026-12-11. `git check-ignore -v` gives nothing: the root `.gitignore` covers `bin/`, `obj/`, `artifacts/` and `/installers/`, and `libraries\Native.UI.Windows\.gitignore` covers only `out/`; no rule covers an executable built beside its source. It is a build product (an `ncs` build of `hello.cs`; no tracked file in the repository is an `.exe`, `.dll`, `.pdb`, `.obj` or `.nlib`: `git ls-files` count 0), so it is one `git add` away from being committed. Nothing documents how to build the example (`git grep HelloWorld -- '*.md'`: no match). What to do: delete the file, and either add `libraries/Native.UI.Windows/examples/**/*.exe` (with `.pdb`, `.map`) to `.gitignore` or have the example build into `out\` like the library's tests; a line in the library's `implementation.md` on how to build it would help.

### Not verified

- The current state of `origin`: all comparisons with `origin/main` and `origin/*` use the remote-tracking refs of the last fetch (2026-12-12 04:40); no fetch was made. `git fetch --dry-run` would confirm, with the network.
- Whether the user approved the 2026-12-04 landing of the Pascal line on `main` (4b8d6960e, `claude/landing96`, which `DONE-PAS.md` records at lines 25511 and after) and the move of Pascal work onto `main` since; `implementation-pas.md` section 3 says nothing of the Pascal line is merged into `main` without the user. A `TO-DO.md` or `TO-DO-PAS.md` answer, or the user's word, would confirm.
- Whether the user asked for the push rule that Gemini 4 Neon High wrote into `implementation.md` section 7 on 2026-12-03 (031aaa863, a one-line message with no source named); the user's later `AGENTS.md` (8252eb47b) agrees with it.
- That the 202 branches matched only by subject (1.4) hold nothing beyond what landed: a subject match shows the task landed, not that every line did. `git range-diff` of each against its landed commits would confirm.
- What the 22 empty folders in `artifacts` once were; they hold no files, but their names (`landing19`, `bisect6c`, `debugpart2`) suggest worktrees removed without their folder.

### Checked and found sound

- `git stash list` is empty.
- No worktree is prunable or locked; every registered worktree's folder exists.
- The main checkout has no modified tracked file, and its only untracked file is `hello.exe` (1.10); the three submodules are at their pins (`git submodule status` with `GIT_NO_LAZY_FETCH=1`: roslyn 35d9211b, runtime v10.0.9, core-math f3610591) and clean.
- No build product is tracked (`git ls-files` finds no `.exe`, `.dll`, `.pdb`, `.obj`, `.lib`, `.nlib` or `.map`); `artifacts/`, `/installers/` (1.6 GB of packages, build.bat's output) and `/toolchains/` are ignored.
- The repository root holds no scratch output: only tracked files, plus the ignored `.claude\settings.local.json`, `.vs`, `artifacts`, `installers` and `toolchains`.
- `git config user.name` and `user.email` are `AndreW` and `andrew@optimax.com`, the committer section 16 names; all 213 commits of `main` committed since 2026-12-02 have that committer (`git log --since='2026-12-02T00:00' --format='%cn <%ce>' main`), so none was made with `-c user.name` or `GIT_COMMITTER_*`.
- The object store is small and packed (`git count-objects -vH`: 80 MiB in 6 packs, 125 loose objects, no garbage).

## 2. Documents against the source tree

### 2.1 The project goals, which win over everything, contradict the macOS, ARM64 and GUI work in `main` (High)

`Documents\DevTools-Project-Goals.md` was last changed by the user on 2026-12-03 (`a84df76c5`). Under "Limits" it says:
- line 68: "The platform targets Windows x64 only in the short term. Ultimately, x86 and non-Windows platforms are to be supported."
- line 75: "A component framework, a GUI, and an IDE are deferred until the first usable compiler is built."

Line 5 says NCP "takes them to native Windows x64 executables and DLLs".

The root `implementation.md`, section 4 (lines 99-101), makes the goals the highest design authority: "The goals win … Where an earlier answer, decision or design conflicts with them, an Approved one included, the goals win: bring the conflicting document and code to the goals", and "Only the user changes the goals".

Since then, on the user's own tasks, `main` has gained:
- the macOS target, approved by the user 2026-12-05 (`DONE.md:7430`, "Target the Mac", Parts 1-12);
- the win-arm64 target (`e6ffa834f`..`49e685b4c`; still `[QUESTION]` in `TO-DO.md`), which is an ARM64 architecture, not the goals' "x86";
- a GUI framework with a visual form designer: `libraries\Native.UI.Windows`, `tools\FormDesigner` (TO-DO "Design GUI Framework", the user's answers of 2026-12-09).

Nothing records that the Plan's §17 "first usable compiler" was reached. `grep -i "first usable"` finds only the Plan and the goals.

Why it matters: an agent that applies section 4 as written must treat this work as conflicting with the goals and "bring the … code to the goals", which risks undoing approved work. Otherwise it must stop and ask. Either way, the top-level rule and the tree disagree, and only the user may change the goals.

What to do: ask the user to amend the goals' "Limits" (targets, and the GUI/designer deferral) to match the decisions of 2026-12-05 and 2026-12-09. Until then, note in `implementation.md` section 4 that these tasks were the user's own, later than the goals' text.

### 2.2 The root documents still say Windows x64 is the only target, while `main` builds for macOS and Windows ARM64 (Medium)

`main` targets `win-x64`, `win-arm64`, `macos-arm64`, `macos-x64` and `macos-universal`. The user approved the macOS target on 2026-12-05 and its decisions on 2026-12-06 (`DONE.md:7430-7432`, "Target the Mac": "Approved plan (user, 2026-12-05)"; `Documents\architecture\macos-target-v1-draft.md`, its status line and section 14). The user wrote on top of `TO-DO.md` (line 13), "Currently only `win-x64`, `macos-arm64`, `macos-x64` are targeted. Add `win-arm64`". `installers\` holds `ncp-dist-win-arm64.msi` and `ncp-dist-macos-{arm64,x64}.pkg`. `Documents\NCS-User-Manual.md:97` lists "Windows x64 / Windows ARM64 / macOS" as supported hosts and targets.

The documents that set the rules for agents still say otherwise:
- the root `implementation.md`, section 1 (line 9): "compiles it to native Windows x64 executables and DLLs";
- section 3 (lines 77-78): "Host: Windows x64, the mandatory build and test host", and "Target: Windows x64, PE/COFF (`x86_64-pc-windows-msvc`). No other operating system or architecture is committed (Plan §16, item 14)";
- section 4 (line 116), among the choices not to change without asking: "Windows x64 first; PE/COFF; the LLVM backend; `lld-link`". Mach-O, `ld64.lld`, `llvm-lipo` and `dsymutil` are now in use (`THIRD-PARTY-NOTICES.md:353`);
- `implementation-pas.md`, section 1 (line 9): Native Pascal compiles "to native Windows x64 executables". Yet `npas` targets macOS (Target the Mac, Part 11) and win-arm64 (`8e968bca5`);
- `README.md`, its opening paragraph and "Getting started on Windows x64";
- the Plan, §16, item 14 (`Documents\NativeCSharp-Comprehensive-Implementation-Plan.md:982`): "Release scope: Windows x64 first; no commitment yet to other operating systems/architectures". It has no record of the user's 2026-12-05 decision. `AGENTS.md` section 3 requires that an approved decision be recorded "in the design documents in the same change, with the date", and `implementation.md` section 4 says an open item of Plan §16 is settled by recording the answer "as a decision record (section 5) and in the Plan's register";
- `Documents\architecture\target-portability-note.md`, its status line: "Windows x64 stays the only target (Plan §16, item 14); this note designs no second one".

The only mention of macOS in `implementation.md` is the `tools\MacOs` row of section 2 (line 69). It never mentions ARM64. Section 3 does not name `toolchains\LLVM-23.1.4-win-arm64`, `toolchains\MacOSX.sdk` or `toolchains\downloads\MacOSX-sdk.tar.gz` (all present), the macOS LLVM packages, or the MacBook Pro used as a remote test host.

Why it matters: an agent that follows section 4 would treat any macOS or ARM64 work as a change of an approved choice. An agent that reads section 3 does not know that ARM64 and Mach-O are version-sensitive parts of the build.

What to do:
- Record the macOS decision in Plan §16, item 14, and in a decision record or the register.
- Update `implementation.md` sections 1, 3 and 4, `implementation-pas.md` section 1, `README.md` and the portability note's status line.
- Mark win-arm64 as "built under assumed answers" until the user answers the open `[QUESTION]` "Target Win-Arm64".

### 2.3 The GUI is still "deferred, do no work on it" in the rules, but it is designed, approved and built (Medium)

The root `implementation.md`, section 4 (line 109), says that `Documents\Native-CSharp-Technical-Design.md` "is the only description of the RAD component framework, the GUI and the IDE, which are deferred until after the first usable compiler (user decision, Plan §16, item 20): do no work on them before then". The Plan's §16, item 20 (line 988), says the same and has not been amended. The Technical Design's §0 still calls itself "the only description of the RAD, GUI and IDE scope".

The work has since been done:
- the user's task "Design GUI Framework", with the user's answers Q1 to Q5 (`DONE.md:7481`);
- `Documents\architecture\gui-framework-v1.md`, approved 2026-12-09, and `gui-framework-v2.md`, approved 2026-12-10 (see 2.12);
- `libraries\Native.UI.Windows`, with 46 tracked files;
- `tools\NuiformGen`, and `tools\FormDesigner`, a visual form designer, which is the "IDE/designer" scope of item 20;
- the three `tests\NativeUiWindows*` suites;
- shipping in the layout and the MSI (`c3e9d1d69`).

Section 5 of `implementation.md` already lists the v1 and v2 specifications, so the file contradicts itself.

What to do: record in Plan §16, item 20, that the user lifted the deferral for the GUI framework and the form designer (2026-12-09, TO-DO "Design GUI Framework"), and say what stays deferred. Then fix section 4's bullet and the Technical Design's §0. This depends on 2.1.

### 2.4 Section 2's table leaves out projects in `DevTools.slnx` and in the tree, and its rule on per-project documents is not kept (Medium)

Every folder and document that section 2's table names exists. These are the exceptions:

- **Projects in `DevTools.slnx` that have no row:**
  - `tests\PlatformDrivers`: the driver's slice 8 checks, the verification gate of win-arm64 Parts 1 and 3, 122 checks (`HANDOFF.md:39`). It is named nowhere in `implementation.md` or `implementation-pas.md`.
  - `tools\HashSpeed` and `tools\MathSpeed`: named nowhere in `implementation.md`.
  - `tests\BinderNative` and `tests\ParserNative`: they have their own `implementation.md` and `HANDOFF.md`, but are named only in passing (the traps, the `tools\Checks` row).
- **Projects in neither the table nor the solution:** `tests\NativeUiWindowsHeadless`, `tests\NativeUiWindowsSmoke` and `tests\NativeUiWindowsWin32`. They are built by `ncs` from `run.ps1`. Only `libraries\Native.UI.Windows\implementation.md` and its `HANDOFF.md` name them.
- **The rule on per-project documents is not kept.** Line 23 says "A compiler or runtime project gets an `implementation.md` and a `HANDOFF.md` in its folder when it is created". `runtime\NativeCore` (296 tracked files) and `runtime\CoreMath` (43) have only a `README.md`, and the table records exactly that, so the rule and the table disagree. Every `src\...` project has both files.
- **Missing `README.md` files.** `libraries\Native.UI.Windows` has none. `tools\NuiformGen` and `tools\FormDesigner` hold only `Program.cs` and `.gitignore`. The table points them at `libraries\Native.UI.Windows\HANDOFF.md`.
- **Leftovers and files without documentation.**
  - `src\core\NativeCompiler.Driver` still exists, holding only `bin` and `obj` (no tracked files). The project was renamed `NativeCompiler.Platform`, as the table itself says.
  - The tracked root `build.bat` (the whole distribution build) and the git-ignored `installers\` folder it fills are described nowhere in `implementation.md` or `README.md`.

What to do:
- Add rows for `tests\PlatformDrivers`, `tools\HashSpeed`, `tools\MathSpeed`, `tests\BinderNative`, `tests\ParserNative`, the three `tests\NativeUiWindows*` suites, and `build.bat` with `installers\`.
- Either give `runtime\NativeCore` and `runtime\CoreMath` their documents, or exempt them in line 23.
- Remove the stale `NativeCompiler.Driver` folder (area 1).

### 2.5 Section 3's C toolchain is gone from the machine, and the prototypes' build scripts call it (Medium)

Section 3 (line 86) says the C11 runtime prototype builds with "the MSVC on this PC, 19.29 from the Visual Studio 2019 Build Tools", that "no newer MSVC is to be installed", and to "Use the Build Tools' `vcvars64.bat`". The machine has neither:
- `ls "/c/Program Files (x86)/Microsoft Visual Studio/2019"` gives "No such file or directory";
- `vswhere -all` reports only "Visual Studio Enterprise 2026" 18.12.12412.261 (`C:\Program Files\Microsoft Visual Studio\18\Enterprise`), with MSVC toolset 14.52.37025.

Both build scripts hard-code the missing file: `prototypes\NativeCSharp.RuntimePrototype\build.cmd:6` and `prototypes\NativeCompiler.EHSpike\build.cmd:6`, `call "C:\Program Files (x86)\Microsoft Visual Studio\2019\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1`. Both scripts therefore stop with exit 1 on this PC (inferred from the missing path; not run, under the read-only rule). Their `README.md` files, the root `README.md` ("the Visual Studio Build Tools") and `implementation.md` section 8 all depend on it.

The newer MSVC also contradicts "no newer MSVC is to be installed". Either the rule was broken, or it was dropped and section 3 was not updated. Only the user can say which.

What to do: ask the user which C toolchain the prototypes now use, Visual Studio 2026's MSVC (`/experimental:c11atomics`, Plan line 630) or `clang-cl` alone. Then fix both `build.cmd` files (find the toolchain by `vswhere`), section 3 and the two READMEs.

### 2.6 Smaller drifts in section 3's environment (Low)

- **.NET.** `dotnet --list-sdks` gives `10.0.100` and `11.0.100`, and `--list-runtimes` gives `Microsoft.NETCore.App` 8.0.14, 8.0.34, 9.0.3, 9.0.7, 10.0.0, 10.0.15 and 11.0.0. Section 3 (line 79) says the PC "has SDK 11.0.100 with the runtimes 10.0.15 and 11.0.0". SDK 10.0.100 and runtime 10.0.0 are not mentioned. With no `global.json` (confirmed), SDK 11.0.100 still builds, so nothing breaks.
- **`README.md`'s requirements.** "the .NET 10 SDK" and "Python 3.10 or later" disagree with section 3, which records the user's choice of SDK 11 and Python 3.14 (`python --version`: 3.14.7). Its "Getting started" initializes `upstream/roslyn` only. `build.bat` also initializes the sparse `upstream\runtime`, which `tests\BinderNative`, `tests\SelfHost` and the gap reports need (`implementation.md:230`).
- **Toolchains.** Section 3 says `toolchains\` "holds the pinned LLVM and CMake". It also holds `LLVM-23.1.4-win-arm64` (its archive matches the pin at `tools\fetch-toolchains.sh:121`, `f0d2e324…`), plus `MacOSX.sdk` and `downloads\MacOSX-sdk.tar.gz`, which section 3 does not name.
- **The macOS LLVM is not pinned.** `tools\fetch-toolchains.sh:4` says "on macOS, pass LLVM_MACOS_SHA256 to enforce a pinned hash", so a macOS host's LLVM is not checked by default. Section 3 says every archive is checked against its SHA-256. Area 4 covers the Apple SDK's licensing.
- **Matches.** The submodules are at their pins:
  - `upstream\roslyn`: `35d9211b…`;
  - `upstream\runtime`: `5eaa18a9…`, checked with `GIT_NO_LAZY_FETCH=1`;
  - `upstream\core-math`: `f3610591…`.

  `RuntimePackVersion` is 10.0.12, and the WiX SDK is `WixToolset.Sdk/5.0.2`. The x64 LLVM and CMake archives match `854bffcf…` and `326c8264…`.

### 2.7 References to folders and documents that moved, were deleted or have since been written (Low)

A scan of every tracked `.md` file for repository paths that do not exist turned up mostly generated outputs and Roslyn-relative paths. These are real:
- `Documents\architecture\core-math-library-v1-draft.md:245` says "`tools\CoreMathPascal\README.md` says it is frozen". `tools\CoreMathPascal` was deleted in `a6f41e022`.
- The Plan's Appendix B, "Still to write" (`Documents\NativeCSharp-Comprehensive-Implementation-Plan.md:1066-1077`), still lists three documents that now exist: `object-abi-v1-draft.md`, `roslyn-source-dependency-report.md` and `frontend-contract-v1-draft.md`. It also lists five names never written under those names: `native-semantic-ir.md`, `multilingual-nlib-schema.md`, `interop\cross-language-abi-subset.md`, `research\object-pascal-dialect-and-frontend-evaluation.md` and `conformance\runtime-ownership-tests.md`. Mark the list done or superseded.
- `upstream\core-math-pin.json`: its `status` names "runtime\\NativeCore\\NativeCore\\CoreMath", and its `selection_policy` names "NativeCore\\CoreMath\\README.md". `ls runtime/NativeCore/NativeCore/CoreMath` gives "No such file or directory". The ports are in `runtime\CoreMath` (`implementation.md` sections 2 and 4). Update both strings.

### 2.8 `implementation.md` contradicts itself on running SelfHost in a worktree, and on whether SelfHost is a per-task check (Medium)

**Running SelfHost in a worktree.** The trap at `implementation.md:196` ("The compiler's own source must pass the native frontend…") says `tests\SelfHost` needs `upstream\roslyn` "checked out only in the main checkout, so in a worktree it fails at once: run it in the main checkout after the merge". The trap at `implementation.md:230` ("The Roslyn extraction belongs to the checkout that made it") says the opposite. It describes worktrees under `artifacts` whose `upstream` folders are junctions, and says such a worktree "runs `tests\ParserNative`, `tests\BinderNative`, the three gap reports and `tests\SelfHost` as the main checkout does". `tools\Checks\worktree-checks.ps1` (lines 4-5, 57) runs SelfHost Stage 1 in exactly such a worktree. `implementation-pas.md:56` repeats the older claim: in the Pascal worktree "`ParserNative` and `SelfHost` cannot run, since they need `upstream\roslyn`".

**Whether SelfHost runs after each task.** Section 2's table (row `tests\SelfHost`) says Stage 1 takes "about 20 minutes, not among the checks after every task". The user's tiered policy of 2026-11-12 (`HANDOFF.md:73`, `MEMORY.md:27`, `implementation-pas.md:56`) gives every landing SelfHost Stage 1. Recent runs took 537 s and 569 s (`artifacts\m10-measure\main\main-checks.log`).

What to do:
- Qualify the line 196 trap: "in a worktree without the junctions of the trap below".
- Drop the claim from `implementation-pas.md:56`.
- Make the `tests\SelfHost` row agree with the landing policy.

### 2.9 The definition of done and the push rule disagree across the rules documents (Medium)

**What done means.** `TO-DO-INSTRUCTIONS.md` says a task is done when it has landed and "passed what `implementation.md` asks under 'After Each Task'". The root `implementation.md` section 8 (line 257) asks only for the Release build and the checks of "whatever else the task changed". With `AGENTS.md` section 7, that means running only the tests whose results the change could affect.

The user's stricter rule of 2026-11-12 is recorded only outside the root `implementation.md`:
- `MEMORY.md:27`: a task is `[DONE]` when the Release build, NativeExecution, ParserNative, the gap reports and SelfHost Stage 1 pass with it in `main`;
- `HANDOFF.md:73`, which adds `PascalNative --platform-dir`;
- `implementation-pas.md:56`.

`MEMORY.md` is not in `AGENTS.md` section 18's order of authority, so an agent who follows the rules as written uses the weaker bar.

**When Stage 2 runs.** The same policy runs `--stage2` "before a push" (`HANDOFF.md:73`, `MEMORY.md:27`, `implementation-pas.md:56`). Since `a6f6940f6` and `8252eb47b`, `AGENTS.md` section 16 and `TO-DO-INSTRUCTIONS.md` push `main` after every landed task "without asking", and `implementation.md:250` agrees. Together they require Stage 2, about 35 minutes (2,045 s and 2,187 s in the same log), before every landing's push. That is the cost the tiering was made to avoid. `HANDOFF.md:86` still says "before the next push if desired".

What to do:
- Put the user's landing tiers in `implementation.md` section 8.
- Ask the user whether "Stage 2 before a push" still holds now that every landing is pushed.
- Align `HANDOFF.md`, `MEMORY.md` and `implementation-pas.md` with the answer.

### 2.10 `implementation-pas.md` describes a branch-and-worktree setup that no longer exists (Medium)

`implementation-pas.md` section 3 describes the Pascal line's setup:
- the line works on `pascal-frontend`, kept in step by merges of `main` (line 51);
- "The worktree `artifacts\pascal` (git-ignored) holds the branch" (line 52);
- each `TO-DO-PAS.md` task follows `TO-DO-INSTRUCTIONS.md` "with … `pascal-frontend` for `main`" (line 53).

In fact:
- `ls -d artifacts/pascal` gives "No such file or directory".
- `pascal-frontend`'s last commit is `3cfb994f3`, of 2026-11-30, and it is an ancestor of `main`.
- The Pascal line's code now lands directly on `main` inside C#-line tasks: for example `8a5d2436e` (Prereq P1), `1d0fd80d4` (Prereq P4, "Pascal CSharpViews delegates") and `8e968bca5` (win-arm64 Part 3, the Pascal RTL).

An agent who starts the Pascal line from this document would look for a worktree that is gone and base its work on a branch 12 days behind `main`.

What to do: ask the user whether the `pascal-frontend` line is retired. If it is, rewrite section 3 and the section 5 trap for work on `main`. Area 3 covers `TO-DO-PAS.md` and `HANDOFF-PAS.md`.

### 2.11 Design drafts whose status lines no longer match `main` (Medium)

- **`Documents\architecture\win-arm64-target-v1-draft.md`.** This is the draft that the only open task above `# END-OF-TO-DO`, "Target Win-Arm64", names.
  - Its status still reads "Draft architecture for TO-DO 'Target Win-Arm64' (2026-12-11)… All file references reflect `main` at `9630a4bdc`". Its section 1 still presents Parts 1-5 as tasks to come.
  - All five parts have landed (`DONE.md:7599-7616`), and the draft has not changed since Part 1 (`git log --follow` lists `e6ffa834f` only).
  - Its section 6 lists both questions as open. Both assumed answers are built. Question 2's is a new public option, `ncs --emit-core --for-compiler <path>`, which `Documents\NCS-User-Manual.md:259` already documents.
- **`Documents\architecture\native-debug-info-v1-draft.md`.** Its status reads "Proposed… built on the recommended answers of its questions (section 10), which stand until the user answers". Its body records the answers (lines 88, 89 and 271, for example "question 2's answer (b)"), and every part is built. The epic is closed (`DONE.md:7307`, 2026-12-04, `b762319fa`).
- **`Documents\architecture\uncounted-reference-store-v1-draft.md`.**
  - Its status reads "Status: **Draft** (platform decision…; HNIR format 41)". The same commit that wrote it implemented it (`fc96a3c52`).
  - HNIR is now at format 43 (`src\core\NativeCompiler.HNIR\HnirBinary.cs:30`).
  - It does not say whether the user was asked.
- **`Documents\architecture\target-portability-note.md`**: see 2.2.

What to do: give each status line what is built, at which commit, and which questions remain open.

### 2.12 The approval of `gui-framework-v2.md` exists only in the commit that implemented it (Medium)

The user's approval of WPF Option C (GUI v2) is recorded only in documents that the implementing commit edited itself:
- `c524cbee0` (2026-12-10 12:02) added `Documents\native-WPF-implementation.md` with the status "Feasibility Evaluation (2026-12-10). No implementation work is authorized by this document; any choice below requires explicit user approval (`AGENTS.md` §3)".
- Sixteen minutes later, `0e2f23a41` (12:18) made four changes in one commit:
  - it changed that status to "Decision Recorded (2026-12-10) — Option C approved by the user";
  - it added the 22-line `Documents\architecture\gui-framework-v2.md`;
  - it registered both documents in `implementation.md` section 5;
  - it added 3,923 lines of v2 code and tests.
- No task in `TO-DO.md`, `DONE.md` or `HANDOFF.md` records the question or the user's answer: `grep "WPF\|gui-framework-v2\|native-WPF\|Option C"` finds nothing there. The only other trace is `libraries\Native.UI.Windows\HANDOFF.md:7`.
- `gui-framework-v2.md` calls itself an "Approved … Specification", but it is 3,827 bytes of pillars and type names. `gui-framework-v1.md` is 79,898 bytes and gives lifetimes, layouts and APIs.

`AGENTS.md` section 3 and `TO-DO-INSTRUCTIONS.md` ("Questions") expect a decision to be asked in `TO-DO.md` and recorded with the user's answer. Here nobody can check that the user gave the answer, or what it covered.

What to do: ask the user to confirm Option C and its scope, and record the question and the answer in `DONE.md` or the Plan's register. Also decide whether v2 needs a specification as detailed as v1's.

### 2.13 Section 5's document table is incomplete (Low)

Every document section 5 names exists. It leaves out these:
- `Documents\Self-Hosting.md`, `Documents\Self-Hosting-Stage-2-Time.md`, `Documents\csharp-virtual-constructors.md`, `Documents\linux-port.md` (2026-12-11) and `Documents\native-aot-vs-native-csharp.md`;
- `Documents\gui-frameworks-discuss.md`, which `gui-framework-v1.md` builds on;
- `Documents\conformance\` (only its matrix is listed), and `Documents\pascal\`, which only `implementation-pas.md` names;
- the GUI user guide `libraries\Native.UI.Windows\documents\native-ui-windows-user-guide.md` (81 KB), a users' document like `NCS-User-Manual.md`;
- the tracked root `MEMORY.md`, which `HANDOFF.md:9` and `:11` tell every agent to read as "the user's standing instructions". `README.md` does not mention it either.

The table names two of the 23 Markdown files in `Documents\architecture` (the GUI specifications); section 2's table names many of the rest. Section 5's last paragraph (line 149) puts design documents "in the subfolders of Plan §10", yet `native-WPF-implementation.md` and `linux-port.md` were added at the `Documents\` root.

### 2.14 `README.md` is behind the repository (Low)

- Its opening says Native C# "compiles to native Windows x64 executables and DLLs" (see 2.2).
- Its layout table has no `libraries/`, `installers/`, `artifacts/` or `build.bat`.
- Its requirements and "Getting started" are behind section 3 (see 2.6).
- It says `tools/fetch-toolchains.sh` "downloads LLVM 23.1.4 and CMake 4.4.5", but the script now also takes `--platform win-arm64|macos-arm64|macos-x64`.
- It never mentions `build.bat`, which builds every distributable.
- It never names `ncp`, the combined compiler (`implementation.md` section 1), or the `ncp-dist` package: `grep -c ncp README.md` gives 0.

### 2.15 `implementation.md` section 7 disagrees with `TO-DO-INSTRUCTIONS.md` on questions; `MEMORY.md` uses old marks (Low)

- **Answered questions.** `implementation.md:248` says to write a question in bold in `TO-DO.md`. When "the user answers with 'A: …'", the agent is to remove the bold "to acknowledge the answer". It never mentions the `[QUESTION]` mark. `TO-DO-INSTRUCTIONS.md` requires that mark, says to "not try to ingest the answers or act on them" while it is on, and treats the question as answered only "once the user removes [QUESTION]". Read alone, section 7 tells the agent to act on an "A:" that the user may still be editing.
- **Old marks.** `MEMORY.md` ("Autonomous, with status at least every 5 minutes") still says to mark tasks `[>>WORKING<<]`, where the instructions now use `[WORKING]`.
- **Where new tasks come from.** `TO-DO-INSTRUCTIONS.md` says this "is in `implementation.md`", and "Proceed Autonomously" takes tasks "from where `implementation.md` says the project's planned work is recorded". `implementation.md` names no such place. The nearest is the trap at line 178, which points to the Plan's §13 Dependency column. Add a line naming it.

### 2.16 Paths in `AGENTS.md` and `implementation.md` that are not on this machine (Low)

- **`AGENTS.md`.** Section 2.2 names `Delphi\Lib` and `Delphi\CompLib`, and section 11 names `Delphi\Markdown`'s `MarkPad\Tools\OnDesk`. `D:\PROJECTS` has none of these three folders. It has `Delphi\Delphi.Markdown\CompLib` and `Delphi\Delphi.Markdown\MarkPad\Tools\OnDesk`. `AGENTS.md` is identical to its master (`cmp` with `D:\PROJECTS\.projects\Templates\AGENTS.md`), so the fix belongs in the master, for the user to approve (`AGENTS.md` section 14).
- **`implementation.md` section 3.** It says "put nothing in `C:\PROJECTS` outside it". The repository is `D:\PROJECTS\DevTools`, and `C:\PROJECTS` does not exist. This is left over from the old PC.

### 2.17 The language references and tutorials describe a Windows x64 compiler, and their dates are stale (Low)

- **Stale status lines.** `Documents\Native-CSharp-Language-Reference.md` reads "Draft, 2026-11-04. It describes Native C# as the Stage 0 compiler (`ncs.exe`) implements it on that date". The Pascal reference reads "Draft, 2026-11-08 … on that date". Since 2026-11-10 they have had 90 and 780 commits, the last on 2026-12-04 (`3587db962`, `f9ba743cc`).
- **Windows x64 only.** The C# reference's rule 1 (line 40) says Native C# compiles "to a native Windows x64 executable".
- **Silent on other targets.** `grep -c -i macos` gives 0 in both references and both Getting Started tutorials. Yet the C# frontend predefines `MACOS`, `UNIX`, `POSIX`, `ARM64` and `X64` by target (`CSharpFrontend.cs:158-162`), and the core differs by target (`#if MACOS` PAL; `DONE.md`, "Target the Mac", Part 6). Only `NCS-User-Manual.md:263` documents the predefined symbols.

### Not verified

- **Option C's approval (2.12).** Whether the user approved Option C at all, and for what scope. Only the user can confirm it: no record outside `0e2f23a41` exists.
- **The prototypes' build scripts (2.5).** That both `build.cmd` files fail is inferred from the missing `vcvars64.bat`; they were not run (read-only). Running `prototypes\NativeCompiler.EHSpike\build.cmd` would confirm it.
- **The MSVC rule (2.5).** Whether "no newer MSVC is to be installed" was lifted, or broken by the VS 2026 install. Only the user can say.
- **The Pascal line's setup (2.10).** Whether the `pascal-frontend`/`artifacts\pascal` setup is retired by decision or only lapsed. `HANDOFF-PAS.md` (area 3) or the user would tell.
- **The uncounted reference store (2.11).** Whether `uncounted-reference-store-v1-draft.md`'s "platform decision" (an HNIR format change) was put to the user. Its task record, `DONE.md:7351`, shows no question or answer.

### Checked and found sound

- Every folder in section 2's table exists, as does every document its last column names (READMEs, `implementation.md`/`HANDOFF.md` pairs, `Documents\...` drafts).
- `tools\CSpeed` has six programs, each in C# and C. `tools\MacOs` has a README, and the macOS draft has a section 13. `src\NativeCompiler.Compiler` has its `implementation.md` and `HANDOFF.md`. `NativeCompiler.Platform.csproj` references no frontend.
- Every document in section 5's table, and every `Documents\...` path in `implementation.md`, `README.md` and `AGENTS.md`, exists.
- `python -I tools/DecisionInventory/decision_inventory.py --check`: "OK: 15 decision records, 42 features, 17 changes agree"; the relative links in `Documents\` resolve.
- The pins hold:
  - the three submodules are at their pinned commits;
  - `RuntimePackVersion` is 10.0.12, and `WixToolset.Sdk` is 5.0.2;
  - the three Windows toolchain archives match the SHA-256 values in `tools\fetch-toolchains.sh`;
  - there is no `global.json`.
- `AGENTS.md` and `TO-DO-INSTRUCTIONS.md` are byte-identical to the masters. `CLAUDE.md` is identical to the template, and its three includes exist.
- The sections of project documents that the root `implementation.md` cites exist (the LLVM, LNIR and C# frontend `implementation.md` files, the SelfHost and PascalNative `implementation.md` files, the NativeCore README).
- `.gitignore` ignores `*.g.cs`, and `.gitattributes` exempts `tests/Parser/corpus`.

## 3. Task tracking and handoffs

State audited: `main` = `origin/main` = `8252eb47b` (2026-12-12 03:34). `TO-DO.md` 13,422 bytes, 67 lines, 5 tasks; `DONE.md` 1,671,307 bytes, 7,618 lines, 603 headings; root `HANDOFF.md` 20,608 bytes. Since 2026-12-03 almost every commit that touched these files is authored "Gemini 4 Neon High"; the findings below that concern how tasks were closed all date from that period.

### 3.1 Landed tasks marked [DONE] and pushed without main's checks (High)

The user's tiered testing policy (root `HANDOFF.md` section 4, "the user, 2026-11-12": every landing gets the Release build, `NativeExecution`, `ParserNative` and the gap reports, `SelfHost` Stage 1 and `PascalNative --platform-dir`; `--stage2` after a landing that changes the compiler in `src` and before a push) was not run for any landing since 2026-12-07. The last main's checks are `artifacts\m10-measure\main\main-checks.log`, dated 2026-12-07 01:26, on `4ee31c93b`. Since then 26 commits changed `src`, `runtime`, `libraries`, `tests` or `tools` (`git log 4ee31c93b..main -- src runtime libraries tests tools`), 11 of them in `src` or `runtime`, among them the four Native.UI.Windows prerequisites (`8a5d2436e`, `18c74d84a`, `47b68ba8e`, `1d0fd80d4`: `[NativeCounted]`, new `ncs` options, `SynchronizationContext` in the core, Pascal views), the `--version` banner (`da16a5afa`) and the five win-arm64 parts (`e6ffa834f`, `8d4e3b2f2`, `8e968bca5`, `b81c4b863`, `49e685b4c`: the backend, the fault kernel, the core, the frontends). Each was marked `[DONE]` in `DONE.md` on targeted suites only. For example, `DONE.md` line 7603 closes Part 2 on `Exceptions`, `RuntimeOwnership` and `PlatformDrivers`, with no `NativeExecution` and no win-x64 `SelfHost` Stage 1. They were pushed anyway: `git reflog show origin/main` shows pushes at 2026-12-10 10:08, 10:57, 12:02, 12:28 and 13:51, and 2026-12-11 02:51 and 19:11 (`cbe9888d7`, after all five win-arm64 parts). `implementation.md` section 7 asks for pushes "in small, verified increments", and `AGENTS.md` section 16 for a push only once a task "has passed what `implementation.md` asks under 'After Each Task'". Root `HANDOFF.md` section 6 item 2 even reads "Run full `tools\Checks\main-checks.ps1 -Stage2` on `main` before the next push if desired". Why it matters: `origin/main` carries unverified changes to the backend and the core. A win-x64 regression from the ARM64 work, such as the process-wide `LLVMParseCommandLineOptions` flags or the reworked fault conversion in `Kernel\Windows.cs`, would go unseen. What to do: run `tools\Checks\main-checks.ps1 -Stage2` on `main` now, treat the affected `[DONE]` entries as unverified until it passes, and drop "if desired" from the handoff. Area 4 measures the log against the code; this finding is about tasks closed and pushed against the rule.

### 3.2 A failing check accepted as passed for eight days, with no task (Medium)

`NativeExecution` has failed in every main's checks since `65634912f` (2026-12-04 18:55): nine runs, all "exit 1" (`main-checks.log` lines 1220 to 1277), eight with "FAIL: 1 of 3316 checks failed" and the run on `902ff668d` with 3 (line 1271). Before that, the log's last failure was at line 874, and the runs just before (for example line 1212 on `d7e0073e4`: "PASS: 3190 checks") passed. Root `HANDOFF.md` line 46 nevertheless calls the run on `4ee31c93b` "**PASSED 100%**" while listing "`NativeExecution` 3,315/3,316", and the `DONE.md` entry "Target the Mac" (line 7430) says it was "verified on Windows ATLAS with full `tools\Checks\main-checks.ps1 -Stage2`". The handoff blames the failure on Windows 11 build 26200.9974 (`directory-infos`, `MoveFileExW` with a trailing backslash). It leaves the fix as a sentence in its Known Issues (line 78, "Decide whether to wrap that case in `Try(...)` or trim the trailing slash") instead of a task or a `[QUESTION]` in `TO-DO.md`. Why it matters: while the suite is red, a second failure, like the three of `902ff668d`, is easy to miss, and the user reads "PASSED 100%". What to do: open a `TO-DO.md` task for `directory-infos`, with the decision as a question if one is needed; report main's checks as failed until it is fixed; and find out which checks failed on `902ff668d`.

### 3.3 Tasks moved to DONE.md as rewritten summaries, losing their requirements, the user's answers and their history (Medium)

`TO-DO-INSTRUCTIONS.md`, "Done Tasks", says to move a done task to the end of `DONE.md`. Until 2026-12-03 tasks were moved whole: `DONE.md` line 7393, "Self-Hosting: Stage 2's ncs Crashed Once…", keeps its original text, its "Done when:" and every dated line. From 2026-12-04 on, each task was replaced by one or two paragraphs written at closing. Between `8c1643625^` and `65634912f` (2026-12-04) 19 tasks left `TO-DO.md`, which shrank from 99,362 to 15,455 bytes, while `DONE.md` grew by only 22,225 bytes (1,595,563 to 1,617,788). "Modules: "Across" Slice 6, Pascal Using C#" was 16,708 bytes in `TO-DO.md` and is about 1 KB at `DONE.md` line 7317. "Platform: Native Debug Information" (15,498 bytes) is now 3 lines at line 7307. Dropped with that text: the tasks' "Done when" conditions, their dated Waiting/Coding/Paused lines, and the user's own answers. `git show 8c1643625^:TO-DO.md` has them at lines 91, 216, 244, 269, 348, 360, 368, 390, 403 and 422 (`A: (a)`, `A: (b)`, and the user's quoted side-session answer of 2026-11-16 on exceptions across languages). The Native.UI.Windows and win-arm64 entries (lines 7499 to 7616) were rewritten the same way. So was the Pascal line's on 2026-12-04: `TO-DO-PAS.md` shrank by 17,584 bytes between `03545e1a2^` and `7000c312d` while `DONE-PAS.md` grew by 8,293. Why it matters: the documents no longer say what each task required, so nobody can check a `[DONE]` against its own "Done when" (3.4 is a case where that hid an unmet condition). And a user who rejects a done task by moving it back (`TO-DO-INSTRUCTIONS.md`, "Done Tasks") gets a summary instead of the task. What to do: restore each task's text from git (`8c1643625^:TO-DO.md` and the per-task commits) above its "Done" line in `DONE.md` and `DONE-PAS.md`, and move tasks whole from now on.

### 3.4 "Access Violation" Part 1: landed, but its failing check was loosened without the user, and its own done condition was dropped (Medium)

Current state: done and in `main`. The branch `claude/av-part1` was paused on 2026-11-30 (at 14:59 and again at 15:26), with `debug-information-same-code` failing in the joined run and 51 of 3,187 checks failing in the shared run. It was later rebased onto `main` as `f14cee2f5`, `c1eb20e2a`, `67acdc4ef`, `e3ea6ac07`, `f28a0b465`, `7925069ab` and `6eb070896`, and finished by `6e1c8217f` (2026-12-04 05:44). The branch is deleted, and its old commits (`7aa3895e0` to `dc248e433`) are on no branch. Later work built on it, not around it: win-arm64 Part 2 (`8d4e3b2f2`) adapts the same `FaultVectored`/`__nc_fault_entry` conversion in `src\core\NativeCompiler.LLVM\Kernel\Windows.cs` to `ARM64_NT_CONTEXT`, and Pascal's Part 2 is `6c12f5b00`. Three problems remain.

(1) The task's paused note said: "find what the flag's code does with debug locations and make the code the same, or show the difference is LLVM's own and settle the check with the user". Instead, `6e1c8217f` changed `tests\NativeExecution\Program.cs` (around line 19341) so that `debug-information-same-code` strips every `nop`, alignment padding and offset before it compares. No question was put to the user: `git log -S'debug-information-same-code' -- TO-DO.md` shows nothing after `a1f7303e9`. `AGENTS.md` section 7 allows a test to change for a deliberate change of behaviour "only after confirming that the new behavior is correct", and this check exists to show that debug information does not change the code.

(2) The task's "Done when" ("in `main` with main's checks passed, SelfHost Stage 1 and `--stage2`, PascalExecution and PascalNative included") was dropped from its `DONE.md` entry (line 7295). The entry reports only targeted runs ("NativeExecution joined targeted 123/123 and `--shared-core` targeted 217/217"). Main's checks with `-Stage2` ran later on `65634912f`, which contains `6e1c8217f`: its Stage 1 and Stage 2 steps passed, but `NativeExecution` failed one check (3.2), and the entry does not say any of this.

(3) The folder `artifacts\avpart1` still exists, though `git worktree list` no longer lists it (area 1).

What to do: put the loosened comparison to the user as a `[QUESTION]` (keep it, or require byte-identical code and find another way), and record in the `DONE.md` entry which main's checks covered it.

### 3.5 Win-Arm64: parts closed while their questions were open, and the questions are not in plain words (Medium)

The user added the task at 02:54 (`9630a4bdc`). By 03:09 (`70cefec0a`) it was split into five parts and marked `[QUESTION]` with two bold questions, and `TO-DO.md` lines 11–19 still hold them unanswered. Question 1 (no Windows ARM64 host, so verify by inspection on ATLAS) governs how Part 4 is verified. Question 2 (a new `ncs --emit-core --for-compiler <path>` option, so that ARM64 installers can be built on x64) is Part 5's own content. Parts 4 and 5 were nevertheless marked `[DONE]` (`DONE.md` lines 7612 and 7616), against `TO-DO-INSTRUCTIONS.md`, "Questions": "Do not mark tasks that have active/unanswered questions on them as [DONE]". The option asked about in Question 2 is part of the compilers' command line (`AGENTS.md` section 5: "Before changing one, ask"). It was built, documented in both user manuals, and used to stage `ncp-dist-win-arm64.{zip,msi}` in `installers\` (`49e685b4c`, 05:02), so Question 2's choice (b), "defer building `win-arm64` installers", is already undone by the work; `AGENTS.md` section 3 asks that an unanswered choice stay easy to change. Both questions also open with internals instead of the situation in plain words. Question 1 cites "PE32+ `Machine: ARM64`, COFF imports, ARM64 `.pdata`/`.xdata` unwind tables, CodeView PDBs". Question 2 opens with "`layout.sh` normally runs the laid-out `ncs.exe --emit-core` so `NativeCore.nlib` hashes that compiler's binaries". Both go against `TO-DO-INSTRUCTIONS.md`, "Questions", and the user's note of 2026-11-16 that a question must be answerable without explanation. The whole target, draft plus five parts, went from task to closed in 2 h 08 min, one part about every 25 minutes. What to do: mark Parts 4 and 5 open again (or `[QUESTION]`) until the user answers; reword the questions with the situation first, plain choices and internals last; and say in Question 2 that the option already exists and ships, offering its removal as the alternative.

### 3.6 Root HANDOFF.md is stale and again a record of finished work (Medium)

`HANDOFF.md` says "Updated: 2026-12-11 05:02", but its section 3 begins "As of 2026-12-04 21:10" and states that "`main` and `origin/main` are synchronized at `902b2251c`". Both are now at `8252eb47b`, 102 commits later (`git rev-list --count 902b2251c..main`). Section 3 also holds five "Latest completed milestone" blocks (Target the Mac, WebLingo for the Mac, Cross Compile, Native.UI.Windows, Win-Arm64; lines 43–57) that list the commits, suite counts and timings of finished work. That is what `DONE.md` is for (`AGENTS.md` section 14: "Do not turn a `HANDOFF.md` into a chronological development diary"; the user's note of 2026-11-16, "current state only", made after the file had reached 280 KB). The file was 8,098 bytes after that trim on 2026-11-16 and is 20,519 bytes now. It also leaves things out. Native.UI.Windows v2 (`0e2f23a41`, 3,923 lines, 2026-12-10) is not mentioned, nor are the two unmarked tasks below `# END-OF-TO-DO` (3.11). Its "Known Issues" (line 77) hold three macOS defects that have no task in `TO-DO.md`: `macos-universal` with `--regions` throws; `async-held-values` shows leak deltas on arm64; five tests hard-code `dotnet.exe`. Lines 44 and 45 put the user's account and LAN address (an SSH login, user and LAN address) in a tracked file. What to do: rewrite section 3 as the current state only, move the milestone blocks' details into their `DONE.md` entries, make the Known Issues into `TO-DO.md` tasks, and write the remote host as a placeholder or as an environment variable's name.

### 3.7 Projects' HANDOFF.md files are oversized diaries, not updated since the macOS and win-arm64 work (Medium)

Four of them exceed 70 KB:
- `src\frontends\pascal\NativePascal.Frontend\HANDOFF.md`: 117,490 bytes;
- `src\frontends\csharp\NativeCSharp.Frontend\HANDOFF.md`: 115,033 bytes;
- `src\core\NativeCompiler.LLVM\HANDOFF.md`: 109,483 bytes;
- `src\core\NativeCompiler.HNIR\HANDOFF.md`: 70,728 bytes.

Their bullets record finished tasks, each "on `claude/<branch>`" and often "for ATLAS DevTools' review before it is stacked". Most of the branches they name no longer exist:

| Handoff | Branches named | Gone |
|---|---|---|
| `NativeCSharp.Frontend` | 19 | 19 |
| `NativeCompiler.LLVM` | 23 | 15 |
| `NativeCompiler.Modules` | 12 | 10 |
| `NativeCompiler.HNIR` | 30 | 12 |
| `tests\SelfHost` | 9 | 9 |

`NativeCompiler.LLVM`'s handoff says "Updated: 2026-11-30", and its first bullet still says Part 1 is "on `claude/av-part1`, rebased onto `main` at a87239b40". None of these files was updated for the macOS target (2026-12-05 to 12-07) or for win-arm64 (2026-12-11), though both changed their folders. Commits to each folder after its handoff last changed:

| Project | Handoff last changed | Later commits to the folder |
|---|---|---|
| `NativeCompiler.Platform` | `ae9f05078`, 2026-11-30 | 26 |
| `NativeCompiler.LLVM` | 2026-12-04 | 16 |
| `NativeCSharp.Frontend` | 2026-12-04 | 14 |
| `NativePascal.Compiler` | 2026-11-30 | 11 |
| `NativeCSharp.Compiler` | 2026-11-30 | 10 |
| `NativeCompiler.Linker` | 2026-12-04 | 10 |
| `tests\SelfHost` | 2026-12-04 | 9 |
| `NativeCompiler.Modules` | 2026-11-30 | 8 |

`AGENTS.md` section 14 asks that the changed project's `HANDOFF.md` be updated before work is handed on, showing the current state with obsolete information removed. What to do: cut each to its current state (objective, open problems, next step), drop the finished-task bullets (they are in `DONE.md` and in git), and add what the macOS and win-arm64 work left open in each project.

### 3.8 LLVM 23.1.4 AArch64 workarounds recorded only in DONE.md and the root handoff (Medium)

The win-arm64 work works around three LLVM 23.1.4 AArch64 WinEH defects in `src\core\NativeCompiler.LLVM\Backend.cs` (`DONE.md` lines 7603 and 7612):
- `CodeGenOptLevel::Less` for unoptimized `win-arm64`, against a `RegAllocFast` crash on `cleanuppad` funclets;
- `-aarch64-enable-compress-jump-tables=false`, against a 1-byte compressed jump table overflowing in `NativeCore.dll`;
- `-aarch64-tbz-offset-bits=12` and `-aarch64-cbz-offset-bits=17`, against branch fixups overflowing in large images.

`git grep -l -i 'tbz-offset\|compress-jump-tables' -- '*.md'` finds only `DONE.md` and `HANDOFF.md`. None of these has them: the root `implementation.md`, section 6 ("Known Traps"); `src\core\NativeCompiler.LLVM\implementation.md` (220 KB, last changed in `f9ba743cc` on 2026-12-04, no match for "arm64"); `Documents\architecture\win-arm64-target-v1-draft.md`. `AGENTS.md` section 12 says traps go in `implementation.md`. The handoff is to be cut to the current state, and nobody reads `DONE.md` before debugging, so the next agent who meets these failures will not find them. What to do: add them to the LLVM `implementation.md` (or to the root's section 6), each with the LLVM version and its symptom.

### 3.9 Work landed with no task, done record or handoff entry (Medium)

These landings have no task in `TO-DO.md`'s history and no `DONE.md` entry (`git log -S` on their titles and `grep -i` on `DONE.md` find nothing):
- `da16a5afa` (2026-12-10 13:11), "CLI: print --version banner at start of compilation on ncs, npas, and ncp": it changes the output of all three compilers' command lines, which is part of the contract (`AGENTS.md` section 5: "Before changing one, ask").
- `0e2f23a41` (2026-12-10 12:18), Native.UI.Windows v2 (Option C): 20 files and 3,923 lines, recorded only in `libraries\Native.UI.Windows\HANDOFF.md`.
- `c524cbee0` (`Documents\native-WPF-implementation.md`), `69a833dd2` (the Native.UI.Windows user guide), `709a7eea4` (a fix to an edit control's caret), `4d57bf3df` (`NCP_VERSION` in `layout-macos.sh`) and `2ce552fab` (`Documents\linux-port.md`).

The user may have asked for them in chat, which the repository cannot show. But `AGENTS.md` section 16's workflow holds "for every task, whether or not it came from `TO-DO.md`", and a change to the compilers' output needs the user's approval on record. What to do: add a `DONE.md` entry for each, and either record the user's approval of the banner or revert it.

### 3.10 The Pascal line's task file and handoff stopped on 2026-11-17 to 11-21 (Medium)

`TO-DO-PAS.md` has one open task, `## [WORKING] The Pascal Line in main` (line 7). Its last dated line is "Since (2026-11-21 21:22)". Lines 17–126 are a chronological diary of about 50 KB that names 48 branches, 31 of which no longer exist. What the task waits for has happened: `pascal-frontend` (`3cfb994f3`, 2026-11-30) is an ancestor of `main` (`git merge-base --is-ancestor pascal-frontend main`), and the Pascal line has landed directly in `main` since then. `[WORKING]` means "being worked on right now" (`TO-DO-INSTRUCTIONS.md`, "Marks"). Root `HANDOFF.md` line 28 says all tasks above `# END-OF-TO-DO` in `TO-DO-PAS.md` are complete, which contradicts that mark. `HANDOFF-PAS.md` says "Updated: 2026-11-17" and is stale throughout:
- it says `pascal-frontend` is at `f06396b4`, which "ATLAS DevTools lands … in `main` with its next landing line";
- its validation is that of 2026-11-17 (`PascalExecution` 1,448 checks);
- it says the Language Reference's section 16 "lists 27 known defects", where `Documents\pascal\Native-Pascal-Language-Reference.md` section 16 now has 91 numbered items;
- its Next Steps send the reader to "the generics design's nine items", all of which went to `DONE-PAS.md` on 2026-12-04 (`7000c312d`).

What to do: close the `[WORKING]` task (or reduce it to what is still open, with the diary moved to `DONE-PAS.md`), and rewrite `HANDOFF-PAS.md` for the current state.

### 3.11 Tasks below `# END-OF-TO-DO`: one restates finished work, one names branches that are gone (Low)

Below the marker (`TO-DO.md` line 21) are:
- "Platform: NativeExecution Died Once in LNIR's FinalReturn…", marked `[IDLE]`;
- "Linker: Identical Code Folding (/opt:icf) for Monomorphized Functions", with no mark;
- "Platform: Canonical Reference-Type Generic Sharing (__Canon)", with no mark;
- ".NET 11 and C# 15", marked `[DEFER]`.

The user put the marker there (`02245c372`, 2026-12-06, for ICF and `__Canon`; `9630a4bdc`, 2026-12-11, for FinalReturn), so agents must leave these tasks alone. Three things are still wrong with them.

(1) The ICF task (added by `a0575d8da`, 2026-12-05) asks to "Enable safe Identical Code Folding (`lld-link` `/opt:icf` … and LLVM `unnamed_addr` where legal) so byte-identical monomorphized functions merge … without breaking function-pointer or delegate identity". That was done on 2026-11-12: `DONE.md` line 3977 holds "[DONE] Backend: Identical Code Folded by the Linker"; `src\core\NativeCompiler.Linker\Linker.cs` line 466 passes `/opt:icf` (since `716247b12`); and `src\core\NativeCompiler.LLVM\implementation.md` line 254 describes it ("Sections, and identical code folded"). Its 94.84 MB measurement of `ncs.exe` was taken with folding already on. A user who brings the task back gets work whose premise does not hold (`AGENTS.md` section 3).

(2) The FinalReturn task's last dated line (2026-11-30 03:33) still waits for "a quieter machine" for its bounded search, which has never been run. Root `HANDOFF.md` line 60 lists it as the one "passive/monitoring item remaining in `TO-DO.md`" without saying it is below the marker, and does not mention ICF and `__Canon` at all.

(3) The FinalReturn task names `claude/finalreturn-crash`, `claude/landing88` and the worktree `artifacts\finalreturn`, all of which are gone (`git branch --list`, `ls artifacts`); `AGENTS.md` section 14 lets a branch be named "only while the branch exists".

What to do: rewrite the ICF task as what is actually left (measure what folding saves now, and what it does not fold), or note that it is done; name commits (`b10ed2e03`, `8824d8fff`) instead of the gone branches; and say in the handoff that these tasks are held below the marker.

### 3.12 `[DONE]` at the end of headings, and DONE files too big to read (Low)

Seven entries closed on 2026-12-03/04 put the mark after the title (`DONE.md` lines 7233, 7357, 7363, 7369, 7375, 7381 and 7386, for example "## Platform: One Language-Neutral Driver [DONE]"), against `TO-DO-INSTRUCTIONS.md`, "Marks" ("A mark goes at the beginning of a task's heading"). About 230 older entries (lines 5 to 3634) do the same, and 150 in `DONE-PAS.md`, but those predate the rule. Separately, `DONE.md` is 1.67 MB in 7,618 lines and `DONE-PAS.md` 4.65 MB in 26,182 lines, far more than an agent can read whole. That is acceptable for an archive, but `HANDOFF.md` sends readers there for finished work ("Finished work is in `DONE.md` and `DONE-PAS.md`"). What to do: move the mark to the front in the seven recent entries, and consider splitting the DONE files by month, if the user agrees.

### Not verified

- Whether the user asked in chat for the landings in 3.9 (the `--version` banner, Native.UI.Windows v2 and the documents). The repository has no record either way. The user's own session transcripts would show it.
- Which three `NativeExecution` checks failed in main's checks on `902ff668d` (2026-12-06 23:53). `artifacts\m10-measure\main\mc-ne.txt` was overwritten by the next run, so a rerun on `902ff668d` would be needed to know.
- Whether `artifacts\avpart1`, no longer a registered worktree, still has its `upstream` junctions into the main checkout (area 1 covers it). `Get-Item artifacts\avpart1\upstream\* | Select LinkType` would show it.
- Whether the HNIR `StoreUncounted` design (`Documents\architecture\uncounted-reference-store-v1-draft.md`, "Status: Draft", HNIR format 41, `fc96a3c52`), designed and built in one sitting on 2026-12-04, needed the user's approval under `AGENTS.md` section 3. The task asked for "a platform decision first … in a design document", without saying whose.

### Checked and found sound

- `TO-DO.md` has no `[WORKING]` task, no `[DONE]` task left in it, and no duplicate titles; `DONE.md` and `DONE-PAS.md` have no duplicate headings either.
- Every `DONE.md` heading carries a `[DONE]` mark (the one exception, line 1062, is the old "M8: Low-Level Code [SPLIT]").
- The four tasks the brief names are done and in `main`, each before `65634912f`, where main's `-Stage2` checks ran: "A Dependency on a Named Module's Library…" `76060aa31`, "A Reference Stored Uncounted…" `fc96a3c52` (with its Pascal follow-on at `DONE-PAS.md` line 26111), "CSpeed's Generic Program…" `e741b97a4`, and "Access Violation" Part 1 `6e1c8217f` (3.4).
- The win-arm64 commits named in `TO-DO.md` line 15 exist in `main`.
- The groupings in use are defined in permanent documents: the five parts in `win-arm64-target-v1-draft.md` section 1; P1–P4, 1.1–1.6, 2.1–2.5 and 3.1–3.5 in `gui-framework-v1.md` section 14; question 13 in the driver draft's slice table; the nine generics items in `generics-v1-draft.md` section 12.
- The bold questions in `TO-DO-PAS.md` (lines 142–160) are under "Free Pascal Compatibility", which the user marked `[DEFER]` (`cd9f0957b`), so leaving them alone is correct.
- No left-behind `exceptions-seen.log` was found in `artifacts\m10-measure\main` (only `walk-cut-exceptions-seen.log`, which a test leaves there on purpose), so FinalReturn's log has caught nothing new.

## 4. Build, checks, licensing and code rules

### 4.1 Main's checks have not run on any of the 25 code commits since 2026-12-07 (High)

The last run of `tools\Checks\main-checks.ps1` checked `4ee31c93b` (committed 2026-12-07 00:18) and ended at 01:26 that night: `artifacts\m10-measure\main\main-checks.log` ends `00:19:19 main at 4ee31c93b` … `01:26:04 SelfHost --stage2: exit 0` … `done`, and `stage2-last.txt` reads `2026-12-07 01:26 exit 0 at 4ee31c93b`. Nothing has been logged since. `git log --oneline 4ee31c93b..main -- src runtime tests tools libraries` lists 26 commits (25 that change code; `69a833dd2` adds only a user guide), from `49ba176d8` (2026-12-07 02:28, Mach-O backend fixes) to `cbe9888d7` (2026-12-11 19:10), among them:

- the five win-arm64 parts `e6ffa834f`, `8d4e3b2f2`, `8e968bca5`, `b81c4b863`, `49e685b4c` (backend, linker, `__chkstk`, fault conversion, NativeCore, frontends, CLI, `layout.sh`);
- the GUI prerequisites `8a5d2436e` (`[NativeCounted]` and `NlibModifiers.Counted` across C# and Pascal), `18c74d84a` (`--win32res`, `--win32-manifest`), `47b68ba8e` (`SynchronizationContext` in the core, await continuation capture), `1d0fd80d4` (Pascal delegates and events), all of which change `src\` or `runtime\NativeCore`;
- `da16a5afa` (a banner printed by every compilation, 4.4) and the GUI library's phases.

`tools\Checks\README.md` says main's checks run at "every landing", with `-Stage2` "after a landing that changes the compiler itself". The root `HANDOFF.md` (section 3, the Win-Arm64 milestone) records only `PlatformDrivers` 207/207, `SelfHost --platform win-arm64`, `PascalNative --platform win-arm64` and `NativeExecution --platform win-arm64 --compile-only` 13/13 for the ARM64 work: not the x64 NativeExecution suite, ParserNative, SelfHost Stage 1 or Stage 2 on `main`. The gap reports were refreshed in `cbe9888d7` without a log line, so it is not known on which code they ran. The daily `-Stage2Only` run last wrote `stage2.log` on 2026-11-17.

So `main`'s latest code, including changes to the backend, the core and both frontends, is unchecked by the tier the user set. What to do: run `main-checks.ps1 -Stage2` on `main` now, from PowerShell, before more lands, and bisect any failure over these commits.

### 4.2 NativeExecution has failed in every run of main's checks since 2026-12-04, and no task tracks it (High)

Every NativeExecution line in `main-checks.log` from the run on `65634912f` (2026-12-04) onwards is `exit 1`: nine runs, `FAIL: 1 of 3316 checks failed`, and `FAIL: 3 of 3316` on `902ff668d` (2026-12-06 23:53). The last output, `mc-ne.txt` (UTF-16), names the one failure: `CHECK failed: directory-infos: threw System.Reflection.TargetInvocationException … System.IO.IOException: The parameter is incorrect. at System.IO.FileSystem.MoveDirectory … at System.IO.DirectoryInfo.MoveTo … at Program.Moving()`, thrown on the CLR's side of `AgreesPrinting` (`tests\NativeExecution\Program.cs` line 444). `HANDOFF.md` (lines 42 and 78) puts it down to Windows 11 build 26200.9974 refusing a destination with a trailing backslash (`x\..\move3\`), and lists it as a next step to "decide", but `TO-DO.md` has no task for it (`grep -n "directory-infos\|26200\|move3" TO-DO.md` finds nothing).

A suite that is always red hides new failures: the run on `902ff668d` failed 3 checks, and nothing records what the other two were (`mc-ne.txt` has since been overwritten). Meanwhile the documents call these runs green: `HANDOFF.md` line 46 says "Final Windows `main-checks.ps1 -Stage2` on `4ee31c93b` (2026-12-07): **PASSED 100%**", and commit `852a2ba9b` says "after green main-checks -Stage2 on 4ee31c93b", though that run's NativeExecution exited 1. What to do: open a task to change `directory-infos` so that it no longer depends on the OS's handling of a trailing separator (or confirm the cause and drop that case), so that the suite is green again; and report a run with a failing step as failed.

### 4.3 The macOS packages ship a libLLVM.dylib the project links itself, which the notices call LLVM's unaltered release (Medium)

`THIRD-PARTY-NOTICES.md` line 353 says the LLVM binaries "are LLVM's official 23.1.4 releases (… `LLVM-23.1.4-macOS-ARM64.tar.xz` / `LLVM-23.1.4-macOS-X64.tar.xz` for macOS), unaltered", and that `layout-macos.sh` redistributes `libLLVM.dylib`. But `tools/fetch-toolchains.sh` lines 159 to 192 build `libLLVM.dylib` where the release has none: `clang++ -shared … -Wl,-all_load $LIBS $ZSTD_ARG -lz -lcurses -lxml2`, with `ZSTD_ARG` Homebrew's static `/opt/homebrew/lib/libzstd.a` or `/usr/local/lib/libzstd.a` if the build machine has one (any version), or else a stub of eight `ZSTD_*` functions written by the script. `tests/SelfHost/layout-macos.sh` lines 69 and 70 copy that file into the package, and the packages in `installers\` carry it: `ncp-dist-macos-arm64.tar.gz`'s `bin/libLLVM.dylib` loads `/usr/lib/libxml2.2.dylib` and `/usr/lib/libncurses.5.4.dylib`, as that link line makes it (the x64 one loads `libedit` instead, so the two packages' libraries were made differently).

So the notices describe neither what is shipped nor, where Homebrew's `libzstd.a` was linked in, the Zstandard version in it: the notices' Zstandard 1.5.7 entry is for "LLVM's Windows release" only (line 636), and nothing says what the macOS release's own `ld64.lld`, `dsymutil`, `llvm-lipo` and `llvm-objdump` link statically. The heading (line 351) also leaves out `llvm-objdump`, which `layout-macos.sh` ships (lines 73 to 75). And the macOS archive's SHA-256 is checked only if `LLVM_MACOS_SHA256` is set (line 151), where both Windows archives are pinned (`854bffcf…` for x64, `f0d2e324…` for ARM64), against `AGENTS.md` Rule 10 and the pinning that `implementation.md` section 3 describes. What to do: pin the macOS archives' hashes; build `libLLVM.dylib` the same way on every machine (always the stub, or a pinned Zstandard); and say in the notices that the project links it, and with what.

### 4.4 Every compilation now prints a two-line banner, a change to the command line's output with no recorded request (Medium)

Commit `da16a5afa` (2026-12-10, "CLI: print --version banner at start of compilation on ncs, npas, and ncp") makes `Tool.Build` print `Version(...)` first (`src\core\NativeCompiler.Platform\Tool.cs` line 692, `printBanner = true` by default, line 617), and `ncs --emit-core` and `--emit-core-dll` do the same (`src\frontends\csharp\NativeCSharp.Compiler\Program.cs` lines 235 and 261). The banner is two lines on the standard output (`Tool.cs` lines 325 to 330: the name, version and build number, then the HNIR format, `.nlib` and ABI versions and LLVM's). The manual's row for `--version` was changed to say so (`Documents\NCS-User-Manual.md` and `Documents\pascal\NPAS-User-Manual.md`).

The output of a command line is part of the contract (`AGENTS.md` section 5: "Before changing one, ask"), and every build's output changed. Neither `TO-DO.md`, `DONE.md`, `TO-DO-PAS.md`, `DONE-PAS.md` nor `HANDOFF.md` holds a request or an approval for it (`grep -n -i "banner\|--version"` finds nothing there), and main's checks have not run since (4.1), so whether a check that compares a compiler's output is affected is not known. What to do: ask the user whether builds should print the banner; until then, the request's absence is worth recording in `TO-DO.md` as a question.

### 4.5 No check script builds or tests the GUI library that the packages now ship (Medium)

Since `c3e9d1d69` (2026-12-10), `tests\SelfHost\layout.sh` builds `Native.UI.Windows.nlib` and `bin\shared\Native.UI.Windows.dll` into every Windows package (lines 188 to 215). Its three suites, `tests\NativeUiWindowsHeadless`, `tests\NativeUiWindowsWin32` and `tests\NativeUiWindowsSmoke`, are PowerShell scripts (`run.ps1`) that only an agent or the user starts: `grep -n -i "NativeUi\|Native.UI\|layout" tools\Checks\main-checks.ps1 tools\Checks\worktree-checks.ps1` finds nothing, and main's checks run the build, NativeExecution, `parser-gap.sh`, SelfHost, PascalNative and Stage 2 only (`main-checks.ps1` lines 35 to 65). The library is 40 files and about 18,500 lines of Native C# that use the core, the C# frontend's `[NativeCounted]`, delegates, COM interop and `--win32-manifest`, so a change to the core or the compiler can break it, or the package's build, with every check green. The results the handoffs give (`libraries\Native.UI.Windows\HANDOFF.md` lines 21 and 22: 274 and 263 passed; root `HANDOFF.md` section 3: 212/212 and 239/239) are of single runs at landing. What to do: add the headless suite and the Win32 suite (through `OnDesk`) to `worktree-checks.ps1`, and at least the library's build to main's checks; or say in `implementation.md` that they are left out, and why.

### 4.6 Pascal test programs make windows and call MessageBox on the user's desktop (Low)

`AGENTS.md` section 11 asks that every test that opens a window or a dialog run on a desktop of its own. Several programs that `tests\PascalExecution` builds and runs on the user's desktop create windows: `CreateWindowEx` in `ControlsShell.dpr` line 96, `HelpManagerWindow.dpr` line 88 (`WS_OVERLAPPEDWINDOW`), `ProceduralFields.dpr` line 201, `WindowsHookTypes.dpr` line 82, `WindowsOtherUnits.dpr` line 37, `WindowsParameterModes.dpr` lines 70, 159 and 171, `WindowsPointerParameters.dpr` line 44; and `WindowsApi.dpr` lines 153 and 154 call `MessageBox` and `MessageBoxW` with the owner `HWND($DEAD0)`, counting on the call failing with `ERROR_INVALID_WINDOW_HANDLE`. None of the windows has `WS_VISIBLE` and none is shown (`grep -n "WS_VISIBLE\|ShowWindow("` finds no call), so today nothing appears; but nothing but each program's care keeps it so, and a message box that did not fail would wait on the user's screen with the check blocked. What to do: run PascalExecution's programs through an `OnDesk` launcher too (the one in `tests\NativeUiWindowsWin32\OnDesk.cs`), or accept the hidden windows explicitly in `implementation-pas.md`.

### 4.7 Source lines over the length rule throughout (Low)

`AGENTS.md` Rule 4 asks for lines under about 125 characters where `implementation.md` gives no other length, and none of the `implementation.md` files gives one. Counting tracked `.cs` and `.pas` files (`awk 'length($0)>140'`): `src\core` 2,209 lines over 140 (116 over 200), `src\frontends` 6,940 (318), `runtime\NativeCore` 4,993 (394), `tests\NativeExecution` 3,649 (961), `libraries\Native.UI.Windows\src` 90 (5). Most is older work that predates the rule's present wording; it is worth only a note in `implementation.md` (the length the project actually keeps) or a rule for new code, not a reformatting (`AGENTS.md` Rule 7).

### 4.8 Small faults in the notices and the pins (Low)

- `THIRD-PARTY-NOTICES.md` lines 6 to 8 are one paragraph wrapped over three lines, against Rule 4's "Do not wrap Markdown"; and 196 lines inside its code blocks are over 75 characters. The latter are license texts reproduced as their sources give them, which should stay verbatim: Rule 4's 75-character limit does not fit them, and it is worth saying so as an exception.
- The OpenSSL 3 entry (lines 799 to 810) is for a library that is neither in the repository nor in any layout (`layout-macos.sh` copies no `libssl` or `libcrypto`; the macOS package lists none), which compiled programs load from the user's own installation at run time. `implementation.md` section 1 says the file holds "the exact license text of each third-party component in the repository, in the native compiler's layout or in its installer"; the entry gives a short notice instead of the Apache License 2.0 text. Either keep it as information and say so, or drop it.
- `upstream\core-math-pin.json`'s `status` names `runtime\\NativeCore\\NativeCore\\CoreMath` as where the functions are; that folder no longer exists, they are in `runtime\CoreMath` (as `THIRD-PARTY-NOTICES.md` line 168 says).
- `tests\NativeUiWindowsSmoke\run.ps1` line 13 falls back to the absolute path `d:\PROJECTS\DevTools\toolchains\LLVM-23.1.4\bin\llvm-readobj.exe`, which is wrong in any other checkout or worktree; `$RepoRoot` is computed two lines earlier.

### Not verified

- Whether LLVM's Windows ARM64 release links zlib 1.3.2, Zstandard 1.5.7 and libxml2 2.9.12 into `LLVM-C.dll`, `lld-link.exe` and `llvm-dlltool.exe` as the x64 release does: the notices' paragraph (line 636) speaks of "LLVM's Windows release" and was written before the ARM64 package existed (`git show 3ce76b59b:THIRD-PARTY-NOTICES.md`). `build_llvm_release.bat` at `llvmorg-23.1.4`, or the ARM64 binaries' version strings, would confirm.
- What the macOS release's `ld64.lld`, `dsymutil`, `llvm-lipo` and `llvm-objdump`, which `layout-macos.sh` ships, link statically.
- Whether the shipped arm64 `libLLVM.dylib` holds Homebrew's Zstandard or the script's stub: it carries only a few `ZSTD_` names (`ZSTD_createCCtx`, `ZSTD_freeCCtx`, `ZSTD_compressBound`, `ZSTD_compress`, `ZSTD_isError`) and none of Zstandard's error strings, which points to the stub, but that is not proof. Running `nm` on it on the Mac would confirm.
- Apple's terms for `MacOSX.sdk`: `tools\MacOs\README.md` ("Staging `MacOSX.sdk`") has it copied from the MacBook Pro to `toolchains\MacOSX.sdk` on the Windows PC. It is git-ignored and not redistributed, but Apple's SDK agreement may limit its use to Apple-branded computers; the user's reading of that agreement would settle it.
- Crash dialogs: NativeExecution and PascalExecution start programs that fail fast or fault on purpose, and no harness sets `SetErrorMode(SEM_NOGPFAULTERRORBOX)` or a WER flag for them (`git grep` for `SetErrorMode`, `SEM_NOGPFAULTERRORBOX`, `WerSetFlags`, `DontShowUI` finds only the core's `DriveInfo` and Pascal's declarations). On ATLAS, Windows Error Reporting is off (`HKLM\SOFTWARE\Microsoft\Windows\Windows Error Reporting`, `Disabled` = 1), so no dialog shows here; on a machine where WER's UI is on, such a crash might show one on the user's desktop.
- Whether the banner of 4.4 breaks a check that compares a compiler's standard output: only main's checks would tell.

### Checked and found sound

- `dotnet build DevTools.slnx -c Release -nologo -v q`: 0 warnings, 0 errors, 43 s (`build-release.log` in this folder); then a full rebuild with `--no-incremental --no-restore`, so that no warning was hidden by an up-to-date project: 0 warnings, 0 errors, 3 min 42 s (`build-release-rebuild.log`).
- Warning suppressions, outside `upstream\` and `artifacts\`: the one `NoWarn` (`tools\CoreMathCheck\CoreMathCheck.csproj` line 14), the `#pragma warning disable` in `runtime\CoreMath\UInt128.cs` line 13, `RegexParser.cs` lines 88 and 141 (dotnet/runtime's own) and `tests\NativeExecution\ExceptionsSeen.cs` line 70, and the installer's `SuppressIces` ICE61, each with its reason beside it. The six in `tests\NativeExecution\Program.cs` (CS1998 line 17920, CS8500 lines 20363, 20407 and 21037, SYSLIB0051 line 26961, SYSLIB0037 line 27003) are inside the C# programs the tests compile, which use obsolete or unsafe members on purpose; they carry no reason but do not touch the build. No `TreatWarningsAsErrors`, `WarningLevel` or `-nowarn` in any project or script; no `Directory.Build.props`.
- Every package the 50 projects restore: `Microsoft.CodeAnalysis.CSharp` and `Microsoft.CodeAnalysis.Common` 5.9.0 (the Roslyn notice), `Microsoft.CodeAnalysis.Analyzers` 5.9.0-1.26328.17 (an analyzer used at build time only, never shipped), the `PackageDownload` `Microsoft.NETCore.App.Runtime.win-x64` 10.0.12 (`RuntimePackVersion`, matching its notice), and `WixToolset.Sdk` and `WixToolset.UI.wixext` 5.0.2 (matching theirs). No test framework is used: the tests are console programs.
- `Microsoft.Windows.SDK.Win32Metadata` 71.0.45-preview (`tools\WinapiGenerator\Program.cs` line 16) matches its notice; both Windows LLVM archives are pinned by SHA-256 in `tools\fetch-toolchains.sh` and named in the notice; `tools\MacOs` references no package and runs the system's `ssh` and `scp` (`RemoteRunner.cs` lines 113 and 114); CMake 4.4.5 builds only the C11 prototype and ships nowhere, so it needs no notice; the submodules' pins (Roslyn `35d9211b`, dotnet/runtime `v10.0.9` `5eaa18a9`, CORE-MATH `f3610591`) match the notices.
- Every file a notice names still exists and holds what the notice says (puff's `Inflater` in `Compression.cs`, Dragon4 in `FloatingFormat.cs`, `GenericMathTranscendental.cs`, `UnicodeData.cs`, `System.Character.pas`, `RegexCaseEquivalences.Data.cs`, `runtime\CoreMath`, `SslStream.cs`); nothing in `libraries\Native.UI.Windows\src` is copied from a third party (no copyright, license or "ported" text in it).
- No root `LICENSE`, and no `PackageLicense*`, `Copyright`, `Authors`, `Company` or `Product` metadata in any project; no `AssemblyCopyright` or `LegalCopyright` in the source; `Documents\License.txt` is the one license, laid out by both layout scripts.
- GUI programs and the user's desktop: `tests\NativeUiWindowsWin32\run.ps1` and `tests\NativeUiWindowsSmoke\run.ps1` start every GUI program, `FormDesigner.exe` included, through `OnDesk.exe` (`CreateDesktopW` and `CreateProcessW` with `lpDesktop`, `OnDesk.cs` lines 172 and 196); `tests\NativeUiWindowsHeadless` makes no window (it reads `Screen` only); `tests\RuntimeOwnership`'s window is message-only (parent `-3`, `HWND_MESSAGE`); the user's `examples\HelloWorld` has no runner.
- Rule 11: `Native.UI.Windows`' `ToolTip` clamps its width to 350 DIPs (`ToolTipAndValidation.cs` lines 19 and 57 to 66) and wraps.
