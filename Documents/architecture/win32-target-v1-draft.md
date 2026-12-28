# Win32 (`win-x86`) Target Architecture v1 — Design and Scope Assessment

**Status:** Implemented (Parts 1–8 landed 2026-12-17–2026-12-18) — Approved decisions: Q1(a) cross-compilation target (`--platform win-x86`) in 64-bit `ncs`/`npas`/`ncp` producing Win32 EXEs, `.nlib`s, and DLLs verified via WOW64 on ATLAS; Q2(b) uniform 16-byte counted header (`{ descriptor (4B), count (4B), length (4B), pad (4B) }`, payload at offset `16`); Q3(a) `pentium4` (SSE2) baseline with Pascal `Extended` = 8-byte IEEE `Double`; Q4(a) zero-CRT x86 `_except_handler3` in `Kernel\X86.cs` calling inbox `ntdll!RtlUnwind` plus `ntdll` 64-bit helpers; Q5(a) standard Win32 calling conventions (`stdcall`/`cdecl`/`safecall`/`pascal`) for interop/COM/callbacks, default internal Pascal CC (no Borland `register` ABI), and dual-arch `tools\WinapiGenerator` across all `Winapi.*.pas` units.

**Related documents:** [DevTools Project Goals](../DevTools-Project-Goals.md), [Target Portability Note](target-portability-note.md), [Native Object ABI v1](object-abi-v1-draft.md), [macOS Target Architecture v1](macos-target-v1-draft.md), [Linux Target Architecture v1](linux-target-v1-draft.md).

------

## 0. Executive Summary and Scope Assessment

Every target implemented to date (`win-x64`, `win-arm64`, `macos-arm64`, `macos-x64`, `macos-universal`, `linux-x64`, `linux-arm64`) is **64-bit little-endian** (`PointerSize = 8`, uniform calling convention per OS, table-based `.pdata` or `.eh_frame` unwinding). Adding **Win32** (`win-x86`, `i686-pc-windows-msvc`) is the platform's **first 32-bit target**, which makes its scope structurally different from `win-arm64` or `linux-*`:

- **What works out of the box (zero new toolchains or VMs):** Our pinned `toolchains\LLVM-23.1.4` on Windows already includes the 32-bit x86 backend (`X86` target in `LLVM-C.dll`), `lld-link /machine:x86`, and `llvm-dlltool -m i386 -k`. Inbox `C:\Windows\SysWOW64\ntdll.dll` exports `_alldiv`, `_allrem`, `_aulldiv`, `_aullrem`, `_allmul`, `_allshl`, `_allshr`, `_aullshr`, `_alldvrm`, `_aulldvrm`, `_ftol2_sse`, `_chkstk`, `RtlUnwind`, and `_except_handler4_common`; inbox `C:\Windows\SysWOW64\icu.dll` provides 32-bit ICU. Windows x64 (ATLAS) executes Win32 PE32 binaries **natively via WOW64** with no emulator. `LinkStamps.cs`, `Natvis.cs`, `WriteResourceFile`, and `DefaultGuiManifestBytes` already support PE32.
- **What makes Win32 non-trivial (the three heavy architectural changes):**
  1. **Pointer-width parameterization (`4` vs `8` bytes) across the entire pipeline:** ~150+ hardcoded 8-byte pointer/descriptor/VMT/table offsets and `_i64` word assumptions in `NativeCompiler.LLVM` (including 4 direct 32-bit GEP bugs where `{ i64, [N x ptr] }` tables index by `ptr` strides), plus `PointerSize` plumbing in `HNIR`, `LNIR`, `Generics`, `Modules` (`.nlib` target tagging), `NativeCSharp.Frontend`, `NativeCore`, and `NativePascal.Frontend`.
  2. **Win32 calling conventions (`stdcall` vs `cdecl` vs `safecall`) and COFF `@N` import decoration:** HNIR currently carries no calling convention because all 64-bit targets use one OS ABI. On Win32, Windows DLL APIs (212 externs in `NativeCore`, ~45 in `Kernel\Windows.cs`, all COM methods, `DllMain`, callbacks, and Pascal `Winapi.*`) require **`stdcall`** (`x86_stdcallcc`, `_Name@N` import stubs via `llvm-dlltool -m i386 -k`), whereas `icu.dll` (79 externs in `NativeCore`) and `ntdll` C functions require **`cdecl`**.
  3. **32-bit frame-based SEH (`FS:[0]`) and hardware fault unwinding:** 64-bit table-based SEH (`__C_specific_handler`, `.pdata`, `RtlLookupFunctionEntry`, `RtlVirtualUnwind`) does not exist on Win32. LLVM `i686-pc-windows-msvc` lowers the same `catchswitch`/`catchpad`/`cleanuppad` IR to **`_except_handler3`** with 0-argument filter funclets (`llvm.eh.exceptioncode`/`llvm.eh.exceptioninfo`), and fault reports/conversions need x86 `CONTEXT` (`0x2CC` bytes) and `EBP`-chain walking.
