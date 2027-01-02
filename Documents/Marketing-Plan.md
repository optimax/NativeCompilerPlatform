# Native Compiler Platform — Public Launch & Sustained Marketing Plan

**Prepared:** 2026-12-28  
**Target launch:** `0.1` Technical Preview (`https://nativecompiler.org`, `https://forum.nativecompiler.org`, `https://github.com/optimax/NativeCompilerPlatform`)

This plan covers announcing the **Native Compiler Platform (NCP)** (`ncs`, `npas`, and `ncp`) to developer communities worldwide and sustaining public visibility across the first six months with high-substance technical follow-ups, milestone announcements, and community prompts.

---

## 1. Core Positioning & Audiences

### Positioning Statement

**Native Compiler Platform** compiles **C# 14** (`ncs`, built on pinned Roslyn 5.9.0 source) and **Delphi 13–dialect Object Pascal** (`npas`, parsed by Aster) ahead of time through one shared LLVM 23 platform to standalone native executables and shared libraries for Windows (`win-x64`, `win-x86`, `win-arm64` preview), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31) — with no .NET runtime, no garbage collector, no JIT, and no external Windows C runtime, full bidirectional C#/Pascal `.nlib` and DLL interop, and byte-identical Stage 1/2/3 self-hosting.

### Four Target Audiences (Tailor Every Post to the Reader)

| Audience | What Makes Them Care | Lead Proof Point |
|---|---|---|
| **.NET / C# Systems & Desktop Developers** | Deterministic latency (no GC pauses), zero-CRT standalone executables, real C# 14 via Roslyn 5.9.0, `--trace` use-after-free detection, Visual Studio 2026 PDB + Natvis debugging | Side-by-side C# vs C (`clang-cl -O2`) vs Native AOT numbers from `tools\CSpeed`; `llvm-readobj --coff-imports` showing only `kernel32.dll` + `ntdll.dll` |
| **Delphi & Object Pascal Developers** | Free, MIT-licensed Delphi 13–dialect compiler over LLVM 23 targeting Windows, macOS, and Linux, plus multi-file partial classes and direct C# interop — written from scratch with zero GPL/FPC or proprietary code | Native Pascal calling C# `List<T>`/`Dictionary<K,V>` natively via `.nlib`; 67 Windows RTL/`Winapi.*` units + 41 POSIX units |
| **Compilers / LLVM / PL Enthusiasts** | Trimming and self-hosting Roslyn's own source through Stage 1 -> Stage 2 -> Stage 3 byte-identical fixed points; language-neutral HNIR/LNIR; zero-CRT Win32 `FS:[0]` SEH; CORE-MATH transcendentals | Exact pipeline architecture (`Documents/Self-Hosting.md`), automated verification scale (3,337+ C# checks, 2,880+ Pascal checks) |
| **Cross-Platform Tool & Native App Builders** | Single command (`ncp`) mixing C# and Pascal; target C-ABI struct-by-value interop + `NativeLibrary`; upcoming open-source `Native.UI` native GUI framework | 8 targets from one CLI (`--platform`), relocatable `.zip`/`.tar.gz` plus `.msi`/`.pkg`/`.deb`/`.rpm` |

### Tone Rules (Critical for Developer Credibility)

- **Lead with concrete engineering facts, never hype.** Show real commands, real import tables, real benchmarks, and real limitations.
- **State `0.1` preview caveats upfront:** pre-`1.0` ABI/NLIB is intentionally unfrozen; `0.1` installers are unsigned on Windows / ad-hoc signed on macOS (signing + notarization arrive at `1.0` GA); `win-arm64` is preview; thin `ncs.exe` is currently ~95 MB pending `__Canon` generic sharing. Developer communities reward radical honesty and punish overclaiming.
- **Show runnable code in the first 10 seconds.** Always pair an announcement with a 10-line C# or Pascal snippet and the exact `ncs` / `npas` command line.

---

## 2. Pre-Launch Checklist (T-7 to T-0)

Complete every gate before publishing the first public announcement:

