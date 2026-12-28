# Linux Target Architecture v1

**Status:** Implemented (2026-12-17) — all 10 parts implemented and verified (`linux-x64` natively in WSL2 `Ubuntu-24.04`, `linux-arm64` under `qemu-aarch64`, native Linux self-hosting Stage 2 == Stage 3 byte-for-byte, and `.tar.gz`, `-symbols.tar.gz`, `.deb`, and `.rpm` packages). User approved Q1(a) `linux-x64` + `linux-arm64` targeting glibc >= 2.31 (deferring `musl`), Q2(b) local WSL2 Ubuntu on ATLAS (plus `qemu-user` for `linux-arm64`), Q3(a) minimal git-ignored sysroot in `toolchains\linux-sysroot-<arch>`, and Q4(a) relocatable `.tar.gz` first then (b) `.deb`/`.rpm` system packages.

**Related documents:** [DevTools Project Goals](../DevTools-Project-Goals.md), [Porting Observations](../linux-port.md), [macOS Target Architecture v1](macos-target-v1-draft.md), [Target Portability Note](target-portability-note.md), [Object ABI v1](object-abi-v1-draft.md), [Native Debug Info v1](native-debug-info-v1-draft.md).

------

## 0. In Short

- **Most of the multi-target foundation is already built.** The macOS and Windows ARM64 ports already established `TargetDescription` (`src\core\NativeCompiler.FrontendContract\Contract.cs`), `--platform` CLI plumbing (`src\core\NativeCompiler.Platform\Tool.cs`), `CallingAbi.SysVAmd64` and `CallingAbi.Aapcs64`, `TargetExceptionModel.ItaniumDwarf` (`Kernel\ItaniumEh.cs`), `Kernel\X64.cs` and `Kernel\Arm64.cs`, `Kernel\Posix.cs`, DWARF emission (`Debug.cs`), POSIX `NativeCore` PAL files, and `{$IFDEF POSIX}` Pascal RTL units.
- **LLVM 23.1.4 already ships ELF cross-tools on Windows.** `toolchains\LLVM-23.1.4\bin` already includes `ld.lld.exe`, `llvm-objcopy.exe`, `llvm-strip.exe`, `llvm-readelf.exe`, `llvm-objdump.exe`, `llvm-dwarfdump.exe`, and `llvm-symbolizer.exe`, with both `X86` and `AArch64` targets compiled in.
- **HNIR and Object ABI v9 stay 64-bit little-endian neutral.** Both `x86_64-unknown-linux-gnu` and `aarch64-unknown-linux-gnu` are 64-bit little-endian targets with 8-byte pointers, so the object header, class descriptor, interface map, and counted-object layout carry over unchanged. `.nlib` manifests tag `Target` (`linux-x64`, `linux-arm64`) so libraries from different OSes/architectures cannot be mixed silently.
- **Zero Windows and macOS regressions.** Every Windows (`win-x64`, `win-arm64`) and macOS (`macos-arm64`, `macos-x64`, `macos-universal`) code path stays untouched behind `TargetOs.Linux` / `ObjectFormat.Elf`.

------

## 1. Phased Implementation Roadmap

Each part lands independently on `main` with Windows checks green and, from Part 2 onward, live Linux verification on the chosen Linux test host/environment (Section 10 Q2):

