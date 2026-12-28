# macOS Target Architecture v1 — Draft

**Status:** Approved design decisions recorded (user, 2026-12-06), Part 1 of TO-DO "Target the Mac". Implements the approved high-level direction (user, 2026-12-05): (1) target both 64-bit Apple Silicon (`arm64`) and 64-bit Intel (`x86_64`); (2) cross-compile macOS binaries from Windows x64 first; (3) run `ncs` and `npas` natively on macOS as well; (4) use an available MacBook Pro to supply Xcode `MacOSX.sdk` `.tbd` stubs locally and run live verification. Approved CLI, deployment-target, SDK/SSH, and TLS decisions (2026-12-06) are recorded in section 14.

This draft builds directly on `Documents\architecture\target-portability-note.md` (whose section 3.1 kernel split is already built), `Documents\architecture\object-abi-v1-draft.md`, `Documents\architecture\native-compiler-platform-driver-draft.md`, `Documents\architecture\frontend-contract-v1-draft.md`, `Documents\architecture\nlib-v1-draft.md`, and `Documents\architecture\native-debug-info-v1-draft.md`. All line and file references reflect `main` at `0e0f855ce` (2026-12-06).

------

## 0. In Short

- **The pinned Windows LLVM 23.1.4 toolchain is already cross-compilation ready.** `toolchains\LLVM-23.1.4\bin\llvm-config.exe --targets-built` reports `AArch64 ARM X86 BPF WebAssembly RISCV NVPTX`, and `toolchains\LLVM-23.1.4\bin` already ships `ld64.lld.exe` (with native `-adhoc_codesign`, default on for `arm64`), `llvm-lipo.exe`, `dsymutil.exe`, `llvm-objdump.exe`, and `llvm-symbolizer.exe`. No extra cross-compiler or third-party Windows linker download is required.
- **No Apple SDK files ever enter git.** Cross-linking Mach-O binaries on Windows requires only the text-based dynamic library stubs (`.tbd`) and `SDKSettings.json` from an Xcode `MacOSX.sdk` copied from the MacBook Pro into a git-ignored local directory (`toolchains\MacOSX.sdk` by default, or `NATIVE_COMPILER_MACOS_SDK`).
- **HNIR and Object ABI v9 stay 64-bit little-endian neutral.** Both `arm64-apple-macosx` and `x86_64-apple-macosx` are 64-bit little-endian targets with 8-byte pointers, so the 8-byte word object header, class descriptor, interface table, and counted-object layout (`Nlib.AbiVersion` 9) carry over unchanged. Only `.nlib` manifests need target tagging so Windows and macOS `.nlib`s cannot be mixed silently.
- **Zero Windows regressions.** Every Windows x64 default, CLI flag (`--target <exe|library|dll>`), PE/COFF code path, and Windows check stays unchanged while macOS is added behind explicit target abstractions.

------

## 1. Twelve-Part Roadmap

Each part below is a separate task in `TO-DO.md` that lands independently on `main` with Windows checks passing and, from Part 2 onward, macOS `arm64` and `x86_64` verification on the MacBook Pro.

| Part | Title | Primary Components | Verification Gate |
|---|---|---|---|
| Part 1 | Architecture Draft, Target Selection CLI, and MacBook Pro Test Harness | `Documents\architecture\macos-target-v1-draft.md`, `tools\MacOs` | Design review; sysroot validator and SSH runner unit/integration checks; Windows checks green |
| Part 2 | Target Plumbing, Calling Conventions (SysV AMD64 and AAPCS64), and Mach-O Linking | `NativeCompiler.FrontendContract`, `NativeCompiler.Platform`, `NativeCompiler.Modules`, `NativeCompiler.LLVM`, `NativeCompiler.Linker` | Minimal Native C# binary (exit code, `write(1, ...)`, structs by value, direct/varargs calls) cross-compiled on Windows and run on MacBook Pro for `arm64` and `x86_64` |
| Part 3 | POSIX Runtime Kernel (Heap, Regions, Threads, TLS, Signals, and Fault Reports) | `NativeCompiler.LLVM\Kernel\Posix.cs`, `Kernel\Darwin.cs`, `Kernel\Regions.cs`, `Kernel\Arm64.cs` | `tests\RuntimeOwnership`, regions, and fault reports pass on MacBook Pro for `arm64` and `x86_64` with zero `--trace` leaks |
| Part 4 | Itanium / DWARF Exception Handling | `NativeCompiler.LLVM\Lowering\Lowering.Exceptions.cs`, `Kernel\ItaniumEh.cs` | `tests\Exceptions` and lifetime-on-unwind checks pass at `-O0` and `-O2` on MacBook Pro for both architectures |
| Part 5 | Dynamic Libraries (`.dylib`), Shared Core, and Universal Binaries (`lipo`) | `Images.cs`, `Sections.cs`, `Linker.cs`, `LinkStamps.cs`, `Driver.cs` | `libNativeCore.dylib`, user `.dylib`s, cross-dylib exceptions/regions, and universal fat binaries pass on MacBook Pro |
| Part 6 | `NativeCore` OS Layer Part 1 — Console, Environment, Paths, Files, and Directories | `runtime\NativeCore` (`*.Windows.cs` / `*.Unix.cs` / `*.MacOs.cs` PAL split) | Console, environment, path, file, and directory `tests\NativeExecution` pass against .NET on macOS (`arm64` and `x86_64`) |
| Part 7 | `NativeCore` OS Layer Part 2 — Threads, Timers, Processes, Pipes, and Sockets | `runtime\NativeCore` (`pthread`, `kqueue`, `posix_spawn`, BSD sockets) | Threading, async, timer, process, pipe, and socket `tests\NativeExecution` pass on macOS (`arm64` and `x86_64`) |
| Part 8 | `NativeCore` OS Layer Part 3 — ICU Globalization, Time Zones, Crypto, and TLS | `runtime\NativeCore` (`libicucore`, TZif, `CommonCrypto`, `Security.framework` / TLS) | Globalization, time zone, crypto, TLS, HTTP, and `PlatformNotSupportedException` checks pass on macOS |
| Part 9 | DWARF Debug Information (`.dSYM`) | `NativeCompiler.LLVM\Debug.cs`, `Linker.cs`, `Kernel\Posix.cs` | `-O0` and `-O2 -g` binaries verified with `llvm-dwarfdump` and `lldb` on MacBook Pro; fault reports include source lines |
| Part 10 | `NativeExecution` Suite Verification on MacBook Pro (`arm64` and `x86_64`) | `tests\NativeExecution`, `Documents\Native-CSharp-Language-Reference.md` | Full joined and `--shared-core` `NativeExecution` at `-O0` and `-O2` passes 100% on macOS (`arm64` and `x86_64`) |
| Part 11 | Native Pascal (`npas`) Cross-Compilation and POSIX RTL | `NativePascal.Parser`, `NativePascal.Frontend`, `NativePascal.Helpers` | `npas --build-rtl`, cross-compiled macOS executables/`.dylib`s, non-Windows `PascalExecution`, and `FrontendContract` pass on MacBook Pro |
| Part 12 | Self-Hosted Native `ncs` and `npas` Running on macOS and Packaging | `tests\SelfHost`, `tests\PascalNative`, macOS layout/installer scripts, user manuals, `THIRD-PARTY-NOTICES.md` | Native `ncs` Stage 2 fixed point, native `npas`, and macOS `.tar.gz`/`.pkg` clean-machine install pass on MacBook Pro |

