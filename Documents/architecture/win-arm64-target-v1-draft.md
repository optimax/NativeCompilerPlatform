# Windows ARM64 (`win-arm64`) Target Architecture v1 — Draft

**Status:** Implemented (Parts 1–5 landed on `main` in `e6ffa834f`, `8d4e3b2f2`, `8e968bca5`, `b81c4b863`, and `49e685b4c`; both open questions answered and approved by the user on 2026-12-13). Builds directly on `Documents\architecture\macos-target-v1-draft.md`, `Documents\architecture\target-portability-note.md`, `Documents\architecture\object-abi-v1-draft.md`, `Documents\architecture\access-violation-v1-draft.md`, and `Documents\architecture\native-debug-info-v1-draft.md`.

------

## 0. In Short

- **Both halves of `win-arm64` already exist in the platform.** Windows PE/COFF linking, import-library generation (`llvm-dlltool`), SEH (`__C_specific_handler`), CodeView PDBs, Win32 PAL (`runtime\NativeCore`), Windows RTL/Winapi (`NativePascal.Helpers`), and `Native.UI.Windows` already exist for `win-x64`; LLVM AArch64 initialization, `Kernel\Arm64.cs` baseline FMA/features, and AArch64 `PreserveNone` bridging already exist from `macos-arm64`.
- **The pinned LLVM 23.1.4 toolchain on Windows x64 cross-compiles `win-arm64` out of the box.** `toolchains\LLVM-23.1.4\bin` already has the `AArch64` LLVM backend, `lld-link.exe /machine:arm64`, `llvm-dlltool.exe -m arm64`, `llvm-readobj.exe`, and `llvm-objdump.exe`. For native Windows ARM64 execution and distribution packages, LLVM 23.1.4 publishes official `clang+llvm-23.1.4-aarch64-pc-windows-msvc.tar.xz`.
- **Object ABI v9 and HNIR format 43 stay unchanged.** `aarch64-pc-windows-msvc` is 64-bit little-endian with 8-byte pointers, natural alignment matching `win-x64`, and PE32+ (`0x20B`) images with `Machine = 0xAA64`.
- **Zero `win-x64` or `macos-*` regressions.** Every `win-x64` default, define set, cache key, and test remains byte-for-byte unaffected.

------

## 1. Five-Part Roadmap

All five parts below are implemented and landed on `main` (`e6ffa834f`, `8d4e3b2f2`, `8e968bca5`, `b81c4b863`, `49e685b4c`; both section 6 questions answered and approved by the user on 2026-12-13, `d9cccfd52`).