| Part | Title | Primary Components | Verification Gate |
|---|---|---|---|
| Part 1 | Target Plumbing, `TargetOs.Linux`, `ObjectFormat.Elf`, and Minimal `ld.lld` Linking | `NativeCompiler.FrontendContract`, `NativeCompiler.Platform`, `NativeCompiler.Modules`, `NativeCompiler.LLVM`, `NativeCompiler.Linker`, `tools\Linux` | Minimal Native C# program (exit code, `write(1, ...)`, structs by value, standard AAPCS64 varargs) cross-compiled on Windows and run on Linux (`linux-x64` / `linux-arm64`) |
| Part 2 | Linux POSIX Kernel (Heap, Regions, Locks, Threads, TLS, Signals, Fault Reports) | `NativeCompiler.LLVM\Kernel\Posix.cs`, `Kernel\Linux.cs`, `Kernel\Regions.cs` | `tests\RuntimeOwnership`, regions, multi-threaded contention, and fault reports with `/proc/self/exe` + backtraces pass on Linux with zero `--trace` leaks |
| Part 3 | Itanium / DWARF Exception Handling on ELF (`.eh_frame`) | `NativeCompiler.LLVM\Lowering\Lowering.Exceptions.cs`, `Kernel\ItaniumEh.cs` | `tests\Exceptions` and lifetime-on-unwind checks pass at `-O0` and `-O2` on Linux |
| Part 4 | Shared Objects (`.so`), `$ORIGIN` Rpath, Symbol Exports, and Shared Core | `Images.cs`, `Sections.cs`, `Linker.cs`, `LinkStamps.cs`, `Driver.cs` | `libNativeCore.so`, user `.so` libraries (`--target library`, `--target dll`), cross-`.so` exceptions/regions, and `NativeLibrary.Load` pass on Linux |
| Part 5 | `NativeCore` Linux PAL Part 1 — Console, Environment, Paths, Files, `inotify` | `runtime\NativeCore` (`*.Unix.cs` / `*.Linux.cs` split from macOS-only Darwin structs) | Console, environment, path, file, directory, and watcher `tests\NativeExecution` pass against .NET on Linux |
| Part 6 | `NativeCore` Linux PAL Part 2 — Threads, Timers, `epoll`, Processes, Pipes, Sockets | `runtime\NativeCore` (`pthread`, `epoll`, `posix_spawn`, BSD/Linux sockets) | Threading, async, timers, processes, pipes, and sockets `tests\NativeExecution` pass on Linux |
| Part 7 | `NativeCore` Linux PAL Part 3 — Dynamic ICU, TZif, `getrandom`, OpenSSL 3 TLS | `runtime\NativeCore` (`libicuuc`/`libicui18n`, `/usr/share/zoneinfo`, `libcrypto`/`libssl`) | Globalization, time zones, crypto, TLS, HTTP, and `PlatformNotSupportedException` checks pass on Linux |
| Part 8 | Embedded & Split DWARF Debug Information | `NativeCompiler.LLVM\Debug.cs`, `Linker.cs`, `Kernel\Linux.cs` | `-O0` and `-O2 -g` ELF binaries verified with `llvm-dwarfdump` and `gdb`/`lldb`; split `.debug` symbols and fault stack traces show file + line |
| Part 9 | Native Pascal (`npas`) Cross-Compilation and Linux POSIX RTL | `NativePascal.Parser`, `NativePascal.Frontend`, `NativePascal.Helpers` | `npas --build-rtl --platform linux-*`, cross-compiled executables/`.so`s, non-Windows `PascalExecution`, and `FrontendContract` pass on Linux |
| Part 10 | Self-Hosting on Linux (`tests\SelfHost`, `tests\PascalNative`), Packaging, and Docs | `tools\fetch-toolchains.sh`, `tests\SelfHost\layout-linux.sh`, user manuals, `THIRD-PARTY-NOTICES.md` | Native `ncs` Stage 2 fixed point, native `npas`, `ncp`, and clean-machine Linux package verification pass |

------

## 2. Target Triples, Platforms, and `TargetDescription`

### 2.1 Supported Targets

| Platform (`--platform`) | LLVM Target Triple | CPU Baseline | OS / Object Format | Linker | Exception Model | Debug Format |
|---|---|---|---|---|---|---|
| `linux-x64` | `x86_64-unknown-linux-gnu` | `x86-64` | Linux / ELF | `ld.lld` | Itanium / DWARF (`.eh_frame`) | DWARF (embedded; optional split `.debug`) |
| `linux-arm64` | `aarch64-unknown-linux-gnu` | `generic` | Linux / ELF | `ld.lld` | Itanium / DWARF (`.eh_frame`) | DWARF (embedded; optional split `.debug`) |

Optional later targets (`linux-musl-x64`, `linux-musl-arm64`, `linux-riscv64`) follow the same `TargetDescription` record without breaking CLI flags or existing `.nlib` manifests (see Section 10 Q1).

