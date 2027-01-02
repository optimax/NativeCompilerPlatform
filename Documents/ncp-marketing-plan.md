# Native Compiler Platform (NCP) — Global Launch & Sustained Marketing Campaign

**Date:** 2026-12-29 (updated 2026-12-30) | **Release:** `v0.1.0-preview.1` (`0.1` Technical Preview) | **License:** Free & Open Source (MIT License with Compiled-Program Exception)

This document is the execution-ready global marketing campaign for the **Native Compiler Platform (NCP)** (`ncs`, `npas`, and `ncp`), tailored to our active external channels (**Hacker News**, **Reddit**, **X**, **LinkedIn**, and **Dev.to**) plus direct email pitches to developer newsletters and podcasts. Every core public asset and pre-launch deliverable is live and verified, so this campaign moves directly into Launch Week (Wave 1), followed by a 6-month engineering-led visibility engine (Waves 2 and 3).

---

## 1. Live Public Assets (Already Verified & Ready)

| Asset | Live URL / Location | Verified Status |
|---|---|---|
| **Main Website & Live Video Demo** | `https://nativecompiler.org/` | Live HTTPS (Cloudflare + IIS), static HTML/CSS/SVG, light/dark modes, 8-target matrix, live click-to-play 68.3s PowerShell demo (`media/ncp-launch-demo.mp4` + `images/zero-crt-proof.png`), 21/21 downloads HTTP 200 |
| **Architecture & Parser Pages** | `https://nativecompiler.org/hnir.html` and `https://nativecompiler.org/aster.html` | Dedicated HNIR/LNIR pipeline page (SVG diagram + 6 stages + CLI inspection flags) and clean-room Aster Delphi 13 parser overview |
| **Direct Downloads & Checksums** | `https://nativecompiler.org/downloads/SHA256SUMS.txt` | All 20 host packages + symbol archives (`0.1.5717` across all 6 hosts, bundling `ncs`, `npas`, and `ncp`) SHA-256 verified 20/20; external HTTPS smoke test passed |
| **Discussion Forum** | `https://forum.nativecompiler.org/` | Live WebLingo WASP forum, 6 NCP boards, 4 seeded starter threads (`#2`–`#5`) live and indexed, Brevo-authenticated `forum@nativecompiler.org` mail confirmed working |
| **Public Source Repository** | `https://github.com/optimax/NativeCompilerPlatform` | Public MIT repo, 3 upstream submodule gitlinks preserved, green GitHub Actions CI |
| **GitHub Release (`v0.1.0-preview.1`)** | `https://github.com/optimax/NativeCompilerPlatform/releases/tag/v0.1.0-preview.1` | Published prerelease with `Documents/Release-Notes-0.1.md` and all 21 verified assets |
| **Launch Media & Copy Kit** | `artifacts/launch-kit/launch-week-posts.md` | Ready-to-paste copy for Hacker News, X, Reddit, Dev.to, LinkedIn, and email pitches, plus 3 real `PrintWindow`-captured PNGs and `ncp-launch-demo.mp4` |
| **Self-Hosted Analytics** | `website/analytics/run-goaccess.ps1` | GoAccess over Web1 IIS W3C logs for both `nativecompiler.org` and `forum.nativecompiler.org` |

---

## 2. Core Narrative, Hook & Brand Guardrails

### The 10-Second Hook

**Native Compiler Platform (NCP)** is a **free and open-source** (MIT) ahead-of-time LLVM 23 compiler platform for **two languages (for now)** — **C# 14** (`ncs`, built on pinned Roslyn 5.9.0 source) and **Delphi 13–dialect Object Pascal** (`npas`, clean-room Aster parser) — compiling straight to standalone native executables and shared libraries across **8 targets** (`win-x64`, `win-x86` Win32, `win-arm64` preview, `macos-arm64`, `macos-x64`, `macos-universal`, `linux-x64`, `linux-arm64`) with **no .NET runtime, no garbage collector, no JIT, and no external Windows C runtime**.

### Five Engineering Proof Points That Earn Developer Attention