| Part | Title | Primary Components | Verification Gate |
|---|---|---|---|
| Part 1 | Target Selection, Frontends, and ARM64 COFF Linker | `Documents\architecture\win-arm64-target-v1-draft.md`, `NativeCompiler.FrontendContract`, `NativeCompiler.Platform`, `NativeCSharp.Frontend`, `NativePascal.{Parser,Frontend,Compiler}`, `NativeCompiler.Linker` | `DevTools.slnx` Release 0 warnings/0 errors; `PlatformDrivers` and `FrontendContract` tests covering `--platform win-arm64`, CLI validation, `CPUARM64`/`ARM64` defines, and `/machine:arm64` + `llvm-dlltool -m arm64` |
| Part 2 | Windows ARM64 LLVM Backend, Runtime Kernel, and `NativeCore` | `NativeCompiler.LLVM` (`BackendOptions`, `Backend.cs` `__chkstk`, `Kernel\Windows.cs`, `Kernel\Arm64.cs`), `runtime\NativeCore` (`EnvironmentMembers.cs`, `StackTraces.cs`) | Cross-compiled `win-arm64` C# EXEs and DLLs (console, FMA, large-stack `__chkstk`, SEH `try`/`catch`/`finally`/`when`, hardware-fault conversion with `.seh_context`, `--shared-core`, `-g` CodeView PDB) verified via `llvm-readobj` (`Machine: ARM64`, imports, `.pdata`/`.xdata` unwind, PDB) and `llvm-objdump`; Windows x64 suites pass |
| Part 3 | Native Pascal RTL (`rtl\win-arm64`) and `Native.UI.Windows` for `win-arm64` | `NativePascal.Helpers\Units\System.SysUtils.pas`, `npas --build-rtl --platform win-arm64`, `libraries\Native.UI.Windows` | All 67 Windows Pascal RTL/Winapi `.nlib`s compile for `win-arm64` into `rtl\win-arm64\`; cross-compiled `win-arm64` Pascal EXE/DLL, mixed `ncp`, and `Native.UI.Windows.dll` verified via `llvm-readobj` (`Machine: ARM64`, imports, exports, unwind) |
| Part 4 | Self-Hosting Cross-Builds (`tests\SelfHost` and `tests\PascalNative`) for `win-arm64` | `tests\SelfHost\Program.cs`, `tests\PascalNative\Program.cs`, optional `NATIVE_COMPILER_WIN_ARM64_HOST` remote runner hook | `tests\SelfHost --platform win-arm64` cross-builds `NativeCore.dll`, `NativeCompiler.Platform.dll`, thin `ncs.exe` + PDBs (`Machine: ARM64`, import isolation verified); `tests\PascalNative --platform win-arm64 --platform-dir ...` cross-builds thin `npas.exe` + PDB |
| Part 5 | Toolchains, Distribution Layout, ARM64 MSI Installer, and Documentation | `tools\fetch-toolchains.sh`, `NativeCSharp.Frontend` (`--for-compiler` cross-host `NativeCore.nlib` emit), `tests\SelfHost\layout.sh`, `tests\SelfHost\installer\NativeCompiler.Installer.wixproj`, `Documents\NCS-User-Manual.md`, `Documents\pascal\NPAS-User-Manual.md`, `THIRD-PARTY-NOTICES.md`, `HANDOFF.md` | `ncp-dist-win-arm64.zip`, `ncp-dist-win-arm64-symbols.zip`, and WiX 5.0.2 `arm64` `ncp-dist-win-arm64.msi` built and verified (every binary `Machine: ARM64`, MSI admin unpack verified), staged in `installers\`, and full `win-x64` `main-checks.ps1` green |

------

## 2. Target Description and CLI

| Field | `win-x64` | `win-arm64` |
|---|---|---|
| `--platform` | `win-x64` | `win-arm64` |
| LLVM Triple | `x86_64-pc-windows-msvc` | `aarch64-pc-windows-msvc` |
| LLVM CPU | `x86-64` | `generic` (baseline ARMv8.0-A) |
| `Os` / `Arch` | `Windows` / `X64` | `Windows` / `Arm64` |
| `Format` / `Exceptions` | `Coff` / `WindowsSeh` | `Coff` / `WindowsSeh` |
| `Abi` | `CallingAbi.Win64` | `CallingAbi.Aapcs64` |
| `lld-link` machine | `/machine:x64` | `/machine:arm64` |
| `llvm-dlltool` machine | `-m i386:x86-64` | `-m arm64` |
| C# automatic defines | *(none, unchanged)* | `ARM64` |
| Pascal automatic defines | `MSWINDOWS`, `WIN64`, `CPUX64`, `CPU64BITS`, ... | `MSWINDOWS`, `WIN64`, `CPUARM64`, `CPU64BITS`, ... |
| Pascal RTL `.nlib` folder | `rtl\` (unchanged) | `rtl\win-arm64\` |

`TargetDescription.HostDefault` returns `WindowsArm64` when running on Windows with `RuntimeInformation.ProcessArchitecture == Architecture.Arm64`, `WindowsX64` on Windows x64, and `MacOsArm64` / `MacOsX64` on macOS.

Windows-only CLI flags (`--subsystem`, `--win32res`, `--win32-manifest`) are accepted on `win-arm64` because `target.Os == TargetOs.Windows`. macOS-only flags (`--macos-version`, `--macos-sdk`) are rejected with exit code 2 on `win-arm64` just as on `win-x64`.

------

## 3. Windows ARM64 ABI, `__chkstk`, SEH, and Fault Conversion

### 3.1 Stack Probe (`__chkstk`)

Verified directly against LLVM 23.1.4 (`llc -mtriple=aarch64-pc-windows-msvc -mcpu=generic`): for stack frames >= 4 KB or dynamic `alloca`, LLVM loads `size_in_bytes / 16` into `x15`, calls `bl __chkstk`, and immediately executes `sub sp, sp, x15, lsl #4`. Therefore `__chkstk` must preserve `x15` and every register except `x16`, `x17`, and `nzcv`:

```asm
.text
.globl __chkstk
.p2align 2
__chkstk:
.seh_proc __chkstk
.seh_endprologue
    lsl x16, x15, #4
    mov x17, sp
1:  cmp x16, #0x1000
    b.lo 2f
    sub x17, x17, #0x1000
    ldr xzr, [x17]
    sub x16, x16, #0x1000
    b 1b
2:  sub x17, x17, x16
    ldr xzr, [x17]
    ret
.seh_endproc
```

### 3.2 Structured Exception Handling (`__C_specific_handler`)

LLVM 23.1.4 lowers `personality ptr @__C_specific_handler`, `catchswitch`, `catchpad`, `catchret`, `cleanuppad`, `cleanupret`, `llvm.localescape`, and `llvm.localrecover` natively to Windows ARM64 `.pdata`/`.xdata` unwind metadata and LSDA tables with zero IR changes.

### 3.3 `ARM64_NT_CONTEXT` and Hardware Fault Conversion

Verified against Windows 11 SDK `10.0.26100.0\um\winnt.h` (`_ARM64_NT_CONTEXT`):

- `sizeof(ARM64_NT_CONTEXT) = 0x390` (912 bytes, 16-byte aligned).
- `X0 = 0x08`, `X1 = 0x10`, `X2 = 0x18`, `X3 = 0x20`, `X9 = 0x50`, `X10 = 0x58`, `Fp (X29) = 0xF0`, `Lr (X30) = 0xF8`, `Sp = 0x100`, `Pc = 0x108`.
- `FaultReport` reads the faulting instruction pointer from `Pc` (`0x108`) on `win-arm64` instead of x64 `Rip` (`0xF8`).
- In `FaultVectored` on `win-arm64`:
  - Case (c) (execution fault at a bad call target, `BLR Xn`) and leaf unwind when `RtlLookupFunctionEntry` returns null read the caller's return address from `Lr` (`0xF8`) with `Sp` unchanged (ARM64 calls do not push the return address onto the stack).
  - Redirect copies the unwound `ARM64_NT_CONTEXT` (with `Pc = resume`, `Sp = frame`, and every GP/FP register intact, including `Lr` for leaf functions) onto the faulting thread's stack below `frame - 128` aligned to 16 (`0x3A0` bytes), sets `Context.Sp` to that saved `ARM64_NT_CONTEXT`, loads `(faultPc, data, access, failure, __nc_fault_throw, resume)` into `(X0, X1, X2, X3, X9, X10)`, and resumes at `__nc_fault_entry`.
- `__nc_fault_entry` uses Windows ARM64's `.seh_context` (`0xEA`) unwind opcode (verified in LLVM 23.1.4 `llvm-mc` + `llvm-readobj --unwind`), which restores the full `ARM64_NT_CONTEXT` from `[sp]` during `RtlVirtualUnwind`:

```asm
.text
.globl __nc_fault_entry
.def __nc_fault_entry
.scl 2
.type 32
.endef
.p2align 2
__nc_fault_entry:
.seh_proc __nc_fault_entry
    nop
.seh_context
.seh_endprologue
    cmp x10, x0
    b.ne 1f
    blr x9
    brk #0
    .ascii "FAULTAT\0"
1:
    blr x9
    brk #0
    .ascii "FAULTIN\0"
.seh_endproc
```

`NativeCore.StackTraces.FromFault` matches `*(uint*)frames[i] == 0xD4200000` (`brk #0`) followed by `"FAULTAT\0"` or `"FAULTIN\0"` at `frames[i] + 4` under `#if ARM64` (keeping x64 `0xCC` + `"FAULTAT"`/`"FAULTIN"` unchanged).

### 3.4 Processor Features, FMA, and `PreserveNone`

`Kernel\Arm64.cs` (`FusedArm64`, `FeaturesArm64`) and `Lowering.Calls.cs` (`EmitPreserveNoneCall`) already dispatch on `_isArm64`, so baseline ARM64 `llvm.fma` and the `PreserveNone` bridge apply automatically to `win-arm64`.

------

## 4. `NativeCore`, Native Pascal, and `Native.UI.Windows`