- **Why Win32 should be a cross-compilation target (not a 32-bit self-hosted compiler):** Building native `ncs.exe` (Roslyn + SRM + compiler) peaks at ~15 GB committed memory, which cannot fit in a 32-bit 2 GB / 4 GB (`/LARGEADDRESSAWARE`) virtual address space. Hosting `--platform win-x86` inside the 64-bit `ncs`, `npas`, and `ncp` compilers gives full Win32 executable, `.nlib`, and DLL code generation without impossible 32-bit self-hosting memory pressure.

### Scope Inventory by Layer

| Layer | Files Audited | Affected Files | Effort | Key Work Required |
|---|---:|---:|---|---|
| `NativeCompiler.FrontendContract` | 3 | 1 | Trivial | `TargetArch.X86`, `CallingAbi.Win32`, `TargetExceptionModel.WindowsSeh32`, `TargetDescription.WindowsX86` (`i686-pc-windows-msvc`, `PointerSize = 4`), `ParsePlatform("win-x86")` |
| `NativeCompiler.HNIR` / `LNIR` / `Generics` / `Modules` | 18 | 10 | Medium | Calling convention enum on `Function`/`Export`/`DelegateType`/`InterfaceDef`; thread `PointerSize` through `Model`, `InPlaceParameters`, `Verifier`, `LifetimeLowering`, `Specializer`; add `Target` + `PointerSize` to `NlibManifest` and `NlibLayout.Hash` |
| `NativeCompiler.LLVM` (Layouts, Lowering, Debug) | 48 | ~26 | Heavy | Parameterize ~150+ hardcoded `8/12/16/24/32` offsets and `_i64` pointer-word math on `PointerSize`/`_iptr`; fix `{ i64, [N x ptr] }` GEP bugs in `Tables`, `ElementTypes`, `TypeTests`, `Com`, `Regions`; gate `PreserveNone`/`PreserveMost`; emit 32-bit CodeView pointers/layouts in `Debug.cs` |
| `NativeCompiler.LLVM` (Win32 Kernel, SEH, Faults) | 12 | 6 | Heavy | `x86_stdcallcc` on ~45 kernel imports & COM thunks; Win32 `FS:[0]` `_except_handler3` lowering in `Lowering.Exceptions.cs`; x86 `CONTEXT`/`EXCEPTION_RECORD`/fault trampoline/EBP stack walk; `fs:0x2C` (addrspace `257`) TEB TLS; 32-bit `RegionReserve` (not 64 GB); x86 `PROCESS_HEAP_ENTRY`/`PROCESS_MEMORY_COUNTERS`/`IMAGEHLP_LINEW64`; `ntdll` 64-bit arithmetic & `_chkstk` helpers |
| `NativeCompiler.Linker` & `NativeCompiler.Platform` | 8 | 5 | Medium | Replace `bool arm64` with `TargetArch`; `/machine:x86`, `/safeseh:no`, `/largeaddressaware`, `llvm-dlltool -m i386 -k` with per-import `@N` stack bytes; `DllMain` `__nc_entry@12` and `stdcall` `/export:`; thread `TargetDescription` + calling conventions through `Driver`/`Tool`/`MixedTool` |
| `NativeCSharp.Frontend` | 56 | 14 | Medium–Heavy | Accept `win-x86`, emit `X86`/`WIN32` defines, fix `NaturalLayout`/`Alignment`/`ConstantOf`/`CheckedConversion` for 4-byte `nint`/pointers, propagate calling conventions on `[DllImport]`, `[LibraryImport]`, `[UnmanagedCallConv]`, `[UnmanagedFunctionPointer]`, `delegate* unmanaged[...]`, `[UnmanagedCallersOnly]`, COM, and `NativeCore.*` (212 `stdcall` vs 79 `cdecl` ICU) |
| `runtime\NativeCore` | 296 | 22 | Medium | Fix 15 Win64-hardcoded Win32 structs across 8 files (`STARTUPINFOW`, `PROCESS_INFORMATION`, `SECURITY_ATTRIBUTES`, `OVERLAPPED`, `SecHandle`, `SCHANNEL_CRED`, `SecBuffer`, `CERT_CONTEXT`, `CERT_CHAIN_*`, `fd_set`, `addrinfo`, `IMAGEHLP_LINEW64`, `PROCESS_MEMORY_COUNTERS`, `MEMORY_BASIC_INFORMATION`); 32-bit `IntPtr`/`UIntPtr` members (size, parsing, formatting, GenericMath, `Is64Bit*`, `ProcessArchitecture`, `StackTraces` sign-extension) |
| `NativePascal.Parser` & `NativePascal.Frontend` | 138 | ~22 | Heavy | `WIN32`/`CPU386`/`CPUX86`/`CPU32BITS` symbols; `SizeOfBuiltIn` pointer size; `SystemUnit`/`TypeLayout`/`TypeRelations`/`Conversions`/`Lowerer.Types`/`ReferenceBits`/`InterfaceBits` for 4-byte pointers & `NativeInt = Integer`; Win32 `stdcall`/`cdecl`/`safecall`/`pascal` & x86 stack/sret struct passing across 7 ABI files |
| `NativePascal.Helpers\Units\` & `tools\WinapiGenerator` | 68 | 6 core + 22 `Winapi.*` | Medium–Heavy | `MakeObjectInstance` x86 thunk (`System.Classes.pas`); `IMAGEHLP_LINEW64` & `TOSVersion` (`System.SysUtils.pas`); `TWordFiller`/`TDWordFiller` (`Winapi.Messages.pas`); `GetWindowLongW`/`SetWindowLongW` (`Winapi.Windows.pas`); dual-arch `X86`/`X64` emission in `tools\WinapiGenerator` for `pshpack1` vs `pshpack8` structs across 22 `Winapi.*.pas` units |

------

## 1. Phased Implementation Roadmap

Each part lands independently on `main` with zero regressions on existing 64-bit targets (`win-x64`, `win-arm64`, `macos-arm64`, `macos-x64`, `linux-x64`, `linux-arm64`) and live WOW64 execution tests on ATLAS from Part 3 onward:

| Part | Title | Primary Components | Verification Gate |
|---|---|---|---|
| Part 1 | Target Description, HNIR Calling Conventions, and Pointer-Width Plumbing | `FrontendContract`, `HNIR`, `LNIR`, `Generics`, `Modules`, `Platform` | `NlibManifest` records target & pointer size; HNIR validates calling conventions; all 64-bit suites pass unchanged |
| Part 2 | Pointer-Size-Parameterized Layout in `NativeCompiler.LLVM` | `NativeCompiler.LLVM` (`Lowering\*`, `Kernel\*`, `ClassSide`, `Com`, `ElementTypes`, `Variance`, `Images`, `Debug`) | Hardcoded `8/12/16/24/32` offsets & `{ i64, [N x ptr] }` GEP bugs eliminated; 64-bit emitted binaries unchanged (`DevTools.slnx`, `IRVerifier`, `RuntimeOwnership`, `Exceptions`, `Modules`, `PlatformDrivers`) |
| Part 3 | Win32 PE32 Linker, `stdcall`/`cdecl` ABI, and Minimal WOW64 Execution | `NativeCompiler.Linker`, `Kernel\Windows.cs`, `Kernel\X86.cs`, `Kernel\Arithmetic.cs`, `NativeCSharp.Frontend` | Minimal Native C# Win32 program (exit code, `WriteFile`, `HeapAlloc`, `int64` div/rem/mul, `stdcall`/`cdecl` imports, structs, strings, arrays, classes, interfaces) compiles with `--platform win-x86` and runs natively under WOW64 |
| Part 4 | Win32 `FS:[0]` SEH (`_except_handler3`), Fault Reports, Regions, and Debug Info | `Lowering.Exceptions.cs`, `Kernel\Windows.cs`, `Kernel\Regions.cs`, `Debug.cs` | `try`/`catch`/`finally`/`when`, nested unwind, `NullReferenceException`/`DivideByZeroException` fault conversion, `fs:0x2C` TLS + regions, `--trace`, and PE32 CodeView PDBs pass under WOW64 |
| Part 5 | Win32 DLLs (`--target library`, `--target dll`, `--shared-core`) and COM | `Images.cs`, `Com.cs`, `Linker.cs`, `Driver.cs` | `NativeCore.dll` (32-bit), shared library DLLs, C-ABI `stdcall`/`cdecl` exported DLLs, and 32-bit COM calls/thunks pass under WOW64 |
| Part 6 | `runtime\NativeCore` Win32 PAL and 32-bit `nint`/`nuint` | `runtime\NativeCore` (22 files) | All 15 Win32 structs, `IntPtr`/`UIntPtr` 32-bit math/formatting/parsing, `Environment.Is64Bit*`, `Process`, `Sockets`, `SslStream`, `StackTraces`, and `icu.dll` (`cdecl`) pass under WOW64 |
| Part 7 | Native Pascal (`npas`) Win32 Target, RTL, and Dual-Arch `Winapi.*` | `NativePascal.Parser`, `NativePascal.Frontend`, `NativePascal.Helpers\Units`, `tools\WinapiGenerator` | `npas --platform win-x86 --build-rtl`, Win32 Pascal console/DLL/COM/WinAPI programs, `MakeObjectInstance`, and cross-language C#/Pascal `.nlib` + DLLs pass under WOW64 |
| Part 8 | Test Harness Integration (`PlatformDrivers`, `NativeExecution`, `PascalExecution`) and Docs | `tests\PlatformDrivers`, `NCS-User-Manual.md`, `NPAS-User-Manual.md` | Full Win32 regression matrix passes under WOW64; manuals document `--platform win-x86` |

*(All 8 parts implemented and verified under WOW64, 2026-12-17–2026-12-18.)*

------

## 2. Target Triple, Predefined Symbols, and `.nlib` Tagging

### 2.1 `TargetDescription.WindowsX86`

- **CLI flag:** `--platform win-x86`
- **LLVM triple:** `i686-pc-windows-msvc`
- **Target CPU (approved 2026-12-17, Q3(a)):** `pentium4` (baseline SSE2, matching MSVC's default `/arch:SSE2` since VS 2012, avoiding x87 80-bit excess precision and floating-point ABI quirks).
- **Enum additions (`NativeCompiler.FrontendContract\Contract.cs`):**
  - `TargetArch.X86`
  - `CallingAbi.Win32`
  - `TargetExceptionModel.WindowsSeh32`
  - `PointerSize = 4`
- **Predefined symbols:**
  - **Native C# (`CSharpFrontend.EffectiveDefines`):** `X86` (and `WIN32`, `BIT32` if desired; note `WIN64` is not currently defined on x64, whereas `ARM64` is defined on `win-arm64`).
  - **Native Pascal (`Preprocessor.PredefinedSymbolsForWindowsX86`):** `MSWINDOWS`, `WIN32`, `CPU386`, `CPUX86`, `CPU32BITS`, `UNICODE`, `CONDITIONALEXPRESSIONS`, `DCC`, `VER370`, `NATIVEPASCAL`, `NATIVE_PASCAL`.
- **`.nlib` target isolation (`NativeCompiler.Modules`):** Record `Target` (`win-x64`, `win-arm64`, `win-x86`, `macos-arm64`, `macos-x64`, `linux-x64`, `linux-arm64`) and `PointerSize` in `NlibManifest`, validate in `LibrarySet` / `NativeCoreLibrary` / `UnitLibrary`, and keep Win32 Pascal RTL `.nlib`s under `rtl\win-x86\` (matching `Tool.LibraryFolders`'s existing `<dir>/<target.Platform>` lookup).

------

## 3. 32-Bit Object ABI and Layout

All 64-bit targets keep Object ABI v9 completely unchanged. Win32 (`PointerSize = 4`) uses natural 32-bit pointers while keeping 64-bit primitives (`long`, `ulong`, `double`) 8-byte aligned (matching MSVC `i686` data layout `e-m:x-p:32:32-p270:32:32-p271:32:32-p272:64:64-i64:64-i128:128-f80:32-n8:16:32-a:0:32-S32`):

| Construct | 64-bit Layout (unchanged) | Proposed Win32 (`PointerSize = 4`) Layout |
|---|---|---|
| `nint`, `nuint`, `T*`, class ref, string ref, array ref, delegate ref | 8 bytes (align 8) | **4 bytes (align 4)** |
| Interface reference `{ object, table }` | 16 bytes (align 8) | **8 bytes (align 4)** |
| COM interface reference | 8 bytes (align 8) | **4 bytes (align 4)** |
| `Span<T>` / `ReadOnlySpan<T>` `{ T*, int }` | 16 bytes (align 8) | **8 bytes (align 4)** |
| Native class header | `0`: descriptor (8B) | **`0`: descriptor (4B)** |
| Counted class header (`ClassDef.Counted`) | `0`: descriptor (8B), `8`: count (i32 + 4B pad), `16`: fields | **`0`: descriptor (4B), `4`: count (i32), `8`: fields** (or pad to 8B — naturally 8B aligned!) |
| Counted object header (`string`, `T[]`, box, delegate) — **Approved Q2(b)** | `0`: descriptor (8B), `8`: count (4B), `12`: length (4B), `16`: payload | **`0`: descriptor (4B), `4`: count (4B), `8`: length (4B), `12`: pad (4B), `16`: payload** (8-byte aligned for `double[]`/`long[]`/`cmpxchg8b`, keeps payload offset `16` invariant across all targets). |
| Delegate payload `{ fn, target, retained }` | `16`: fn (8B), `24`: target (8B), `32`: retained (1B) | `payload+0`: fn (4B), `+4`: target (4B), `+8`: retained (1B) |
| Descriptor positive slots `{ base, destroy, name, ifaceMap, VMT... }` | `0/8/16/24/32...` (`4 * 8`) | **`0/4/8/12/16...` (`4 * PointerSize`)** |
| Descriptor negative class-side slots (`-8..-64 - 8k`) | `-(1..8) * 8 - 8k` | **`-(1..8) * PointerSize - PointerSize * k`** |
| Table headers (`InterfaceMap`, `ArraysTable`, `ComTable`, `Table`) | `{ i64 count, [N x ptr] }` | **`{ iptr count, [N x ptr] }`** (fixes all 32-bit GEP stride bugs by construction!) |
| `Region` header & reserve | 16B header, `1UL << 36` (64 GB) reserve | 8B/16B header, **64 MB–128 MB** reserve (or dynamic chunks) |

### Key 32-Bit Layout Traps Identified During Audit

1. **Direct GEP stride mismatch:** `Lowering.Tables.cs` (`[-2 - bases.Count]`), `ElementTypes.cs` (`[index + 1]`), `Kernel\TypeTests.cs` (`[2*index + 1]`), and `Com.cs` (`ByteAt(-8/-16/-24)`) mix `_i64` counts with `_ptr` element GEP indices. Changing table header words from `_i64` to `_iptr` fixes all four uniformly on both 32-bit and 64-bit.
2. **TEB TLS slot:** `Kernel\Regions.cs:869` loads `gs:0x58` via LLVM `addrspace(256)`. On Win32 x86, the TEB segment is **`fs:`** (`addrspace(257)`) and `ThreadLocalStoragePointer` is at offset **`0x2C`**.
3. **x86 stack alignment:** Win32 `stdcall`/`cdecl` guarantees only **4-byte** incoming stack alignment (process heap is 8-byte aligned). `MayBeUnaligned` (`Lowering.Statements.cs:41`) and `CopyAlignment` (`Lowering.Types.cs:254`) must reflect 4-byte stack alignment on Win32; LLVM automatically emits dynamic stack realignment (`and esp, -16`) for 16-byte SSE/vector allocas.
4. **Unsupported LLVM CCs on x86-32:** `PreserveNone` (CC 21) is unsupported on 32-bit x86 in LLVM and must be gated off on `IsX86`.

------

## 4. Calling Conventions, `lld-link /machine:x86`, and `llvm-dlltool -m i386`

### 4.1 HNIR Calling Convention Model

Add `CallingConvention` (`Default`, `Cdecl`, `StdCall`, `ThisCall`, `FastCall`, `Pascal`, `Safecall`) to HNIR `Function`, `Export`, `DelegateType`, and `InterfaceDef` (all 64-bit targets ignore `StdCall`/`Cdecl` distinction and keep the existing single OS ABI; Win32 maps them to LLVM calling conventions):

- **`StdCall` -> LLVM `x86_stdcallcc` (CC 64):** Used by all ~45 `Kernel\Windows.cs` Win32 imports, all 212 Win32 API externs in `NativeCore`, all 5 Windows `[UnmanagedCallersOnly]` callbacks, all 9 DbgHelp `delegate* unmanaged` calls, `DllMain` (`__nc_entry`), `FaultFilter`, `FaultVectored`, `TlsCallback`, all COM methods & thunks (`Com.cs`), all Pascal `stdcall`/`safecall` imports/exports/callbacks, and C# `[DllImport]` / `[LibraryImport]` default (`CallingConvention.Winapi`).
- **`Cdecl` -> LLVM C CC (CC 0):** Used by all 79 `icu.dll` externs in `NativeCore`, `ntdll` C runtime helpers (`memcpy`, `memset`, `strlen`, `wcslen`), and explicit `cdecl` imports/exports/delegates.
- **Internal managed/Pascal calls:** Stay on LLVM's default Win32 `cdecl`/internal CC so zero extra calling-convention machinery is needed for internal functions (see Question 5 regarding Delphi 32-bit `register`).

### 4.2 PE32 Linking and `@N` Import Decoration

- **`lld-link` flags for `TargetArch.X86`:**
  - `/machine:x86`
  - `/safeseh:no` (unless a `.sxdata` SafeSEH table is emitted for `_except_handler3`)
  - `/largeaddressaware` (unlocks 4 GB user VA space on 64-bit Windows WOW64 instead of 2 GB)
  - `/entry:__nc_entry` for EXE (`cdecl` or no-arg entry), `/entry:__nc_entry@12` for `stdcall` `DllMain(hInst, reason, reserved)`
  - `/include:__tls_used` (x86 COFF leading underscore)
- **`llvm-dlltool -m i386 -k` (`--kill-at`):**
  - LLVM decorates `x86_stdcallcc` symbols as `_FuncName@<stackBytes>` (e.g., `_ExitProcess@4`), whereas Windows DLLs (`kernel32.dll`, `user32.dll`, etc.) export undecorated `ExitProcess`.
  - `Linker.cs` computes `<stackBytes>` from the HNIR/Kernel parameter signature (`sum of AlignUp(paramSize, 4)`), writes `FuncName@<stackBytes>` into the generated `.def` file for `stdcall` imports (and undecorated `FuncName` for `cdecl` imports), and runs `llvm-dlltool -m i386 -k` so the import library provides `_FuncName@<stackBytes>` while importing undecorated `FuncName` from the DLL!
- **Win32 64-bit arithmetic & stack probe without a CRT:**
  - Verified empirically against `toolchains\LLVM-23.1.4` and `C:\Windows\SysWOW64\ntdll.dll`: `ntdll.dll` exports `_alldiv`, `_alldvrm`, `_allmul`, `_allrem`, `_allshl`, `_allshr`, `_aulldiv`, `_aulldvrm`, `_aullrem`, `_aullshr`, `_ftol`, `_ftol2`, `_ftol2_sse`, `_chkstk`, `_alloca_probe`, and `RtlPcToFileHeader`.
  - Importing the 64-bit integer/float helpers from inbox `ntdll.dll` (or emitting a small x86 `__chkstk` inline asm probe matching MSVC's `EAX` convention) keeps **zero external CRT dependencies** (`msvcrt.dll` / `vcruntime140.dll` not required).

------

## 5. Win32 Frame-Based SEH (`FS:[0]`) and Hardware Fault Conversion

Empirical verification with `toolchains\LLVM-23.1.4\bin\clang-cl.exe -m32` confirms that LLVM 23.1.4 `i686-pc-windows-msvc` lowers the **exact same** `invoke` / `catchswitch` / `catchpad` / `cleanuppad` IR structure used on `win-x64` and `win-arm64`, with three concrete differences:

1. **Personality function (approved 2026-12-17, Q4(a)):** LLVM emits `FS:[0]` `EXCEPTION_REGISTRATION_RECORD` frames pointing to `personality ptr @_except_handler3`. Because inbox `ntdll.dll` does not export `_except_handler3` (it exports `_except_handler4_common` and `RtlUnwind`), we emit our own ~60-line x86 `_except_handler3` in `Kernel\X86.cs` calling inbox `ntdll!RtlUnwind` to walk the frame's `ScopeTable` (`{ EnclosingLevel, FilterFunc, HandlerFunc }`), evaluate filters with `EBP` set to the parent frame, unwind nested `finally` handlers via `RtlUnwind`, and transfer control to matching `catch` handlers, keeping compiled Win32 executables 100% free of external C runtime DLLs (`msvcrt.dll` / `vcruntime140.dll`).
2. **Filter funclets:** On Win32 x86, filter funclets take **0 parameters** (instead of Win64's `(EXCEPTION_POINTERS*, frame)`) and retrieve the exception code / `EXCEPTION_POINTERS*` via `llvm.eh.exceptioncode` / `llvm.eh.exceptioninfo` (reading `ExceptionInformation[0]` at Win32 `EXCEPTION_RECORD` offset **20**, not 32).
3. **Hardware fault conversion & stack walking:** `RtlLookupFunctionEntry` and `RtlVirtualUnwind` do not exist on Win32 x86. With `frame-pointer=all` on x86 (`EBP` frame chain), `FaultWalk` walks the `EBP` frame chain (or `CaptureStackBackTrace`, which works natively on Win32), and `FaultVectored` / `FaultEntryAssembly` save/redirect `CONTEXT.Eip` (`0xB8`), `CONTEXT.Esp` (`0xC4`), and `CONTEXT.Ebp` (`0xB4`) in the 32-bit `CONTEXT` (`0x2CC` bytes).

------

## 6. Runtime (`NativeCore`) and Native Pascal Scope

### 6.1 `runtime\NativeCore` (22 of 296 files)

- **15 Win32 structs** with hardcoded Win64 byte offsets across 8 files (`Process.cs`, `FileHandles.cs`, `SslStream.cs`, `SystemLibraries.cs`, `Sockets.cs`, `IPAddress.cs`, `StackTraces.cs`, `EnvironmentMembers.cs`, `MemoryMappedFiles.cs`) — switch to `#if X86` / `sizeof(nint)` layouts.
- **32-bit `IntPtr`/`UIntPtr` semantics** across 10 files (`Pointers.cs`, `RuntimeServices.cs`, `EnvironmentMembers.cs`, `GenericMathOthers.cs`, `GenericMathBytes.cs`, `Number.cs`, `Parsing.cs`, `Int128Conversions.cs`, `BigIntegerConversions.cs`, `StackTraces.cs` sign-extension fix for `/LARGEADDRESSAWARE`).
- **212 Win32 API externs (`stdcall`) + 79 ICU externs (`cdecl`) + 5 `[UnmanagedCallersOnly]` callbacks + 9 DbgHelp `delegate*` calls** wired through the C# frontend's calling-convention plumbing.