1. **Fresh synchronized `0.1` installers:** Finish Stage 2 verification on ATLAS (`>= 339a130a7`) and run `tools\release.ps1` across all six hosts (`win-x64` + Win32 prebuilds, `win-arm64`, `linux-x64`, `linux-arm64`, `macos-arm64`, `macos-x64`) with `SHA256SUMS.txt`.
2. **Publish clean `NativeCompilerPlatform` GitHub repo:** Run `tools\export-public.ps1 -InitGit -Verify`, push to `https://github.com/optimax/NativeCompilerPlatform`, enable GitHub Releases, GitHub Security Advisories, and Issues, and attach all six host packages + `SHA256SUMS.txt` to the `v0.1.0-preview.1` release.
3. **Verify `https://nativecompiler.org` and `https://forum.nativecompiler.org` live on Web1:** Confirm HTTPS certificates, IIS bindings, populated `downloads/` + `SHA256SUMS.txt` (`website\publish-website.ps1 -Live -InstallersDir ...`), working SQL Server `NcpForum` registration/posting, and Brevo verification email delivery.
4. **Seed the forum before Day 0:** Post four initial threads on `forum.nativecompiler.org`:
   - *Welcome to the Native Compiler Platform 0.1 Preview* (links to downloads, manuals, and GitHub)
   - *Show & Tell: What did you compile with `ncs` / `npas`?*
   - *0.1 Known Limitations & Roadmap to 1.0*
   - *Benchmarks, Binary Size (`__Canon`), and Platform Feedback*
5. **Prepare two visual assets:**
   - A 60–90 second terminal/IDE clip (MP4/GIF) showing: `ncs hello.cs`, `llvm-readobj --coff-imports` (zero CLR/CRT), a mixed C# + Pascal `ncp` build, and hitting a breakpoint in Visual Studio 2026 with Natvis expanding native strings and arrays.
   - A clean architecture diagram (`C# 14 (Roslyn) + Delphi 13 (Aster) -> HNIR -> Generics -> LNIR -> LLVM 23 -> Windows/macOS/Linux`) for blog posts and social cards.

---

## 3. Launch Week Playbook (Day 0 to Day 7)

Stagger announcements across channels over 7 days so each community gets a tailored post and you have bandwidth to answer every technical question thoroughly.

| Day | Channel | Tailored Angle & Action |
|---|---|---|
| **Day 0 (Tue, 08:30 CT)** | **GitHub Release + `nativecompiler.org` + `forum.nativecompiler.org`** | Publish `v0.1.0-preview.1`, verify every download link and SHA-256 hash, post the launch thread on `forum.nativecompiler.org`, and publish the flagship launch blog post. |
| **Day 0 (Tue, 09:00 CT)** | **Hacker News (`Show HN`)** | Submit `https://nativecompiler.org` with title `Show HN: Native Compiler Platform – AOT C# 14 and Delphi 13 compilers over LLVM 23`. Immediately post a concise Maker Comment covering architecture, self-hosting, honest `0.1` caveats, and links to docs/benchmarks. Stay online for 6+ hours to answer questions. |
| **Day 0 (Tue, 10:00 CT)** | **Lobste.rs** | Submit the self-hosting / architecture overview (`compilers`, `c#`, `pascal`, `llvm`). Emphasize language-neutral HNIR/LNIR, explicit `Free` + RC, and Roslyn source trimming. |
| **Day 1 (Wed)** | **Reddit: `r/csharp` and `r/dotnet`** | Focus on Native C# 14: Roslyn 5.9.0 frontend, deterministic `Free`/`using` without GC, `--trace` use-after-free detection, `async`/`await`, LINQ, VS 2026 PDB+Natvis, and honest comparison with .NET Native AOT. |
| **Day 2 (Thu)** | **Delphi & Pascal Communities (`r/delphi`, `r/pascal`, Delphi-PRAXiS)** | Focus on Native Pascal (`npas`): open-source MIT Delphi 13–dialect compiler over LLVM 23 (Windows/macOS/Linux), Aster parser written from scratch, multi-file partial classes, 67 Windows RTL/`Winapi.*` + 41 POSIX units, and direct C# `.nlib` interop. |
| **Day 3 (Fri)** | **Reddit: `r/ProgrammingLanguages` and `r/compilers`** | Focus on the multi-language platform design: shared HNIR/LNIR, cross-language object header/exceptions/generics, zero-CRT Win32 `FS:[0]` SEH, and byte-identical Stage 1->2->3 self-hosting. |
| **Day 4–5 (Weekend)** | **X / Bluesky / Mastodon / LinkedIn / YouTube** | Post the 60–90 s demo video + thread (`#csharp`, `#dotnet`, `#delphi`, `#pascal`, `#llvm`, `#compilers`) and publish a 4-minute YouTube walkthrough ("Zero-runtime C# 14 & Delphi 13 native compilation in 4 minutes"). |
| **Day 6–7 (Mon)** | **Developer Newsletters** | Submit the launch write-up to *The Morning Brew*, *Morning Dew*, *.NET Weekly*, *LLVM Weekly*, and Pascal/Delphi newsletters. |

---

## 4. Sustained Follow-Up Cadence (Weeks 2–26)