------

## 2. Target Triples, Platforms, and `TargetDescription`

### 2.1 Supported Targets

| Platform (`--platform`) | LLVM Target Triple | Architecture | OS / Object Format | Linker | Exception Model | Debug Format |
|---|---|---|---|---|---|---|
| `win-x64` (default on Windows) | `x86_64-pc-windows-msvc` | `x86-64` | Windows / PE-COFF | `lld-link` | Windows x64 SEH | CodeView + PDB |
| `macos-arm64` | `arm64-apple-macosx13.0` | `apple-m1` / baseline `arm64` | macOS / Mach-O | `ld64.lld` | Itanium / DWARF | DWARF + `.dSYM` |
| `macos-x64` | `x86_64-apple-macosx13.0` | `x86-64` (baseline) | macOS / Mach-O | `ld64.lld` | Itanium / DWARF | DWARF + `.dSYM` |
| `macos-universal` (Part 5) | builds `macos-arm64` + `macos-x64`, joined by `llvm-lipo` | fat (`arm64` + `x86_64`) | macOS / Mach-O fat | `ld64.lld` + `llvm-lipo` | Itanium / DWARF | universal `.dSYM` |

The default minimum deployment version is macOS `13.0` (Ventura) for both `arm64` and `x86_64` (approved 2026-12-06, section 14 Q2), overridable with `--macos-version <ver>`. On an Apple Silicon host running `ncs` or `npas` natively (Part 12), the default target platform becomes the host's own platform (`macos-arm64` on Apple Silicon, `macos-x64` on Intel macOS, `win-x64` on Windows x64).

### 2.2 Generalizing `TargetDescription`

`NativeCompiler.FrontendContract.TargetDescription` (`src\core\NativeCompiler.FrontendContract\Contract.cs`) expands cleanly without breaking existing callers:

```csharp
public enum TargetOs { Windows, MacOs }
public enum TargetArch { X64, Arm64 }
public enum ObjectFormat { Coff, MachO }
public enum TargetExceptionModel { WindowsSeh, ItaniumDwarf }
public enum CallingAbi { Win64, SysVAmd64, Aapcs64 }

public sealed record TargetDescription(
    string Triple, int AbiVersion, int PointerSize)
{
    public TargetOs Os { get; init; } = TargetOs.Windows;
    public TargetArch Arch { get; init; } = TargetArch.X64;
    public ObjectFormat Format { get; init; } = ObjectFormat.Coff;
    public TargetExceptionModel Exceptions { get; init; } =
        TargetExceptionModel.WindowsSeh;
    public CallingAbi Abi { get; init; } = CallingAbi.Win64;
    public string Cpu { get; init; } = "x86-64";
    public string MinOsVersion { get; init; } = "";
    public string Platform { get; init; } = "win-x64";
}
```

Predefined constants `TargetDescription.WindowsX64`, `TargetDescription.MacOsArm64`, and `TargetDescription.MacOsX64` are provided alongside `TargetDescription.ParsePlatform(string, string?)`, `ForMacOsArm64(string?)`, and `ForMacOsX64(string?)`. `BackendOptions` (`src\core\NativeCompiler.LLVM\BackendOptions.cs`) carries `TargetTriple` and `TargetCpu` (defaulting to Windows x64 / `"x86-64"`).

### 2.3 `.nlib` Target Isolation

`NlibManifest` (`src\core\NativeCompiler.Modules\NlibManifest.cs`) currently records `HnirFormat` and `AbiVersion` but not the target OS/architecture. Because conditional compilation (`WINDOWS` vs `MACOS`/`POSIX`, `CPUX64` vs `CPUARM64`) and platform-specific `ImportLibrary` names (`kernel32` vs `libSystem`) are baked into a `.nlib`'s lowered HNIR code and declarations, mixing a Windows `.nlib` with a macOS build must be caught immediately at load time rather than at link time.

Before shipping macOS `.nlib`s (Part 5), `NlibManifest` records `Target` (the canonical platform key, e.g., `win-x64`, `macos-arm64`, `macos-x64`, or `""` for target-neutral libraries such as `CoreMath.nlib`, which has no OS calls and no target-dependent layout). `Nlib.FormatMajor` bumps from 6 to 7 when `Target` is added to the encoded manifest, and `LibrarySet` refuses a mismatched target with a clear `NlibProblem.IncompatibleTarget` diagnostic.

------

## 3. CLI Target Selection

The existing platform flag `--target <exe|library|dll>` (`src\core\NativeCompiler.Platform\Tool.cs`) chooses the output image kind and is part of the public contract for `ncs`, `npas`, and `ncp`. It remains untouched (with `--target dll` and `--target library` producing Mach-O `.dylib` images when targeting macOS).

### 3.1 Approved Flags (2026-12-06, Q1)

- `--platform <win-x64|macos-arm64|macos-x64|macos-universal>` — target OS and CPU architecture (default: `win-x64` on Windows). No `--rid` or `--target-triple` flags are exposed.
- `--macos-version <ver>` — optional minimum macOS deployment version (default: `13.0`, e.g., `14.0` or `15.2`). Rejected with exit code 2 when targeting Windows.
- `--macos-sdk <folder>` — explicit path to an Xcode `MacOSX.sdk` directory, taking precedence over `NATIVE_COMPILER_MACOS_SDK` and automatic discovery.
- Windows-only flags (`--subsystem <console|windows>`) are rejected with exit code 2 when targeting macOS so silently ignored options do not surprise users.

