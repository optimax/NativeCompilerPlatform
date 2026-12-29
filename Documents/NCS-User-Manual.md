# ncs User Manual

`ncs` is the Native C# compiler. It compiles C# 14 source files into standalone native executables and dynamic libraries for Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`) that run with no .NET runtime, no CLR, no garbage collector, no JIT, and no external Windows C runtime.

Part of the Native Compiler Platform (NCP), `ncs` pairs a Roslyn-based C# frontend with an LLVM 23.1.4 backend, linking PE/COFF images with `lld-link` on Windows, Mach-O images with `ld64.lld` (and `llvm-lipo` for universal binaries) on macOS, and ELF PIE executables and `.so` shared objects with `ld.lld` on Linux.

This manual covers how to install and configure `ncs`, run it from the command line, use its options and response files, build console apps, Windows GUI apps, native libraries, DLLs/dylibs/`.so`s, and cross-platform binaries, diagnose failures, and troubleshoot common issues. It describes `ncs` as of **2026-12-25** (HNIR format 44, `.nlib` 7.0, ABI 9, LLVM 23.1.4).

For language rules and how Native C# differs from .NET C#, see the [Native C# Language Reference](Native-CSharp-Language-Reference.md). For a guided walkthrough of your first project, see [Getting Started with Native C#](Native-CSharp-Getting-Started.md). Native Windows desktop GUI libraries (`Native.UI.Windows`, `FormDesigner`, and `NuiformGen`) live in the separate upcoming `Native.UI` companion repository.

## Contents