### 2.2 `TargetDescription` Additions (`Contract.cs`)

Extend `TargetOs` and `ObjectFormat` cleanly:

```csharp
public enum TargetOs { Windows, MacOs, Linux }
public enum ObjectFormat { Coff, MachO, Elf }
```

Add `TargetDescription.LinuxX64` and `TargetDescription.LinuxArm64`, extend `TargetDescription.HostDefault` to detect `OperatingSystem.IsLinux()`, and extend `TargetDescription.ParsePlatform` to accept `linux-x64` and `linux-arm64`.

### 2.3 CLI Options and Output Naming

- `--platform <linux-x64|linux-arm64>` selects the Linux target.
- `--linux-sysroot <folder>` (or env var `NATIVE_COMPILER_LINUX_SYSROOT`, falling back to `toolchains\linux-sysroot-<arch>`) locates the cross-linking sysroot when cross-compiling from Windows or macOS; on a native Linux host, standard system library directories (`/usr/lib/...`, `/lib/...`) are discovered automatically when no sysroot override is given.
- Windows-only flags (`--subsystem`, `--win32res`, `--win32-manifest`) and macOS-only flags (`--macos-version`, `--macos-sdk`) are rejected with exit code 2 when targeting Linux.
- Output naming when `-o` is omitted:
  - `--target exe` (default): `<name>` (no extension, mode `0755` on POSIX).
  - `--target library`: `lib<name>.so` + `<name>.nlib` + `<name>.exports`.
  - `--target dll`: `lib<name>.so`.
  - Debug symbols (`-g`, default at `-O0`): embedded DWARF in the ELF binary; packaging scripts extract separate `.debug` files via `llvm-objcopy --only-keep-debug` / `--add-gnu-debuglink` for `-symbols.tar.gz`.

### 2.4 C Library Baseline (`glibc` vs. `musl`)

As analyzed in `Documents\linux-port.md`, dynamic loading (`dlopen`/`dlsym`), shared-platform libraries (`libNativeCore.so`, `libNativeCompiler.Platform.so`), `libLLVM.so`, `pthread_*`, NSS DNS resolution (`getaddrinfo`), ICU, and OpenSSL all depend on the host C library. Targeting **glibc** (recommended minimum baseline **glibc 2.31**, compatible with Ubuntu 20.04+, Debian 11+, RHEL 9+, Fedora, Arch, and modern cloud VMs) provides full compatibility with desktop/server distros and system `libLLVM.so` / OpenSSL / ICU packages.

### 2.5 ABI Differences vs. macOS

- **x86_64:** Standard System V AMD64 ABI (`CallingAbi.SysVAmd64`) — identical register classification to `macos-x64`, **no** leading underscore on ELF symbol names (`exit`, `write`, `main` rather than `_exit`, `_write`, `_main`).
- **aarch64:** Standard AAPCS64 (`CallingAbi.Aapcs64`) — unlike Apple Darwin, variadic arguments follow standard AAPCS64 (passed in `x0`–`x7`/`v0`–`v7` before spilling to stack), handled automatically by LLVM when the target triple is `aarch64-unknown-linux-gnu`. No leading underscore on ELF symbol names; default page size is 4 KB (64 KB-aligned region allocations work on both 4 KB and 64 KB Linux kernels).

------

## 3. ELF Object Format and `ld.lld` Linking (`NativeCompiler.Linker`)

### 3.1 Executables

`Linker.Link` dispatches `ObjectFormat.Elf` to `ld.lld` (bundled in `toolchains\LLVM-23.1.4\bin\ld.lld.exe` on Windows and `bin/ld.lld` on Linux):