### 3.2 Output Naming Conventions on macOS

When `-o` / `--out` is omitted:

| `--target` | Windows (`win-x64`) | macOS (`macos-arm64`, `macos-x64`, `macos-universal`) |
|---|---|---|
| `exe` (default) | `<name>.exe` | `<name>` (no extension, executable bit set on macOS/remote runner) |
| `library` | `<name>.dll` + `<name>.lib` + `<name>.nlib` + `<name>.exports` | `lib<name>.dylib` + `<name>.nlib` + `<name>.exports` (no `.lib` needed; `ld64.lld` links `.dylib` directly) |
| `dll` | `<name>.dll` + `<name>.lib` | `lib<name>.dylib` |
| Debug symbols (`-g`) | `<output>.pdb` | `<output>.dSYM/` bundle |

When `-o <path>` is given explicitly, the exact path is honored as today.

------

## 4. Xcode `MacOSX.sdk` Sysroot Discovery and Licensing

Cross-linking Mach-O images on Windows requires the macOS SDK's `.tbd` (text-based stub) files — primarily `usr/lib/libSystem.tbd`, `usr/lib/libicucore.tbd`, and framework `.tbd` files under `System/Library/Frameworks/` (`CoreFoundation`, `Security`, `Foundation`) — plus `SDKSettings.json` (which records the SDK version passed as the third argument to `ld64.lld -platform_version macos <min> <sdk>`).

### 4.1 Discovery Order