### 6.2 Native Pascal (`npas`) and `Winapi.*` Units

- **Frontend (~22 files):** Predefined symbols (`WIN32`, `CPU386`, `CPUX86`, `CPU32BITS`), `Preprocessor.SizeOfBuiltIn`, `SystemUnit`/`TypeLayout` (4-byte pointers, `NativeInt` = `Integer`, `NativeUInt` = `Cardinal`), `TypeRelations`/`Conversions`/`ReferenceBits`/`InterfaceBits`, and Win32 struct-passing ABI across the 7 interop lowering files (`Lowerer.Com`, `RoutineAddresses`, `NativeDelegates`, `Declarations`, `Exports`, `CodePointers`, `ConstReferences`).
- **Pascal ABI decisions (approved 2026-12-17, Q3(a) and Q5(a)):**
  - `Extended`: 8-byte IEEE `Double` (consistent with all other targets).
  - `Variant` / `TVarData`: 24 bytes on Win32 (padded before 8-byte counted `IInterface` `VRef` at offset 16 so `VRef` does not overlap `VInt64` at 8..15).
  - Calling conventions: `stdcall`, `cdecl`, `safecall`, and `pascal` honored on all `external` imports, `exports`, COM interfaces, and callbacks; internal Pascal-to-Pascal calls use the platform's default convention (no Borland `EAX`/`EDX`/`ECX` `register` ABI).
