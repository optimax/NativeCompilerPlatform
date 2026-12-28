# Native Compiler Platform (NCP) — Production & Distribution Readiness Assessment

**Date:** 2026-12-18  
**Baseline commit:** `main` at `688124dd1` (HNIR format 44, `.nlib` 7.0, ABI 9, LLVM 23.1.4, Roslyn 5.9.0 / C# 14, Delphi 13 dialect)

---

## Executive Verdict

**NCP is ready for public `0.1` distribution (all Phase A items closed on 2026-12-18; all six host distributions rebuilt from one verified commit with `SHA256SUMS.txt` and published). Per user policy (2026-12-18), Object ABI and `.nlib` are NOT frozen until `1.0` GA and are not an obstacle to any pre-`1.0` public release.**

The core compiler, multi-language platform, runtime library, and 7-target code generation are mature and backed by extensive automated and self-hosted verification. The remaining gaps are concentrated in **release synchronization** (rebuilding stale cross-platform installers and running a post-Linux/post-Win32 Stage 2 sweep) for `0.1`, and **ecosystem/operational hardening** (ABI 1.0 freeze, code signing/notarization, real `win-arm64` hardware testing, Visual Studio PDB verification, and binary size reduction via `__Canon`) for `1.0`.

---

## 1. What Is Ready Today

### 1.1 Compiler, Languages, and Self-Hosting

- **Shared language-neutral platform:** `ncs` (Native C# 14, built from pinned Roslyn 5.9.0), `npas` (Native Pascal / Delphi 13 dialect via Aster, including multi-file partial units/classes/methods), and `ncp` (mixed C# + Pascal driver) share one native platform library (`NativeCompiler.Platform`) and `NativeCore` runtime with no .NET runtime, CLR, garbage collector, JIT, or external Windows CRT dependency.
- **Cross-language interop:** C# and Pascal exchange `.nlib` libraries and shared-core DLLs/dylibs/`.so`s in both directions with unified object headers, strings, arrays, interfaces, generics, and cross-image exceptions.
- **Byte-identical self-hosting:** Full Stage 1 -> Stage 2 -> Stage 3 fixed-point self-hosting has been proven on Windows x64, macOS arm64, and Linux x64 (WSL2).
- **Diagnostics & memory safety:** Explicit `Free` / `using` for class instances and reference counting for strings, arrays, delegates, boxes, tasks, and Pascal interfaces, backed by `--trace` double-free / use-after-free detection, hardware fault conversion, and debug symbolization (CodeView PDB on Windows, `.dSYM` on macOS, embedded/split DWARF v4 on Linux).

### 1.2 Target Coverage

| Target | Format / EH | Status | Live Execution Verified |
|---|---|---|---|
| `win-x64` | PE32+ x86-64 / Windows SEH | Complete (host + target) | Yes (ATLAS, Stage 1/2/3 self-hosted) |
| `win-arm64` | PE32+ ARM64 / Windows SEH | Complete (cross-built) | **No** (binary/header verified only; no hardware host yet) |
| `win-x86` | PE32 x86 (`pentium4` SSE2) / zero-CRT `FS:[0]` `_except_handler3` | Complete (cross-target) | Yes (WOW64 on ATLAS, C# + Pascal + DLL + COM) |
| `macos-arm64` | Mach-O arm64 / Itanium DWARF EH | Complete (host + target) | Yes (Apple Silicon Mac, Stage 1/2 self-hosted) |
| `macos-x64` | Mach-O x86_64 / Itanium DWARF EH | Complete (host + target) | Yes (Rosetta 2) |
| `macos-universal` | Fat Mach-O (`arm64` + `x86_64` via `llvm-lipo`) | Complete | Yes (Apple Silicon Mac + Rosetta 2) |
| `linux-x64` | ELF64 PIE / `.so` / Itanium DWARF EH | Complete (host + target) | Yes (WSL2, Stage 1/2/3 self-hosted, clean-machine `check.sh` 20/20) |
| `linux-arm64` | ELF64 PIE / `.so` / Itanium DWARF EH | Complete (cross-built) | Yes (WSL2 `qemu-aarch64`, `PlatformDrivers`) |

### 1.3 Automated Test Coverage

- `IRVerifier`: 1,115/1,115 passed.
- `Modules`: 200/200 passed.
- `Generics`: 103/103 passed.
- `Exceptions`: 171/171 passed (including Win32 `FS:[0]` SEH and fault conversion).
- `RuntimeOwnership`: 295/295 passed (including Win32 regions and `--trace`).
- `PlatformDrivers`: 312/312 passed across Windows x64, Windows ARM64, Windows x86 (WOW64), macOS, and Linux x64/arm64 (WSL2).
- `PascalParser`: 1,296/1,296 passed; `PascalSemantics`: 2,154/2,154 passed.
- `NativeExecution`: 553 tests (~3,300 checks on Win64 joined + shared-core); Win32 WOW64 verified across 130 tests (Wave 1: 221/221; Wave 2 + fixes: 447/451, with remaining diffs strictly 32-bit `nint` vs. 64-bit host CLR and `pentium4` non-FMA).
- `PascalExecution`: Win64 suite + 63 Win32 WOW64 programs (0 crashes/bugs across `-O0`, `-O2`, `.nlib`, and Win32 RTL `.nlib`s).

### 1.4 Packaging Infrastructure

- Standalone relocatable layouts and native installers exist for all host platforms:
  - Windows (`tests\SelfHost\layout.sh`): `.msi`, `.zip`, `-symbols.zip`, plus Windows Sandbox check config (`.wsb`).
  - macOS (`tests\SelfHost\layout-macos.sh`): `.pkg`, `.tar.gz`, `-symbols.tar.gz`.
  - Linux (`tests\SelfHost\layout-linux.sh`): `.deb`, `.rpm`, `.tar.gz`, `-symbols.tar.gz`, plus clean-machine `check.sh`.
- All layouts include `THIRD-PARTY-NOTICES.md` and pinned runtime-pack license notices.

---

## 2. Blockers Before Distributing a `0.1` Early-Adopter Snapshot

These items must be resolved before handing installers to early adopters:

1. **Staged installers are stale and mutually incompatible across platforms:**
   - As of 2026-12-18 in `installers\` and `C:\Programs\Optimax\Installers\NativeCompiler`:
     - `macos-arm64` / `macos-x64` packages are dated **2026-12-11** (built on HNIR 43 / `.nlib` 6.0, predating Linux and Win32).
     - `win-x64` / `win-arm64` packages are dated **2026-12-16** (predating Linux and Win32 / HNIR 44 / `.nlib` 7.0).
     - `linux-x64` / `linux-arm64` packages are dated **2026-12-17** (predating Win32 / HNIR 44 / `.nlib` 7.0).
   - **Action:** Rebuild all six host distributions (`win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `macos-arm64`, `macos-x64`) from the exact same `main` commit so every platform ships identical HNIR 44 / `.nlib` 7.0 / ABI 9 formats, and emit a `SHA256SUMS.txt` manifest.
2. **Windows distribution layout does not yet pre-bundle Win32 cross-target RTL/core artifacts:**
   - `tests\SelfHost\layout.sh` currently runs `ncs --emit-core` and `npas --build-rtl` only for the host platform (`win-x64` or `win-arm64`). Installed `win-x64` users targeting `--platform win-x86` will fall back to compiling Pascal RTL units from source unless `layout.sh` also pre-builds `rtl\win-x86\` (and optionally `win-x86` `NativeCore.nlib` / `NativeCore.dll`).
   - **Action:** Extend `tests\SelfHost\layout.sh` for `win-x64` to pre-build `rtl\win-x86\` (and add a Win32 WOW64 smoke check to `check.cmd`).
3. **Full post-Linux / post-Win32 `main-checks.ps1 -Stage2` sweep has not been run:**
   - The last recorded full `main-checks.ps1 -Stage2` green run was on `a3e59edb0` (2026-12-13), prior to `Target Linux` and `Target Win32` (which bumped HNIR 43 -> 44, `.nlib` 6.0 -> 7.0, and touched `NativeCompiler.LLVM` layouts).
   - **Action:** Run `tools\Checks\main-checks.ps1 -Stage2` plus full `NativeExecution --shared-core` and full Win64 `PascalExecution` on `main` (`688124dd1` or newer) and record results in `HANDOFF.md`.
4. **Top-level repository docs lag current `main`:**
   - `Documents\DevTools-Project-Goals.md` (currently has uncommitted local edits), `README.md`, and `HANDOFF.md` still list Linux as "planned" and omit Win32 (`win-x86`).
   - **Action:** Update and commit `Documents\DevTools-Project-Goals.md`, `README.md`, and `HANDOFF.md` so distributed docs match the shipped product.

---

## 3. Release Gates Before General External Production (`1.0` GA)

| Gate | Current State | Requirement for `1.0` GA |
|---|---|---|
| **ABI & `.nlib` stability freeze (`1.0` GA only)** | ABI v9, HNIR 44, `.nlib` 7.0 remain intentionally unfrozen for all pre-`1.0` public releases (user policy, 2026-12-18). | Freeze Object ABI 1.0 and `.nlib` 1.0 only at the `1.0` GA release, backed by executable conformance gates for both C# and Pascal. |
| **Code signing & macOS notarization** | Windows `.msi` / `.exe` / `.dll` are unsigned unless `NCP_SIGNTOOL_ARGUMENTS` is provided; macOS Mach-O binaries and `.pkg` are only ad-hoc signed (`-`), so Gatekeeper blocks downloaded packages on other Macs. | Authenticode signing for all Windows PE binaries and `.msi` installers; Apple Developer ID signing and notarization (`notarytool` + stapling) for macOS `.pkg` and `.tar.gz` distributions. |
| **Real Windows ARM64 hardware verification** | Cross-compiled and PE32+ header-verified on ATLAS x64; never executed natively on Windows ARM64 hardware. | Full native execution pass (`NativeExecution`, `PascalExecution`, `PlatformDrivers`, `check.cmd`) on a real Windows ARM64 machine, or explicit "preview / unverified on hardware" labeling. |
| **Visual Studio PDB debugger check** | Open manual verification item in `HANDOFF.md`: `ncs -g` CodeView PDB, embedded `NativeCompiler.natvis`, and `--debug-static-names cpp` have not yet been inspected interactively in Visual Studio 2026. | Complete interactive debugging verification in Visual Studio (breakpoints, stepping, locals/Watch, Natvis string/array/delegate rendering, call stacks). |
| **Binary size & installer footprint** | Installers are ~126–229 MB per target; thin `ncs.exe` is ~95 MB (73.6% of specialized functions are monomorphized reference-type `NativeCore` generics). | Implement canonical reference-type generic sharing (`__Canon`, tracked in `TO-DO.md`) and `/opt:icf` audit to reduce binary size, memory footprint, and link times. |
| **Rare fail-fast soak test** | One historical non-reproduced fail-fast in `NativeExecution --shared-core` (`TO-DO.md` `[IDLE]`: `NativeExecution Died Once in LNIR's FinalReturn`). `exceptions-seen.log` instrumentation is in place, but the bounded repeat-under-load soak has not been run. | Run bounded repeated `--shared-core` stress runs under load with dump capture armed and close the issue. |
| **Reproducible release pipeline** | Packaging and verification are run manually across ATLAS, WSL2, and the remote macOS host. | Single scripted release workflow that tags a commit, runs Stage 2 + cross-target checks, builds all platform packages from that exact tag, verifies clean-machine smoke tests, and publishes checksums. |

---

## 4. Recommended Release Plan

### Phase A — `0.1` Internal / Early-Adopter Release (Immediate)

1. Run `tools\Checks\main-checks.ps1 -Stage2`, full `NativeExecution --shared-core`, and full Win64 `PascalExecution` on `main`.
2. Add Win32 `rtl\win-x86\` prebuild and WOW64 smoke check to `tests\SelfHost\layout.sh` / `check.cmd`.
3. Update and commit `Documents\DevTools-Project-Goals.md`, `README.md`, and `HANDOFF.md`.
4. Rebuild all six platform installers (`win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `macos-arm64`, `macos-x64`) from the single verified commit, verify clean-machine `check.cmd` / `check.sh`, and stage + publish with `SHA256SUMS.txt`.

### Phase B — `1.0` Production GA (Follow-On)

1. Complete Visual Studio 2026 PDB / Natvis manual verification and the `FinalReturn` repeat-under-load soak test.
2. Execute the full Windows ARM64 test matrix on real ARM64 hardware.
3. Implement `__Canon` generic sharing and complete the `/opt:icf` footprint review.
4. Wire Authenticode signing (Windows) and Developer ID signing + notarization (macOS) into the layout scripts.
5. Freeze Object ABI 1.0 and `.nlib` 1.0 compatibility contracts and bump compiler banners from `0.1` to `1.0`.
