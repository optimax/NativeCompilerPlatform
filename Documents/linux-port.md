# Porting the Native Compiler Platform to Linux — Observations

**Status:** Notes and observations (2026-12-11), not an approved specification or scheduled task. Summarizes processor architectures, `--platform` naming, the role of the C library on Linux (`glibc` vs. `musl`), and how a future Linux port relates to the existing Windows and macOS architecture (`Contract.cs`, `Tool.cs`).

------

## 1. Processor Platforms Linux Runs On

Linux supports a wide range of CPU architectures, though in practice almost every modern deployment falls into two 64-bit targets:

- **Mainstream 64-bit (covers virtually all Linux desktops, servers, cloud VMs, and modern single-board computers):**
  - **`x64` (`x86_64` / `amd64`):** Intel and AMD 64-bit PCs, workstations, and servers.
  - **`arm64` (`aarch64`):** AWS Graviton, Ampere Altra/One, Raspberry Pi 3/4/5, ARM SBCs, and Apple Silicon Linux VMs / Asahi Linux.
- **Growing and secondary targets:**
  - **`riscv64`:** 64-bit RISC-V (emerging developer boards and server hardware).
  - **`arm` (`armv7` / `armhf`):** 32-bit ARM (older Raspberry Pi and embedded devices; would require a 32-bit Object ABI).
  - **`x86` (`i386` / `i686`):** legacy 32-bit x86 (dropped by most modern distributions; would require a 32-bit Object ABI).
- **Enterprise and niche architectures supported by the Linux kernel:** `ppc64le` (IBM Power), `s390x` (IBM Z mainframes), `loongarch64` (Loongson), `mips` / `mips64`, `sparc64`, plus legacy and embedded targets (`m68k`, `sh`, `xtensa`, `arc`, `hexagon`, `parisc`, `alpha`, `openrisc`, `csky`).

The pinned LLVM 23.1.4 toolchain (`toolchains\LLVM-23.1.4\bin\llvm-config.exe --targets-built`) already ships with `AArch64`, `ARM`, `X86`, `RISCV`, `BPF`, `WebAssembly`, and `NVPTX` enabled, plus `ld.lld.exe` for ELF linking. No extra cross-compiler download is needed for `linux-x64`, `linux-arm64`, or a future `linux-riscv64`.

------

## 2. Proposed `--platform` Naming

The compiler command line (`src\core\NativeCompiler.Platform\Tool.cs`, `src\core\NativeCompiler.FrontendContract\Contract.cs`) selects target OS and CPU via `--platform` (`win-x64`, `win-arm64`, `macos-arm64`, `macos-x64`, `macos-universal`), keeping `--target <exe|library|dll>` for output kind and keeping LLVM target triples internal. Linux fits the same naming cleanly:

| `--platform` | Internal LLVM Triple | Target Audience |
|---|---|---|
| `linux-x64` | `x86_64-unknown-linux-gnu` | Mainstream 64-bit x86 Linux (Ubuntu, Debian, Fedora, RHEL, Arch — glibc) |
| `linux-arm64` | `aarch64-unknown-linux-gnu` | Mainstream 64-bit ARM Linux (Graviton, Ampere, Raspberry Pi, VMs — glibc) |
| `linux-musl-x64` (optional, later) | `x86_64-unknown-linux-musl` | Alpine Linux / minimal containers and fully static single-file binaries |
| `linux-musl-arm64` (optional, later) | `aarch64-unknown-linux-musl` | Alpine Linux / minimal containers on 64-bit ARM |
| `linux-riscv64` (future) | `riscv64-unknown-linux-gnu` | 64-bit RISC-V Linux |

------

## 3. Why the C Library Matters on Linux

Each operating system exposes its system interface differently:

- **Windows:** No C runtime is needed at all. `kernel32.dll`, `ntdll.dll`, `ws2_32.dll`, and other Win32 DLLs *are* the OS ABI, so `ncs` and `npas` link directly against them with `/nodefaultlib`.
- **macOS:** Apple forbids direct raw kernel syscalls (syscall numbers are private and unstable). `libSystem.dylib` is the single official OS ABI present on every Mac, so there is no choice of C library to make.
- **Linux:** The Linux kernel *does* maintain a stable raw syscall ABI, so a trivial self-contained program can issue syscalls directly without `libc` (as Go does when `cgo` is disabled). However, a full native compiler and runtime still depend on services the Linux kernel does not provide on its own:
  1. **Dynamic loading (`dlopen`/`dlsym`) and shared `.so` libraries:** Shared-platform binaries (`libNativeCore.so`, `libNativeCompiler.Platform.so`), user `.so` libraries, `NativeLibrary.Load`, and system libraries (`libLLVM.so`, `libicu`, OpenSSL, SQLite) all depend on the dynamic loader, which is part of the C library (`ld-linux-*.so` for glibc, `ld-musl-*.so` for musl).
  2. **POSIX threads and thread-local storage (`pthread_*`):** Thread creation, thread stack setup, synchronization primitives, and dynamic-linker TLS initialization are managed by `libc`.
  3. **Hostname and DNS resolution (`getaddrinfo`):** Resolving names through `/etc/nsswitch.conf`, `/etc/hosts`, DNS, mDNS, and NSS plugins lives in `libc`, not the kernel.
  4. **Unwinding and C library interop:** External native libraries installed on the host (especially `libLLVM.so`, ICU, OpenSSL, database drivers) are compiled against the distribution's C library; mixing two C libraries in a single process is unsupported.