- **`NativeCore`:** `EnvironmentMembers.cs` guards `get_OSArchitecture()` and `get_ProcessArchitecture()` with `#if ARM64` returning `Architecture.Arm64` (mirroring `EnvironmentMembers.MacOs.cs`). All Win32 P/Invokes and PE32+ pointer/struct layouts are 8-byte aligned identically to `win-x64`.
- **Native Pascal:** `Preprocessor.PredefinedSymbolsForWindowsArm64` defines `MSWINDOWS`, `WIN64`, `CPUARM64`, `CPU64BITS`, `UNICODE`, `CONDITIONALEXPRESSIONS`, `DCC`, `VER370`, `NATIVEPASCAL`, `NATIVE_PASCAL`. `System.SysUtils.pas` (`TOSVersion.Create`) sets `FArchitecture := TOSVersion.TArchitecture.arARM64` under `{$IFDEF CPUARM64}` in the Windows branch. `npas --build-rtl --platform win-arm64` emits all 67 Windows RTL/Winapi `.nlib`s into `rtl\win-arm64\`.
- **`Native.UI.Windows`:** Uses standard Win32/Direct2D/DirectWrite/WIC COM vtables and 64-bit Win32 structs (`TASKDIALOGCONFIG` with `Pack = 1` is 160 bytes on both x64 and arm64; `NOTIFYICONDATAW` v4 is 976 bytes on both). Cross-compiles directly to `Native.UI.Windows.nlib` and `Native.UI.Windows.dll` with `--platform win-arm64`.

------

## 5. Self-Hosting, Toolchains, and Distribution

- **LLVM 23.1.4 for Windows ARM64:** `tools\fetch-toolchains.sh --platform win-arm64` downloads and verifies official `clang+llvm-23.1.4-aarch64-pc-windows-msvc.tar.xz` into `toolchains\LLVM-23.1.4-win-arm64` (or `toolchains\LLVM-23.1.4` on a Windows ARM64 host).
- **Cross-host `NativeCore.nlib` emission:** On a Windows ARM64 host, `layout.sh` executes the laid-out `win-arm64` `ncs.exe --emit-core` and `npas.exe --build-rtl`. When packaging `win-arm64` on a Windows x64 host (where `win-arm64` `ncs.exe` cannot execute), `ncs --emit-core --platform win-arm64 --for-compiler <win-arm64-ncs.exe>` hashes the target `win-arm64` `ncs.exe`, `NativeCompiler.Platform.dll`, and `NativeCore.dll` into `NativeCore.nlib`'s `CompilerDependency`, while `npas --build-rtl --platform win-arm64` produces `rtl\win-arm64\*.nlib`.
- **WiX 5.0.2 ARM64 MSI:** `tests\SelfHost\installer\NativeCompiler.Installer.wixproj` parameterizes `InstallerPlatform` (`x64` default, `arm64` for `win-arm64`) so `ncp-dist-win-arm64.msi` installs natively into `Program Files\Optimax\Native Compiler Platform` on Windows on Arm.

------

## 6. Decisions (Answered in `TO-DO.md`, 2026-12-13)

1. **Windows ARM64 live execution host — Decided (a) by the user on 2026-12-13:** Verify on ATLAS (Windows x64) via cross-compilation and PE32+ `Machine: ARM64` / COFF import / ARM64 `.pdata`/`.xdata` unwind / CodeView PDB inspection, with the optional `--win-arm64-host` / `NATIVE_COMPILER_WIN_ARM64_HOST` SSH execution hook in `tests\NativeExecution` ready whenever a Windows ARM64 host is configured.
2. **Cross-host `win-arm64` packaging (`--for-compiler`) — Decided (a) by the user on 2026-12-13:** `ncs --emit-core` and `ncs --emit-core-dll` accept `--for-compiler <path>` (landed in `49e685b4c`, documented in `Documents\NCS-User-Manual.md`), stamping `NativeCore.nlib` and `CoreMath.nlib` with the target native compiler's exact content hash so complete `ncp-dist-win-arm64.zip`, `ncp-dist-win-arm64-symbols.zip`, and `ncp-dist-win-arm64.msi` build cleanly on Windows x64 as well as natively on Windows ARM64.