1. `--macos-sdk <path>` on the command line (highest priority).
2. Environment variable `NATIVE_COMPILER_MACOS_SDK`.
3. On Windows (and cross-compilation hosts): `toolchains\MacOSX.sdk` in the nearest ancestor directory above the running compiler (mirroring `Toolchain.FindLlvm`'s lookup of `toolchains\LLVM-23.1.4`).
4. On macOS hosts (Part 12): `xcrun --sdk macosx --show-sdk-path`, falling back to `/Library/Developer/CommandLineTools/SDKs/MacOSX.sdk` and `/Applications/Xcode.app/Contents/Developer/Platforms/MacOSX.platform/Developer/SDKs/MacOSX.sdk`.

### 4.2 Licensing and Git Hygiene

Apple's Xcode SDK is proprietary and governed by the Xcode and Apple SDKs Agreement. **No Apple SDK file (`.tbd`, header, `SDKSettings.json`, or archive) may ever be committed to this repository or redistributed in any installer or package.** `toolchains/` is already git-ignored at the repository root; users building for macOS on Windows supply their own `MacOSX.sdk` copied from a Mac with Xcode or Command Line Tools installed.

### 4.3 Sysroot Validation

The Part 1 sysroot validator (`tools\MacOs`) verifies:

- The sysroot directory exists and contains `SDKSettings.json` (parsing `Version`, e.g., `15.2`, and `SupportedTargets.macosx.ValidArchs` containing `arm64` and `x86_64`).
- Required `.tbd` stubs exist and declare the expected architectures: `usr/lib/libSystem.tbd`, `usr/lib/libicucore.tbd`, and `System/Library/Frameworks/CoreFoundation.framework/CoreFoundation.tbd` + `Security.framework/Security.tbd`.
- Required LLVM 23.1.4 cross-tools exist in `toolchains\LLVM-23.1.4\bin`: `ld64.lld.exe`, `llvm-lipo.exe`, `dsymutil.exe`, and `llvm-objdump.exe`, and `llvm-config.exe --targets-built` includes `AArch64` and `X86`.

------

## 5. Calling Conventions and Machine ABIs (SysV AMD64 and AAPCS64)

### 5.1 Internal Platform Calls vs. System Calls

Within Native Compiler Platform code (between compiled C#/Pascal functions, virtual methods, interface methods, and kernel helpers), LLVM controls register allocation freely using the target's default C calling convention plus our existing rules:

- Structs larger than 256 bytes (`LargeStructThreshold`) are passed by pointer to a caller-owned copy (`ByCopy`) and returned via an explicit last-parameter out-pointer (`ResultByAddress`, Object ABI v2), and structs with value hooks of any non-zero size are returned via caller storage (Object ABI v9). Both rules are already expressed in target-neutral LLVM IR (`ptr` parameter) and work identically on Win64, SysV AMD64, and AAPCS64.
- Small structs (<= 256 bytes, no value hooks) passed between internal functions use LLVM's first-class aggregate value types today. On Windows x64, LLVM handles this consistently for internal calls. For `extern` / `[LibraryImport]` / Pascal `external` calls and exported C-ABI functions, however, **LLVM IR does NOT automatically apply C ABI struct classification** — the frontend/backend must lower C-ABI parameters and returns according to the target ABI:

| ABI Feature | Win64 (`x86_64-pc-windows-msvc`) | System V AMD64 (`x86_64-apple-macosx`) | AAPCS64 / Apple ARM64 (`arm64-apple-macosx`) |
|---|---|---|---|
| Integer arg registers | 4 (`rcx`, `rdx`, `r8`, `r9`) | 6 (`rdi`, `rsi`, `rdx`, `rcx`, `r8`, `r9`) | 8 (`x0`–`x7`) |
| FP / SIMD arg registers | 4 (`xmm0`–`xmm3`, shared slots) | 8 (`xmm0`–`xmm7`, independent) | 8 (`v0`–`v7`, independent) |
| Shadow space / red zone | 32-byte home space; no red zone | No home space; 128-byte red zone | No home space; 128-byte red zone (Apple Darwin) |
| Small structs at C ABI | Power-of-2 sizes 1/2/4/8 in GPR; others by hidden ptr | Up to 16 B classified per 8-byte eightbyte (`INTEGER`/`SSE`) into 1–2 regs; >16 B via `byval` on stack | Up to 16 B in `x0`–`x1`, or HFA (up to 4 `float`/`double`) in `v0`–`v3`; >16 B via hidden pointer (and `sret` in `x8`) |
| Variadic args (`...`) | Same register slots as fixed args | `al` holds count of XMM registers used (LLVM handles on `vararg` call) | **Apple Darwin divergence from standard AAPCS64:** variadic arguments are passed **on the stack**, never in registers `x0`–`x7`/`v0`–`v7`; LLVM lowers this automatically when the LLVM function type has `isVarArg = 1` |
| Stack alignment | 16 bytes at call site | 16 bytes before `call` | 16 bytes always (hardware-enforced SP alignment) |
| Symbol prefix | None (`exit`, `write`) | Leading underscore (`_exit`, `_write`, emitted automatically by LLVM Mach-O mangler from IR name `exit`, `write`) | Leading underscore (`_exit`, `_write`, emitted automatically by LLVM Mach-O mangler) |
| Stack probing | `__chkstk` for frames >= 4 KB | Not required (guard page; `-fstack-check` optional) | Not required (16 KB pages on Apple Silicon; guard page) |
| `_fltused` | Required on COFF | Not used on Mach-O | Not used on Mach-O |

### 5.2 Backend Changes in Part 2

1. **`LlvmApi.cs` and `Backend.cs`:** Bind and invoke `LLVMInitializeAArch64TargetInfo`, `LLVMInitializeAArch64Target`, `LLVMInitializeAArch64TargetMC`, `LLVMInitializeAArch64AsmPrinter`, and `LLVMInitializeAArch64AsmParser` alongside the existing X86 initializers. Pass `target.Triple` and `target.Cpu` (`"x86-64"` or `"apple-m1"` / `"generic"`) to `LLVMCreateTargetMachine` instead of hardcoding `"x86-64"`.
2. **`Kernel\Arm64.cs` beside `Kernel\X64.cs`:** On `arm64`, fused multiply-add (`llvm.fma.f64` / `llvm.fma.f32`) is baseline hardware (NEON/FP always has `fmadd`), so `__nc_fma.f64` and `__nc_fma.f32` emit the LLVM intrinsic directly with no CPUID/XGETBV feature dispatch. On `macos-x64`, `X64.cs`'s CPUID/XGETBV probe works identically because it uses x86-64 instructions rather than Windows APIs.
3. **`PreserveNone`:** LLVM 23 supports `preserve_none` (calling convention 21) on both `x86_64` and `aarch64` (used by `WebLingo` threaded VM dispatch); Part 2 verifies it compiles cleanly on both macOS triples.
4. **C-ABI struct lowering in `Lowering.Calls.cs` / `Lowering.Entry.cs`:** Add a small `SystemAbi` helper for `[LibraryImport]` / `external` / `Export` signatures that coerces <= 16-byte structs per SysV AMD64 eightbyte classification or AAPCS64 HFA/integer-pair rules and applies `sret` (`x8` on arm64, `rdi` on SysV x64) for > 16-byte struct returns, keeping Win64 behavior identical on `TargetOs.Windows`.
5. **Mach-O Entry Point:** On macOS executables, `ld64.lld` defaults to `_main` (`main(int argc, char **argv, char **envp)` in LLVM IR). `EmitEntry` emits `main` taking `(i32 %argc, ptr %argv, ptr %envp)`, stores `argc`/`argv`/`envp` into kernel globals (so `Environment.GetCommandLineArgs()` and `Environment.GetEnvironmentVariable()` work without Windows `GetCommandLineW`), runs initializers, invokes the module entry point, runs finalizers, and exits via `_exit` (or returns exit status from `main`).

------

## 6. POSIX Runtime Kernel (`Kernel\Posix.cs` and `Kernel\Regions.cs`)

Following `Documents\architecture\target-portability-note.md`, section 3.1, the target-independent kernel files (`Counting.cs`, `Strings.cs`, `Arrays.cs`, `Delegates.cs`, `TypeTests.cs`, `Objects.cs`, `Threads.cs`, `Arithmetic.cs`, `Trace.cs`) call OS services by logical operation rather than by Win32 function name. `Kernel\Windows.cs` remains the Windows implementation; `Kernel\Posix.cs` (with Darwin-specific helpers) supplies the macOS implementation using `libSystem` (`-lSystem`), which is always linked on macOS.

### 6.1 OS Primitive Mapping

| Logical Operation | Windows (`Kernel\Windows.cs`) | macOS (`Kernel\Posix.cs` via `libSystem`) |
|---|---|---|
| Heap alloc zeroed / realloc / free | `HeapAlloc(HEAP_ZERO_MEMORY)` / `HeapReAlloc` / `HeapFree` | `calloc(1, size)` / `realloc(ptr, size)` / `free(ptr)` |
| Region reserve / commit / release | `VirtualAlloc` / `VirtualFree` | `mmap(PROT_NONE, MAP_PRIVATE\|MAP_ANON)` / `mprotect(PROT_READ\|PROT_WRITE)` / `munmap`; guard pages remain `PROT_NONE` |
| Region escape scan of process heap | `HeapLock` / `HeapWalk` / `HeapUnlock` | **No `HeapWalk` on POSIX:** maintain an intrusive or sharded kernel registry of live process-heap object blocks allocated outside regions (protected by a lock), scanned during region release |
| Reader-writer lock | `AcquireSRWLockShared` / `Exclusive` (`SRWLOCK`, 8 bytes) | `pthread_rwlock_t` (200 bytes on Darwin, initialized with `PTHREAD_RWLOCK_INITIALIZER` or `pthread_rwlock_init`) |
| Thread identity & sleep | `GetCurrentThreadId` / `Sleep(ms)` | `pthread_threadid_np(NULL, &tid)` / `nanosleep` |
| Thread stack limits (`__nc_stack_available`) | `GetCurrentThreadStackLimits` | `pthread_get_stackaddr_np(pthread_self())` (top) and `pthread_get_stacksize_np(pthread_self())` (size); bottom = `top - size` |
| Thread-local storage (TLS) | PE `_tls_used` directory in `.rdata$T` + `_tls_index` + callback | **Native Mach-O TLV:** LLVM emits `__DATA,__thread_vars` / `__tlv_bootstrap` automatically for `thread_local` globals (`dyld` initializes per thread); thread exit hooks use `pthread_key_create` destructor for region TLS cleanup |
| Monotonic / tick clock & CPU count | `GetTickCount64` / `GetActiveProcessorCount` | `clock_gettime_nsec_np(CLOCK_UPTIME_RAW) / 1_000_000` / `sysconf(_SC_NPROCESSORS_ONLN)` |
| Executable path & env var | `GetModuleFileNameW` / `GetEnvironmentVariableW` | `_NSGetExecutablePath` + `realpath` / `getenv` |
| Process memory (committed bytes) | `K32GetProcessMemoryInfo` | `task_info(mach_task_self(), MACH_TASK_BASIC_INFO, ...)` (or `getrusage`) |
| Standard error output | `GetStdHandle(-12)` + `WriteFile` | `write(2, buf, len)` (UTF-8 directly; no `WideCharToMultiByte` needed once UTF-16→UTF-8 helper is emitted in kernel) |
| Process exit & fail-fast | `ExitProcess` / `RaiseFailFastException` | `_exit(code)` / `abort()` (or `_exit(134)` after writing fault report) |
| Hardware fault handler & stack trace | `SetUnhandledExceptionFilter` + `RtlCaptureStackBackTrace` + `dbghelp.dll` | `sigaction` with `SA_SIGINFO \| SA_ONSTACK` on an alternate signal stack (`sigaltstack`) for `SIGSEGV`, `SIGBUS`, `SIGFPE`; stack capture via `backtrace` + `dladdr` (and `.dSYM` symbolization in Part 9) |

### 6.2 Page Size and Guard Pages

Apple Silicon (`macos-arm64`) uses **16 KB hardware pages** (`16384` bytes), whereas `x86_64` macOS and Windows use 4 KB pages. `Kernel\Regions.cs` queries `sysconf(_SC_PAGESIZE)` (or rounds region chunks to a 64 KB multiple, which is aligned on both 4 KB and 16 KB pages) so region commit, decommit, and guard-page boundaries never fail with `EINVAL` on Apple Silicon.

------

## 7. Itanium / DWARF Exception Handling (Part 4)

HNIR represents exceptions neutrally as `Try` blocks with `Catch` clauses (typed + optional `Filter` for C# `when`), `Finally` blocks, `Throw`, `Rethrow`, and `FailFast`. Today `Lowering.Exceptions.cs` lowers these exclusively to Windows x64 SEH funclets (`catchswitch`, `catchpad`, `cleanuppad`, `catchret`, `cleanupret`, `__C_specific_handler`).

On macOS (`TargetDescription.Exceptions == TargetExceptionModel.ItaniumDwarf`), `Lowering.Exceptions.cs` emits standard LLVM Itanium EH IR (`landingpad`, `resume`) paired with a compact, language-neutral personality function `__nc_eh_personality` emitted into the runtime kernel (and exported from `libNativeCore.dylib` in shared-core mode):

- **Exception object wrapper (`__nc_eh_record`):** A small heap structure containing the standard 32-byte `_Unwind_Exception` header (with a unique 8-byte vendor/language exception class, e.g., `0x4E43500045480000` `"NCP\0EH\0\0"`) followed by the Native Compiler Platform exception object pointer (`ptr`), active filter state, and nested/rethrow tracking.
- **Throwing (`Throw`):** Allocates `__nc_eh_record`, stores the platform exception pointer (retaining/notifying `ExceptionLifetime` identically to Windows), and calls `_Unwind_RaiseException` (from `libSystem`'s `libunwind`). If `_Unwind_RaiseException` returns `_URC_END_OF_STACK`, the runtime invokes the module's `UnhandledHandler` (or prints the unhandled exception and exits non-zero, matching Windows).
- **Personality (`__nc_eh_personality`):** Parses the DWARF LSDA (Language-Specific Data Area) emitted by LLVM for each function:
  - Phase 1 (`_UA_SEARCH_PHASE`): walks call-site and action tables; for a typed `catch`, compares the thrown object's descriptor against the LSDA type-info entry (which points directly to the platform's class descriptor global — or null for a catch-all — using `__nc_is_instance` / Pascal catch-all rules).
  - C# `when` filters: because Itanium two-phase unwinding evaluates filters in Phase 1 before running `finally` cleanups, a `try` with a `when` filter either (a) outlines the filter into a helper thunk called during Phase 1 (mirroring Windows SEH filter semantics exactly so `finally` blocks do not run if `when` returns false), or (b) encodes the filter thunk pointer in a dedicated LSDA type-info record recognized by `__nc_eh_personality`. Option (a)/(b) preserves exact C# filter semantics (`tests\Exceptions` filter-before-finally tests) on both `arm64` and `x86_64`.
  - Phase 2 (`_UA_CLEANUP_PHASE`): installs the landing-pad IP and sets return registers (`rax`/`rdx` on `x86_64`, `x0`/`x1` on `arm64`) to `(exception_record_ptr, selector_index)` so cleanup pads run destructors/releases and `resume` continues unwinding, while catch pads jump into the handler and call `__nc_eh_end_catch` when done.
- **Rethrow:** Re-raises the active `__nc_eh_record` via `_Unwind_RaiseException` (or `_Unwind_Resume` when leaving a cleanup pad).
- **Hardware faults to platform exceptions:** Replaces Windows `AddVectoredExceptionHandler` (`Documents\architecture\access-violation-v1-draft.md`) with a POSIX `sigaction` handler (`SIGSEGV`, `SIGBUS`, `SIGFPE`) on `sigaltstack`. On fault inside a protected code range, the signal handler adjusts the saved machine context (`ucontext_t`: `rip`/`rsp` on `x86_64`, `pc`/`sp`/`lr` on `arm64`) to resume at a small trampoline that constructs the `NullReferenceException` / `AccessViolationException` / `DivideByZeroException` and calls `_Unwind_RaiseException` normally outside signal context, keeping DWARF unwind tables valid at every step.

------

## 8. Mach-O Images, `.dylib`, `@loader_path`/`@rpath`, and Universal Binaries (Part 5)

### 8.1 Linking With `ld64.lld`

`NativeCompiler.Linker\Linker.cs` dispatches on `target.Format`:

- `ObjectFormat.Coff` → existing `lld-link.exe` path (unchanged).
- `ObjectFormat.MachO` → `Toolchain.Ld64Lld` (`ld64.lld.exe` on Windows, `ld64.lld` on macOS) with:
  - `-arch arm64` or `-arch x86_64`
  - `-platform_version macos <minVersion> <sdkVersion>` (e.g., `macos 13.0 15.2`)
  - `-syslibroot <sdkPath>`
  - `-lSystem` (plus `-licucore`, `-framework CoreFoundation`, `-framework Security`, etc. only when referenced by the module's imports)
  - `-adhoc_codesign` (explicitly passed on `arm64`; Apple Silicon rejects unsigned Mach-O binaries with `SIGKILL` / `Code Signature Invalid`)
  - `-dead_strip` (analogous to `/opt:ref`; `-icf=safe` evaluated separately in the ICF task)
  - For executables: `-e _main` (default), `-Wl,-rpath,@loader_path` (`-rpath @loader_path`), optional `-stack_size <hex>` when `--stack` is given (note: Mach-O `-stack_size` requires a page-aligned hex value)
  - For `.dylib` (`--target library` or `--target dll`): `-dylib`, `-install_name @rpath/lib<name>.dylib` (or `@loader_path/lib<name>.dylib` for sibling core/platform dylibs), `-exported_symbols_list <file>` (symbols prefixed with `_`), and optional `-map <file>.map` when `--map` is set.

### 8.2 Mach-O Sections and Visibility (`Images.cs` and `Sections.cs`)

| PE/COFF Concept | Mach-O Equivalent |
|---|---|
| `dllexport` / `dllimport` | Default visibility (`LLVMDefaultVisibility`) for exported/imported symbols; hidden visibility (`LLVMHiddenVisibility`) for image-internal symbols; `-exported_symbols_list` controls exact public export surface |
| `.rdata$ncdesc` / custom sections | Mach-O segment,section pairs: `__DATA_CONST,__ncdesc` / `__DATA,__ncdesc` (max 16-char segment and section names) |
| COMDAT sections (`Sections.cs`) | Mach-O does not use COFF COMDATs; LLVM emits Mach-O subsections via `.subsections_via_symbols` (automatic for Mach-O targets) so `ld64.lld -dead_strip` drops unused functions cleanly |
| `DllMain` (`__nc_dll_entry`) | `__DATA,__mod_init_func` constructor (or explicit `__nc_core_start` / `__nc_library_start` called by client startup, matching Windows shared-core startup) and `__nc_library_stop` called on teardown |
| Import library (`.lib`) | Not needed: `ld64.lld` links directly against `libNativeCore.dylib`, `libNativeCompiler.Platform.dylib`, and user `lib<Name>.dylib` |
| `__nc_abi` + `.exports` layout gate | Identical mechanism: each library `.dylib` exports `_ __nc_abi` (ABI version + layout hash) verified by client startup before initializers run |
| `LinkStamps.cs` (deterministic comparison) | PE timestamps (`TimeDateStamp`, debug directory) have no Mach-O counterpart; instead `ld64.lld` writes an `LC_UUID` load command (deterministic from inputs, or pass `-no_uuid` / mask `LC_UUID` in `LinkStamps` if Stage 2/3 byte comparison needs it) |

### 8.3 Universal Fat Binaries (`llvm-lipo`)

When `--platform macos-universal` is requested (Part 5), the driver builds the `macos-arm64` slice and the `macos-x64` slice into temporary slice paths and combines them with `Toolchain.LlvmLipo` (`llvm-lipo -create <arm64> <x64> -output <out>`). Both slices retain their own ad-hoc code signatures inside the fat container, which macOS verifies per active slice at load time.

------

## 9. `NativeCore` OS PAL Split (Parts 6–8)

An inventory of `runtime\NativeCore` on `0e0f855ce` shows **46 source files** that call Win32 import classes (`Kernel32`, `User32`, `Advapi32`, `Secur32`, `Shell32`, `Ole32`, `NtDll`, `Bcrypt`, `Crypt32`, `Icu`, `Ws2_32`).

### 9.1 Conditional Compilation and File Layout

The C# frontend (`CSharpFrontend`) defines platform symbols automatically from `FrontendOptions.Target`:

- On `win-x64`: `WINDOWS` (and existing `NATIVE_CSHARP`, `CPUX64` where applicable).
- On `macos-arm64`: `MACOS`, `UNIX`, `POSIX`, `ARM64`.
- On `macos-x64`: `MACOS`, `UNIX`, `POSIX`, `X64`.

`OperatingSystem.IsWindows()`, `OperatingSystem.IsMacOS()`, `OperatingSystem.IsLinux()`, and `RuntimeInformation.ProcessArchitecture` / `OSArchitecture` evaluate from the target constants so dead OS branches prune cleanly.

Following `target-portability-note.md`, section 3.4, OS-dependent files split into shared + per-OS partial files (`*.Windows.cs`, `*.Unix.cs` / `*.MacOs.cs`), with `LibSystem.cs`, `LibIcuCore.cs`, `CommonCrypto.cs`, and `AppleSecurity.cs` holding `[LibraryImport]` declarations for macOS.

### 9.2 Scope by Part

- **Part 6 (Console, Environment, Paths, Files, Directories):** UTF-8 `stdin`/`stdout`/`stderr` (`read`/`write`/`isatty`/`ioctl(TIOCGWINSZ)`/`termios`); `getenv`/`environ`/`uname`/`sysconf`/`getpwuid` + Apple special folders (`HOME`, `Library/Application Support`, `NSTemporaryDirectory` / `TMPDIR` / `/tmp`); `/` path separator, case rules (macOS APFS default case-insensitive, case-preserving), `realpath`; `open`/`read`/`write`/`pread`/`pwrite`/`lseek`/`ftruncate`/`fstat`/`stat`/`lstat`/`unlink`/`rename`/`mkdir`/`rmdir`/`opendir`/`readdir`/`fcntl`/`flock`/`mmap`; `FileSystemWatcher` via `kqueue` (or `FSEvents`).
- **Part 7 (Threads, Timers, Processes, Pipes, Sockets):** `pthread_create`, `pthread_mutex_t`, `pthread_cond_t`, `dispatch_semaphore` / `pthread` condvar semaphore (note: macOS does not support unnamed `sem_init` — use `pthread_mutex`+`pthread_cond` or `dispatch_semaphore_create`), `ThreadPool`, `Task`/`async`/`await`; `clock_gettime(CLOCK_MONOTONIC)` / `nanosleep` / `kqueue` timers; `posix_spawn` + `pipe` + `waitpid` + `kill` + `fcntl(F_SETFD, FD_CLOEXEC)` for `Process`; BSD sockets (`socket`, `bind`, `listen`, `accept`, `connect`, `send`, `recv`, `sendto`, `recvfrom`, `setsockopt`, `getsockopt`, `getaddrinfo`, `poll`/`kqueue`, `AF_UNIX`, `SO_NOSIGPIPE` / `SIG_IGN` on `SIGPIPE`).
- **Part 8 (ICU Globalization, Time Zones, Crypto, TLS):**
  - **Globalization:** Bind macOS's built-in `/usr/lib/libicucore.dylib` (`-licucore`). Note that Apple's `libicucore` exports unversioned C symbols (`ucol_open`, `ucol_strcoll`, etc.) without version suffixes, matching `Icu.cs` closely; verify each symbol against `MacOSX.sdk/usr/lib/libicucore.tbd` during Part 8.
  - **Time Zones:** Parse IANA TZif v2/v3 files directly from `/var/db/timezone/zoneinfo` (with local zone resolved from symlink `/etc/localtime`), sharing pure-C# TZif parsing logic usable on future Linux targets too.
  - **Crypto & RNG:** `arc4random_buf` / `CCRandomGenerateBytes` for `RandomNumberGenerator`; Apple `CommonCrypto` (`CC_SHA256`, `CC_SHA512`, `CCHmac`, `CCCryptor`, `CCKeyDerivationPBKDF`) for hashing, HMAC, AES, and PBKDF2; `Security.framework` (`SecKey*`) for RSA/ECDSA or matching TLS library.
  - **TLS (`SslStream`, `HttpClient`) & X.509:** Approved (2026-12-06, section 14 Q4): pair Apple `Security.framework` (X.509 certificate verification and Keychain trust) with OpenSSL 3 via memory BIOs (matching .NET on macOS, full TLS 1.2/1.3 over arbitrary `Stream`s, with OpenSSL's Apache-2.0 notice added to `THIRD-PARTY-NOTICES.md`).
  - **Windows-only APIs:** Registry, Windows ACLs, COM/OLE (`Ole32`), and Win32-specific APIs throw `PlatformNotSupportedException` on macOS, matching .NET 10 on macOS.

------

## 10. DWARF Debug Information and `.dSYM` Bundles (Part 9)

`NativeCompiler.LLVM\Debug.cs` already builds debug metadata via LLVM's `DIBuilder` (`LLVMDIBuilderCreateCompileUnit`, subprograms, files, lines, locals, parameters, globals). For `ObjectFormat.MachO`:

- Emit DWARF module flags (`Dwarf Version` = 4, `Debug Info Version` = 3) instead of CodeView (`CodeView` = 1) and omit Windows-only PDB flags.
- After `ld64.lld` writes the Mach-O executable or `.dylib`, invoke `Toolchain.Dsymutil` (`dsymutil.exe` on Windows, `dsymutil` on macOS) on the linked image while the temporary `.o` files are still on disk (Mach-O object debug maps reference the `.o` paths via `OSO` stab entries, so `dsymutil` must run **before** cleaning up temporary `.o` files!).
- Output `<binary>.dSYM` beside the binary; keep `-g` default at `-O0` and off at `-O2`, honoring `--no-debug` and `--debug-static-names`.
- Verify with `llvm-dwarfdump --verify` and `lldb` on the MacBook Pro, and wire symbolized file/line lookup into macOS fault reports.

------

## 11. Native Pascal (`npas`) Cross-Compilation and POSIX RTL Scope (Part 11)

### 11.1 Delphi Conditional Compilation Symbols

In `NativePascal.Parser` (Aster) and `NativePascal.Frontend`, predefined conditional symbols follow Delphi 13's macOS target conventions based on `FrontendOptions.Target`:

| Target Platform | Defined Preprocessor Symbols | Omitted Symbols |
|---|---|---|
| `win-x64` | `MSWINDOWS`, `WIN64`, `CPUX64`, `CPU64BITS`, `NATIVE_PASCAL` | `MACOS`, `MACOS64`, `POSIX`, `CPUARM64` |
| `macos-arm64` | `MACOS`, `MACOS64`, `POSIX`, `CPUARM64`, `CPU64BITS`, `NATIVE_PASCAL` | `MSWINDOWS`, `WIN64`, `CPUX64` |
| `macos-x64` | `MACOS`, `MACOS64`, `POSIX`, `CPUX64`, `CPU64BITS`, `NATIVE_PASCAL` | `MSWINDOWS`, `WIN64`, `CPUARM64` |

### 11.2 RTL Scope

`src\frontends\pascal\NativePascal.Helpers` currently holds 44 generated `Winapi.*` units plus 45 `System*` RTL units (including 4 `System.Win.*` units). On macOS:

- **Cross-platform (`{$IFDEF POSIX}` bindings):** `SysInit`, `System`, `System.SysUtils`, `System.IOUtils`, `System.Classes`, `System.SyncObjs`, `System.DateUtils`, `System.Diagnostics`, `System.Types`, `System.TimeSpan`, `System.Threading`, `System.IniFiles`, `System.Math`, `System.Hash`, `System.JSON`, `System.RegularExpressions`, `System.Rtti`, `System.TypInfo`, `System.Generics.Collections`, `System.Generics.Defaults`, `System.Variants`, `System.Zip`, `System.ZLib`, `System.NetEncoding`, `System.StrUtils`, `System.Character`, `System.AnsiStrings`, `System.WideStrUtils`, `System.Masks`, `System.MaskUtils`, `System.Contnrs`, `System.ConvUtils`, `System.StdConvs`, `System.Messaging`, `System.Actions`, `System.HelpIntfs`, `System.ImageList`, `System.UIConsts`, `System.UITypes`, `System.SysConst`, `System.RTLConsts`.
- **Windows-only (excluded from macOS `npas --build-rtl`):** All 44 `Winapi.*` units, `System.Win.ComObj`, `System.Win.Registry`, `System.Win.Taskbar`, `System.Win.TaskbarCore`, and VCL (`tools\VclCompile`).
- **Cross-language interoperability:** Pascal and C# `.nlib` and `.dylib` interoperability (`FrontendContract`, `ncp`) works on macOS via the same Mach-O `.dylib` and `.nlib` target-isolation mechanism (sections 2.3 and 8).

------

## 12. Native Self-Hosting on macOS and Packaging (Part 12)

Once Parts 1–11 pass on the MacBook Pro:

- **macOS LLVM 23.1.4 toolchain:** Fetch and verify the official macOS LLVM 23.1.4 binaries (`libLLVM.dylib`, `ld64.lld`, `llvm-lipo`, `dsymutil`, `llvm-objdump`) via `tools\fetch-toolchains.sh` (updating `THIRD-PARTY-NOTICES.md` if any macOS-specific notices differ).
- **Shared-platform native binaries:** Build `libNativeCore.dylib`, `libNativeCompiler.Platform.dylib`, thin `ncs`, and thin `npas` for `macos-arm64` and `macos-x64` (plus optional universal fat binaries), linking with `@loader_path` so the installed bin folder is relocatable.
- **Self-hosting verification:** Run `tests\SelfHost --stage2` (Stage 0/1/2 listing equality and Stage 2 vs. Stage 3 fixed point across `libNativeCore.dylib`, `libNativeCompiler.Platform.dylib`, and thin `ncs`, plus `.dSYM` bundles) and `tests\PascalNative` natively on the MacBook Pro for both `arm64` and `x86_64`.
- **Packaging:** Provide a macOS layout script producing a relocatable `.tar.gz`, a signed/installable `.pkg` installer, a `.dSYM` symbols archive, and a clean-machine smoke check; update `Documents\NCS-User-Manual.md`, `Documents\pascal\NPAS-User-Manual.md`, and `THIRD-PARTY-NOTICES.md`.

------

## 13. MacBook Pro Remote Execution and Sysroot Verification Harness (`tools\MacOs`)

Part 1 introduces `tools\MacOs` (a standalone .NET 10 console tool included in `DevTools.slnx`, keeping zero dependencies on `src\core` so Windows compiler builds are untouched) with three commands:

1. **`check-sdk [--sdk <path>] [--llvm <path>]`:**
   - Resolves `MacOSX.sdk` via `--sdk`, `NATIVE_COMPILER_MACOS_SDK`, or `<repo>\toolchains\MacOSX.sdk`.
   - Reads and validates `SDKSettings.json` (JSON `Version`, `SupportedTargets.macosx.ValidArchs` containing `arm64` and `x86_64`), checks required `.tbd` stubs (`usr/lib/libSystem.tbd`, `usr/lib/libicucore.tbd`, `System/Library/Frameworks/CoreFoundation.framework/CoreFoundation.tbd`, `System/Library/Frameworks/Security.framework/Security.tbd`) and verifies each `.tbd` mentions both `arm64` and `x86_64` targets.
   - Verifies the pinned LLVM 23.1.4 cross-tools (`ld64.lld.exe`, `llvm-lipo.exe`, `dsymutil.exe`, `llvm-objdump.exe`, `llvm-config.exe --targets-built` containing `AArch64` and `X86`).
   - Prints a concise machine-readable summary and returns `0` on success, `1` on missing/invalid items, `2` on invalid arguments.
2. **`run --host <ssh-target> --arch <arm64|x86_64|native> [--dylib <path> ...] [--timeout <sec>] <binary> [-- <args...>]`:**
   - Resolves the MacBook Pro SSH target via `--host` or `NATIVE_COMPILER_MACOS_HOST` (supporting `~/.ssh/config` aliases as well as `user@host`, optional `NATIVE_COMPILER_MACOS_PORT` / `--port`, and `NATIVE_COMPILER_MACOS_KEY` / `--identity`).
   - Uses OpenSSH `ssh.exe` and `scp.exe` in non-interactive batch mode (`-o BatchMode=yes -o ConnectTimeout=10`) to create a unique remote temporary directory under `/tmp/ncp-macos-<id>`, copy the binary and any sibling `.dylib` files, `chmod +x`, execute directly (for `arm64`/`native`) or via `arch -x86_64` (for `x86_64` on Apple Silicon with Rosetta 2), stream stdout/stderr, remove the remote temporary directory in a `finally` trap, and exit with the remote binary's exact exit code.
   - Supports `--dry-run` to validate arguments, verify local files, and print the exact SSH/SCP command plan without touching the network.
3. **`check-remote [--host <ssh-target>]` and `self-test`:**
   - `check-remote` probes the MacBook Pro over SSH (`uname -a`, `sw_vers`, `arch -x86_64 uname -m` to confirm Rosetta 2, `xcrun --sdk macosx --show-sdk-path`, `xcrun --sdk macosx --show-sdk-version`, `dotnet --version`).
   - `self-test` runs automated offline verification on Windows (no network or Apple SDK required): validates `SDKSettings.json` + `.tbd` parsing against synthetic valid and intentionally broken temporary SDK directories, verifies LLVM 23.1.4 cross-tool discovery (`AArch64`, `X86`, `ld64.lld`, `llvm-lipo`, `dsymutil`), verifies remote command construction and quoting (`arm64`, `x86_64`, `--dylib`, arguments with spaces), and verifies error exit codes on bad input.

------

## 14. Approved Decisions (2026-12-06)

All four design questions from Part 1 were answered and approved by the user on `2026-12-06`:

- **Q1 — Approved (2026-12-06):** Target platform selection uses `--platform <win-x64|macos-arm64|macos-x64|macos-universal>` plus `--macos-version <ver>` when a non-default deployment target is needed. No `--rid` or `--target-triple` flags are exposed. Existing `--target <exe|library|dll>` remains unchanged.
- **Q2 — Approved (2026-12-06):** Default minimum macOS deployment target is **macOS 13.0 (Ventura)** for both `arm64` and `x86_64`.
- **Q3 — Approved (2026-12-06):** `MacOSX.sdk` from the MacBook Pro is staged locally in git-ignored `toolchains\MacOSX.sdk` (or `NATIVE_COMPILER_MACOS_SDK`), and live MacBook Pro remote execution uses OpenSSH via `NATIVE_COMPILER_MACOS_HOST`.
- **Q4 — Approved (2026-12-06):** Part 8 TLS (`SslStream` / `HttpClient`) pairs Apple `Security.framework` (X.509 and Keychain trust) with OpenSSL 3 via memory BIOs, recording OpenSSL's Apache-2.0 notice in `THIRD-PARTY-NOTICES.md`.