1. **Zero-runtime, zero-CRT native output:** `llvm-readobj --coff-imports` on a Windows executable built by `ncs`, `npas`, or `ncp` shows only Windows OS DLLs (`kernel32.dll`, `ntdll.dll`, and built-in `icu.dll` when using globalization/formatting) — no CLR, no CoreRT, no `vcruntime140.dll`, no `ucrtbase.dll`.
2. **Real self-hosting at compiler scale:** `ncs` compiles Roslyn 5.9.0 and itself through byte-identical **Stage 1 -> Stage 2 -> Stage 3** fixed points on Windows x64, macOS ARM64, and Linux x64, backed by 3,337+ C# checks and 2,880+ Pascal checks.
3. **True cross-language native interop with zero marshaling:** `ncp` compiles mixed C# and Pascal files together, and `.nlib` / native DLLs share strings, arrays, classes, interfaces, generics, and exceptions bidirectionally across both languages.
4. **Deterministic memory with safety diagnostics:** Class instances use explicit `Free` (and C# `using` calls `Dispose` + `Free`); strings, arrays, delegates, boxes, tasks, and Pascal interfaces are atomically reference-counted; `--trace` catches double frees and use-after-free bugs immediately.
5. **First-class native debugging & math:** CodeView PDBs with embedded `NativeCompiler.natvis` verified interactively in Visual Studio 2026 (including C# and Pascal locals, strings, arrays, and statics), DWARF / `.dSYM` on macOS, split DWARF v4 on Linux, and correctly rounded CORE-MATH transcendentals.

### Credibility Rules (Never Violate These)

- **Lead with radical honesty about `0.1` Technical Preview:** Explicitly state upfront that Object ABI v9 / `.nlib` 7.0 are unfrozen until `1.0` GA, `0.1` installers are unsigned on Windows / ad-hoc signed on macOS (checksums in `SHA256SUMS.txt`; signing and notarization arrive at `1.0`), `win-arm64` is cross-compiled preview awaiting physical hardware testing, `musl` Linux and `.csproj`/MSBuild integration are not implemented yet, and thin `ncs.exe` is ~95 MB pending `__Canon` reference-type generic sharing.
- **Show runnable code and exact CLI commands in every post:** Never publish an abstract press release without a 10-line C# or Pascal snippet and the exact `ncs`/`npas`/`ncp` command.
- **Respect every community's culture:** Tailor each post to the specific reader (never cross-post identical marketing copy). Spend 100% of Day 0 answering technical comments with concrete numbers, file paths, and links into the public repo.

---

## 3. Target Audiences & Channel Fit

Active self-submit accounts are **Hacker News**, **Reddit**, **X**, **LinkedIn**, and **Dev.to**, supplemented by direct email outreach to developer newsletters and podcasts. Invite-only or external niche forums (such as Lobste.rs and Delphi-PRAXiS) are treated as organic community pickup rather than self-submit steps.

| Segment | Core Pain Point | Winning Angle | Primary Channels |
|---|---|---|---|
| **1. C# / .NET Systems, Tools & Desktop Devs** | GC latency, .NET runtime size/deployment, wanting C-like startup and zero-CRT binaries without leaving C# 14 | Real Roslyn 5.9.0 C# 14, deterministic `Free`/`using`, `--trace`, VS 2026 PDB+Natvis, honest comparison with .NET Native AOT | Hacker News, `r/csharp`, `r/dotnet`, Dev.to, *.NET Weekly*, *The Morning Brew*, *.NET Rocks!* |
| **2. Delphi & Object Pascal Developers** | Expensive commercial licenses, closed toolchains, wanting modern LLVM codegen, macOS/Linux support, and C# library interop | Free MIT-licensed Delphi 13 dialect over LLVM 23, clean-room Aster parser (zero GPL/FPC or Embarcadero code), partial classes, 67 Windows RTL + 41 POSIX units, direct C# `.nlib` interop | `r/delphi`, `r/pascal`, Dev.to, *The Delphi Podcast* (plus organic pickup on Delphi-PRAXiS and Delphi Feeds) |
| **3. Compilers, LLVM & PL Engineers** | Rare real-world multi-language compiler platforms that actually self-host large codebases | Language-neutral HNIR/LNIR (`nativecompiler.org/hnir.html`), Roslyn trimming + M10 regions (147 GB -> 17 GB peak RAM), zero-CRT Win32 `FS:[0]` SEH, Stage 1->2->3 fixed points, CORE-MATH | Hacker News, `r/compilers`, `r/ProgrammingLanguages`, `r/llvm`, *LLVM Weekly* (plus organic pickup on Lobste.rs) |
| **4. Cross-Platform Native App & CLI Builders** | Maintaining C/C++ build matrices across Windows, macOS, and Linux | One CLI (`--platform`) for 8 targets including Win32 and `macos-universal`, C-ABI struct-by-value interop + `NativeLibrary`, upcoming open-source `Native.UI` | Hacker News, X, Dev.to, LinkedIn |
| **5. Developer Media, Newsletters & Podcasts** | Looking for genuinely original, verifiable open-source engineering stories | "Self-hosted C# 14 + Delphi 13 LLVM 23 compiler platform written with zero .NET runtime" + reproducible benchmarks & live downloads | Email pitches: *TLDR Dev*, *Console.dev*, *Morning Dew*, *LLVM Weekly*, *Phoronix*, *InfoQ*, *The New Stack* |

---

## 4. Pre-Launch 48-Hour Sprint (Completed 2026-12-30)

All 4 pre-launch deliverables are complete and verified live:

1. **[DONE] Seeded 4 starter threads on `https://forum.nativecompiler.org/`** (`#2` pinned *Announcements*, `#3` *Native C# (`ncs`)*, `#4` *Native Pascal (`npas`)*, and `#5` pinned *Ideas & Roadmap*) with staggered Dec 29–30 timestamps and updated full-text search index.
2. **[DONE] Captured 3 genuine live-run proof screenshots** via hidden-desktop `conhost.exe` + `powershell.exe` + `PrintWindow` in `artifacts/launch-kit/`:
   - **Screenshot A (`screenshot-a-zero-crt.png`, 966x553):** Real `ncs hello.cs -O2 -o hello.exe`, run output, `llvm-readobj --coff-imports` (`kernel32.dll`, `ntdll.dll`, `icu.dll`), and size (`556,032 B` / `543 KB`). Deployed live onto `https://nativecompiler.org/` as `images/zero-crt-proof.png`.
   - **Screenshot B (`screenshot-b-pdb-natvis.png`, 1166x613):** Real `ncs DebugDemo.cs -O0 -g --debug-static-names cpp`, run output, and `llvm-pdbutil` proving embedded `NativeCompiler.natvis` (`Stream 21`) and CodeView symbols.
   - **Screenshot C (`screenshot-c-mixed-interop.png`, 966x553):** Real `ncp Greeter.pas App.cs -O2 -o mixed.exe` compiling mixed Delphi 13 + C# 14 into a `581,120 B` (`567.5 KB`) native binary with zero-CRT OS-only imports.
3. **[DONE] Recorded live 68.3-second PowerShell demo video (`artifacts/launch-kit/ncp-launch-demo.mp4`, 1280x720, 2.11 MB):** Genuine human-paced terminal session running `ncs` + `llvm-readobj`, `npas`, and mixed `ncp`, wired as click-to-play inline video on `https://nativecompiler.org/` (`media/ncp-launch-demo.mp4`, HTTP 200 with byte-range streaming).
4. **[DONE] Verified external HTTPS download & end-to-end compile smoke check:** Downloaded `https://nativecompiler.org/downloads/ncp-dist.zip` and `SHA256SUMS.txt` (`0.1.5666`), verified SHA-256 match, compiled and ran `ncs`, `npas`, and `ncp`, and confirmed Brevo email delivery on `https://forum.nativecompiler.org/`.

---

## 5. Wave 1 — Launch Week Calendar (Day 0 to Day 7)

Stagger announcements across 7 days across our 5 active channels plus email outreach so each community receives a native, thoughtful post and you have full bandwidth to respond to every technical thread within minutes. Ready-to-paste copy for every day is collected in `artifacts/launch-kit/launch-week-posts.md`.

| Day & Time (US Central) | Channel | Action & Tailored Angle | Goal |
|---|---|---|---|
| **Day 0 (08:30 CT)** | **Hacker News (`Show HN`)** | Submit `https://nativecompiler.org/` (Section 6A title + Maker Comment posted within 60 seconds). Stay online 6+ hours answering every technical comment with concrete numbers and repo links. | Primary global discovery wave |
| **Day 0 (11:00 CT)** | **X** | Post the 5-part launch thread (Section 6E) attaching `ncp-launch-demo.mp4` on Post 1 and Screenshots A, C, and B on Posts 2, 3, and 5 (`#csharp`, `#dotnet`, `#delphi`, `#pascal`, `#llvm`, `#compilers`). | Social amplification during HN peak |
| **Day 1 (09:00 CT)** | **Reddit: `r/csharp` and `r/dotnet`** | Post the C#-focused launch write-up (Section 6B) with Screenshots A + B and a direct, respectful comparison with .NET Native AOT. | Reach .NET / C# developers |
| **Day 2 (09:00 CT)** | **Reddit: `r/delphi` and `r/pascal`** | Post the Native Pascal write-up (Section 6C) with Screenshot C emphasizing free MIT Delphi 13 over LLVM 23, clean-room Aster parser, partial classes, and direct C# `.nlib` interop. | Reach Delphi / Pascal developers |
| **Day 3 (09:00 CT)** | **Reddit: `r/compilers`, `r/ProgrammingLanguages`, `r/llvm`** | Post the compiler-architecture write-up (Section 6D) linking `nativecompiler.org/hnir.html` and focusing on shared HNIR/LNIR, Roslyn trimming, M10 regions, Win32 `FS:[0]` SEH, and Stage 1->2->3 self-hosting. | Attract compiler contributors |
| **Day 4 (10:00 CT)** | **Dev.to** | Publish the full launch technical article (in `artifacts/launch-kit/launch-week-posts.md`, using `https://nativecompiler.org/images/zero-crt-proof.png?v=2` as cover image and `canonical_url: https://nativecompiler.org/`). | Evergreen search & tutorial discovery |
| **Day 5 (16:00 CT)** | **LinkedIn** | Publish the engineering milestone post (in `artifacts/launch-kit/launch-week-posts.md`) attaching `ncp-launch-demo.mp4` or Screenshot C and linking `nativecompiler.org`, `hnir.html`, and GitHub. | Reach enterprise / engineering leads |
| **Day 6–7** | **Email: Newsletters, Press & Podcasts** | Send individualized short pitches (Section 6F) to *The Morning Brew*, *Morning Dew*, *.NET Weekly*, *LLVM Weekly*, *TLDR Dev*, *Console.dev*, *Phoronix*, *InfoQ*, *.NET Rocks!*, and *The Delphi Podcast*. | Second discovery wave in Week 2 |

*(Forum starter threads `#2`–`#5` are already live and pinned on `https://forum.nativecompiler.org/` — monitor incoming replies throughout Launch Week.)*

---

## 6. Copy-Paste Ready Campaign Assets

### A. Hacker News (`Show HN`)

**Title (79 chars):**

```text
Show HN: Native Compiler Platform – AOT C# 14 & Delphi 13 over LLVM 23
```

**URL:** `https://nativecompiler.org/`

**Maker Comment (post within 60 seconds of submitting):**

```text
Hi HN! I built Native Compiler Platform (NCP), a free and open-source
(MIT + compiled-program exception) ahead-of-time compiler platform that
compiles C# 14 and Delphi 13-dialect Object Pascal through one shared
LLVM 23 backend to standalone native binaries for Windows (x64, Win32
x86, ARM64 preview), macOS (ARM64, x64, universal), and Linux (x64,
ARM64, glibc >= 2.31).

There is no .NET runtime, no CLR, no GC, no JIT, and no external Windows
C runtime -- a Windows executable imports only OS system DLLs
(kernel32.dll, ntdll.dll, plus Windows' built-in icu.dll when formatting
or globalization is used).

Architecture:
- ncs (Native C# 14): built directly from pinned Roslyn 5.9.0 source;
  self-hosts through byte-identical Stage 1 -> Stage 2 -> Stage 3 fixed
  points on Windows x64, macOS ARM64, and Linux x64.
- npas (Native Pascal): Delphi 13 dialect + multi-file partial classes,
  parsed by a clean-room parser (Aster) with zero GPL or Delphi code,
  67 Windows RTL/Winapi units, and 41 POSIX units.
- ncp: compiles mixed C# + Pascal in one command with bidirectional
  .nlib and DLL/dylib/.so interop (shared strings, arrays, classes,
  interfaces, generics, and cross-image exceptions).
- Shared IR pipeline: HNIR -> generic specializer -> LNIR (explicit
  lifetime lowering) -> LLVM 23.1.4 + lld.

Memory model:
Class instances use explicit Free (and C# `using` calls Dispose + Free);
strings, arrays, delegates, boxes, tasks, and Pascal interfaces are
atomically reference-counted. Build with `--trace` to catch double frees
and use-after-free bugs immediately.

Honest 0.1 Technical Preview caveats:
1. Object ABI (v9) and .nlib (7.0) are intentionally unfrozen until 1.0.
2. 0.1 installers are unsigned on Windows / ad-hoc signed on macOS
   (SHA256SUMS.txt included; signing + notarization planned for 1.0 GA).
3. win-arm64 is cross-compiled and PE32+-verified only (no physical
   Windows ARM64 box yet).
4. Thin ncs.exe is ~95 MB today because reference-type generics are
   monomorphized; __Canon reference-type generic sharing is next.
5. CLI + @response.rsp builds for now (no .csproj / MSBuild yet).

Site:     https://nativecompiler.org/
GitHub:   https://github.com/optimax/NativeCompilerPlatform
Releases: https://github.com/optimax/NativeCompilerPlatform/releases
Forum:    https://forum.nativecompiler.org/

Happy to answer any questions about self-hosting Roslyn, memory
lowering, zero-CRT Win32 FS:[0] SEH, VS 2026 PDB/Natvis, or C#/Pascal
interop!
```

### B. Reddit `r/csharp` and `r/dotnet` Post

**Title:**

```text
Native Compiler Platform 0.1 Preview: Free, MIT-licensed AOT C# 14
compiler (Roslyn 5.9 + LLVM 23) with no .NET runtime, GC, or CRT
```

**Body:**

```text
Hi r/csharp! Today we are releasing the 0.1 Technical Preview of Native
Compiler Platform (NCP) -- a free, MIT-licensed AOT compiler platform
built on pinned Roslyn 5.9.0 source and LLVM 23.1.4.

What `ncs` compiles:
- Real C# 14 syntax and mainstream semantics (generics, LINQ,
  async/await, pattern matching, regex, generic math, CORE-MATH
  transcendentals, C-ABI struct-by-value P/Invoke, NativeLibrary).
- Standalone native binaries across 8 targets: Windows (x64, Win32 x86,
  ARM64 preview), macOS (Apple Silicon, Intel, Universal), and Linux
  (x64, ARM64, glibc >= 2.31).
- Zero CLR, zero GC, zero JIT, zero external Windows CRT (only OS system
  DLLs: kernel32.dll, ntdll.dll, and built-in icu.dll).
- Visual Studio 2026 CodeView PDB + embedded NativeCompiler.natvis
  debugging (locals, native strings, arrays, static fields).
- Self-hosted through byte-identical Stage 1 -> 2 -> 3 fixed points.

Quick example:
  ncs hello.cs -o hello.exe && .\hello.exe
  ncs --platform win-x86 hello.cs -o hello32.exe

How is this different from .NET Native AOT?
.NET Native AOT ships a full .NET GC runtime and BCL; NCP trades GC for
deterministic memory (explicit `Free` / `using` for class instances,
atomic RC for strings/arrays/delegates/boxes/tasks, `--trace` for UAF
and double-free detection) and a shared multi-language LLVM platform
that interoperates natively with Object Pascal (`npas` / `ncp`).

Honest 0.1 caveats:
- Pre-1.0 ABI/.nlib is unfrozen; CLI/@response.rsp only (no MSBuild yet)
- 0.1 Windows installers are unsigned (SHA256SUMS.txt provided)
- win-arm64 is preview (awaiting physical ARM64 hardware verification)
- Binary sizes will drop sharply once __Canon generic sharing lands

Downloads: https://nativecompiler.org/
Source:    https://github.com/optimax/NativeCompilerPlatform
Docs:      Documents/Native-CSharp-Getting-Started.md in the repo
Forum:     https://forum.nativecompiler.org/

Would love feedback from anyone trying small CLI tools or benchmarks!
```

### C. Reddit `r/delphi` and `r/pascal` Post

**Title:**

```text
Native Compiler Platform 0.1 Preview: Free, MIT-licensed Delphi 13
dialect compiler (npas) over LLVM 23 for Windows, macOS, and Linux
```

**Body:**

```text
Hello Pascal and Delphi developers! Today we are publishing the 0.1
Technical Preview of Native Compiler Platform (NCP), including `npas` --
a free, open-source (MIT) ahead-of-time Delphi 13-dialect Object Pascal
compiler over LLVM 23.1.4.

Highlights for Pascal/Delphi developers:
- Clean-room implementation from scratch (Aster parser) -- zero GPL/FPC
  or proprietary Embarcadero code.
- Delphi 13 dialect plus practical extensions: multi-file partial units,
  classes, and methods, `try..except..finally`, `case` on strings, and
  exception filters.
- 67 Windows RTL / Winapi.* units and 41 POSIX RTL units prebuilt.
- Targets Windows x64, Win32 (win-x86, zero-CRT FS:[0] SEH), Windows
  ARM64 (preview), macOS (ARM64, Intel, Universal), and Linux (x64,
  ARM64).
- Direct native interop with C# 14 (`ncs`) via `.nlib` modules, shared
  DLLs/dylibs/.so, or single-command mixed builds (`ncp`) -- share
  strings, arrays, generics, classes, and exceptions both ways with zero
  marshaling.
- CodeView PDB + Natvis debugging in Visual Studio 2026 on Windows,
  DWARF/.dSYM on macOS, DWARF v4 on Linux.

Quick start:
  npas Hello.dpr -o Hello.exe && .\Hello.exe
  npas --platform win-x86 Hello.dpr -o Hello32.exe

Honest 0.1 notes:
- This is a compiler & RTL preview (not an IDE or VCL clone). A
  companion native GUI library + FormDesigner (`Native.UI`) is in
  development for its own open-source MIT release.
- 0.1 installers are unsigned on Windows / ad-hoc signed on macOS
  (SHA256SUMS.txt included).

Downloads: https://nativecompiler.org/
Source:    https://github.com/optimax/NativeCompilerPlatform
Forum:     https://forum.nativecompiler.org/

What Delphi RTL units or language features would unblock your own code?
```

### D. Reddit `r/compilers`, `r/ProgrammingLanguages`, and `r/llvm` Post

**Title:**

```text
Self-hosting Roslyn 5.9 and a clean-room Delphi 13 frontend on one
language-neutral LLVM 23 platform (NCP 0.1 Preview)
```

**Body:**

```text
We just open-sourced Native Compiler Platform 0.1 Preview (MIT) -- a
multi-language AOT compiler platform where C# 14 (Roslyn 5.9.0) and
Delphi 13 Object Pascal (Aster) lower to one shared IR pipeline:

  Frontend (Roslyn / Aster)
    -> HNIR (high-level neutral IR, binary format v44)
    -> Generic specializer + cross-module .nlib linker (format 7.0)
    -> LNIR (explicit lifetime & atomic RC lowering, exception tables)
    -> LLVM 23.1.4 + lld (PE32+/PE32, Mach-O/fat, ELF64)

Interesting engineering problems we solved along the way:
1. Self-hosting Roslyn natively without a GC: trimming Roslyn members
   and introducing arena/region lifetimes (M10) cut Stage 2 peak memory
   from 147 GB down to ~17 GB and achieved byte-identical Stage 1 -> 2
   -> 3 fixed points on win-x64, macos-arm64, and linux-x64.
2. Zero-CRT Win32 x86 SEH: custom `_except_handler3` lowering over
   `FS:[0]` with zero UCRT/MSVC runtime dependency.
3. Unified C#/Pascal object model: shared object header, vtables,
   interface thunks, cross-image exceptions, and bidirectional generics.
4. C-ABI struct-by-value lowering across Win64, Win32 (cdecl/stdcall),
   SysV AMD64, and AAPCS64 (including overloaded `objc_msgSend`).
5. Correctly rounded transcendentals ported from CORE-MATH.

Open engineering problems next on our roadmap:
- Canonical reference-type generic sharing (`__Canon`) to shrink thin
  `ncs.exe` (~95 MB today, 73.6% monomorphized `NativeCore` generics).
- Deeper `/opt:icf` analysis on exception-handling functions.

Repo & docs: https://github.com/optimax/NativeCompilerPlatform
Self-hosting walkthrough: Documents/Self-Hosting.md
Downloads:   https://nativecompiler.org/
Forum:       https://forum.nativecompiler.org/
```

### E. X Launch Thread (5 Posts)

*(Each post fits within 275 characters. Ready-to-paste Dev.to and LinkedIn posts are also in `artifacts/launch-kit/launch-week-posts.md`.)*

```text
1/ Today we're launching Native Compiler Platform 0.1 Preview -- free &
open source (MIT): AOT C# 14 (ncs) & Delphi 13 Object Pascal (npas)
over one LLVM 23 platform for Windows, macOS & Linux.
Zero .NET runtime. Zero GC. Zero JIT. Zero Windows CRT.
https://nativecompiler.org/

2/ Native C# (ncs) builds directly from Roslyn 5.9.0 source and
self-hosts through byte-identical Stage 1 -> 2 -> 3 fixed points.
Classes use deterministic Free / `using`; strings, arrays, delegates,
boxes & tasks are reference-counted. `--trace` catches UAF & double
frees.

3/ Native Pascal (npas) uses our clean-room Aster parser for Delphi 13
+ multi-file partial classes, 67 Windows RTL units & 41 POSIX units.
Mix C# 14 and Delphi 13 in one `ncp` command (567.5 KB native exe) or
share `.nlib` libraries both ways with zero marshaling.

4/ Both languages lower to one shared language-neutral IR (HNIR ->
Generics -> LNIR -> LLVM 23) across 8 targets:
- Windows: x64, Win32 x86 (zero-CRT FS:[0] SEH), ARM64 preview
- macOS: Apple Silicon, Intel, Universal
- Linux: x64, ARM64
https://nativecompiler.org/hnir.html

5/ Honest 0.1 notes: ABI isn't frozen until 1.0, 0.1 installers are
unsigned/ad-hoc signed (SHA256SUMS included), and __Canon generic
sharing is next to shrink binaries.
Downloads: https://nativecompiler.org/
GitHub: https://github.com/optimax/NativeCompilerPlatform
```

### F. Developer Newsletter & Podcast Pitch Email

```text
Subject: Open-source 0.1 preview: AOT C# 14 & Delphi 13 over LLVM 23

Hi [Name],

Thought this might interest your readers/listeners: we just open-sourced
Native Compiler Platform 0.1 Technical Preview (MIT) -- an ahead-of-time
compiler platform compiling both C# 14 (built on Roslyn 5.9.0 source)
and Delphi 13-dialect Object Pascal (clean-room Aster parser) through
one shared LLVM 23 backend to Windows (x64, Win32, ARM64 preview), macOS
(ARM64, Intel, Universal), and Linux (x64, ARM64).

Key engineering highlights:
- Zero .NET runtime, zero GC, zero JIT, zero external Windows CRT
- Byte-identical Stage 1 -> 2 -> 3 self-hosting of Roslyn in Native C#
- Bidirectional C# / Pascal `.nlib` and DLL interop with zero marshaling
- Native Visual Studio 2026 PDB + Natvis debugging

Website & downloads: https://nativecompiler.org/
GitHub repo (MIT):   https://github.com/optimax/NativeCompilerPlatform
Release notes:       https://github.com/optimax/NativeCompilerPlatform/
                     releases/tag/v0.1.0-preview.1

Happy to share reproducible benchmarks or jump on for a technical Q&A!

Best,
Andrew
```

### G. Four Starter Threads to Seed on `https://forum.nativecompiler.org/` (Before Launch)

1. **Board: `Announcements` — Title: *Welcome to Native Compiler Platform 0.1 Technical Preview***
   - Link to `https://nativecompiler.org/`, `https://github.com/optimax/NativeCompilerPlatform/releases/tag/v0.1.0-preview.1`, Getting Started guides, and `SHA256SUMS.txt`. Invite newcomers to post what OS/target they tested and what worked or broke.
2. **Board: `Native C# (ncs)` — Title: *Show & Tell: Share your first Native C# compile, binary size, or benchmark***
   - Include a 10-line C# 14 example (`ncs hello.cs -O2 -o hello`), explain `--trace` and `--platform win-x86`, and ask what .NET APIs users hit first.
3. **Board: `Native Pascal (npas)` — Title: *Delphi 13 Compatibility & RTL Wishlist for 0.2***
   - Summarize current Delphi 13 support, partial classes, 67 Windows RTL / 41 POSIX units, and ask which missing RTL units or syntax features would unlock real Delphi codebases first.
4. **Board: `Ideas & Roadmap` — Title: *0.1 Known Limitations & Roadmap to 0.2 and 1.0***
   - Openly list `__Canon` reference-type generic sharing (binary size), `/opt:icf` analysis, upcoming open-source `Native.UI` release, physical `win-arm64` verification, Authenticode/Apple notarization, and ABI 1.0 freeze — inviting community votes on priorities.

---

## 7. Live Q&A Objection-Handling Playbook (HN / Reddit Cheat Sheet)

Keep these concise, factual answers ready for Launch Day comments:

| Common Question / Skepticism | Concise, Grounded Answer |
|---|---|
| **"Why not just use .NET Native AOT?"** | .NET Native AOT is excellent when you want the full .NET GC and BCL. NCP targets cases where you want zero GC pauses, zero CLR/CRT dependencies (only `kernel32.dll` + `ntdll.dll`), explicit deterministic lifetimes (`Free`/`using` + RC), Win32 x86 support, or seamless native interop with Object Pascal on one LLVM 23 backend. |
| **"Why explicit `Free` instead of a GC or Rust's borrow checker?"** | Delphi and C++ developers have shipped massive production apps with explicit object ownership + RC strings/arrays for decades. NCP keeps C# 14 and Delphi 13 ergonomics intact (no borrow-checker syntax rewrite) and pairs explicit `Free` / C# `using` with `--trace` to catch use-after-free and double frees immediately in testing. |
| **"How can you legally compile Delphi 13 / Roslyn?"** | Roslyn (`dotnet/roslyn`) and `dotnet/runtime` are MIT-licensed and explicitly attributed in `THIRD-PARTY-NOTICES.md`. The Native Pascal frontend (`Aster`) and RTL were written completely clean-room from scratch with zero Embarcadero or GPL/FPC source code. |
| **"Why is thin `ncs.exe` ~95 MB right now?"** | Today every generic instantiation is monomorphized per client (73.6% of functions in `ncs.exe` are `NativeCore` collection generics over reference types). Implementing canonical reference-type generic sharing (`__Canon`) is our top `0.2` engineering milestone and will dramatically cut binary sizes. |
| **"Why are the 0.1 installers unsigned / triggering SmartScreen or Gatekeeper?"** | `0.1` is a free community technical preview, so we ship unsigned on Windows and ad-hoc signed on macOS with full `SHA256SUMS.txt` verification and clear trust instructions. Opt-in `signtool` and Apple `notarytool` hooks are already built into `tools/release.ps1` for `1.0` GA. |
| **"Does it support `.csproj`, NuGet, WinForms, WPF, or VCL?"** | Not in `0.1`: builds use the CLI and `@response.rsp` files. For native GUI apps, our companion native GUI framework (`Native.UI` — Direct2D Windows UI, `CodeEditor`, and visual `FormDesigner` compiled natively with NCP) is being prepared for its own open-source MIT release shortly. |
| **"What does 'Two languages (for now)' mean — what's third?"** | Because HNIR, generic specialization, LNIR lifetime lowering, and LLVM 23 codegen are 100% language-neutral, any static language frontend that lowers to HNIR plugs straight into the same native platform and `.nlib` interop ecosystem. We are focused on hardening C# and Pascal toward `1.0` first and welcome community ideas on the forum. |

---

## 8. Waves 2 & 3 — 6-Month Sustained Visibility Engine (Weeks 2–26)

Launch spikes fade in 48 hours. Publish **one substantive technical artifact or preview release every 2–3 weeks**, cycling through different communities so NCP stays in front of developers without ever repeating itself.

| Window | Campaign Beat / Deliverable | Primary Channels | Engagement Hook |
|---|---|---|---|
| **Week 2** | **Launch Retrospective + `v0.1.1-preview` Patch Release** | `forum.nativecompiler.org`, `r/csharp`, `r/delphi`, X | "What broke in Week 1 and what we fixed in 10 days" — proves rapid responsiveness to early adopters. |
| **Week 4** | **Deep Dive #1: How We Self-Hosted Roslyn 5.9 Without a GC (147 GB -> 17 GB RAM)** | Hacker News, `r/compilers`, Dev.to, X | Concrete memory-engineering war story (ILLink trimming + M10 arenas + Stage 1->2->3 byte identity). |
| **Week 6** | **Deep Dive #2: Benchmarks — Native C# vs `clang-cl -O2` vs .NET Native AOT** | Hacker News, `r/csharp`, `r/dotnet`, Dev.to, X | Reproducible `tools/CSpeed` and `tools/MathSpeed` (CORE-MATH exact rounding vs UCRT) scripts anyone can re-run. |
| **Week 8** | **Deep Dive #3: Zero-Marshaling C# 14 + Delphi 13 Interop in One Binary** | `r/delphi`, `r/csharp`, `r/ProgrammingLanguages`, Dev.to | Live demo calling C# generics from Pascal and catching Pascal exceptions in C# across a `.nlib` boundary. |
| **Week 10** | **Deep Dive #4: Zero-CRT Win32 `FS:[0]` SEH & Visual Studio 2026 Natvis Internals** | Hacker News, `r/compilers`, `r/llvm`, Dev.to, *LLVM Weekly* | Rare systems-level breakdown of LLVM 23 `_except_handler3` lowering and CodeView `T&` Natvis rendering. |
| **Week 12** | **Milestone Release `0.2`: Binary Size Breakthrough (`__Canon` + `/opt:icf`)** | Hacker News, Reddit, X, LinkedIn, Dev.to + newsletters | Side-by-side before/after binary-size charts showing the `ncs.exe` and user-app footprint drop. |
| **Week 16** | **Companion Launch: `Native.UI` Open-Source MIT Release** | Hacker News (`Show HN`), `r/csharp`, `r/delphi`, X, LinkedIn, Dev.to | High-visual demo: native Direct2D GUI apps + `CodeEditor` + visual `FormDesigner` compiled natively with NCP (zero .NET runtime). |
| **Week 20** | **Milestone Release `0.3`: `win-arm64` Promoted Out of Preview + Top Community RTL Requests** | `forum.nativecompiler.org`, `r/csharp`, `r/delphi`, LinkedIn, X | Real Windows ARM64 hardware verification + spotlighting external community PRs and bug reporters. |
| **Week 24–26** | **`1.0` RC & GA Campaign (Signed/Notarized + Frozen ABI 1.0)** | All 5 channels, newsletters, podcasts, press (*Phoronix*, *InfoQ*, *The New Stack*) | Production-readiness report: Authenticode + Apple notarized installers, frozen Object ABI 1.0 and `.nlib` 1.0. |

### Monthly & Bi-Weekly Community Cadence (Zero-Spam Rhythm)

- **1st Tuesday of each month — "What Shipped in NCP" Digest** (posted on `forum.nativecompiler.org` Announcements + GitHub Release notes + 3-post social summary): 5 concrete merged changes, 1 benchmark or binary-size delta, 1 link to `nativecompiler.org/#download`, and 1 open question for testers.
- **Bi-Weekly Interactive Forum Prompts** (rotating every 2 weeks on `forum.nativecompiler.org` + social):
  1. *"Port Challenge: Compile a small single-file C# or Delphi CLI tool with `ncs`/`npas` and share its size, startup time, or any `NC0001`/`NP0001` refusal."*
  2. *"Which single missing .NET API or Delphi RTL unit blocks your real project today?"*
  3. *"Debug check: Try `ncs -g` in Visual Studio 2026 or `lldb`/`gdb` and report any awkward stepping or variable view."*
  4. *"Interop challenge: Wrap a Pascal unit for C# (or C# library for Pascal) in `.nlib` and post the snippet."*
  5. *"Roadmap poll: Rank what matters most to you next (`__Canon` size, `.csproj` support, `musl` Linux, Free Pascal mode, or `Native.UI` cross-platform)."*
- **30-Day Heartbeat Rule:** Never let more than 30 days pass without either a tagged preview release (`0.1.x` / `0.2`) or a substantive technical blog post.

---

## 9. Measurement, Analytics & Weekly Review Loop

Every core metric is already instrumented with zero third-party ad trackers:

| Metric | Data Source (Already Live) | 7-Day Target | 30-Day Target | 90-Day Target |
|---|---|---|---|---|
| **Website & Forum Visitors** | Self-hosted GoAccess (`website/analytics/run-goaccess.ps1` -> `O:\www\_analytics\`) | 5,000+ unique visitors | 15,000+ unique visitors | 40,000+ unique visitors |
| **Installer / Archive Downloads** | GoAccess `/downloads/*` hits + `gh release view v0.1.0-preview.1 --json assets` download counts | 500+ package downloads | 2,000+ package downloads | 8,000+ package downloads |
| **GitHub Stars & Forks** | `gh repo view optimax/NativeCompilerPlatform` | 300+ stars | 1,000+ stars | 2,500+ stars |
| **Forum Activation** | `NcpForum` registered confirmed users & active threads | 50+ members, 20+ threads | 150+ members, 60+ threads | 400+ members, 180+ threads |
| **Actionable Engineering Feedback** | External GitHub issues with minimal reproducers + first external PRs | 15+ quality issues | 50+ issues, 3+ external PRs | 100+ issues, 15+ external PRs |

### Weekly 15-Minute Review Checklist (Every Monday)

1. Run `website\analytics\run-goaccess.ps1` to see top referrers (Hacker News vs Reddit vs X vs Dev.to vs LinkedIn) and which OS packages (`win-x64`, `macos-arm64`, `linux-x64`, `linux-arm64`, `win-arm64`) lead downloads.
2. Run `gh release view v0.1.0-preview.1 -R optimax/NativeCompilerPlatform --json assets --jq '.assets[] | [.name, .downloadCount]'` to track GitHub Release download distribution by platform.
3. Review unanswered threads on `https://forum.nativecompiler.org/` and open GitHub Issues — convert recurring friction points into the next `0.1.x` patch release and the next technical deep-dive topic.
