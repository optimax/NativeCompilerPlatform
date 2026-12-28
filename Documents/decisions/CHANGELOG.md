# Decision Change Log

The changes to the decisions of the Native Compiler Platform, newest first (Plan WS-A, task 1). A decision changes only with the user's approval and a new or amended record (`implementation.md`, section 4); each change gets an entry here. `tools/DecisionInventory/decision_inventory.py` checks that every record has an entry, and reads this log into `inventory.json`.

## 2026-12-28

- Root `LICENSE` adopted by the user (answer (a) to TO-DO "Release: Add Root LICENSE and Update README.md for Public End Users"): moved `Documents\License.txt` (MIT License with Compiled-Program Exception) to repository root `LICENSE` and updated `tests\SelfHost\layout.sh`, `layout-linux.sh`, and `layout-macos.sh` to lay out root `LICENSE` as `License.txt`.
- Plan §16, item 21, amended by the user (TO-DO "Release: Build Clean Public Export Script for `NativeCompilerPlatform` and Clean Up `Native.UI` References", Q1(c) and Q2(b)): `DevTools` remains the internal working repository while the public open-source release is exported to a clean repository named `NativeCompilerPlatform` (without internal agent files or private commit history); `Native.UI` stays private for now and will be released shortly as its own clean public repository under the same license once ready, with broken local-path links removed from public user manuals.

## 2026-12-18

- Plan §16, item 14, aligned with the user's Target Linux, Target Win32, `win-arm64` preview, and pre-1.0 ABI decisions (`Documents\DevTools-Project-Goals.md`, updated 2026-12-18): Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31; `Documents\architecture\linux-target-v1-draft.md`) and Win32 (`win-x86`, 32-bit cross-compilation target hosted by the 64-bit compilers; `Documents\architecture\win32-target-v1-draft.md`) are implemented in `main`; `win-arm64` is labeled preview pending real ARM64 hardware verification; `musl` Linux and native 32-bit self-hosted compilers remain deferred; and Object ABI 1.0 / `.nlib` 1.0 freeze is reserved for `1.0` GA rather than blocking pre-`1.0` releases.

## 2026-12-17

- Goals and Plan §16, items 14 and 20, aligned with the user's later approvals (`Documents\DevTools-Project-Goals.md`, updated 2026-12-17): item 14 records Windows (`win-x64`, `win-arm64`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), the shared platform library (`NativeCompiler.Platform.dll` / `libNativeCompiler.Platform.dylib`, approved 2026-12-04), and queued Linux (`linux-x64`, `linux-arm64`), with 32-bit x86 still deferred; item 20 records `Native.UI.Windows` v1/v2, `CodeEditor`, `FormDesigner`, and `NuiformGen` (approved 2026-12-09 to 2026-12-15, now in sibling repository `..\Native.UI`), with cross-platform GUI (`Native.UI.Mac`, `Native.UI.Linux`) and a full IDE still deferred.

## 2026-11-30

- NC-006 amended by the user (answer (a) of 2026-11-29 to TO-DO "Platform: An Access Violation as an Exception a Program Can Catch", and answers (a) and (b) of 2026-11-30 to the two questions of [`architecture/access-violation-v1-draft.md`](../architecture/access-violation-v1-draft.md), section 11): an access violation in an image's own code is the module's failure exception, raised where it happened, under exact exception tables in every module, a `try` that may see one compiled as an asynchronous region, its `finally` running for a fault in its own routine; other faults stay fatal ([NC-006 amendment](NC-006-amendment-faults.md)). NC-006 is "Approved, amended". Built for C# by TO-DO "Platform: "Access Violation" Part 1, Faults as the Platform's Exceptions".

## 2026-11-17