- Link as PIE (`-pie --eh-frame-hdr --build-id=sha1 --gc-sections`), matching modern hardened Linux defaults (`RELRO` via `-z relro -z now`).
- Set the dynamic linker explicitly by architecture: `--dynamic-linker=/lib64/ld-linux-x86-64.so.2` (`linux-x64`) or `--dynamic-linker=/lib/ld-linux-aarch64.so.1` (`linux-arm64`).
- Pass `-rpath '$ORIGIN'` (`--enable-new-dtags` or `--disable-new-dtags` consistently so transitive shared-platform dependencies resolve beside executables).
- Link minimal startup CRT objects (`Scrt1.o`, `crti.o`, `crtn.o` from the sysroot) so `glibc`'s `__libc_start_main` initializes `libc`, TLS, and `atexit` before calling `main(int argc, char **argv, char **envp)`, and link `-lc -lm -lpthread -ldl` (plus `-lgcc_s` for `_Unwind_*`). Note: on glibc >= 2.34, `libpthread` and `libdl` are folded into `libc.so.6`, while stub `.so`/`.a` files keep `-lpthread -ldl` compatible with glibc 2.31+.
- No code signing step (unlike macOS `arm64`) and no `lipo` step.

### 3.2 Shared Objects (`--target library` and `--target dll`)

- Link with `-shared -soname lib<name>.so -rpath '$ORIGIN' --eh-frame-hdr --gc-sections`.
- Emit an ELF `--version-script` listing exact exported symbols from `<name>.exports` (mirroring Windows `.def` and macOS `-exported_symbols_list`) with `local: *;` so internal symbols stay hidden and do not interpose across `.so` boundaries.
- Emit `.init_array` / `.fini_array` entries (or `__attribute__((constructor))` / `__attribute__((destructor))` via LLVM `llvm.global_ctors` / `llvm.global_dtors`) for library initialization and shutdown (`__nc_library_start` / `__nc_library_stop`).
- `LinkStamps.cs`: ELF builds carry deterministic `--build-id` or section layout (no PE `TimeDateStamp` to mask when comparing Stage 2 vs. Stage 3 binaries).

------

## 4. Runtime Kernel (`Kernel\Posix.cs` and `Kernel\Linux.cs`)

`Kernel\Posix.cs` currently mixes portable POSIX calls (`calloc`, `realloc`, `free`, `mmap`, `mprotect`, `munmap`, `nanosleep`, `clock_gettime`, `sysconf`, `pthread_self`, `pthread_key_create`, `pthread_setspecific`, `sigaction`, `sigaltstack`, `backtrace`, `dladdr`, `write`, `_exit`, `__cxa_atexit`, `_Unwind_*`) with Darwin-specific constants and APIs (`os_unfair_lock_*`, `pthread_threadid_np`, `pthread_get_stackaddr_np`, `task_info`, `_NSGetExecutablePath`, Darwin `MAP_ANON = 0x1000`, Darwin `CLOCK_MONOTONIC = 6`, Darwin `ucontext_t`).

Refactor cleanly into shared POSIX logic plus small OS-specific helpers (`TargetOs.MacOs` vs. `TargetOs.Linux`):