1. [Overview](#1-overview)
2. [Quick start and common recipes](#2-quick-start-and-common-recipes)
3. [Setting up and installing](#3-setting-up-and-installing)
4. [The command line](#4-the-command-line)
5. [Inputs](#5-inputs)
6. [Outputs](#6-outputs)
7. [The build pipeline and `--timings`](#7-the-build-pipeline-and---timings)
8. [The native core and `CoreMath`](#8-the-native-core-and-coremath)
9. [Diagnostics and exit codes](#9-diagnostics-and-exit-codes)
10. [The produced executable](#10-the-produced-executable)
11. [Stage 1: the native `ncs` compiler](#11-stage-1-the-native-ncs-compiler)
12. [Performance notes](#12-performance-notes)
13. [Troubleshooting](#13-troubleshooting)
14. [Environment variables at a glance](#14-environment-variables-at-a-glance)
15. [Known limitations](#15-known-limitations)
16. [Further reading](#16-further-reading)

---

## 1. Overview

### 1.1 What `ncs` builds

`ncs` compiles your C# source files together with the **native core** (a Native C# implementation of the .NET base class library in `runtime\NativeCore`) and any native libraries (`.nlib` files) you reference. The compiler prunes unreachable code, specializes generics, inserts explicit reference counting, generates native machine code with LLVM, and links the result with no C runtime.

Depending on the options you pass, `ncs` produces:

- **Standalone console executables** (default) for Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), or Linux (`linux-x64`, `linux-arm64`).
- **Windows GUI executables** (`--subsystem windows --win32-manifest default`), including native desktop apps built with `Native.UI.Windows`.
- **Native libraries (`.nlib`)** (`--emit-nlib`) that hold portable intermediate code and cross-language declarations usable from both Native C# (`ncs`) and Native Pascal (`npas`).
- **Shared-core library DLLs / dylibs / `.so`s** (`--target library`) that export types, descriptors, and functions for other NCP programs to share at run time.
- **Standalone C-ABI DLLs / dylibs / `.so`s** (`--target dll`) exporting `[UnmanagedCallersOnly(EntryPoint = "...")]` functions callable from C, C++, Delphi, Python, Rust, or .NET.

### 1.2 Stage 0 and Stage 1

The compiler ships in two builds from the same source (`src\frontends\csharp\NativeCSharp.Compiler`) with identical command-line options and identical output:

| | Stage 0 (.NET build) | Stage 1 (Native build) |
|---|---|---|
| What it is | `ncs` built by the .NET SDK, running on the .NET 10 runtime | `ncs` compiled natively by Stage 0 into `NativeCore.dll`, `NativeCompiler.Platform.dll`, and thin `ncs.exe` (or `ncs` + `.dylib`s on macOS) |
| Where | `src\frontends\csharp\NativeCSharp.Compiler\bin\Release\net10.0\ncs.exe` | Pre-packaged in the distribution installers/archives (`bin\ncs.exe` / `bin/ncs`) or built by `tests\SelfHost` |
| Needs .NET at runtime | Yes (.NET 10 runtime) | No (reads bundled .NET reference DLLs as metadata only) |
| Typical use | Fast day-to-day development in the repository | Standalone installation on machines without .NET |

Both builds generate byte-identical intermediate listings for the same source.

### 1.3 Native C# in one paragraph

Native C# keeps C# 14 syntax and semantics, but replaces garbage collection with deterministic ownership: class instances are freed explicitly (`Object.Free(x)` / `using`), while strings, arrays, delegates, boxes, and `[NativeCounted]` classes are automatically reference-counted. Standard .NET types (`System.String`, `List<T>`, `Dictionary<K,V>`, `Regex`, `Task`, `File`, etc.) come from the native core. Anything the compiler cannot translate faithfully is refused at compile time (`NC0001`) rather than silently approximated. See the [Native C# Language Reference](Native-CSharp-Language-Reference.md) for the full specification.

---

## 2. Quick start and common recipes

### 2.1 Your first program

Save this file as `hello.cs`:

```csharp
using System;

class Program
{
    static int Main(string[] args)
    {
        Console.WriteLine("Hello from Native C#!");
        foreach (var a in args)
            Console.WriteLine("argument: " + a);
        return args.Length;
    }
}
```

Compile and run it (PowerShell on Windows):

```powershell
ncs hello.cs
.\hello.exe one "two words"
```

On every compilation, `ncs` identifies itself with its two-line version banner before printing any diagnostics:

```text
ncs 0.1 (2026.12.13.1011-a3e59ed) Native C# Compiler
(Native Compiler Platform: HNIR format 44, .nlib 7.0, ABI 9, LLVM 23.1.4)
```

Running `.\hello.exe one "two words"` prints:

```text
Hello from Native C#!
argument: one
argument: two words
```

The first build on a machine compiles and caches `NativeCore.nlib` and `CoreMath.nlib` (a few seconds); subsequent builds reuse the cache automatically ([section 8](#8-the-native-core-and-coremath)).

### 2.2 Common recipes at a glance

| Goal | Command |
|---|---|
| Release console app (default `-O2`, no PDB) | `ncs hello.cs -o hello.exe` |
| Debug build (unoptimized `-O0`, PDB or `.dSYM` included) | `ncs -O0 hello.cs -o hello.exe` |
| Release build with debug symbols | `ncs -O2 -g hello.cs -o hello.exe` |
| Modern C# nullable checks enabled | `ncs --nullable enable app.cs -o app.exe` |
| Multi-file build in PowerShell | `ncs (Get-ChildItem *.cs).Name -o app.exe` |
| Windows GUI app (`Native.UI.Windows`, static `.nlib`) | `ncs hello.cs -l Native.UI.Windows.nlib --subsystem windows --win32-manifest default -o hello.exe` |
| Cross-compile for Windows ARM64 | `ncs --platform win-arm64 hello.cs -o hello-arm64.exe` |
| Cross-compile for Windows 32-bit (Win32) | `ncs --platform win-x86 hello.cs -o hello-x86.exe` |
| Build a macOS universal fat binary (`arm64` + `x86_64`) | `ncs --platform macos-universal hello.cs -o hello` |
| Cross-compile for Linux x64 or ARM64 | `ncs --platform linux-x64 hello.cs -o hello` |
| Compile a reusable native library (`.nlib`) | `ncs --emit-nlib shapes.nlib shapes.cs` |
| Link against a native library | `ncs -l shapes.nlib app.cs -o app.exe` |
| Build a shared-core library DLL | `ncs --target library words.cs -o lib\Words.dll` |
| Build a standalone C-ABI DLL for any language | `ncs --target dll mathlib.cs -o mathlib.dll` |
| Compile C# and Pascal sources together in one step | `ncp App.cs GeoUnit.pas -o App.exe` |
| Diagnose double-frees, dangling uses, and throws | `ncs --trace -O0 app.cs -o app.exe` |

---

## 3. Setting up and installing

You can either install a pre-built standalone distribution (no .NET or LLVM setup required) or build Stage 0 from source.

### 3.1 Installing a standalone distribution package

Pre-built standalone packages include native `ncs`, `npas`, `ncp`, LLVM 23.1.4, `NativeCore.nlib`, `CoreMath.nlib`, shared `bin\shared\NativeCore.dll` (Windows), the Pascal RTL, and reference metadata — requiring no .NET runtime, Visual C++ runtime, or separate toolchain. (The Windows GUI framework `Native.UI.Windows`, `FormDesigner.exe`, and `NuiformGen.exe` ship in the separate `Native.UI` package.)

| Target | Installer | Relocatable archive | Debug symbols archive |
|---|---|---|---|
| Windows x64 | `ncp-dist.msi` | `ncp-dist.zip` | `ncp-dist-symbols.zip` |
| Windows ARM64 (preview: cross-compiled, not yet hardware-verified) | `ncp-dist-win-arm64.msi` | `ncp-dist-win-arm64.zip` | `ncp-dist-win-arm64-symbols.zip` |
| macOS Apple Silicon (`arm64`) | `ncp-dist-macos-arm64.pkg` | `ncp-dist-macos-arm64.tar.gz` | `ncp-dist-macos-arm64-symbols.tar.gz` |
| macOS Intel (`x64`) | `ncp-dist-macos-x64.pkg` | `ncp-dist-macos-x64.tar.gz` | `ncp-dist-macos-x64-symbols.tar.gz` |
| Linux x64 (`glibc >= 2.31`) | `ncp-dist-linux-x64.deb`, `ncp-dist-linux-x64.rpm` | `ncp-dist-linux-x64.tar.gz` | `ncp-dist-linux-x64-symbols.tar.gz` |
| Linux ARM64 (`glibc >= 2.31`) | `ncp-dist-linux-arm64.deb`, `ncp-dist-linux-arm64.rpm` | `ncp-dist-linux-arm64.tar.gz` | `ncp-dist-linux-arm64-symbols.tar.gz` |

**Windows MSI installer (`ncp-dist.msi` / `ncp-dist-win-arm64.msi`):**

1. Double-click the `.msi` (or run `msiexec /i ncp-dist.msi`). Accept the license and choose an install folder (default: `C:\Program Files\Optimax\Native Compiler Platform`). For a silent install: `msiexec /i ncp-dist.msi /qn INSTALLFOLDER="D:\Tools\NCP"`.
2. The installer appends `bin` to the system `PATH`. Open a new terminal window and run `ncs --version`.
3. Verify the installation by running `"C:\Program Files\Optimax\Native Compiler Platform\check.cmd" %TEMP%\ncs-check` (pass a writable results folder).
4. Uninstall from Settings > Apps ("Native Compiler Platform") or `msiexec /x ncp-dist.msi`.

**Windows relocatable ZIP (`ncp-dist.zip` / `ncp-dist-win-arm64.zip`):**

```powershell
tar -xf ncp-dist.zip -C C:\Tools
$env:PATH = "C:\Tools\ncp-dist\bin;$env:PATH"
ncs --version
C:\Tools\ncp-dist\check.cmd
```

Use Windows' built-in `tar` from PowerShell or `cmd` (Git Bash's `tar` handles Windows drive letters differently).

**macOS installer (`.pkg`) or relocatable tarball (`.tar.gz`):**

```bash
# Installer package (installs /usr/local/lib/optimax-ncp and /etc/paths.d/optimax-ncp)
sudo installer -pkg ncp-dist-macos-arm64.pkg -target /

# Or relocatable tarball (no root required)
tar -xzf ncp-dist-macos-arm64.tar.gz -C ~/tools
export PATH="$HOME/tools/ncp-dist-macos-arm64/bin:$PATH"
ncs --version
```

**Linux package (`.deb` / `.rpm`) or relocatable tarball (`.tar.gz`):**

```bash
# Debian / Ubuntu package (installs /usr/lib/optimax-ncp and /usr/bin/{ncs,npas,ncp})
sudo apt install ./ncp-dist-linux-x64.deb

# Fedora / RHEL / openSUSE package
sudo dnf install ./ncp-dist-linux-x64.rpm

# Or relocatable tarball (no root required; uses $ORIGIN rpath)
tar -xzf ncp-dist-linux-x64.tar.gz -C ~/tools
export PATH="$HOME/tools/ncp-dist-linux-x64/bin:$PATH"
ncs --version
~/tools/ncp-dist-linux-x64/check.sh
```

**Package layout (Windows):**

| Path | Contents |
|---|---|
| `bin\ncs.exe`, `bin\npas.exe`, `bin\ncp.exe` | Native C#, Native Pascal, and mixed-language compilers |
| `bin\NativeCompiler.Platform.dll`, `bin\NativeCore.dll` | Shared compiler platform (the only image importing `LLVM-C.dll`) and shared runtime DLL |
| `bin\LLVM-C.dll` | LLVM 23.1.4 shared library |
| `bin\NativeCore.nlib`, `bin\CoreMath.nlib` | Pre-built native core and correctly rounded math library |
| `bin\shared\NativeCore.dll`, `bin\shared\NativeCore.nlib` | Pre-built shared native core DLL and matching `.nlib` for external `--shared-core` libraries (such as `Native.UI`) |
| `bin\runtime-pack\` | Reference .NET metadata DLLs (`System.Private.CoreLib.dll`, `System.Runtime.dll`, `System.Linq.dll`, `System.Security.Cryptography.dll`), plus `NativeCSharp.Helpers.dll` and `NativeCompiler.Helpers.dll` beside `ncs.exe` |
| `bin\rtl\` | Native Pascal run-time library units and `.nlib` files |
| `toolchains\LLVM-23.1.4\bin\` | `LLVM-C.dll`, `lld-link.exe`, `llvm-dlltool.exe` |
| `License.txt`, `THIRD-PARTY-NOTICES.md` | MIT license with compiled-program exception and third-party notices |
| `check.cmd`, `programs\` | Self-contained verification suite |

Windows distributions require **Windows 10 version 1903 or later** (for inbox `icu.dll`). macOS distributions default to **macOS 13.0 Ventura or later** (adjustable via `--macos-version`) and require Apple's `MacOSX.sdk` (from Xcode or Command Line Tools) for linking. Linux distributions require **glibc 2.31 or later** (Ubuntu 20.04+, Debian 11+, RHEL 9+, Fedora 34+) and C development CRT objects (`libc6-dev` / `glibc-devel`) for native linking. Leave `NATIVE_COMPILER_CORE`, `NATIVE_COMPILER_LLVM`, and `NATIVE_PASCAL_RTL` unset when using a distribution package so the packaged copies are used automatically.

### 3.2 Building Stage 0 from source

**Requirements:**

| Requirement | Purpose |
|---|---|
| Windows (`win-x64` / `win-arm64`), macOS (`arm64` / `x64`), or Linux (`x64` / `arm64`) | Host OS for building and running `ncs` |
| .NET 10 SDK (or newer SDK targeting `net10.0`) | Builds and runs Stage 0 |
| LLVM 23.1.4 | Code generation and linking |
| Git Bash (Windows) or `bash` (macOS) | Runs `tools/fetch-toolchains.sh` |
| Network access (first setup only) | Downloads LLVM 23.1.4 and restores NuGet packages (`Microsoft.CodeAnalysis.CSharp` 5.9.0) |

From the repository root, run once:

```bash
tools/fetch-toolchains.sh
dotnet build DevTools.slnx -c Release
```

To fetch LLVM for a specific platform (for example, cross-packaging Windows ARM64 on Windows x64, or setting up macOS):

```bash
tools/fetch-toolchains.sh --platform win-arm64
tools/fetch-toolchains.sh --platform macos-arm64
tools/fetch-toolchains.sh --platform macos-x64
tools/fetch-toolchains.sh --platform linux-x64
tools/fetch-toolchains.sh --platform linux-arm64
```

`fetch-toolchains.sh` downloads the pinned LLVM 23.1.4 archive into `toolchains\downloads\`, verifies Windows archives against their SHA-256 checksums, and extracts into `toolchains\LLVM-23.1.4` (or `toolchains\LLVM-23.1.4-win-arm64` when cross-fetched on x64). Stage 0 is built at `src\frontends\csharp\NativeCSharp.Compiler\bin\Release\net10.0\ncs.exe`.

**LLVM 23.1.4 files used by `ncs`:**

| File | Platform | Used for |
|---|---|---|
| `bin\LLVM-C.dll` / `lib/libLLVM.dylib` / `lib/libLLVM.so` | Windows / macOS / Linux | IR generation, verification, optimization, and code generation |
| `bin\lld-link.exe` | Windows | PE/COFF linking and PDB emission |
| `bin\llvm-dlltool.exe` | Windows | Synthesizing Windows import libraries at link time (no Windows SDK needed) |
| `bin/ld64.lld` | macOS | Mach-O linking against `MacOSX.sdk` |
| `bin/llvm-lipo` | macOS | Combining `arm64` and `x86_64` slices into `macos-universal` fat binaries |
| `bin/dsymutil` | macOS | Creating `.dSYM` debug symbol bundles for `-g` / `-O0` builds |
| `bin/ld.lld` | Linux | ELF PIE executable and `.so` shared-object linking against a glibc sysroot |
| `bin/llvm-objcopy`, `bin/llvm-dwarfdump` | Linux | Splitting `.debug` symbols (`.gnu_debuglink`) and verifying DWARF v4 debug info |

Only LLVM 23.1.4 is supported (the version is pinned in `Toolchain.LlvmVersion`).

### 3.3 How `ncs` locates its files

`ncs` searches relative to its own executable directory (never the current working directory), so you can add its folder to `PATH` and run it from anywhere:

| Resource | Default search order | Override |
|---|---|---|
| LLVM 23.1.4 toolchain | `toolchains\LLVM-23.1.4` in `ncs`'s folder or any parent folder | `NATIVE_COMPILER_LLVM` |
| Native core (`NativeCore.nlib`) | `--core`, then beside `ncs`, then `<key>.nlib` in the core cache (`runtime\NativeCore.cache`), else compiled from source | `--core`, `NATIVE_COMPILER_CORE_CACHE` |
| Native core source | `runtime\NativeCore` in `ncs`'s folder or any parent folder (only needed when no matching `.nlib` exists) | `NATIVE_COMPILER_CORE` |
| Math library (`CoreMath.nlib`) | Declared hash from `--core`, then beside `ncs`, then cache, else compiled from `runtime\CoreMath` | `--core`, `NATIVE_COMPILER_CORE`, `NATIVE_COMPILER_CORE_CACHE` |
| Reference metadata | `runtime-pack\` beside `ncs`, plus `NativeCSharp.Helpers.dll` and `NativeCompiler.Helpers.dll` | `-r` (replaces .NET assemblies only) |
| Pascal RTL `.nlib`s | `--library-path`, then `NATIVE_COMPILER_LIBRARIES`, then `rtl\` beside `ncs` (under module `NativePascal`) | `--library-path`, `NATIVE_COMPILER_LIBRARIES` |
| macOS SDK sysroot | `--macos-sdk`, then `NATIVE_COMPILER_MACOS_SDK`, then `toolchains\MacOSX.sdk` (or `xcrun --show-sdk-path` on macOS) | `--macos-sdk`, `NATIVE_COMPILER_MACOS_SDK` |
| Linux glibc sysroot | `--linux-sysroot`, then `NATIVE_COMPILER_LINUX_SYSROOT`, then `toolchains/linux-sysroot-<arch>` (or `/` on matching Linux hosts) | `--linux-sysroot`, `NATIVE_COMPILER_LINUX_SYSROOT` |

### 3.4 Running a copied Stage 0 folder outside the repository

If you copy Stage 0's output folder outside the checkout, point `NATIVE_COMPILER_LLVM` and `NATIVE_COMPILER_CORE` at the repository (or pre-emit `NativeCore.nlib` and `CoreMath.nlib` beside `ncs.exe` with `ncs --emit-core NativeCore.nlib` so `NATIVE_COMPILER_CORE` is no longer needed):

```powershell
$env:NATIVE_COMPILER_CORE = "C:\ncp\runtime\NativeCore"
$env:NATIVE_COMPILER_LLVM = "C:\ncp\toolchains\LLVM-23.1.4"
ncs hello.cs
```

### 3.5 Environment variables

| Variable | Value | Effect | Default when unset |
|---|---|---|---|
| `NATIVE_COMPILER_LLVM` | Folder path | Root of the LLVM 23.1.4 toolchain (`bin\` underneath). Not required for `--emit-nlib` or `--emit-module` (which do not link). | `toolchains\LLVM-23.1.4` above `ncs` |
| `NATIVE_COMPILER_CORE` | Folder path | Path to `runtime\NativeCore` source (`*.cs` recursively). | `runtime\NativeCore` above `ncs` |
| `NATIVE_COMPILER_CORE_CACHE` | Folder path or `off` | Cache folder for compiled `<key>.nlib` cores and `<key>-dll\` shared cores. `off` disables cache reads and writes. | `NativeCore.cache` beside core source |
| `NATIVE_COMPILER_LIBRARIES` | `[NAME=]<folder>` list (`;` separated) | Extra search folders for transitive `.nlib` dependencies after `--library-path` and before `rtl\` beside `ncs`. | None |
| `NATIVE_COMPILER_MACOS_SDK` | Folder path | Path to Apple's `MacOSX.sdk` sysroot for macOS linking. | `toolchains\MacOSX.sdk` or `xcrun` |
| `NATIVE_COMPILER_LINUX_SYSROOT` | Folder path | Path to a glibc sysroot for Linux ELF cross-linking. | `toolchains/linux-sysroot-<arch>` or `/` on Linux |
| `NATIVE_COMPILER_MACOS_HOST` | SSH target | Remote macOS host used by `tools\MacOs` and macOS test harnesses. | None |
| `NATIVE_COMPILER_FAULT_REPORT` | `0` to disable | Read at run time by compiled programs. Hardware faults print a stack/register report to stderr by default; set to `0` to silence. | Enabled |
| `NATIVE_COMPILER_DUMP_IR` | File path | Diagnostic: writes pre-optimization LLVM IR text to this file on every build. | Not written |

---

## 4. The command line

### 4.1 Synopsis

```text
ncs [options] <source.cs>... [@<response-file>]...
```

Options and source files may appear in any order. At least one source file is required unless linking from `.nlib` files alone or running a standalone command (`--emit-core`, `--emit-core-dll`, `--show-nlib`, `--version`, `--help`).

### 4.2 Options summary

| Option | Argument | Default | Meaning |
|---|---|---|---|
| `-o`, `--out` | `<file>` | First source's path with `.exe` (Windows), no ext (macOS/Linux), or `.dll`/`.dylib`/`.so` | Output executable, DLL/dylib/`.so`, or `.nlib` path |
| `-O2` / `-O0` | | `-O2` | Optimize with LLVM `default<O2>`, or disable optimization (`-O0`) |
| `-g`, `--debug`, `--no-debug` | | On at `-O0`, off at `-O2` | Emit debug symbols (`.pdb` on Windows, `.dSYM` on macOS, DWARF v4 on Linux) or omit them |
| `--debug-static-names` | `dotted` \| `cpp` | `dotted` | Format of static field names in PDB (`Program.s_x` vs. `Program::s_x`) |
| `--platform` | `win-x64`, `win-arm64`, `win-x86`, `macos-arm64`, `macos-x64`, `macos-universal`, `linux-x64`, `linux-arm64` | Host platform | Target OS and CPU architecture |
| `--macos-version` | `<ver>` | `13.0` | Minimum macOS deployment version (macOS targets only) |
| `--macos-sdk` | `<folder>` | `NATIVE_COMPILER_MACOS_SDK` / `toolchains\MacOSX.sdk` | Path to `MacOSX.sdk` sysroot for macOS linking |
| `--linux-sysroot` | `<folder>` | `NATIVE_COMPILER_LINUX_SYSROOT` / `toolchains/linux-sysroot-<arch>` / `/` | Path to Linux glibc sysroot for ELF linking |
| `--subsystem` | `console` \| `windows` | `console` | Windows PE subsystem (`windows` hides the console window for GUI apps) |
| `--win32res` | `<file.res>` | None | Link a compiled Win32 `.res` resource file into the Windows image (repeatable) |
| `--win32-manifest` | `<file>` \| `default` | None | Embed a Windows `RT_MANIFEST` XML (`default` enables ComCtl32 v6 + Per-Monitor V2 DPI) |
| `--target` | `exe` \| `library` \| `dll` | `exe` | Build an executable, a shared-core library DLL/dylib, or a standalone C-ABI DLL/dylib |
| `-r`, `--reference` | `<file.dll>` \| `[NAME=]<file.nlib>` | Default runtime-pack DLLs | Metadata assembly (`.dll`, replaces defaults) or native library (`.nlib`, repeatable) |
| `-l`, `--library` | `<file.nlib>` | None | Native library to bind against and join (repeatable, dependency order) |
| `--library-path` | `[NAME=]<folder>` | `NATIVE_COMPILER_LIBRARIES`, then `rtl\` | Folder searched for transitive `.nlib` dependencies (repeatable) |
| `--emit-nlib` | `<file.nlib>` | None | Compile sources into a portable native library (`.nlib`) instead of an executable |
| `--nlib-version` | `<version>` | `0.0` | Version string recorded in a written `.nlib` manifest |
| `--show-nlib` | `<file.nlib>` | | Print a `.nlib`'s manifest, sections, declarations, and C# view, then exit |
| `-d`, `--define` | `<symbols>` | None | Conditional-compilation symbols, `;` or `,` separated (repeatable) |
| `--nowarn` | `<ids>` | `CS0436` always suppressed | Warning IDs to suppress, `;` or `,` separated (repeatable) |
| `--nullable` | `enable` \| `warnings` \| `annotations` \| `disable` | `disable` | C# nullable reference type context |
| `--resource` | `<file.resx>,<base>` | None | Embed `.resx` string table under `<base>` for `ResourceManager` (repeatable) |
| `--first-use` | | Off | Run static initializers lazily on first use instead of at startup in source order |
| `--core` | `<file.nlib>` | Auto-discovered / cached | Explicit `NativeCore.nlib` to bind against and join |
| `--emit-core` | `<file.nlib>` | | Pre-build `NativeCore.nlib` and `CoreMath.nlib` beside it, then exit |
| `--emit-core-dll` | `<file.dll>` | | Build `NativeCore` as a shared DLL/dylib with sidecars, then exit |
| `--for-compiler` | `<file>` | Running compiler | With `--emit-core` / `--emit-core-dll`, stamp target native compiler's identity |
| `--shared-core` | `<folder>` | Off (auto for `--target library`) | Link against `NativeCore.dll` / `libNativeCore.dylib` in `<folder>` |
| `--declare` | `<source.cs>` | None | Bind another module's source for declarations without compiling it (repeatable) |
| `--emit-module` | `<file>` | None | Write intermediate compiled module for multi-process builds |
| `--module` | `<file>` | None | Join a pre-compiled `--emit-module` file (repeatable) |
| `--stack` | `<bytes>` | `1048576` (1 MB) | Stack reserve size in bytes |
| `--partitions` | `<n>` | Auto (`1`, or up to `16` for >40k funcs) | Split backend optimization/codegen across `n` parallel partitions |
| `--keep-object` | | Off | Keep generated `.obj` / `.o` object files beside the output |
| `--map` | | Off | Write a linker map (`<name>.map`) beside the output (no code change) |
| `--trace` | | Off | Diagnostic build: logs initializers/throws/faults, catches double-free/use-after-free, writes `.map` |
| `--timings` | | Off | Print elapsed time for each compiler stage |
| `--progress` | | Off | Print stage start/end timestamps and committed memory while compiling |
| `--regions` / `--no-regions` | | `--regions` | Native `ncs` only: free each stage's region when it ends (default), or keep until exit |
| `--repeat` | `<n>` | `1` | Run the build `n` times in one process (for memory/region diagnostics) |
| `--emit-hnir` / `--emit-lnir` | `<path>` | Off | Write text HNIR (`.hnir`, `.specialized.hnir`) or LNIR (`.lnir`) listings |
| `--listings-without-spans` | | Off | Omit source file/line annotations from HNIR/LNIR listings |
| `@<file>` | | | Read additional arguments from a response file, one per line |
| `--version` | | | Print compiler version banner and exit 0 |
| `-h`, `--help`, `-?`, `/?` | | | Print usage help and exit 0 |

### 4.3 Options in detail (with examples)

#### Output path: `-o`, `--out <file>`

Sets the output path. If omitted, `ncs` uses the first source file's path with its extension replaced by `.exe` (Windows executable), `.dll` (Windows `--target library` or `dll`), no extension (macOS executable), or `.dylib` (macOS dynamic library).

```powershell
# Writes build\greeter.exe (creating build\ if needed)
ncs src\Program.cs src\Greeter.cs -o build\greeter.exe
```

- The name is used literally: `-o greeter` on Windows produces a file named `greeter` without `.exe`.
- Always specify `-o` when passing multiple files whose order might vary.
- If the output `.exe` is currently running on Windows, linking fails with `NCP1006` (`permission denied`). Close the running program and rebuild.

#### Optimization: `-O2` and `-O0`

`-O2` (the default) runs LLVM's `default<O2>` pipeline and produces compact, fast code. `-O0` skips optimization for faster compilation and unoptimized step-through debugging. Only `-O0` and `-O2` exist (`-O1`, `-O3`, and `-Os` are rejected). If both are passed, the last one wins.

Target CPUs are `x86-64` (for `win-x64`, `macos-x64`, and `linux-x64`), `pentium4` with SSE2 (for `win-x86`), `generic` ARM64 (for `win-arm64` and `linux-arm64`), and `apple-m1` (for `macos-arm64`).

```powershell
ncs -O0 app.cs -o app-debug.exe    # unoptimized + PDB by default
ncs -O2 app.cs -o app-release.exe  # optimized, no PDB by default
```

#### Debug information: `-g`, `--debug`, `--no-debug`, `--debug-static-names`

By default, debug symbols are **on at `-O0`** and **off at `-O2`**. Pass `-g` (`--debug`) to add symbols to an `-O2` build, or `--no-debug` to omit them from an `-O0` build. Enabling `-g` never alters the generated machine code (identical `.text` outside async-EH unwind metadata).

- **Windows:** writes `<name>.pdb` beside the executable or DLL, embedding `NativeCompiler.natvis` so Visual Studio displays strings, arrays, and delegates naturally.
- **macOS:** invokes `dsymutil` to emit `<name>.dSYM` beside the binary (and merges DWARF for universal binaries).
- **Stack traces:** when the `.pdb` sits beside a Windows executable, `Exception.StackTrace`, `Environment.StackTrace`, `Debug.Assert`, and hardware fault reports resolve method names, source files, and line numbers ([section 10.4](#104-unhandled-exceptions-and-stack-traces)).
- **`--debug-static-names <dotted|cpp>`:** by default (`dotted`), static fields are recorded as `Program.s_count`. Pass `--debug-static-names cpp` to emit `Program::s_count` so Visual Studio's C++ Watch window evaluates them directly.

```powershell
# Release build with full PDB and Visual Studio C++ static-field names
ncs -O2 -g --debug-static-names cpp app.cs -o app.exe
```

Relative source paths are recorded under the canonical root `X:\ncp\` (for example `X:\ncp\hello.cs`) with their SHA-256 hash so identical sources built in different directories produce reproducible PDBs.

#### Cross-platform targets: `--platform`, `--macos-version`, `--macos-sdk`

`ncs` defaults to the host platform and can cross-compile to any supported target:

| `--platform` | Output format | Predefined symbols | Notes |
|---|---|---|---|
| `win-x64` | PE32+ x86-64 (`.exe` / `.dll`) | `X64` | Windows SEH, `lld-link`, `.pdb` |
| `win-arm64` | PE32+ ARM64 (`.exe` / `.dll`) | `ARM64` | Preview (cross-compiled and PE32+ verified; not yet executed on Windows ARM64 hardware); Windows ARM64 SEH, `lld-link`, `.pdb` |
| `win-x86` | PE32 x86 (`pentium4`/SSE2, `.exe` / `.dll`) | `X86`, `WIN32` | Zero-CRT Win32 `FS:[0]` SEH (`_except_handler3`), `lld-link /machine:x86 /largeaddressaware`, `.pdb`, runs natively via WOW64 on 64-bit Windows |
| `macos-arm64` | Mach-O arm64 | `MACOS`, `UNIX`, `POSIX`, `ARM64` | Itanium/DWARF EH, `ld64.lld`, ad-hoc codesigned |
| `macos-x64` | Mach-O x86_64 | `MACOS`, `UNIX`, `POSIX`, `X64` | Itanium/DWARF EH, `ld64.lld` |
| `macos-universal` | Fat Mach-O (`arm64` + `x86_64`) | Per-slice above | Builds both slices and joins with `llvm-lipo` |
| `linux-x64` | ELF64 x86-64 (PIE / `.so`) | `LINUX`, `UNIX`, `POSIX`, `X64` | Itanium/DWARF EH, `ld.lld`, DWARF v4 |
| `linux-arm64` | ELF64 aarch64 (PIE / `.so`) | `LINUX`, `UNIX`, `POSIX`, `ARM64` | Itanium/DWARF EH, `ld.lld`, DWARF v4 |

Examples:

```powershell
# Cross-compile for Windows 32-bit (Win32) and run under WOW64
ncs --platform win-x86 hello.cs -o hello-x86.exe
.\hello-x86.exe

# Cross-compile for Windows ARM64 from Windows x64
ncs --platform win-arm64 hello.cs -o hello-arm64.exe

# Cross-compile for macOS Apple Silicon from Windows (with staged SDK)
ncs --platform macos-arm64 --macos-version 14.0 `
    --macos-sdk C:\ncp\toolchains\MacOSX.sdk `
    hello.cs -o hello-macos
```

```bash
# On macOS: build a universal binary for both Apple Silicon and Intel Macs
ncs --platform macos-universal --macos-version 13.0 hello.cs -o hello
file hello
```

`--platform macos-universal` produces executables and dylibs, not `.nlib` files (use `macos-arm64` or `macos-x64` with `--emit-nlib`).

#### Windows GUI apps: `--subsystem`, `--win32-manifest`, `--win32res`

By default, Windows executables use the `console` subsystem (opening a console window if launched from Explorer). For desktop GUI applications, pass `--subsystem windows` and `--win32-manifest default` (which embeds an `RT_MANIFEST` enabling Windows ComCtl32 v6 modern visual styles and Per-Monitor V2 high-DPI awareness). Pass `--win32res <file.res>` to embed custom icons or version resources compiled with `rc.exe` or `llvm-rc`.

Example — `gui-hello.cs` using `Native.UI.Windows`:

```csharp
#nullable enable
using Native.UI.Windows;
using Native.UI.Windows.Controls;
using Native.UI.Windows.Drawing;

public sealed class MainForm : Form
{
    private readonly Label _label;
    private readonly TextBox _input;
    private int _clicks;

    public MainForm()
    {
        Text = "Hello Native.UI.Windows";
        Size = new Size(420, 200);
        StartPosition = FormStartPosition.CenterScreen;
        Padding = new Padding(12);

        var stack = new StackPanel(this)
        {
            Dock = Dock.Fill,
            Spacing = 8,
            Parent = this,
        };
        _label = new Label(this)
        {
            Text = "Enter your name:",
            Parent = stack,
        };
        _input = new TextBox(this)
        {
            PlaceholderText = "Type here...",
            Height = 26,
            Parent = stack,
        };
        var btn = new Button(this)
        {
            Text = "Greet",
            IsDefault = true,
            Height = 28,
            Parent = stack,
        };
        btn.Click += OnGreet;
        AcceptButton = btn;
    }

    private void OnGreet(Component sender)
    {
        _clicks++;
        string who = string.IsNullOrWhiteSpace(_input.Text)
            ? "World" : _input.Text;
        _label.Text = $"Hello, {who}! (clicks: {_clicks})";
    }
}

static class Program
{
    static int Main()
    {
        Application.Run(new MainForm());
        return 0;
    }
}
```

Compile as a single standalone GUI executable (statically joining `Native.UI.Windows.nlib`):

```powershell
ncs gui-hello.cs -l Native.UI.Windows.nlib `
    --subsystem windows --win32-manifest default `
    -o gui-hello.exe
```

Or link against the shared `Native.UI.Windows.dll` (smaller executable, faster rebuilds):

```powershell
ncs gui-hello.cs -l bin\shared\Native.UI.Windows.nlib `
    --shared-core bin\shared `
    --subsystem windows --win32-manifest default `
    -o gui-hello.exe
```

For the full widget, MVVM, styling, animation, and `.nuiform` reference, see the `Native.UI.Windows` documentation in the separate upcoming `Native.UI` companion repository.

#### Defines, warnings, nullable context, and `.resx` resources

- **`-d`, `--define <symbols>`:** Defines preprocessor symbols (`;` or `,` separated, repeatable) for both your code and the native core. Passing `-d DEBUG` keeps `Debug.Assert` calls active.
- **`--nowarn <ids>`:** Suppresses specific Roslyn warnings (`CS0168`, `CS0219`) or Native C#'s `NC0004` escaping-`using` warning. Errors cannot be suppressed. `CS0436` is always suppressed automatically.
- **`--nullable <context>`:** Sets C#'s project-level nullable context (`enable`, `warnings`, `annotations`, or `disable`, the default). Enable it when compiling projects that use `string?` annotations without per-file `#nullable enable`.
- **`--resource <file.resx>,<base>`:** Compiles string `<data>` entries from a `.resx` file into the binary under `<base>` (split at the last comma), readable at run time via `new ResourceManager("<base>", typeof(Program).Assembly)`. Quote the argument in PowerShell.

```powershell
ncs --nullable enable -d "DEBUG;TRACE" --nowarn CS0168 `
    --resource "Strings.resx,MyApp.Strings" `
    Program.cs -o MyApp.exe
```

#### References: `-r`, `--reference <file>`

- Passing a `.dll` replaces the four default .NET reference assemblies ([section 5.3](#53-metadata-references)); `NativeCSharp.Helpers.dll` and `NativeCompiler.Helpers.dll` are always added automatically, and `System.Memory.dll` is automatically skipped because the native core supplies `MemoryExtensions`.
- Passing `[NAME=]<file.nlib>` references a native library (same as `-l`, with an optional module namespace prefix `NAME=`).

To bind against a full installed .NET 10 reference pack via a response file in PowerShell:

```powershell
$refDir = "C:\Program Files\dotnet\packs\" +
    "Microsoft.NETCore.App.Ref\10.0.10\ref\net10.0"
$lines = @("# .NET 10 reference pack")
foreach ($f in Get-ChildItem "$refDir\*.dll") {
    $lines += "-r"
    $lines += $f.FullName
}
Set-Content -Path refpack.rsp -Value $lines
ncs '@refpack.rsp' hello.cs
```

#### Native libraries (`.nlib`): `--emit-nlib`, `-l`, `--nlib-version`, `--show-nlib`

A `.nlib` file packages compiled intermediate code (HNIR), cross-language declarations, a body-stripped C# view, and a dependency manifest so libraries can be distributed and reused without source files. Because the `.nlib` carries portable HNIR rather than machine code, generic templates are specialized seamlessly for each consumer's types and unused code is pruned per executable.

```powershell
# Build a library (no Main required)
ncs --emit-nlib shapes.nlib --nlib-version 1.2 shapes.cs

# Inspect its manifest, declarations, and C# view
ncs --show-nlib shapes.nlib

# Build a program that uses it
ncs -l shapes.nlib app.cs -o app.exe
```

**Dependency & compatibility rules:**

- **Transitive dependencies:** List libraries in dependency order (`-l base.nlib -l derived.nlib`) or let `ncs` locate dependencies automatically by name and hash via `--library-path` / `NATIVE_COMPILER_LIBRARIES`.
- **Implementation vs. API changes:** Changing a method body inside a library does not invalidate dependent libraries; changing its public declarations changes its declaration hash and requires rebuilding dependents (`NC0003`).
- **Visibility:** `internal`, `private protected`, and out-of-hierarchy `protected` members are enforced across `.nlib` boundaries (`NC0005`). `InternalsVisibleTo` is not supported.
- **Disambiguating same-named libraries (`-r NAME=file.nlib`):** If two vendors ship libraries with the same name (`Awesome.Text.nlib`), qualify each with a module prefix and access them via `VendorA.Awesome.Text` or C#'s `extern alias VendorA;` + `VendorA::Awesome.Text`:

```csharp
extern alias VendorA;
extern alias VendorB;
using B = VendorB::Awesome.Text;

static class Program
{
    static int Main()
    {
        var a = new VendorA::Awesome.Text.Greeter(3);
        var b = new VendorB.Awesome.Text.Greeter(5);
        System.Console.WriteLine($"{a.Greet("Ann")} {b.Greet("Bob")}");
        return 0;
    }
}
```

```powershell
ncs --emit-nlib a\Awesome.Text.nlib a\Awesome.Text.cs
ncs --emit-nlib b\Awesome.Text.nlib b\Awesome.Text.cs
ncs program.cs -r VendorA=a\Awesome.Text.nlib `
    -r VendorB=b\Awesome.Text.nlib -o program.exe
```

**Compiling programs to `.nlib` and linking from `.nlib`s alone:**

`--emit-nlib` also accepts programs with `Main` (or top-level statements). Either `ncs` or `npas` can then link an executable from `.nlib` files alone with no source files, producing byte-identical output:

```powershell
ncs --emit-nlib shapes.nlib shapes.cs
ncs --emit-nlib app.nlib -l shapes.nlib app.cs
ncs -l app.nlib -l shapes.nlib -o app.exe
```

#### Mixed C# + Pascal builds (`ncp`) and Pascal units from C#

The simplest way to mix C# and Pascal sources is the unified driver **`ncp`**, which routes `.cs`, `.pas`, `.dpr`, `.dpk`, and `.nlib` files automatically:

```pascal
// GeoUnit.pas
unit GeoUnit;
interface
function Hypot2(A, B: Integer): Integer;
implementation
function Hypot2(A, B: Integer): Integer;
begin
  Result := A * A + B * B;
end;
end.
```

```csharp
// App.cs
using System;
using GeoUnit;

static class Program
{
    static int Main()
    {
        Console.WriteLine("3^2 + 4^2 = " + Unit.Hypot2(3, 4));
        return 0;
    }
}
```

```powershell
ncp App.cs GeoUnit.pas -o App.exe
.\App.exe
```

You can also compile Pascal units to `.nlib` (or `--target library` DLLs) with `npas` and reference them directly from `ncs`:

```powershell
npas Shapes.Geometry.pas --emit-nlib Shapes.Geometry.nlib
ncs program.cs -l Shapes.Geometry.nlib `
    --library-path NativePascal=C:\Tools\ncp-dist\bin\rtl -o app.exe
```

**How Pascal declarations appear in Native C#:**

- A unit `Shapes.Geometry` becomes namespace `Shapes.Geometry`. Its unit-level routines, variables, and constants appear on static class `Shapes.Geometry.Unit`.
- Pascal `enum`, `record`, `class` (rooted at `NativePascal.System.TObject`), and `interface` types map directly to C# `enum`, `struct`, `class`, and `interface`.
- `var` maps to `ref`, `out` to `out`, `string` to `string?` (zero-copy — test with `string.IsNullOrEmpty`), dynamic arrays to `T[]?`, and `ByteBool`/`WordBool`/`LongBool` to structs with implicit `bool` conversions.
- Native Pascal's RTL lives under the `NativePascal` root namespace (`NativePascal.System.SysUtils.Unit.IntToStr(42)`) so it never collides with .NET's `System`.
- C# classes can derive from Pascal classes (`class Circle : TShape`), override virtual methods, implement `~Circle()` (which overrides Pascal's `Destroy`), and implement Pascal interfaces by deriving from `TInterfacedObject`. Free Pascal class objects with `obj.Free()`; Pascal interface references are reference-counted automatically.
- **Unified exceptions:** C# `System.Exception` and Pascal `System.SysUtils.Exception` unify across static and `--shared-core` builds. C# `catch (Exception e)` and typed `catch (EMyPascalError e)` catch Pascal exceptions, and shared failure types (`NullReferenceException`/`EAccessViolation`, `DivideByZeroException`/`EDivByZero`, `InvalidCastException`/`EInvalidCast`, etc.) interoperate seamlessly in both directions.
- **Pascal-only constructs** (sets, static arrays, variant records, open arrays, short strings, `Variant`, class methods, class properties) are declared in the view and produce a clear `NCP1010` diagnostic if referenced from C#.
- **Using C# libraries from Pascal:** Compile with `ncs --emit-nlib` and pass `-l MyLib.nlib` to `npas`. Pascal can instantiate C# classes (`Create`/`Free`), derive from C# classes, use C# generics (`List<T>`, `Dictionary<K,V>`), bind C# delegates, subscribe to C# events via `Add<Event>`/`Remove<Event>`, and catch C# exceptions.

#### Shared core and library DLLs: `--emit-core-dll`, `--shared-core`, `--target library`

By default, each executable statically joins the pieces of `NativeCore` it reaches. For suites of multiple executables or modular DLL architectures, build `NativeCore` once as a shared DLL/dylib and link programs and library DLLs against it:

```powershell
# 1. Build NativeCore.dll + sidecars (.lib, .exports, .nlib) once
ncs --emit-core-dll shared\NativeCore.dll

# 2. Build a reusable C# library as a DLL
ncs --target library --shared-core shared `
    words.cs -o shared\Words.dll

# 3. Link a client executable against both DLLs
ncs --shared-core shared -l shared\Words.nlib `
    client.cs -o out\client.exe
```

- `ncs` automatically copies `NativeCore.dll` and `Words.dll` beside `out\client.exe`.
- If you omit `--shared-core` when building `--target library` (or linking against one), `ncs` automatically builds and caches the core DLL in `<cache>\<key>-dll\` (keeping the 4 most recent).
- Client programs construct library classes, override virtual methods, implement interfaces, instantiate library generics, catch library exceptions, and use `NativeRegions` seamlessly across DLL boundaries.
- **ABI & layout verification:** At startup, each client verifies every imported DLL's ABI version and public layout hash. Mismatched DLLs fail fast immediately (`0x80131623`) with a clear diagnostic naming the expected and actual hashes. Changing method bodies inside a DLL preserves its layout hash and requires no client rebuild.

#### Standalone C-ABI DLLs / dylibs: `--target dll`

`--target dll` compiles a self-contained dynamic library (with its own statically joined runtime) that any language can load via `LoadLibrary`/`dlopen`, an import library (`.lib`), or FFI (`ctypes`, P/Invoke, Delphi `external`).

Export static unmanaged methods with `[UnmanagedCallersOnly(EntryPoint = "...")]`:

```csharp
// mathlib.cs
using System.Runtime.InteropServices;

public static class Exports
{
    [UnmanagedCallersOnly(EntryPoint = "ncp_add")]
    public static int Add(int a, int b) => a + b;

    [UnmanagedCallersOnly(EntryPoint = "ncp_factorial")]
    public static long Factorial(int n)
    {
        long r = 1;
        for (int i = 2; i <= n; i++) r *= i;
        return r;
    }
}
```

```powershell
# Build mathlib.dll and mathlib.lib
ncs --target dll mathlib.cs -o mathlib.dll

# Test it immediately from Python ctypes
$py = "import ctypes; m = ctypes.CDLL('./mathlib.dll'); " +
      "print(m.ncp_add(20, 22), m.ncp_factorial(10))"
python -c $py
```

Key rules for `--target dll`:
- Parameters and return values must be unmanaged types (integers, floats, pointers, unmanaged structs). Pass strings as `char*` (UTF-16) or `byte*` (UTF-8).
- Catch all exceptions inside exported methods before returning across the C ABI boundary (an escaping exception raises `0xE04E4321` on Windows).
- Static initializers run under the OS loader lock when the DLL loads (or lazily with `--first-use`), so initializers must not block on other threads.
- `--target dll` cannot be combined with `--shared-core`, `--emit-nlib`, or `--emit-module`.

#### Static initialization order: `--first-use`

By default, static initializers run before `Main` in dependency order (native core, libraries, then source files in command-line order). Pass `--first-use` to initialize each type lazily on first use, matching standard C# semantics:

```csharp
using System;

static class Settings
{
    public static readonly string Name = Log("Settings initialized");
    static string Log(string text)
    {
        Console.WriteLine(text);
        return "settings";
    }
}

static class Program
{
    static void Main()
    {
        Console.WriteLine("Main starts");
        Console.WriteLine(Settings.Name);
    }
}
```

```text
Default order:                With --first-use:
Settings initialized          Main starts
Main starts                   Settings initialized
settings                      settings
```

#### Pre-building cores & cross-packaging: `--core`, `--emit-core`, `--for-compiler`

```powershell
# Pre-emit NativeCore.nlib + CoreMath.nlib for default symbols
ncs --emit-core NativeCore.nlib

# Pre-emit a core built with -d TRACE and use it explicitly
ncs -d TRACE --emit-core NativeCore-trace.nlib
ncs -d TRACE --core NativeCore-trace.nlib hello.cs -o hello.exe

# Cross-host packaging: stamp a target native ncs.exe's identity
ncs --platform win-arm64 --for-compiler dist\bin\ncs.exe `
    --emit-core dist\bin\NativeCore.nlib
```

#### Large multi-process builds: `--declare`, `--emit-module`, `--module`

Very large single-program builds (such as compiling the compiler itself) can split frontend binding and lowering across separate processes without creating public `.nlib` boundaries:

```powershell
ncs part1.cs --declare part2.cs --emit-module part1.nmod
ncs part2.cs --declare part1.cs --module part1.nmod -o app.exe
```

Modules are internal build artifacts tied to one compiler version and source set; use `--emit-nlib` for distributable libraries.

#### Tuning, diagnostics, and compiler profiling

- **`--stack <bytes>`:** Sets PE `/stack` reserve in bytes (default `1048576` = 1 MB). Must be a plain positive integer (`--stack 8388608` for 8 MB; suffixes like `8MB` are rejected).
- **`--partitions <n>`:** Splits LLVM optimization and codegen across `n` parallel workers (`1` by default; automatically scales up to `16` when a module exceeds 40,000 functions).
- **`--keep-object`:** Retains `<name>.obj` / `<name>.o` (or `<name>.0.obj`, ...) beside the output instead of deleting them after linking.
- **`--map`:** Writes `<name>.map` beside the output without changing generated code — ideal for sampling profilers and binary-size inspection.
- **`--trace`:** Emits a diagnostic build that logs static initializers, throws, and failures to stderr, catches double-free and use-after-free bugs with exit code `0xDF` (223), and writes `<name>.map` ([section 10.5](#105-diagnosing-memory-bugs-and-throws-with---trace)). Do not use `--trace` for benchmarks or production.
- **`--timings` / `--progress`:** Prints per-stage build times (`--timings`) or live start/end timestamps and committed memory (`--progress`).
- **`--regions` / `--no-regions` / `--repeat <n>`:** Controls native `ncs`'s stage-level region reclamation (on by default; `--no-regions` disables it for comparison; `--repeat <n>` runs `n` consecutive builds in one process and reports memory after each).
- **`--emit-hnir <path>` / `--emit-lnir <path>` / `--listings-without-spans`:** Dumps human-readable IR listings ([section 6.3](#63-listings---emit-hnir---emit-lnir)).

### 4.4 Command-line parsing rules

- Response files (`@file`) are expanded first; remaining arguments are processed left to right.
- Option names are case-sensitive (`-O0` vs. `-o`). Separate options from values with a space (`-o app.exe`, not `-o=app.exe`).
- Unrecognized arguments starting with `-` fail with exit code 2.
- Repeatable options (`-r`, `-l`, `-d`, `--nowarn`, `--resource`, `--library-path`, `--win32res`, `--declare`, `--module`) accumulate; single-value options take the last value given.
- `ncs` does not expand `*` wildcards itself. In PowerShell, use `(Get-ChildItem *.cs).Name`.
- Relative paths are resolved against the current working directory.

### 4.5 Response files (`@<file>`)

Response files let you store build options and file lists in source control:

- Put **one argument per line** — an option and its value go on two separate lines.
- Leading/trailing whitespace is trimmed; blank lines and `#` comments are ignored.
- Do **not** wrap paths with spaces in quotes (quotes would be treated as part of the filename).
- Response files may include other response files (`@common.rsp`), resolved relative to the current directory.
- **PowerShell tip:** Always quote `@file.rsp` (`ncs '@myapp.rsp'`) because unquoted `@` triggers PowerShell splatting.

Example `myapp.rsp`:

```text
# MyApp build configuration
-o
myapp.exe
--nullable
enable
-d
DEBUG;VERBOSE
--resource
Strings.resx,MyApp.Strings

Program.cs
Greeter.cs
```

Run it from PowerShell:

```powershell
ncs '@myapp.rsp' --timings
.\myapp.exe
```

### 4.6 Complete `--help` reference

Running `ncs --help` prints:

```text
ncs: the Native C# compiler. C# sources to a native Windows x64 executable.

ncs [options] <source.cs>...

  -o, --out <file>              output executable, DLL or .nlib
  -O0, -O2                      unoptimized, or LLVM default<O2> (default)
  -g, --debug, --no-debug       debug info (PDB / .dSYM), on at -O0
  --debug-static-names <dotted|cpp>
                                PDB static field name format (default:
                                dotted; cpp for VS C++ Watch)
  -d, --define <symbols>        conditional symbols, ';' or ',' separated
  -l, --library <file.nlib>     native library to bind and join
  --reference [NAME=]<file.nlib>
                                native library under module NAME
  --library-path [NAME=]<folder>
                                search folder for .nlib dependencies
  --emit-nlib <file.nlib>       emit a native library (.nlib)
  --nlib-version <version>      version for emitted .nlib (default: 0.0)
  --show-nlib <file.nlib>       inspect a .nlib and exit
  --target <exe|library|dll>    exe (default), shared-core library DLL,
                                or standalone C-ABI DLL
  --platform <win-x64|win-arm64|macos-arm64|macos-x64|macos-universal>
                                target OS and CPU (default: host)
  --macos-version <ver>         minimum macOS version (default: 13.0)
  --macos-sdk <folder>          path to Xcode MacOSX.sdk
  --shared-core <folder>        link against NativeCore DLL in <folder>
  --emit-hnir <path>            write HNIR and .specialized.hnir listings
  --emit-lnir <path>            write LNIR listing
  --listings-without-spans      omit source locations in listings
  --partitions <n>              parallel backend partitions
  --stack <bytes>               executable stack reserve (default: 1 MB)
  --subsystem <console|windows> Windows PE subsystem (default: console)
  --win32res <file.res>         link compiled Win32 .res file
  --win32-manifest <file|default>
                                embed RT_MANIFEST (default: ComCtl32 v6 +
                                PerMonitorV2 DPI)
  --keep-object                 keep COFF/Mach-O objects beside output
  --map                         write linker map (<name>.map)
  --trace                       diagnostic build (logs + use-after-free)
  --timings                     print per-stage timings
  --progress                    print stage start/end and memory
  --regions / --no-regions      native stage region reclamation (on)
  --repeat <n>                  run build n times in one process
  -r, --reference <file>        metadata .dll (replaces defaults) or .nlib
  --nowarn <ids>                suppress diagnostics (';' or ',' separated)
  --nullable <context>          enable, warnings, annotations, or disable
  --resource <file.resx>,<name> embed .resx string table
  --first-use                   initialize types on first use
  --declare <source.cs>         bind another module's source only
  --emit-module <file>          write compiled module for later join
  --module <file>               join a pre-compiled module
  --core <file.nlib>            explicit NativeCore.nlib
  --emit-core <file.nlib>       emit NativeCore.nlib + CoreMath.nlib
  --for-compiler <file>         stamp target native ncs identity on core
  --emit-core-dll <file.dll>    build NativeCore as a shared DLL/dylib
  @<file>                       read arguments from file, one per line
  --version                     print compiler version and exit
  -h, --help                    print this help and exit
```

---

## 5. Inputs

### 5.1 Source files

- All `.cs` files passed to one invocation compile as a single C# 14 compilation unit (with `unsafe` enabled). External reusable code is supplied via native libraries (`-l <file.nlib>` / `--target library`) or multi-process modules (`--module`).
- Source files are read as UTF-8 (or the encoding indicated by a Unicode BOM).
- Executable builds require an entry point (`Main`, `async Main`, or top-level statements), or fail with `NCP1005`. Library builds (`--emit-nlib`, `--target library`, `--target dll`) need no entry point.
- Diagnostics report source file paths exactly as passed on the command line.
- File order determines the default static initialization order (unless `--first-use` is set) and the default output name (unless `-o` is set).

### 5.2 The native core

Every C# build binds against `NativeCore.nlib` (its stripped C# declaration view) and joins only the functions your program reaches during pruning. When a matching `NativeCore.nlib` is already present (beside `ncs` or in the cache), no core source files are parsed or lowered.

### 5.3 Metadata references

Roslyn binds C# types against reference metadata while the native core supplies the native implementations. Without `-r`, `ncs` loads four pinned .NET 10.0.12 reference assemblies from `runtime-pack\` beside the compiler:

- `System.Private.CoreLib.dll`
- `System.Runtime.dll`
- `System.Linq.dll`
- `System.Security.Cryptography.dll`

`NativeCSharp.Helpers.dll` (providing `Object.Free`, `FreeAndNil`, `ClassRef<T>`, `[VirtualConstructor]`) and `NativeCompiler.Helpers.dll` (providing `[NativeCounted]`, `NativeRegions`, `NativeDiagnostics`) are always referenced automatically. None of these metadata DLLs are shipped with or loaded by your compiled executable.

### 5.4 Resources

- **Managed string tables:** pass `--resource Strings.resx,MyApp.Strings` to compile `.resx` strings directly into your binary (no satellite assemblies needed).
- **Windows native resources:** pass `--win32-manifest default` (or a custom manifest XML) and `--win32res app.res` to embed manifests, icons, and `VERSIONINFO` into Windows PE images.

---

## 6. Outputs

### 6.1 Primary outputs

Written only when the build succeeds completely:

- **Executable** (`--target exe`, default): `<name>.exe` on Windows, `<name>` on macOS.
- **Native library** (`--emit-nlib`): `<name>.nlib`.
- **Shared-core library** (`--target library`): `<name>.dll` + `<name>.nlib` + `<name>.lib` + `<name>.exports` (Windows), or `lib<name>.dylib` + `<name>.nlib` + `<name>.exports` (macOS).
- **Standalone C-ABI DLL** (`--target dll`): `<name>.dll` + `<name>.lib` (Windows), or `lib<name>.dylib` (macOS).

### 6.2 Auxiliary and temporary files

| File | When created | Notes |
|---|---|---|
| `<name>.obj` / `<name>.o` | During linking | Deleted on success unless `--keep-object` is set; left behind if linking fails |
| `<name>.0.obj`, `<name>.1.obj`, ... | Partitioned builds | One object per partition; deleted on success unless `--keep-object` |
| `<name>.pdb` / `<name>.dSYM` | Default at `-O0`, or with `-g` | Debug symbols beside the output; an older symbol file is not removed by `--no-debug` |
| `<name>.map` | With `--map` or `--trace` | Linker symbol address map |
| `NativeCore.dll`, `<Lib>.dll` | `--shared-core` or `--target library` consumers | Automatically copied beside the output executable if missing or outdated |
| `<name>.hnir`, `.specialized.hnir`, `.lnir` | With `--emit-hnir` / `--emit-lnir` | Text IR listings ([section 6.3](#63-listings---emit-hnir---emit-lnir)) |
| `<key>.nlib`, `CoreMath-<key>.nlib`, `<key>-dll\` | First build for a new core key | Cached in `NativeCore.cache` ([section 8](#8-the-native-core-and-coremath)) |

### 6.3 Listings (`--emit-hnir`, `--emit-lnir`)

Listings dump the compiler's intermediate representations for inspection or diffing:

- **`--emit-hnir <path>`** writes `<path>.hnir` (after frontend lowering) and `<path>.specialized.hnir` (after pruning and generic specialization).
- **`--emit-lnir <path>`** writes `<path>.lnir` (after explicit reference-counting insertion).
- Add `--listings-without-spans` to strip `; file:line` comments so two builds can be diffed cleanly across source edits.

Example (`ncs hello.cs --emit-hnir out\hello`):

```text
func static "Program.Main(string[])"(args: string[]): i32  ; hello.cs:5
  local a: string
  local $each0: string[]
  local $index1: i32
{
  call "System.Console.WriteLine(string?)"("Hello from Native C#!")
  $each0 = args
  $index1 = 0
  while ($index1 < length($each0)) {
    a = $each0[$index1]
    call "System.Console.WriteLine(string?)"(("argument: " + a))
  } step {
    $index1 = ($index1 + 1)
  }
  return length(args)
}
```

---

## 7. The build pipeline and `--timings`

Each build runs these stages in sequence and stops at the first error:

| Stage | What happens |
|---|---|
| `frontend` | Loads or builds `NativeCore.nlib` (`frontend: core`), parses (`frontend: parse`), runs Roslyn binding and diagnostics (`frontend: bind`), lowers C# to HNIR (`frontend: lower`), and finalizes module entry/metadata (`frontend: complete`). |
| `join` | Joins `NativeCore`, `CoreMath`, and any `-l` native libraries into one module and verifies the result. |
| `pruning` | Drops unreachable functions and types; unreachable vtable/interface slots become fail-fast stubs. |
| `specialization` | Instantiates generic types and methods for every concrete type argument used, then verifies the result. |
| `lifetime lowering` | Inserts explicit retain/release operations for reference-counted values (HNIR → LNIR) and verifies again. |
| `backend: IR` | Lowers LNIR into LLVM IR. |
| `backend: LLVM verifies` | Runs LLVM's IR verifier. |
| `backend: LLVM optimizes` | Runs LLVM `default<O2>` (`-O2` only). |
| `backend: LLVM's code generation` | Emits native COFF or Mach-O object file(s). Partitioned builds report `parts assigned`, `inlinable written`, `bitcode written`, `parts read`, and per-part times. |
| `linking` | Links the final binary with `lld-link` (Windows) or `ld64.lld` / `llvm-lipo` / `dsymutil` (macOS). |

Example output with `--timings` on `hello.cs`:

```text
ncs: frontend: core 0.4 s, frontend: parse 0.0 s, frontend: bind 0.8 s,
  frontend: lower 0.1 s, frontend: complete 0.1 s, frontend 1.4 s,
  join 0.2 s, pruning 0.1 s, specialization 0.1 s,
  lifetime lowering 0.1 s, backend: IR 0.2 s, backend: LLVM verifies 0.0 s,
  backend: LLVM optimizes 0.2 s, backend: LLVM's code generation 0.2 s,
  linking 0.1 s
```

(Wrapped here for display; `ncs` writes all timings on a single line.)

---

## 8. The native core and `CoreMath`

### 8.1 How `NativeCore.nlib` caching works

Compiling the entire native core from scratch on every build would add several seconds. Instead, `ncs` compiles `runtime\NativeCore` once per unique configuration into a `.nlib` file and reuses it across builds.

Search order:
1. Explicit `--core <file.nlib>` (must match the build's configuration, else `NC0003`).
2. `NativeCore.nlib` beside `ncs` (standard in standalone distribution packages).
3. `<key>.nlib` in `NATIVE_COMPILER_CORE_CACHE` (default: `runtime\NativeCore.cache`).
4. If none matches and `runtime\NativeCore` source is available, `ncs` compiles it into the cache automatically.

### 8.2 What determines cache reuse

A cached core `.nlib` is reused when **all** of the following match:

- Conditional symbols (`-d`).
- Metadata references (`-r` or default `runtime-pack`), hashed by **filename and content** (ignoring timestamps and directory paths).
- Compiler identity, hashed by **binary content** (ignoring PE link timestamps and file paths).
- Core source contents (when `runtime\NativeCore` is present).

Changing `-O0`/`-O2`, `-g`, `--nowarn`, `--nullable`, `--first-use`, `--subsystem`, `--trace`, `--stack`, `--partitions`, `-o`, or your own source files **does not** rebuild the core.

The cache keeps the **16** most recently written `NativeCore` `.nlib`s, **8** `CoreMath` `.nlib`s, and **4** shared-core DLL directories (`<key>-dll\`), automatically evicting older entries.

Inspect any core `.nlib` with `ncs --show-nlib NativeCore.nlib`:

```text
NativeCore 1.0: native-csharp (csharp-14, language version 14),
  contract 1.0, HNIR format 44, ABI 9
identity      812a90f1…
defines
references    NativeCSharp.Helpers.dll, System.Linq.dll, …
depends on    compiler eb0a028d…
depends on    references d6fed231…
depends on    source 85fb5d66…
```

### 8.3 Custom symbols on machines without core source

Standalone distribution packages ship `NativeCore.nlib` built with no `-d` symbols and the default references. If you need custom `-d` symbols (such as `-d TRACE`) on a machine without `runtime\NativeCore`, pre-generate a matching core on a machine with the source and pass it via `--core`:

```powershell
# On a machine with the source tree:
ncs -d TRACE --emit-core NativeCore-trace.nlib

# Copy NativeCore-trace.nlib + CoreMath.nlib to the target machine, then:
ncs -d TRACE --core NativeCore-trace.nlib app.cs -o app.exe
```

### 8.4 The correctly rounded math library (`CoreMath.nlib`)

Transcendental functions on `Math` and `MathF` (`Sin`, `Cos`, `Exp`, `Log`, `Pow`, etc.) come from `CoreMath.nlib` (based on CORE-MATH), shared by both `ncs` and `npas` so C# and Pascal produce identical, correctly rounded results. `ncs --emit-core` always writes `CoreMath.nlib` beside `NativeCore.nlib` — keep the pair together when copying cores between machines.

---

## 9. Diagnostics and exit codes

### 9.1 Message format

Compiler diagnostics go to standard output in MSBuild-compatible format:

```text
file(line,column): error CODE: message
file(line,column): warning CODE: message
```

Examples:

```text
bad.cs(8,27): error CS0103: The name 'undefinedName' does not exist in
  the current context
refused.cs(8,29): error NC0001: 'System.Exception.TargetSite' is not
  supported by this version of the Native C# frontend
lib: error NCP1005: the program has no entry point
```

File-read failures print `ncs: error: <reason>` and exit with `1`. Command-line syntax errors go to standard error and exit with `2`.

### 9.2 Diagnostic codes

| Code | Source | Meaning & action |
|---|---|---|
| `CS`*nnnn* | Roslyn | Standard C# error or warning. Fix the source (or suppress warnings with `--nowarn`). |
| `NC0001` | C# frontend | Unsupported C# construct or .NET member. Rewrite using supported APIs (see the [Language Reference](Native-CSharp-Language-Reference.md)). |
| `NC0002` | C# frontend | Internal frontend exception on a member. Report with a minimal reproducer. |
| `NC0003` | C# frontend | Unreadable, incompatible, or missing `.nlib` / `.nmod` / `NativeCore.nlib` / `CoreMath.nlib`, or duplicate unnamed library. Rebuild stale libraries or specify `--library-path` / `-r NAME=...`. |
| `NC0004` | C# frontend (warning) | A `using` variable escapes its scope and would be freed before use. Manage ownership without `using`, copy the needed value, or silence with `--nowarn NC0004`. |
| `NC0005` | C# frontend | Access to a non-public member (`internal`, `private protected`, out-of-hierarchy `protected`) or `partial` extension of a type from a `.nlib`. Use the library's public API. |
| `NC0006` | C# frontend | Unqualified reference to a namespace or Pascal unit that exists only under named module prefixes (`-r VendorA=...`). Qualify with `VendorA.` or `extern alias VendorA;`. |
| `NCP0001`–`NCP0046` | HNIR verifier | Invalid IR emitted by a frontend (compiler bug). Report it. |
| `NCP1001` | Backend | Unsupported HNIR construct in the LLVM backend. Report it. |
| `NCP1002` | Backend | LLVM has no registered target for the requested `--platform` triple. Check your LLVM 23.1.4 installation. |
| `NCP1003` | Backend | LLVM rejected the generated IR or optimization failed (compiler bug). Capture IR with `NATIVE_COMPILER_DUMP_IR`. |
| `NCP1004` | Backend | Could not write object file (check output directory and disk space). |
| `NCP1005` | Driver | Missing or duplicate entry point, or `--platform macos-universal` used with `--emit-nlib`. |
| `NCP1006` | Linker | `lld-link` or `ld64.lld` failed (for example, output `.exe` is currently running or missing SDK). Read the linker message that follows. |
| `NCP1007` | Driver | Lifetime lowering produced invalid IR (compiler bug). Report it. |
| `NCP1008` | Driver | Shared-core or library DLL mismatch (missing `.exports` file, ABI/layout hash mismatch, or `--shared-core` unavailable with cache off). Rebuild matching DLL + `.nlib`. |
| `NCP1009` | Join | Conflicting or missing symbol/dependency when joining `.nlib` files. Rebuild libraries against matching dependency versions. |
| `NCP1010` | Cross-language | Use of a Pascal-only declaration (set, static array, variant record, open array, etc.) or forbidden operation (`Destroy()`, `Object.Free` on a Pascal interface) from C#. |
| `NCP1011` | `ncp` driver | Unsupported file extension or `--emit-nlib`/`--target library` across mixed languages in one `ncp` invocation. |
| `NCP2001`–`NCP2004` | Specializer | Generic specialization failure or infinite recursive generic instantiation (`NCP2002`). |

### 9.3 Compiler exit codes

| Exit code | Meaning |
|---|---|
| `0` | Build succeeded (or `--help` / `--version` / `--show-nlib` completed) |
| `1` | Compilation/linking error, or an input/reference file could not be read |
| `2` | Invalid command line (no sources, unknown option, missing value, unreadable `@file`) |

---

## 10. The produced executable

### 10.1 What your binary contains

- **Self-contained native code:** PE32+ executable on Windows (`win-x64` or `win-arm64`), Mach-O executable on macOS (`macos-arm64`, `macos-x64`, or `macos-universal`), or ELF PIE executable on Linux (`linux-x64` or `linux-arm64`). No CLR, no JIT, no GC, and no Windows C runtime DLLs (`vcruntime`/`ucrt`).
- **Single-file deployment (default):** A joined executable can be copied anywhere and run directly. A typical small console app is ~350 KB at `-O2` (carrying only the parts of `NativeCore` it reaches). Programs built with `--shared-core` or `--target library` ship beside `NativeCore.dll` and their library DLLs.
- **Subsystem:** Windows executables default to console; `--subsystem windows` produces a GUI executable with no console window.

### 10.2 Runtime OS dependencies

Compiled programs import only standard inbox OS libraries (plus any DLLs/dylibs declared via `[LibraryImport]` / `[DllImport]`):

- **Windows:** `kernel32.dll` and `ntdll.dll` (every program); `icu.dll` when culture-aware string comparison/sorting is used (Windows 10 1903+); `advapi32.dll`, `bcrypt.dll`, `crypt32.dll`, `user32.dll`, `ws2_32.dll`, `d2d1.dll`, `dwrite.dll`, etc., only when your code uses those features (such as networking, crypto, or `Native.UI.Windows`).
- **macOS:** `libSystem.B.dylib` (every program) and system frameworks/libraries only when used.
- **Linux:** `libc.so.6`, `libm.so.6`, `libgcc_s.so.1` (baseline glibc >= 2.31), plus dynamic system `libicuuc`/`libicui18n` when culture APIs are used and system OpenSSL 3 (`libssl.so.3`/`libcrypto.so.3`) when `SslStream` is used.

Inspect Windows imports with `llvm-readobj`:

```powershell
toolchains\LLVM-23.1.4\bin\llvm-readobj --coff-imports hello.exe
```

### 10.3 Program arguments and runtime exit codes

`Main(string[] args)` receives arguments parsed identically to standard Windows/POSIX conventions and returns `Main`'s `int` value (or `0` for `void Main`). Runtime-generated exit codes:

| Windows exit code | macOS signal / code | Meaning |
|---|---|---|
| `0xE0434352` (-532462766) | `1` / `SIGABRT` (134) | Unhandled managed/native exception (message + stack trace printed to stderr) |
| `0x80131623` (-2146232797) | `134` (`SIGABRT`) | Fail-fast: failed `Debug.Assert`/`Debug.Fail`, `Environment.FailFast`, or DLL ABI mismatch |
| `0xDF` (223) | `223` | `--trace` build detected a double-free or use-after-free |
| `0xC0000005` (-1073741819) | `139` (`SIGSEGV`) | Unhandled `NullReferenceException` (access below 64 KB) or non-null hardware access violation (fault report printed to stderr) |
| `0xC0000374` (-1073740940) | `134` (`SIGABRT`) | Native heap corruption |
| `0xC0000135` (-1073741515) | — | Missing imported DLL at startup |

### 10.4 Unhandled exceptions and stack traces

An uncaught exception prints its type, message, and stack trace to stderr. When built with debug info (`-O0` by default, or `-O2 -g`) and run with its `.pdb` beside it on Windows, frames show method names, source files, and line numbers:

```text
> ncs -O0 boom.cs -o boom.exe
> .\boom.exe
Unhandled exception. System.InvalidOperationException: boom
   at Program.Check(int) in X:\ncp\boom.cs:line 6
   at Program.Main() in X:\ncp\boom.cs:line 11
   at $start
   at __nc_entry
   at KERNEL32.DLL+0x2E8D7
   at ntdll.dll+0x8C53C
```

Without a `.pdb` beside the binary (such as a stripped `-O2` release build), frames print as `module+offset` (`at boom.exe+0x16CDA`), which you can symbolize later using `llvm-symbolizer` with your archived `-symbols` PDB or a `--map` file:

```powershell
toolchains\LLVM-23.1.4\bin\llvm-symbolizer --obj=boom.exe 0x140016CD9
```

Symbol resolution runs lazily only when formatting a trace, so caught exceptions pay zero symbol-loading overhead.

### 10.5 Diagnosing memory bugs and throws with `--trace`

Building with `--trace` instruments every allocation, free, field access, and throw so memory bugs report the exact method where they happen instead of crashing later:

```csharp
using System;

class Node { public int Value; }

static class Program
{
    static void Release(Node node) => Object.Free(node);

    static void Main()
    {
        var node = new Node { Value = 1 };
        Release(node);
        Console.WriteLine("freed once");
        Release(node); // bug: double free!
    }
}
```

```text
> ncs --trace -O0 doublefree.cs -o doublefree.exe
> .\doublefree.exe
freed once
Free of an object freed already in Program.Release(Node)
```

The process immediately exits with code `0xDF` (223). Similarly, reading a field or calling a method on a freed object prints `Field access on an object freed already in ...` or `Method call on an object freed already in ...`. Because `--trace` intentionally retains freed memory to catch dangling accesses, use it for debugging only.

### 10.6 Hardware fault reports

If a program hits an unrecoverable hardware fault (access violation at >= 64 KB, illegal instruction, or stack overflow), it prints a diagnostic fault report to stderr before terminating — showing symbolized function/file/line frames when a matching PDB is beside the binary, or `module+offset` RVAs otherwise:

```text
Fault report: exception 0xC0000005 at Program.Faulting(int*) in
  X:\ncp\fault.cs:line 6, a write to 0x0000000000010040
   at Program.Faulting(int*) in X:\ncp\fault.cs:line 6
   at Program.Caller(int*) in X:\ncp\fault.cs:line 8
   at Program.Main(string[]) in X:\ncp\fault.cs:line 17
```

Set `NATIVE_COMPILER_FAULT_REPORT=0` in the environment to silence fault reports for a run.

---

## 11. Stage 1: the native `ncs` compiler

### 11.1 How Stage 1 is built

In the repository, the self-hosting check compiles `ncs`, Roslyn, `System.Reflection.Metadata`, and the shared platform natively:

```bash
dotnet run -c Release --project tests/SelfHost
```

This produces a shared-platform native layout (`NativeCore.dll`, `NativeCompiler.Platform.dll`, and thin `ncs.exe`) where only `NativeCompiler.Platform.dll` imports `LLVM-C.dll`, and verifies that Stage 1 compiles test programs identically to Stage 0. Passing `-- --stage2` compiles Stage 2 with Stage 1 and Stage 3 with Stage 2, confirming binary fixed-point equality.

### 11.2 What Stage 1 needs beside it

The standalone distribution packages ([section 3.1](#31-installing-a-standalone-distribution-package)) lay out every file Stage 1 needs:

- `NativeCore.dll` and `NativeCompiler.Platform.dll` (or `.dylib` on macOS, `.so` on Linux)
- `LLVM-C.dll` (`libLLVM.dylib` on macOS, `libLLVM.so` on Linux)
- `NativeCore.nlib` and `CoreMath.nlib` (stamped with Stage 1's binary identity)
- `runtime-pack\` reference metadata DLLs, plus `NativeCSharp.Helpers.dll` and `NativeCompiler.Helpers.dll`
- `toolchains\LLVM-23.1.4\bin\` (`lld-link.exe` and `llvm-dlltool.exe` on Windows; `ld64.lld`, `llvm-lipo`, `dsymutil` on macOS; `ld.lld`, `llvm-objcopy`, `llvm-dwarfdump`, `llvm-readobj`, `llvm-objdump`, `llvm-symbolizer` on Linux)

### 11.3 Region-based memory management in native `ncs`

By default (`--regions`), native `ncs` runs each compilation stage (frontend, join, pruning, specialization, lifetime lowering, backend) in its own memory region and frees all stage-local Roslyn/compiler objects when the stage finishes — keeping peak memory low and allowing repeated builds in a single process (`--repeat <n>`) with stable memory usage. Pass `--no-regions` only when diagnosing region behavior.

### 11.4 Building distribution packages

- **Windows (`win-x64` / `win-arm64`):** `tests\SelfHost\layout.sh` builds the relocatable `.zip`, the WiX 5 `.msi` installer, the `-symbols.zip` PDB archive, `check.cmd`, and a Windows Sandbox verification configuration (`.wsb`).
- **macOS (`macos-arm64` / `macos-x64`):** `tests\SelfHost\layout-macos.sh` builds the relocatable `.tar.gz`, the `.pkg` installer, the `-symbols.tar.gz` `.dSYM` archive, and `check-macos.sh`.
- **Linux (`linux-x64` / `linux-arm64`):** `tests\SelfHost\layout-linux.sh` builds the relocatable `.tar.gz` (`$ORIGIN` rpath), `.deb` and `.rpm` system packages, the `-symbols.tar.gz` split DWARF `.debug` archive, and `check-linux.sh`.

---

## 12. Performance notes

- **Keep the core cache warm.** Reuse consistent `-d` and `-r` options across builds so `NativeCore.nlib` is read from cache rather than recompiled. Only set `NATIVE_COMPILER_CORE_CACHE=off` when benchmarking cold builds. (`--nowarn`, `-O0`/`-O2`, `-g`, and `--nullable` do not invalidate the core cache.)
- **Use `--shared-core` for rapid edit-compile-run loops.** Linking a small program against a pre-built `NativeCore.dll` (or `Native.UI.Windows.dll`) skips optimizing and code-generating `NativeCore` on every rebuild and shrinks the output executable dramatically.
- **Parallel partitions for huge programs.** Modules with more than 40,000 functions automatically parallelize backend optimization and codegen across up to 16 partitions; override manually with `--partitions <n>` if needed.
- **Parallel builds are safe.** Multiple `ncs` processes can compile concurrently against the same core cache directory.
- **Profile with `--map`, not `--trace`.** `--map` changes zero machine instructions, whereas `--trace` instruments every allocation/free and retains freed memory.

---

## 13. Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `LLVM 23.1.4 was not found in '…'` | Toolchain not fetched, or `NATIVE_COMPILER_LLVM` points to the wrong folder | Run `tools/fetch-toolchains.sh`, or set `NATIVE_COMPILER_LLVM` to the folder containing `bin\` |
| `NC0003: the native core is not here` | `ncs` was copied without `NativeCore.nlib` and outside the repo | Put `NativeCore.nlib` + `CoreMath.nlib` beside `ncs` (`ncs --emit-core`), or set `NATIVE_COMPILER_CORE` |
| `NC0003: … was made for other symbols / references` | Build `-d` or `-r` differs from the packaged `NativeCore.nlib` | Use the matching symbols/references, or pre-emit a matching core with `ncs --emit-core` ([section 8.3](#83-custom-symbols-on-machines-without-core-source)) |
| `NC0003: the correctly rounded math library is not here` | `CoreMath.nlib` was not copied beside `NativeCore.nlib` | Keep `CoreMath.nlib` beside `NativeCore.nlib` (both are written by `--emit-core`) |
| `NCP1006: lld-link failed: … permission denied` | Output `.exe` or `.dll` is still running or locked | Close the running process and rebuild |
| `NCP1005: the program has no entry point` | Building an executable (`--target exe`) without `Main` or top-level statements | Add `Main`/top-level statements, or pass `--emit-nlib`, `--target library`, or `--target dll` |
| `The filename, directory name, or volume label syntax is incorrect: '…\*.cs'` | Unexpanded wildcard in PowerShell or `cmd` | In PowerShell, run `ncs (Get-ChildItem *.cs).Name -o app.exe` |
| PowerShell error mentioning splatting operator `@` | Unquoted `@file.rsp` in PowerShell | Quote it: `ncs '@file.rsp'` |
| `ncs: unknown option -o app.exe` from a `.rsp` file | Option and value placed on the same line | Put `-o` on one line and `app.exe` on the next |
| Executable exits with `0xE0434352` | Unhandled exception | Build with `-O0` (or `-O2 -g`) to see file/line stack traces, or `--trace` to log every throw |
| Executable exits with `0xC0000005` or `0xC0000374` | Memory error (double-free, use-after-free, or null dereference) | Rebuild with `--trace -O0` to pinpoint the exact method and line ([section 10.5](#105-diagnosing-memory-bugs-and-throws-with---trace)) |
| Executable exits with `0xC0000135` silently | Missing imported DLL (e.g. `NativeCore.dll` or a `[LibraryImport]` DLL) | Place the missing DLL beside the executable or on `PATH` |
| Static fields have unexpected values at startup | Default static initialization runs in source-file order before `Main` | Pass `--first-use` for standard C# lazy initialization |
| Console window pops up behind a Windows GUI app | Built with default `--subsystem console` | Rebuild with `--subsystem windows --win32-manifest default` |

---

## 14. Environment variables at a glance

| Variable | Purpose | Example |
|---|---|---|
| `NATIVE_COMPILER_LLVM` | Root folder of LLVM 23.1.4 | `C:\ncp\toolchains\LLVM-23.1.4` |
| `NATIVE_COMPILER_CORE` | Folder containing `runtime\NativeCore` source | `C:\ncp\runtime\NativeCore` |
| `NATIVE_COMPILER_CORE_CACHE` | Core cache folder, or `off` | `C:\Temp\ncs-cache` |
| `NATIVE_COMPILER_LIBRARIES` | Transitive `.nlib` search folders (`;` separated) | `NativePascal=C:\Tools\ncp-dist\bin\rtl;C:\Libs` |
| `NATIVE_COMPILER_MACOS_SDK` | Path to Apple `MacOSX.sdk` for macOS linking | `C:\ncp\toolchains\MacOSX.sdk` |
| `NATIVE_COMPILER_LINUX_SYSROOT` | Path to glibc sysroot for Linux ELF cross-linking | `C:\ncp\toolchains\linux-sysroot-x64` |
| `NATIVE_COMPILER_MACOS_HOST` | SSH target for remote macOS test runs | `macbook-pro` |
| `NATIVE_COMPILER_FAULT_REPORT` | Set to `0` to silence runtime hardware fault reports | `0` |
| `NATIVE_COMPILER_DUMP_IR` | File path to dump pre-optimization LLVM IR | `C:\Temp\hello.ll` |

See [section 3.5](#35-environment-variables) for full defaults and behavior.

---

## 15. Known limitations

As of **2026-12-25**:

- **Target platforms:** Windows (`win-x64`, `win-arm64` preview, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31) are supported (`win-arm64` is cross-compiled and PE32+ binary-verified on x64 and labeled preview pending real ARM64 hardware testing; `win-x86` is cross-compiled from the 64-bit compiler and verified under WOW64; `linux-arm64` is verified under `qemu-aarch64`). `musl` Linux and a native 32-bit self-hosted compiler are not implemented.
- **No `.csproj` / MSBuild integration yet:** Pass sources, references, and options on the command line or via `@response.rsp` files.
- **Whole-program compilation (no incremental object caching):** Every executable build optimizes and links the reached module; use `--shared-core` and `--target library` to avoid recompiling `NativeCore` and stable libraries on every edit.
- **No warnings-as-errors flag:** `--nowarn` suppresses warnings, but there is no `-warnaserror` option yet.
- **`.resx` resources:** String entries only, in the invariant culture.
- **Response files & wildcards:** One argument per line with no quote-escaping; `ncs` does not expand `*` wildcards itself.
- **Debug info edge cases:** Enum fields inside class objects currently display as underlying integers in PDBs; outer-closure captured variables are nested under `$outer`.
- **Cross-language Pascal limits:** Pascal-only types (sets, static arrays, variant records, open arrays) and Pascal class properties/procedural types are rejected with `NCP1010` when called from C#; `InternalsVisibleTo` is not honoured across `.nlib` boundaries.
- **Language subset:** See the [Native C# Language Reference](Native-CSharp-Language-Reference.md) for the exact C#/.NET feature matrix.

---

## 16. Further reading

- [Getting Started with Native C#](Native-CSharp-Getting-Started.md) — step-by-step tutorial for your first native C# project.
- [Native C# Language Reference](Native-CSharp-Language-Reference.md) — memory model, lifetimes, interop, and exact differences from .NET C#.
- `Native.UI` (separate upcoming companion repository) — building native Windows desktop applications with Direct2D, MVVM, themes, `CodeEditor`, `FormDesigner`, and `.nuiform`.
- [npas User Manual](pascal/NPAS-User-Manual.md) — using Native Pascal and sharing `.nlib` / DLL libraries with C#.
- [Language Compatibility Matrix](conformance/language-compatibility-matrix.md) — feature-by-feature C# compatibility status.
- [Comprehensive Implementation Plan](NativeCSharp-Comprehensive-Implementation-Plan.md) — platform architecture and design decisions.