- NC-009's open points and NC-007 Rev. 2's debug registry brought up to date (from the audit's section 9.1): NC-009 lists §16, item 3 as decided (2026-11-08) and item 6 as met (2026-11-04), and no longer calls the dependency report missing; NC-007 Rev. 2's "debug registry checks" name the registry as NC-003.1's amendment makes it, a build with `--trace`. The records' statuses are unchanged.

## 2026-11-16

- Plan §16, item 2, revised by the user (answer (a) to TO-DO "Modules: When the Object ABI Is Frozen", from the audit's section 3.6): the object ABI ([`architecture/object-abi-v1-draft.md`](../architecture/object-abi-v1-draft.md)) is versioned, not frozen, each change a new version numbered as before, until the object model's part 4 and "Across" slices 6 to 9 have landed and M11's gates pass for Pascal too; the frozen version is numbered 1.0.
- NC-003.1 amended by the user (answer (a) to TO-DO "Platform: What --trace Catches", from the audit's section 3.5): the debug allocation registry is a build with `--trace`, extended to check a class object before each field access, method call and interface call and to report a double free inside a region, in place of the C11 prototype's registry ([NC-003.1 amendment](NC-003.1-amendment-trace.md)). NC-003.1 is "Approved, amended".
- NC-010.3 confirmed by the user (answer (a) to TO-DO "Platform: The Three Type Layers Across Languages", from the audit's section 3.4): a crossing between languages is declared by mappings in the `.nlib`'s neutral declarations, each type keeping its identity there, with no conversion at run time where the runtime type is shared and the semantics agree, and a conversion function only where they differ. The record's status is unchanged.
- NC-010.6 read by the user (answer (a) to TO-DO "Runtime: Two Run-Time Libraries Above One Kernel", from the audit's section 4.3; Plan §8A.6): one shared kernel and two run-time libraries above it by design, each in its own language, sharing generated data and ported algorithms from one source. The record's status is unchanged.

## 2026-11-09

- The user decided Plan §16, items 2 and 8, for separately linked images: the object ABI v1 ([`architecture/object-abi-v1-draft.md`](../architecture/object-abi-v1-draft.md)), approved and frozen with M11's gate passing (TO-DO "Modules: An ABI Freeze Candidate (M11)" and "Modules: The DLL Gate (M11)"). Its questions, each answered (a): the layouts the backend emits as v1, a change taking a new ABI version; one runtime and core image, `NativeCore.dll`, for a program that uses a native DLL; an interface map in each descriptor; one descriptor per generic instantiation in the process; the ABI version and the layout hash checked at a client's build and at its start; exceptions crossing an image's boundary as within one image, between C# and Pascal as well.
- NC-004, its amendment and NC-007 Rev. 2: their open points on §16, items 2 and 8, point to the object ABI v1 as decided; the records' statuses are unchanged.

## 2026-10-30

- The user decided Plan §16, items 1, 10 and 20 to 24 (Plan §16; `DONE.md`):
  - item 1: Roslyn 5.9.0, commit `35d9211b`, the current stable release;
  - item 10: LLVM 23.1.4;
  - item 20: the RAD component framework, GUI and IDE are deferred;
  - item 21: the names (Native Compiler Platform, Native C#, Native Pascal) and the repository (DevTools);
  - item 22: one helper library compiled by both stages, with C# 14 extension members for `Free`;
  - item 23: the native build format is chosen at Stage 1;
  - item 24: `FreeAndNil` (the next entry).
- NC-002 amendment: generic `FreeAndNil<T>(ref T? instance) where T : class` adopted by the user. It clears the variable, then frees the object.
- NC-002 amendment: `using` frees its native class resource, with the semantics of `try { … } finally { o.Free(); }` (the user's decision), by the lowering mechanism the user accepted the same day. It makes NC-002 "Approved, amended".
- NC-004 amendment recorded in a file of its own: the common object header that NC-007 Rev. 2 introduced, which makes NC-004 "Approved, amended".
- NC-008: the user confirmed that "Agreed architectural direction" (NC-008.19–.25) binds as a direction, with its details still to be approved.
- Records NC-001, NC-002, NC-003, NC-003.1, NC-004, NC-005, NC-006, NC-007, NC-008, NC-009 and NC-010 reconstructed from the Plan (M0), with the index `README.md`. The original specification texts are not in the repository, so the Plan remains the authority.
- Design documents live in `Documents\` (the user's decision); the Plan's layout was corrected to match.

## 2026-10-14

- NC-010 approved (NC-010.1–.10), as the Plan's update of this date records.

## 2026-10-13

- The Plan, prepared on this date, consolidates the design session's decisions NC-001 to NC-009 and records their status. NC-001 to NC-006, NC-003.1, NC-007 Rev. 2 and NC-009 are approved and NC-007 Rev. 1 rejected. NC-008 is approved in part, and its other parts are an agreed direction or proposed. When each was decided is not recorded.