Visibility fades in 48 hours unless followed by steady, concrete engineering updates. Publish **one substantive technical post or release every 2–4 weeks**, always linking back to `nativecompiler.org`, `forum.nativecompiler.org`, and GitHub.

| Window | Theme / Deliverable | Primary Channels | Why It Earns Fresh Attention |
|---|---|---|---|
| **Week 2** | **Launch Retrospective + `0.1.1` Preview Patch** | `forum.nativecompiler.org`, `r/csharp`, `r/delphi`, X/Bluesky/Mastodon | Closes the loop with early testers, ships quick fixes for reported `0.1` friction, and answers top FAQs publicly. |
| **Week 4** | **Technical Deep Dive #1: Self-Hosting Roslyn in Native C#** | Hacker News, Lobste.rs, `r/compilers`, Dev.to | Compelling compiler-engineering story: ILLink member trimming, regions (M10) dropping peak memory from 147 GB to ~17 GB, and Stage 1->2->3 fixed points. |
| **Week 6** | **Technical Deep Dive #2: Native C# vs C (`clang-cl -O2`) vs .NET Native AOT** | Hacker News, `r/csharp`, `r/dotnet`, YouTube | Reproducible benchmarks from `tools\CSpeed` and `tools\MathSpeed` (CORE-MATH exact rounding vs UCRT), startup times, and binary import comparisons. |
| **Week 8** | **Technical Deep Dive #3: C# 14 + Delphi 13 Interop With Zero Marshaling** | `r/delphi`, `r/csharp`, Delphi-PRAXiS, `r/ProgrammingLanguages` | Live example of a single executable calling C# generics from Pascal and Pascal classes/exceptions from C# via `.nlib` and `ncp`. |
| **Week 10** | **Technical Deep Dive #4: Zero-CRT Win32 `FS:[0]` SEH & VS 2026 CodeView PDB/Natvis** | Hacker News, Lobste.rs, `r/compilers` | Rare systems-level write-up showing LLVM 23 custom `_except_handler3`, `T&` lvalue CodeView symbols, and embedded Natvis in VS 2026. |
| **Week 12** | **Milestone Release `0.2`: Binary Size Breakthrough (`__Canon` + `/opt:icf`)** | All channels + newsletters | Concrete before/after charts showing thin `ncs.exe` and installer footprint drop dramatically after canonical reference-type generic sharing lands. |
| **Week 16** | **Companion Launch: `Native.UI` Open-Source Release** | Hacker News (`Show HN`), `r/csharp`, `r/delphi`, YouTube, X/Bluesky | Visual breakthrough: native Direct2D Windows GUI framework, MVVM, `CodeEditor`, and self-hosted visual `FormDesigner` compiled natively with NCP (usable from both C# and Pascal!). |
| **Week 20** | **Milestone Release `0.3`: `win-arm64` Promoted Out of Preview + Ecosystem Updates** | `forum.nativecompiler.org`, `r/csharp`, `r/delphi`, LinkedIn | Real Windows ARM64 hardware verification, new community-requested .NET/Delphi RTL APIs, and contributor spotlight. |
| **Week 24–26** | **`1.0` Release Candidate & GA Campaign** | All channels, press/newsletters, podcasts | Authenticode + Apple Developer ID notarized installers (zero SmartScreen/Gatekeeper friction), frozen Object ABI 1.0 + `.nlib` 1.0, and production-readiness report. |

---

## 5. Recurring Community Prompts & Reminders

Use a light monthly rhythm on `forum.nativecompiler.org`, GitHub Discussions/Releases, and social channels to keep testers engaged without feeling spammy:

- **Monthly "What Shipped in NCP" Digest (1st Tuesday of each month):** 5 bullet points of merged improvements, 1 short code/benchmark snippet, 1 link to the latest preview build, and 1 open question asking what blocked users this month.
- **Bi-Weekly Interactive Prompts on `forum.nativecompiler.org` and Social:**
  1. *"Port Challenge: Pick a single-file C# or Delphi CLI utility and compile it with `ncs`/`npas` — reply with the binary size, startup time, or any `NC0001`/`NP0001` refusal you hit."*
  2. *"What single missing .NET API or Delphi RTL unit is keeping your real-world project from compiling natively today?"*
  3. *"Debug experience check: try `ncs -g` in Visual Studio 2026 or `lldb`/`gdb` on macOS/Linux and tell us what felt rough."*
  4. *"Cross-language challenge: wrap a Delphi unit for C# (or a C# library for Pascal) in `.nlib` and share the result."*
  5. *"Target check: which OS/architecture matters most to you next (`musl` Linux, Free Pascal mode, `.csproj` project integration, or `Native.UI` on macOS/Linux)?"*
- **Release-Cadence Rule:** Never go more than **30 days** without either a tagged preview build (`0.1.x` / `0.2`) or a substantive technical blog post.

---

## 6. Ready-to-Use Announcement Templates

### A. Hacker News (`Show HN`) Maker Comment Template

```text
Hi HN! I'm the author of Native Compiler Platform (NCP), an open-source
(MIT + compiled-program exception) AOT compiler platform targeting
Windows (x64, Win32 x86, ARM64 preview), macOS (ARM64, x64, universal),
and Linux (x64, ARM64).

Two frontends share one language-neutral IR (HNIR -> specialization ->
LNIR lifetime lowering -> LLVM 23):
- ncs: Native C# 14 built from pinned Roslyn 5.9.0 source (self-hosted
  through byte-identical Stage 1 -> 2 -> 3 fixed points).
- npas: Native Pascal (Delphi 13 dialect + partial classes) via a
  clean-room parser (Aster), zero GPL or Delphi code copied.
- ncp: mixed C# + Pascal builds with bidirectional .nlib/DLL interop.

Memory model: no GC, no CLR, no JIT, no Windows CRT. Class instances
use explicit Free (and C# `using` calls Dispose + Free); strings,
arrays, delegates, boxes, tasks, and Pascal interfaces are atomically
reference-counted. Build with `--trace` to catch double frees and
use-after-free immediately.

Honest 0.1 preview caveats:
1. Object ABI and .nlib are intentionally unfrozen until 1.0 GA.
2. 0.1 installers are unsigned on Windows / ad-hoc signed on macOS
   (checksums in SHA256SUMS.txt; signing/notarization planned for 1.0).
3. win-arm64 is binary-verified only (no ARM64 Windows test box yet).
4. Binaries are larger than they will be once __Canon reference-type
   generic sharing lands.

Downloads: https://nativecompiler.org
Source:    https://github.com/optimax/NativeCompilerPlatform
Forum:     https://forum.nativecompiler.org

Happy to answer any questions about Roslyn self-hosting, lifetime
lowering, Win32 SEH, or C#/Pascal interop!
```

### B. Short Social Launch Thread (X / Bluesky / Mastodon)

```text
1/ Today we're releasing Native Compiler Platform 0.1 Technical Preview:
ahead-of-time C# 14 (ncs) and Delphi 13 Object Pascal (npas) compilers
over one LLVM 23 platform for Windows, macOS, and Linux.
Zero .NET runtime. Zero GC. Zero JIT. MIT licensed.
https://nativecompiler.org

2/ Native C# reuses Roslyn 5.9.0 source directly and compiles itself
through byte-identical Stage 1 -> 2 -> 3 self-hosting. Class instances
use explicit Free / `using`; strings, arrays, delegates, boxes, and
tasks are reference-counted. `--trace` catches UAF & double frees.

3/ Native Pascal uses a clean-room parser (Aster) with Delphi 13
semantics + multi-file partial classes, 67 Windows RTL/Winapi units,
and 41 POSIX units. C# and Pascal share .nlib libraries, generics, and
exceptions in both directions via `ncp`.

4/ 0.1 preview notes: ABI isn't frozen until 1.0, win-arm64 is preview,
and 0.1 installers are unsigned/ad-hoc signed (SHA256SUMS included).
Try it, break it, and tell us what you hit:
GitHub: https://github.com/optimax/NativeCompilerPlatform
Forum:  https://forum.nativecompiler.org
```

### C. Monthly Reminder / Update Template (`forum.nativecompiler.org` + Social)

```text
Native Compiler Platform — [Month YYYY] Update (0.x.y Preview)

What landed this month:
- [Highlight 1: compiler / language improvement]
- [Highlight 2: performance / binary size / platform fix]
- [Highlight 3: debugging / interop / RTL addition]

Numbers this month:
- [Benchmark or binary-size delta]

Try the latest preview build: https://nativecompiler.org/#download
Full changelog: https://github.com/optimax/NativeCompilerPlatform

Question for testers this month:
[Insert one specific prompt from Section 5]
```

---

## 7. Success Metrics to Track (First 90 Days)

- **Downloads (`nativecompiler.org` + GitHub Releases):** total installer/archive downloads broken down by OS/architecture (informs prioritization of `win-arm64`, `musl` Linux, and `.csproj` support).
- **Community activation (`forum.nativecompiler.org` + GitHub):** registered forum members, weekly active discussion threads, external bug reports with minimal reproducers, and first external pull requests.
- **Content reach & retention:** referral traffic from each deep-dive article (`Week 4`–`Week 16`) back to `nativecompiler.org/#download` and repeat engagement across consecutive monthly updates.