------

## 4. `glibc` vs. `musl`

Linux distributions split into two major C library ecosystems that are **not ABI-compatible**:

- **Different dynamic loaders:** `ld-linux-x86-64.so.2` / `ld-linux-aarch64.so.1` for glibc versus `ld-musl-x86_64.so.1` / `ld-musl-aarch64.so.1` for musl.
- **Different binary ABIs:** C struct layouts and sizes (`struct stat`, `pthread_mutex_t`, `pthread_rwlock_t`, `sigaction`, `addrinfo`), errno accessor symbols (`__errno_location`), and symbol versioning differ between the two.
- **Practical impact:** A dynamically linked glibc executable will not run on a musl system (such as Alpine Linux) without a compatibility layer, and vice versa.
- **glibc symbol versioning:** Even within glibc, symbols carry version tags (such as `GLIBC_2.28` or `GLIBC_2.34`). A binary linked against a very recent glibc on a rolling distro will fail to start on an older Ubuntu LTS or RHEL server unless cross-linked against an older baseline glibc sysroot (for example glibc 2.28 or 2.31, matching Debian 10/11 and RHEL 8/9).
- **Recommended priority:** Target **glibc** (`linux-x64`, `linux-arm64`) first because it covers mainstream desktops, servers, cloud VMs, and standard `libLLVM.so` / ICU / OpenSSL packages. Treat **musl** (`linux-musl-x64`, `linux-musl-arm64`) as a later opt-in target for Alpine containers or fully static single-file binaries that do not need to `dlopen` glibc shared libraries.

------

## 5. Carryover From macOS vs. Linux-Specific Work

Because the macOS port already established `CallingAbi.SysVAmd64`, `CallingAbi.Aapcs64`, `TargetExceptionModel.ItaniumDwarf`, DWARF debug metadata, and POSIX layers in the kernel, `NativeCore`, and Native Pascal RTL, a Linux port reuses most of the compiler and runtime architecture:

| Area | Reused From macOS | Linux-Specific Addition |
|---|---|---|
| CPU ABIs & codegen | `SysVAmd64`, `Aapcs64`, `Kernel\X64.cs`, `Kernel\Arm64.cs`, `PreserveNone` | Standard AAPCS64 variadic args (no Apple Darwin stack-only varargs divergence); 4 KB default pages (64 KB-compatible region rounding already safe) |
| Exceptions & debug | Itanium/DWARF `landingpad`/`resume`, `__nc_eh_personality`, DWARF metadata | Standard ELF `.eh_frame` + `libgcc_s`/`libunwind`; embedded DWARF (no `.dSYM` / `dsymutil` step required; optional split debug info) |
| Object format & linking | `TargetDescription` + `--platform` plumbing | `TargetOs.Linux`, `ObjectFormat.Elf`, `ld.lld` (`--rpath='$ORIGIN'`, `--version-script` for `.so` exports, `DT_SONAME`, no code signing, no universal `lipo`) |
| Runtime kernel (`Kernel\Posix.cs`) | `calloc`/`realloc`/`free`, `mmap`/`mprotect`/`munmap`, `pthread_*`, `sigaction`, `write`/`_exit`, `backtrace`/`dladdr` | `pthread_getattr_np` + `pthread_attr_getstack` for stack limits; `gettid` / `SYS_gettid`; `/proc/self/exe` instead of `_NSGetExecutablePath`; `/proc/self/statm` for committed memory; `clock_gettime(CLOCK_MONOTONIC)` |
| `NativeCore` OS PAL | POSIX files, directories, console, pipes, `posix_spawn`, BSD sockets, IANA TZif (`/usr/share/zoneinfo`), OpenSSL TLS | `epoll` / `inotify` in place of `kqueue`; `libicuuc`/`libicui18n` (versioned symbols resolved dynamically, as .NET does) instead of `libicucore`; `getrandom` + OpenSSL `libcrypto` instead of `arc4random_buf` / `CommonCrypto`; Linux `struct stat` / `sockaddr` / `termios` layouts |
| Cross-compilation sysroot | Local git-ignored sysroot under `toolchains\` | Minimal baseline glibc sysroot (`.so` stubs + `crt1.o`/`crti.o`/`crtn.o` or linker script) for `linux-x64` and `linux-arm64` |
| Native Pascal RTL | Existing `{$IFDEF POSIX}` RTL units | Define `LINUX` and `POSIX` (omitting `MACOS`/`MACOS64`/`MSWINDOWS`/`WIN64`) and adjust Darwin-only POSIX struct/constant differences |