- **RTL (6 core units + dual-arch `Winapi.*.pas`):** `System.pas` (`TVarData` padding & `_RefCountBackOffset = 12` on `CPU32BITS`), `System.Classes.MakeObjectInstance` 15-byte x86 `stdcall` thunk (`mov dword ptr [esp+4], Instance; mov eax, @StdWndProc; jmp eax`), `System.SysUtils.SymbolText` (`IMAGEHLP_LINEW64` 24 bytes) & `TOSVersion` (`arIntelX86`), `Winapi.Messages` (`TWordFiller`/`TDWordFiller` guarded by `{$IFDEF WIN32}`), `Winapi.Windows` (`GetWindowLongW`/`SetWindowLongW` under `{$IFDEF WIN32}`), and extending `tools\WinapiGenerator` to read both `X86` and `X64` Win32Metadata so `pshpack1` vs `pshpack8` structs and Win64-only `*Ptr` APIs are emitted cleanly with `{$IFDEF WIN32}` / `{$ELSE}`.

------

## 7. Approved Decisions (2026-12-17)

1. **Q1 — Target scope: (a) approved.** Cross-compilation target (`--platform win-x86`) in 64-bit `ncs`/`npas`/`ncp` producing Win32 executables, `.nlib`s, and DLLs (console, GUI, COM, C#/Pascal interop), verified natively via WOW64 on ATLAS.
2. **Q2 — 32-bit counted object header size: (b) approved.** Uniform 16-byte header (`{ descriptor (4B), count (4B), length (4B), pad (4B) }`, payload at `+16`) guaranteeing 8-byte alignment for `double[]`, `long[]`, and `cmpxchg8b` atomics and minimizing churn across `NativeCompiler.LLVM` and Pascal `Lowerer.ReferenceBits`.
3. **Q3 — CPU baseline & Pascal `Extended`: (a) approved.** `pentium4` (SSE2 enabled) and Pascal `Extended` = 8-byte IEEE `Double`.
4. **Q4 — Win32 SEH personality (`_except_handler3`): (a) approved.** Zero-CRT ~60-line x86 `_except_handler3` emitted in the runtime kernel calling inbox `ntdll!RtlUnwind`, alongside inbox `ntdll.dll` 64-bit integer/float and stack-probe helpers.
5. **Q5 — Delphi `register` CC & `Winapi.*` regeneration: (a) approved.** Honor `stdcall`/`cdecl`/`safecall`/`pascal` on all imports, exports, COM interfaces, and callbacks; keep internal Pascal-to-Pascal calls on the platform default convention (no Borland `register` ABI); extend `tools\WinapiGenerator` to emit dual-arch `{$IFDEF WIN32}` / `{$ELSE}` across all 22 `Winapi.*.pas` units.