| Logical Operation | macOS (Darwin) | Linux (`glibc`) |
|---|---|---|
| `MAP_PRIVATE \| MAP_ANONYMOUS` | `0x1002` | `0x0022` (`MAP_PRIVATE = 0x02`, `MAP_ANONYMOUS = 0x20`) |
| `CLOCK_MONOTONIC` | `6` | `1` |
| `_SC_NPROCESSORS_ONLN` | `58` | `84` |
| Kernel mutex / fast lock | `os_unfair_lock_lock` / `_unlock` (4 bytes) | `pthread_mutex_lock` / `_unlock` (40 bytes x64 / 48 bytes arm64, zero-init valid for `PTHREAD_MUTEX_DEFAULT`) or lightweight atomic spin + `SYS_futex` |
| Thread ID (`GetCurrentThreadId`) | `pthread_threadid_np` | `gettid()` (glibc 2.30+) or `syscall(SYS_gettid)` (`186` x64 / `178` arm64) |
| Thread stack bounds | `pthread_get_stackaddr_np` / `_stacksize_np` | `pthread_getattr_np(pthread_self(), &attr)` + `pthread_attr_getstack(&attr, &addr, &size)` + `pthread_attr_destroy(&attr)` |
| Executable path (`ModulePath`) | `_NSGetExecutablePath` | `readlink("/proc/self/exe", buf, size)` |
| Committed / resident memory | `task_info(MACH_TASK_BASIC_INFO)` | Read `/proc/self/statm` (resident pages * `sysconf(_SC_PAGESIZE)`) |
| Signal numbers & `sigaction` flags | `SIGILL=4`, `SIGFPE=8`, `SIGBUS=10`, `SIGSEGV=11`; `SA_ONSTACK=0x1`, `SA_RESETHAND=0x4`, `SA_SIGINFO=0x40` | `SIGILL=4`, `SIGBUS=7`, `SIGFPE=8`, `SIGSEGV=11`; `SA_SIGINFO=0x4`, `SA_ONSTACK=0x08000000`, `SA_RESETHAND=0x80000000` (with Linux 152-byte `struct sigaction` layout) |
| Fault PC extraction from `ucontext_t` | Darwin `mcontext64` (`__rip` / `__pc`) | Linux `ucontext_t`: `uc_mcontext.gregs[REG_RIP]` (offset 168 on x86_64) / `uc_mcontext.pc` (offset 440 on aarch64) |
| Exception unwinding (`ItaniumEh.cs`) | `libSystem` / `libunwind` (`_Unwind_*`) | `libgcc_s.so.1` (`_Unwind_*`) over ELF `.eh_frame`; identical LSDA and `__nc_eh_personality` logic |
| Process exit & `atexit` | `__cxa_atexit` / `_exit` | `__cxa_atexit` / `_exit` (ELF `__dso_handle`) |

------

## 5. `runtime\NativeCore` and Native Pascal RTL

### 5.1 Native C# Predefined Symbols and `NativeCore` PAL

- **Predefined symbols (`CSharpFrontend`):** When targeting Linux, define `LINUX`, `UNIX`, `POSIX`, and `X64` or `ARM64` (never `WINDOWS`, `MACOS`), matching `OperatingSystem.IsLinux()` = `true`, `IsWindows()` = `false`, `IsMacOS()` = `false`.
- **Shared Unix PAL extraction:** Files currently guarding with `#if MACOS` (`ConsolePal.MacOs.cs`, `EnvironmentMembers.MacOs.cs`, `TimeZoneInfo.MacOs.cs`, `FileHandles.cs`, `FileSystem.cs`, `Directories.cs`, `Threads.cs`, `Pool.cs`, `Ws2_32.cs`) split cleanly into shared `#if UNIX` code and small OS-specific struct/constant definitions (`#if MACOS` vs. `#if LINUX`):
  - **Filesystem & metadata:** Linux `struct stat` (144 bytes on x86_64, 128 bytes on aarch64 — different field ordering than Darwin's 144-byte `stat64`), `stat`/`lstat`/`fstat` (non-`$INODE64` names), `readdir` (`d_name` at offset 19, no `d_namlen`), `O_CLOEXEC`/`O_NONBLOCK` Linux values, and `inotify` for `FileSystemWatcher`.
  - **Networking & polling:** Linux `sockaddr_in` / `sockaddr_in6` (2-byte `sa_family` without Darwin's `sa_len` byte), `errno` via `__errno_location()` (instead of `__error()`), Linux `SOL_SOCKET`/`SO_*`/`MSG_*`/`EAGAIN`/`EINPROGRESS` values, and `epoll` (`epoll_create1`, `epoll_ctl`, `epoll_wait`) in place of `kqueue`.
  - **Globalization (ICU):** Unlike macOS's single unversioned `libicucore.dylib`, Linux distros ship versioned SONAMEs (`libicuuc.so.74`, `libicuuc.so.72`, `libicuuc.so.70`, etc.) with version-suffixed C symbols (`u_tolower_74`). Following .NET's `System.Globalization.Native` pattern, probe `libicuuc.so.<ver>` / `libicui18n.so.<ver>` at startup via `dlopen` (or unversioned `libicuuc.so` fallback), determine the active suffix, and resolve ICU entry points dynamically via `dlsym`.
  - **Time zones:** Existing IANA TZif parser (`TimeZoneInfo.MacOs.cs` -> `TimeZoneInfo.Unix.cs`) works directly against Linux `/usr/share/zoneinfo` and `/etc/localtime`.
  - **Cryptography & TLS:** `getrandom` (fallback `/dev/urandom`) for CSPRNG; dynamically load OpenSSL 3 (`libcrypto.so.3` / `libssl.so.3`, fallback `1.1`) via `dlopen`/`dlsym` for SHA/AES/HMAC/RSA/ECDSA and `SslStream` / `HttpClient` TLS, using the system CA bundle (`/etc/ssl/certs/ca-certificates.crt`, `/etc/pki/tls/certs/ca-bundle.crt`, or `SSL_CERT_FILE`).
  - **Process & pipes:** `posix_spawn` + `waitpid` + `pipe2(O_CLOEXEC)`, `environ` global pointer.
  - **Library naming (`NativeLibrary`):** Resolve `.so` libraries with `lib<name>.so` probing via `dlopen` (`RTLD_LAZY | RTLD_LOCAL`).

### 5.2 Native Pascal (`npas`) and POSIX RTL

- **Predefined symbols (`Preprocessor.cs` & `PascalFrontend.cs`):**
  - `linux-x64`: `LINUX`, `LINUX64`, `POSIX`, `POSIX64`, `UNIX`, `CPUX64`, `CPU64BITS`, `UNICODE`, `CONDITIONALEXPRESSIONS`, `DCC`, `VER370`, `NATIVEPASCAL` (matching Delphi 13 Linux64 defines plus `UNIX`/`NATIVEPASCAL`).
  - `linux-arm64`: `LINUX`, `LINUX64`, `POSIX`, `POSIX64`, `UNIX`, `CPUARM64`, `CPU64BITS`, `UNICODE`, `CONDITIONALEXPRESSIONS`, `DCC`, `VER370`, `NATIVEPASCAL`.
- **RTL prebuilt `.nlib` folders:** `rtl\linux-x64\` and `rtl\linux-arm64\` beside `npas` (matching `rtl\win-arm64\`, `rtl\macos-arm64\`, and `rtl\macos-x64\`), excluding Windows-only units (`Winapi.*`, `System.Win.*`) in `PascalFrontend.RuntimeLibraryOrder`.
- **RTL units (`NativePascal.Helpers\Units\`):** Audit existing `{$IFDEF POSIX}` / `{$IFDEF MACOS}` conditionals across `System.pas`, `System.SysUtils.pas`, `System.Classes.pas`, `System.IOUtils.pas`, `System.SyncObjs.pas`, `System.Threading.pas`, and `System.DateUtils.pas` so Linux uses `libc.so.6` (`external 'libc.so.6'`), Linux `stat`/`errno` (`__errno_location`), and Linux `dlopen` (`libdl.so.2` / `libc.so.6`) cleanly.

------

## 6. Toolchains and Cross-Compilation Sysroots (`tools\fetch-toolchains.sh`)

- **Windows cross-compilation host:** Uses the already-pinned `toolchains\LLVM-23.1.4` (`ld.lld.exe`, `llvm-objcopy.exe`, `llvm-dwarfdump.exe`). Adds git-ignored `toolchains\linux-sysroot-x64\` and `toolchains\linux-sysroot-arm64\` containing only the minimal baseline glibc CRT objects (`Scrt1.o`, `crti.o`, `crtn.o`) and shared library stubs (`libc.so.6`, `libm.so.6`, `libpthread.so.0`, `libdl.so.2`, `libgcc_s.so.1`) needed by `ld.lld` (see Section 10 Q3).
- **Native Linux host (Part 10):** Extend `tools\fetch-toolchains.sh` to download, SHA-256 verify, and unpack official LLVM 23.1.4 Linux release archives (`LLVM-23.1.4-Linux-X64.tar.xz` and `LLVM-23.1.4-Linux-ARM64.tar.xz`), building/linking `libLLVM.so` (if needed) just as the macOS path prepares `libLLVM.dylib`.

------

## 7. Self-Hosting and Distribution Packaging

- **Shared-platform layout on Linux:** Thin native `bin/ncs`, `bin/npas`, and `bin/ncp` executables sharing `bin/libNativeCore.so` and `bin/libNativeCompiler.Platform.so` (with only `libNativeCompiler.Platform.so` importing `libLLVM.so`), plus `bin/ld.lld`, `bin/runtime-pack/`, `bin/rtl/`, `bin/CoreMath.nlib`, `bin/NativeCore.nlib`, `License.txt`, and `THIRD-PARTY-NOTICES.md`.
- **Self-hosting gates (`tests\SelfHost`, `tests\PascalNative`):** Stage 1 builds `libNativeCore.so`, `libNativeCompiler.Platform.so`, `ncs`, `npas`, and `ncp` targeting `linux-x64` / `linux-arm64`; Stage 2 rebuilds `ncs` natively on Linux and compares Stage 2 == Stage 3 binaries byte-for-byte.
- **Packaging (`tests\SelfHost\layout-linux.sh`):** Produces `installers\ncp-dist-linux-<arch>.tar.gz` and `installers\ncp-dist-linux-<arch>-symbols.tar.gz` (plus optional `.deb`/`.rpm` if chosen in Section 10 Q4), with a clean-machine `check.sh` smoke test (`ncs`, `npas`, `ncp`, `--trace`, shared `.so`, cross-language `Across`) and publication to `C:\Programs\Optimax\Installers\NativeCompiler`.

------

## 8. Licensing and Third-Party Notices

- No GPL/LGPL source or proprietary binaries are committed to git.
- Linked Linux system libraries (`glibc`, `libgcc_s`, `libicu`, `OpenSSL`) are dynamically linked system dependencies present on the target Linux machine, never statically bundled into user binaries.
- `THIRD-PARTY-NOTICES.md` is updated in Part 10 to record the pinned Linux LLVM 23.1.4 release archives and any runtime notices shipped in the Linux distribution packages.

------

## 9. Testing and Verification Plan

1. **`tools\Linux`:** Sysroot validator + Linux remote/WSL execution harness (mirroring `tools\MacOs`).
2. **Backend & Runtime:** `tests\RuntimeOwnership`, `tests\Exceptions`, `tests\IRVerifier`, `tests\Modules`, `tests\PlatformDrivers` (adding `linux-x64` and `linux-arm64` CLI/target checks).
3. **Full Suites on Linux:** `tests\NativeExecution` (joined and `--shared-core`, `-O0`, `-O2`, `--trace`), `tests\PascalExecution` (non-Windows corpus + RTL `.nlib`s), and `tests\FrontendContract` (cross-language C#/Pascal `.nlib` and `.so`).
4. **Self-Hosting & Clean Machine:** `tests\SelfHost --stage2`, `tests\PascalNative`, and `check.sh` on a clean Linux environment with no `.NET` SDK or Delphi installed.

------

## 10. Approved Decisions (2026-12-17)

1. **Q1 — Target architectures & C library in v1 (Approved: (a)):** `linux-x64` (`x86_64-unknown-linux-gnu`) and `linux-arm64` (`aarch64-unknown-linux-gnu`) targeting **glibc** (minimum baseline glibc 2.31), deferring `musl` (`linux-musl-*`) to a later task.
2. **Q2 — Linux test & verification environment (Approved: (b)):** Local **WSL2** Ubuntu distribution on ATLAS (`Ubuntu-24.04`) for native `linux-x64` execution, plus `qemu-aarch64` (`qemu-user`) inside WSL2 for `linux-arm64` execution.
3. **Q3 — Cross-compilation sysroot on Windows (Approved: (a)):** Minimal git-ignored local sysroot under `toolchains\linux-sysroot-<arch>\` (`--linux-sysroot` / `NATIVE_COMPILER_LINUX_SYSROOT`), populated via `tools\fetch-toolchains.sh` or synced from WSL2.
4. **Q4 — Linux distribution packages (Approved: (a) first, then (b)):** Relocatable portable `.tar.gz` (`ncp-dist-linux-<arch>.tar.gz` + `-symbols.tar.gz`) using `$ORIGIN` rpath first, followed by `.deb` and `.rpm` system packages.
