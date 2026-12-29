# npas User Manual

`npas` is the Native Pascal compiler. It compiles Delphi 13–dialect Object Pascal source files (`.dpr`, `.pas`, and `.dpk`) into standalone native executables and dynamic libraries for Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`) that run with no .NET runtime, no garbage collector, no JIT, and no external Windows C runtime.

Part of the Native Compiler Platform (NCP), `npas` pairs the Aster Pascal parser and Native Pascal frontend with an LLVM 23.1.4 backend, linking PE/COFF images with `lld-link` on Windows, Mach-O images with `ld64.lld` (and `llvm-lipo` for universal binaries) on macOS, and ELF PIE executables and `.so` shared objects with `ld.lld` on Linux. Because `npas` shares the same intermediate representation (HNIR), ABI, and `.nlib` library format as `ncs` (the Native C# compiler), Pascal programs and C# programs can call each other's classes, generics, exceptions, and UI libraries natively without marshaling overhead.

This manual covers how to install and configure `npas`, run it from the command line, use its Delphi-compatible and platform options, build console apps, Windows GUI apps, `.nlib` units, shared-core and standalone DLLs/dylibs/`.so`s, and cross-platform binaries, work with the RTL and C# libraries, diagnose failures, and troubleshoot common issues. It describes `npas` as of **2026-12-25** (HNIR format 44, `.nlib` 7.0, ABI 9, LLVM 23.1.4).

For language rules and exact differences from Delphi 13, see the [Native Pascal Language Reference](pascal/Native-Pascal-Language-Reference.md) and [Native Pascal Dialect](pascal/Native-Pascal-Dialect.md). For a guided walkthrough of your first project, see [Getting Started with Native Pascal](pascal/Native-Pascal-Getting-Started.md). Native Windows desktop GUI libraries (`Native.UI.Windows`, `FormDesigner`, and `NuiformGen`) live in the separate upcoming `Native.UI` companion repository.

## Contents

1. [Overview](#1-overview)
2. [Quick start and common recipes](#2-quick-start-and-common-recipes)
3. [Setting up and installing](#3-setting-up-and-installing)
4. [The command line](#4-the-command-line)
5. [Inputs](#5-inputs)
6. [Outputs](#6-outputs)
7. [The build pipeline and `--timings`](#7-the-build-pipeline-and---timings)
8. [The run-time library and `CoreMath`](#8-the-run-time-library-and-coremath)
9. [Diagnostics and exit codes](#9-diagnostics-and-exit-codes)
10. [The produced executable](#10-the-produced-executable)
11. [Stage 1: the native `npas` compiler](#11-stage-1-the-native-npas-compiler)
12. [Performance notes](#12-performance-notes)
13. [Troubleshooting](#13-troubleshooting)
14. [Environment variables at a glance](#14-environment-variables-at-a-glance)
15. [Known limitations](#15-known-limitations)
16. [Further reading](#16-further-reading)

---

## 1. Overview

### 1.1 What `npas` builds

`npas` compiles your Pascal program, unit, or library sources together with the **Native Pascal run-time library** (`rtl\`, 67 Delphi-compatible units on Windows and 41 cross-platform POSIX units on macOS and Linux) and any native libraries (`.nlib` files — Pascal or C#) you reference. The compiler prunes unreachable code, specializes generics, lowers managed lifetimes, generates native machine code with LLVM, and links the result with no external Windows C runtime.

Depending on your source file and options, `npas` produces:

- **Standalone console executables** (default for a `program`) for Windows (`win-x64`, `win-arm64`, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), or Linux (`linux-x64`, `linux-arm64`).
- **Windows GUI executables** (`--subsystem windows --win32-manifest default`), including native desktop apps built with `Native.UI.Windows` or direct Win32 / COM APIs.
- **Native libraries (`.nlib`)** (`--emit-nlib`) holding portable HNIR code, Pascal interfaces (including generics), and cross-language declarations usable from both Native Pascal (`npas`) and Native C# (`ncs`).
- **Shared-core library DLLs / dylibs / `.so`s** (`--target library` for a `unit`) exporting Pascal types, routines, and descriptors for other NCP programs (Pascal or C#) to share at run time.
- **Standalone C-ABI DLLs / dylibs / `.so`s** (`library` source, or `--target dll`) exporting `exports` routines callable from Delphi, C, C++, Python, Rust, or .NET via standard `LoadLibrary` / `dlopen`.

### 1.2 Stage 0 and Stage 1

The compiler ships in two builds from the same source (`src\frontends\pascal\NativePascal.Compiler`) with identical command-line options and identical output:

| | Stage 0 (.NET build) | Stage 1 (Native build) |
|---|---|---|
| What it is | `npas` built by the .NET SDK, running on the .NET 10 runtime | `npas` compiled natively by `ncs` into `NativeCore.dll`, `NativeCompiler.Platform.dll`, and thin `npas.exe` (or `npas` + `.dylib`s on macOS) |
| Where | `src\frontends\pascal\NativePascal.Compiler\bin\Release\net10.0\npas.exe` | Pre-packaged in the distribution installers/archives (`bin\npas.exe` / `bin/npas`) or built by `tests\PascalNative` |
| Needs .NET at runtime | Yes (.NET 10 runtime) | No (zero .NET dependency) |
| Typical use | Fast day-to-day development in the repository | Standalone installation on machines without .NET |

Both builds share the same Aster parser, frontend, RTL, and LLVM backend, and generate byte-identical intermediate listings for the same source.

### 1.3 Native Pascal in one paragraph

Native Pascal implements the Delphi 13 Object Pascal dialect — programs, units, libraries, records, managed records, classes, interfaces (COM and reference-counted), generics, helpers, anonymous methods, exceptions, `{$R}` resources, `external` imports, and a broad Delphi-compatible RTL (`System`, `SysUtils`, `Classes`, `Generics.Collections`, `IOUtils`, `JSON`, `RegularExpressions`, `Threading`, `ZLib`, `Zip`, `Winapi.*`, and more) — compiled ahead of time via LLVM 23.1.4. Memory management stays Delphi's own: objects are freed explicitly (`Free`, `FreeAndNil`, `try ... finally`), while strings, dynamic arrays, interfaces, and anonymous methods are deterministically reference-counted. Anything the compiler cannot yet translate faithfully is refused at compile time (`NP0001`) rather than silently approximated.

---

## 2. Quick start and common recipes

### 2.1 Your first program

Save this file as `Hello.dpr`:

```pascal
program Hello;

{$APPTYPE CONSOLE}

var
  I: Integer;
begin
  WriteLn('Hello from Native Pascal!');
  for I := 1 to ParamCount do
    WriteLn('argument: ', ParamStr(I));
  ExitCode := ParamCount;
end.
```

Compile and run it (PowerShell on Windows):

```powershell
npas Hello.dpr
.\Hello.exe one "two words"
```

On every compilation, `npas` identifies itself with its two-line version banner before printing any diagnostics:

```text
npas 0.1 (2026.12.13.1011-a3e59ed) Native Pascal Compiler
(Native Compiler Platform: HNIR format 44, .nlib 7.0, ABI 9, LLVM 23.1.4)
```

Running `.\Hello.exe one "two words"` prints:

```text
Hello from Native Pascal!
argument: one
argument: two words
```

Because the RTL ships precompiled as `.nlib` files beside `npas` (`rtl\*.nlib`), compiling `Hello.dpr` finishes in well under a second.

### 2.2 Common recipes at a glance

| Goal | Command |
|---|---|
| Release console app (default `-O2`, no PDB) | `npas Hello.dpr -o Hello.exe` |
| Debug build (unoptimized `-O0`, PDB or `.dSYM` included) | `npas -O0 Hello.dpr -o Hello.exe` |
| Release build with debug symbols | `npas -O2 -g Hello.dpr -o Hello.exe` |
| Delphi-style unit/include paths and defines | `npas -Ulib;..\shared -Iinclude -DDEBUG -Ebin Main.dpr` |
| Windows GUI app (`Native.UI.Windows`, static `.nlib`) | `npas App.dpr -l Native.UI.Windows.nlib --subsystem windows --win32-manifest default -o App.exe` |
| Cross-compile for Windows ARM64 | `npas --platform win-arm64 Hello.dpr -o Hello-arm64.exe` |
| Cross-compile for Windows 32-bit (Win32) | `npas --platform win-x86 Hello.dpr -o Hello-x86.exe` |
| Build a macOS universal fat binary (`arm64` + `x86_64`) | `npas --platform macos-universal Hello.dpr -o Hello` |
| Cross-compile for Linux x64 or ARM64 | `npas --platform linux-x64 Hello.dpr -o Hello` |
| Precompile a Pascal unit into a `.nlib` | `npas Shapes.pas --emit-nlib Shapes.nlib` |
| Link a program against a Pascal or C# `.nlib` | `npas App.dpr -l Shapes.nlib -o App.exe` |
| Build a shared-core library DLL from a unit | `npas --target library Shapes.pas -o lib\Shapes.dll` |
| Build a standalone DLL from a `library` source | `npas MathLib.dpr -o MathLib.dll` |
| Compile Pascal and C# sources together in one step | `ncp PasApp.dpr CalcLib.cs -o PasApp.exe` |
| Precompile the RTL `.nlib`s for a target | `npas --build-rtl` |
| Diagnose double-frees and use-after-free bugs | `npas --trace -O0 App.dpr -o App.exe` |

---

## 3. Setting up and installing

You can either install a pre-built standalone distribution (no .NET or LLVM setup required) or build Stage 0 from source.

### 3.1 Installing a standalone distribution package

Pre-built standalone packages include native `npas`, `ncs`, `ncp`, LLVM 23.1.4, the precompiled Native Pascal RTL (`bin\rtl\`), `NativeCore.nlib`, `CoreMath.nlib`, and shared `bin\shared\NativeCore.dll` (Windows) — requiring no .NET runtime, Visual C++ runtime, or separate toolchain. (The Windows GUI framework `Native.UI.Windows`, `FormDesigner.exe`, and `NuiformGen.exe` ship in the separate `Native.UI` package.)

| Target | Installer | Relocatable archive | Debug symbols archive |
|---|---|---|---|
| Windows x64 | `ncp-dist.msi` | `ncp-dist.zip` | `ncp-dist-symbols.zip` |
| Windows ARM64 | `ncp-dist-win-arm64.msi` | `ncp-dist-win-arm64.zip` | `ncp-dist-win-arm64-symbols.zip` |
| macOS Apple Silicon (`arm64`) | `ncp-dist-macos-arm64.pkg` | `ncp-dist-macos-arm64.tar.gz` | `ncp-dist-macos-arm64-symbols.tar.gz` |
| macOS Intel (`x64`) | `ncp-dist-macos-x64.pkg` | `ncp-dist-macos-x64.tar.gz` | `ncp-dist-macos-x64-symbols.tar.gz` |
| Linux x64 (`glibc >= 2.31`) | `ncp-dist-linux-x64.deb`, `ncp-dist-linux-x64.rpm` | `ncp-dist-linux-x64.tar.gz` | `ncp-dist-linux-x64-symbols.tar.gz` |
| Linux ARM64 (`glibc >= 2.31`) | `ncp-dist-linux-arm64.deb`, `ncp-dist-linux-arm64.rpm` | `ncp-dist-linux-arm64.tar.gz` | `ncp-dist-linux-arm64-symbols.tar.gz` |

**Windows MSI installer (`ncp-dist.msi` / `ncp-dist-win-arm64.msi`):**

1. Double-click the `.msi` (or run `msiexec /i ncp-dist.msi`). Accept the license and choose an install folder (default: `C:\Program Files\Optimax\Native Compiler Platform`). For a silent install: `msiexec /i ncp-dist.msi /qn INSTALLFOLDER="D:\Tools\NCP"`.
2. The installer appends `bin` to the system `PATH`. Open a new terminal window and run `npas --version`.
3. Verify the installation by running `"C:\Program Files\Optimax\Native Compiler Platform\check.cmd" %TEMP%\ncp-check` (pass a writable results folder).
4. Uninstall from Settings > Apps ("Native Compiler Platform") or `msiexec /x ncp-dist.msi`.

**Windows relocatable ZIP (`ncp-dist.zip` / `ncp-dist-win-arm64.zip`):**

```powershell
tar -xf ncp-dist.zip -C C:\Tools
$env:PATH = "C:\Tools\ncp-dist\bin;$env:PATH"
npas --version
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
npas --version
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
npas --version
~/tools/ncp-dist-linux-x64/check.sh
```

**Package layout (Windows):**

| Path | Contents |
|---|---|
| `bin\npas.exe`, `bin\ncs.exe`, `bin\ncp.exe` | Native Pascal, Native C#, and mixed-language compilers |
| `bin\NativeCompiler.Platform.dll`, `bin\NativeCore.dll` | Shared compiler platform (the only image importing `LLVM-C.dll`) and shared runtime DLL |
| `bin\LLVM-C.dll` | LLVM 23.1.4 shared library |
| `bin\rtl\` | Native Pascal run-time library `.pas` sources and precompiled `.nlib` units |
| `bin\NativeCore.nlib`, `bin\CoreMath.nlib` | Pre-built native core (for C# interop) and correctly rounded math library (`Sin`, `Ln`, `System.Math`) |
| `bin\shared\NativeCore.dll`, `bin\shared\NativeCore.nlib` | Pre-built shared native core DLL and matching `.nlib` for external `--shared-core` libraries (such as `Native.UI`) |
| `toolchains\LLVM-23.1.4\bin\` | `LLVM-C.dll`, `lld-link.exe`, `llvm-dlltool.exe` |
| `License.txt`, `THIRD-PARTY-NOTICES.md` | MIT license with compiled-program exception and third-party notices |
| `check.cmd`, `programs\` | Self-contained verification suite |

Windows distributions require **Windows 10 version 1903 or later**. macOS distributions default to **macOS 13.0 Ventura or later** (adjustable via `--macos-version`) and require Apple's `MacOSX.sdk` (from Xcode or Command Line Tools) for linking. Linux distributions require **glibc 2.31 or later** and C development CRT objects (`libc6-dev` / `glibc-devel`) for native linking. Leave `NATIVE_PASCAL_RTL`, `NATIVE_COMPILER_LLVM`, and `NATIVE_COMPILER_CORE` unset when using a distribution package so the packaged copies are used automatically.

### 3.2 Building Stage 0 from source

**Requirements:**

| Requirement | Purpose |
|---|---|
| Windows (`win-x64` / `win-arm64`), macOS (`arm64` / `x64`), or Linux (`x64` / `arm64`) | Host OS for building and running `npas` |
| .NET 10 SDK (or newer SDK targeting `net10.0`) | Builds and runs Stage 0 |
| LLVM 23.1.4 | Code generation and linking |
| Git Bash (Windows) or `bash` (macOS) | Runs `tools/fetch-toolchains.sh` |
| Network access (first setup only) | Downloads LLVM 23.1.4 and restores NuGet packages |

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

`fetch-toolchains.sh` downloads the pinned LLVM 23.1.4 archive into `toolchains\downloads\`, verifies Windows archives against their SHA-256 checksums, and extracts into `toolchains\LLVM-23.1.4` (or `toolchains\LLVM-23.1.4-win-arm64` when cross-fetched on x64).

Building `src\frontends\pascal\NativePascal.Compiler` places Stage 0 at `src\frontends\pascal\NativePascal.Compiler\bin\Release\net10.0\npas.exe`, copies the 67 RTL `.pas` units into `rtl\` beside it, and runs `npas --build-rtl` automatically so all RTL `.nlib` units are ready immediately.

**LLVM 23.1.4 files used by `npas`:**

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

### 3.3 How `npas` locates its files

`npas` searches relative to its own executable directory (never the current working directory), so you can add its folder to `PATH` and run it from anywhere:

| Resource | Default search order | Override |
|---|---|---|
| LLVM 23.1.4 toolchain | `toolchains\LLVM-23.1.4` in `npas`'s folder or any parent folder | `NATIVE_COMPILER_LLVM` |
| Run-time library (`rtl\`) | `--rtl`, then `rtl\` beside `npas` (with target subfolder `rtl\<platform>\` for cross-targets), then `NATIVE_PASCAL_RTL` | `--rtl`, `NATIVE_PASCAL_RTL` |
| Math library (`CoreMath.nlib`) | `--library-path`, then `NATIVE_COMPILER_LIBRARIES`, then `rtl\` beside `npas`, then beside `npas`, then `NativeCore.cache` (`runtime\NativeCore.cache` above `npas`) | `-l`, `--library-path`, `NATIVE_COMPILER_LIBRARIES`, `NATIVE_COMPILER_CORE_CACHE` |
| Native core (`NativeCore.nlib`, for C# libraries) | Explicit `-l`, then `--library-path` / `NATIVE_COMPILER_LIBRARIES` by hash, then beside `npas`, then newest non-symbol core in `NativeCore.cache` | `-l`, `--library-path`, `NATIVE_COMPILER_CORE_CACHE` |
| Transitive `.nlib` dependencies | `--library-path` (in order), then `NATIVE_COMPILER_LIBRARIES`, then `rtl\` beside `npas`, then beside `npas` | `--library-path`, `NATIVE_COMPILER_LIBRARIES` |
| macOS SDK sysroot | `--macos-sdk`, then `NATIVE_COMPILER_MACOS_SDK`, then `toolchains\MacOSX.sdk` (or `xcrun --show-sdk-path` on macOS) | `--macos-sdk`, `NATIVE_COMPILER_MACOS_SDK` |
| Linux glibc sysroot | `--linux-sysroot`, then `NATIVE_COMPILER_LINUX_SYSROOT`, then `toolchains/linux-sysroot-<arch>` (or `/` on matching Linux hosts) | `--linux-sysroot`, `NATIVE_COMPILER_LINUX_SYSROOT` |

### 3.4 Running a copied Stage 0 folder outside the repository

If you copy Stage 0's output folder outside the checkout, keep `rtl\` beside `npas.exe` (or set `NATIVE_PASCAL_RTL`) and point `NATIVE_COMPILER_LLVM` at the LLVM 23.1.4 folder. If your programs use transcendental math (`Sin`, `Ln`, `System.Math`) or C# libraries, copy `CoreMath.nlib` (and `NativeCore.nlib`) beside `npas.exe` as well:

```powershell
$env:NATIVE_COMPILER_LLVM = "C:\ncp\toolchains\LLVM-23.1.4"
$env:NATIVE_PASCAL_RTL    = "D:\Tools\npas\rtl"
npas Hello.dpr
```

### 3.5 Environment variables

| Variable | Value | Effect | Default when unset |
|---|---|---|---|
| `NATIVE_COMPILER_LLVM` | Folder path | Root of the LLVM 23.1.4 toolchain (`bin\` underneath). Not required for `--emit-nlib` or `--build-rtl` (which do not link). | `toolchains\LLVM-23.1.4` above `npas` |
| `NATIVE_PASCAL_RTL` | Folder path | Folder containing the Pascal RTL `.pas` and `.nlib` units. Overridden by `--rtl`. | `rtl\` beside `npas` |
| `NATIVE_COMPILER_LIBRARIES` | `[NAME=]<folder>` list (`;` separated) | Extra search folders for transitive `.nlib` dependencies after `--library-path` and before `rtl\` beside `npas`. | None |
| `NATIVE_COMPILER_CORE_CACHE` | Folder path or `off` | Cache folder where `CoreMath.nlib`, `NativeCore.nlib`, and `<key>-dll\` shared cores are looked up. `off` disables cache lookups. | `runtime\NativeCore.cache` above `npas` |
| `NATIVE_COMPILER_MACOS_SDK` | Folder path | Path to Apple's `MacOSX.sdk` sysroot for macOS linking. | `toolchains\MacOSX.sdk` or `xcrun` |
| `NATIVE_COMPILER_LINUX_SYSROOT` | Folder path | Path to a glibc sysroot for Linux ELF cross-linking. | `toolchains/linux-sysroot-<arch>` or `/` on Linux |
| `NATIVE_COMPILER_MACOS_HOST` | SSH target | Remote macOS host used by `tools\MacOs` and macOS test harnesses. | None |
| `NATIVE_PASCAL_VERBOSE` | Any value except `0` | Read at run time by compiled Pascal programs: adds thread ID, image path, module+offset, and PDB diagnostics to unhandled exception reports ([section 10.4](#104-unhandled-exceptions-stack-traces-and-native_pascal_verbose)). | Disabled |
| `NATIVE_COMPILER_FAULT_REPORT` | `0` to disable | Read at run time by compiled programs. Unhandled hardware faults print a stack/register report to stderr by default; set to `0` to silence. | Enabled |
| `NATIVE_COMPILER_DUMP_IR` | File path | Diagnostic: writes pre-optimization LLVM IR text to this file on every build. | Not written |

---

## 4. The command line

### 4.1 Synopsis

```text
npas [options] <program.dpr | unit.pas | library.dpr>... [@<file>]...
```

Options and source files may appear in any order. The first source file is the main source — its heading (`program`, `library`, or `unit`) determines what is built unless `--emit-nlib` is given. Additional source files on the command line make their folders searchable for `uses` clauses automatically. At least one source file is required unless linking from `.nlib` files alone or running a standalone command (`--build-rtl`, `--show-nlib`, `--version`, `--help`).

### 4.2 Options summary

| Option | Argument | Default | Meaning |
|---|---|---|---|
| `-o`, `--out` | `<file>` | First source's path with `.exe` (Windows), no ext (macOS/Linux), or `.dll`/`.dylib`/`.so` | Output executable, DLL/dylib/`.so`, or `.nlib` path (overrides `-E`) |
| `-E`, `--output-folder` | `<folder>` | First source's folder | Output folder for the executable or DLL (Delphi-compatible; supports joined `-Ebin`) |
| `-O2` / `-O0` | | `-O2` | Optimize with LLVM `default<O2>`, or disable optimization (`-O0`) |
| `-g`, `--debug`, `--no-debug` | | On at `-O0`, off at `-O2` | Emit debug symbols (`.pdb` on Windows, `.dSYM` on macOS, DWARF v4 on Linux) or omit them |
| `--debug-static-names` | `dotted` \| `cpp` | `dotted` | Format of global variable names in PDB (`Main.Count` vs. `Main::Count`) |
| `--platform` | `win-x64`, `win-arm64`, `win-x86`, `macos-arm64`, `macos-x64`, `macos-universal`, `linux-x64`, `linux-arm64` | Host platform | Target OS and CPU architecture |
| `--macos-version` | `<ver>` | `13.0` | Minimum macOS deployment version (macOS targets only) |
| `--macos-sdk` | `<folder>` | `NATIVE_COMPILER_MACOS_SDK` / `toolchains\MacOSX.sdk` | Path to `MacOSX.sdk` sysroot for macOS linking |
| `--linux-sysroot` | `<folder>` | `NATIVE_COMPILER_LINUX_SYSROOT` / `toolchains/linux-sysroot-<arch>` / `/` | Path to Linux glibc sysroot for ELF linking |
| `--subsystem` | `console` \| `windows` | `console` | Windows PE subsystem (`windows` hides the console window for GUI apps) |
| `--win32res` | `<file.res>` | None | Link a compiled Win32 `.res` resource file into the Windows image (repeatable) |
| `--win32-manifest` | `<file>` \| `default` | None | Embed a Windows `RT_MANIFEST` XML (`default` enables ComCtl32 v6 + Per-Monitor V2 DPI) |
| `--target` | `exe` \| `library` \| `dll` | Determined by first source | Verify target kind (`exe` for `program`, `library` for `unit`, `dll` for `library`) |
| `-U`, `--unit-path` | `<folders>` | Program's folder, then `rtl\` | Unit search folders, `;` separated (repeatable; supports joined `-Ulib;..\shared`) |
| `-I`, `--include-path` | `<folders>` | Including file's folder | Include file search folders for `{$I}` / `{$INCLUDE}` (repeatable; joined `-Iinc`) |
| `-R`, `--resource-path` | `<folders>` | Including file's and unit's folder | Resource search folders for `{$R}` / `{$RESOURCE}` (repeatable; joined `-Rres`) |
| `-D`, `-d`, `--define` | `<symbols>` | Predefined target symbols | Conditional symbols, `;` or `,` separated (repeatable; `-D` supports joined `-DDEBUG`) |
| `-l`, `--library` | `<file.nlib>` | None | Native library (Pascal unit or C# library) to bind against and join (repeatable) |
| `--reference` | `[NAME=]<file.nlib>` | None | Native library like `-l`, placed under module name `NAME` (repeatable) |
| `--library-path` | `[NAME=]<folder>` | `NATIVE_COMPILER_LIBRARIES`, then `rtl\` | Folder searched for transitive `.nlib` dependencies (repeatable) |
| `--emit-nlib` | `<file.nlib>` | None | Compile first source (`unit` or `program`) into a portable `.nlib` and exit |
| `--nlib-version` | `<version>` | `0.0` | Version string recorded in a written `.nlib` manifest |
| `--show-nlib` | `<file.nlib>` | | Print a `.nlib`'s manifest, sections, declarations, and Pascal view, then exit |
| `--shared-core` | `<folder>` | Off (auto for `--target library`) | Link against `NativeCore.dll` / `libNativeCore.dylib` in `<folder>` |
| `--rtl` | `<folder>` | `rtl\` beside `npas`, or `NATIVE_PASCAL_RTL` | Folder containing the Native Pascal run-time library |
| `--rtl-sources` | | Off | Compile all RTL units from `.pas` source instead of using precompiled `.nlib`s |
| `--build-rtl` | | | Precompile all RTL units for the target `--platform` to `.nlib`s and exit |
| `--past-unit-errors` | | Off | Continue compiling past a failed used unit (still reports `F2063` and fails the build) |
| `--stack` | `<bytes>` | `1048576` (1 MB) | Stack reserve size in bytes |
| `--partitions` | `<n>` | Auto (`1`, or more for huge modules) | Split backend optimization/codegen across `n` parallel partitions |
| `--keep-object` | | Off | Keep generated `.obj` / `.o` object files beside the output |
| `--map` | | Off | Write a linker map (`<name>.map`) beside the output (no code change) |
| `--trace` | | Off | Diagnostic build: logs initializers and catches double-free/use-after-free; writes `.map` |
| `--timings` | | Off | Print elapsed time for each compiler stage |
| `--progress` | | Off | Print stage start/end timestamps and committed memory while compiling |
| `--regions` / `--no-regions` | | `--no-regions` | Native `npas` only: free each stage's region when it ends (`--regions`), or keep until exit (default) |
| `--repeat` | `<n>` | `1` | Run the build `n` times in one process (for memory/region diagnostics) |
| `--emit-hnir` / `--emit-lnir` | `<path>` | Off | Write text HNIR (`.hnir`, `.specialized.hnir`) or LNIR (`.lnir`) listings |
| `--listings-without-spans` | | Off | Omit source file/line annotations from HNIR/LNIR listings |
| `@<file>` | | | Read additional arguments from a response file, one per line |
| `--version` | | | Print compiler version banner and exit 0 |
| `-h`, `--help`, `-?`, `/?` | | | Print usage help and exit 0 |

### 4.3 Options in detail (with examples)

#### Output path and folder: `-o`, `--out`, `-E`, `--output-folder`

`-o` sets the exact output file path. `-E` sets an output folder (creating it if needed) and names the binary after the first source file, just like Delphi's `dcc64`. If both `-E` and `-o` are passed, `-o` wins.

```powershell
# Writes bin\Main.exe (creating bin\ if needed)
npas -Ebin Main.dpr

# Exact output path (overrides -E)
npas Main.dpr -o build\myapp.exe
```

- On Windows, `-o` is used literally: `-o myapp` creates a file named `myapp` without `.exe`.
- If the output `.exe` or `.dll` is currently running on Windows, linking fails with `NCP1006` (`permission denied`). Close the running process and rebuild.

#### Optimization: `-O2` and `-O0`

`-O2` (the default) runs LLVM's `default<O2>` pipeline and produces compact, fast native code. `-O0` skips optimization for faster compilation and unoptimized step-through debugging. Only `-O0` and `-O2` exist (`-O1`, `-O3`, and `-Os` are rejected). If both are passed, the last one wins.

Target CPUs are `x86-64` (for `win-x64`, `macos-x64`, and `linux-x64`), `pentium4` with SSE2 (for `win-x86`), `generic` ARM64 (for `win-arm64` and `linux-arm64`), and `apple-m1` (for `macos-arm64`).

```powershell
npas -O0 App.dpr -o App-debug.exe    # unoptimized + PDB by default
npas -O2 App.dpr -o App-release.exe  # optimized, no PDB by default
```

#### Debug information: `-g`, `--debug`, `--no-debug`, `--debug-static-names`

By default, debug symbols are **on at `-O0`** and **off at `-O2`**. Pass `-g` (`--debug`) to add symbols to an `-O2` build, or `--no-debug` to omit them from an `-O0` build. Enabling `-g` never alters the generated machine code.

- **Windows:** writes `<name>.pdb` beside the executable or DLL, containing routines (including RTL routines), source lines, and variables: locals, parameters, `Self`, `Result`, inline `var`s, `for var` variables, `on E: Exception do` variables, and variables captured by nested routines or anonymous methods (accessible through `$frame` / `$given` and `outer$`). Routines compiled under `{$L-}` or `{$D-}` keep their source lines but omit local variable records.
- **macOS:** invokes `dsymutil` to emit `<name>.dSYM` beside the binary (and merges DWARF for universal binaries).
- **Precompiled units:** a `.nlib` built with `--emit-nlib` preserves source line info, so a program built with `-g` against it still gets unit lines and variables without needing the unit's `.pas` source.
- **`--debug-static-names <dotted|cpp>`:** by default (`dotted`), global variables are recorded as `Main.Count`. Pass `--debug-static-names cpp` to emit `Main::Count` so Visual Studio's C++ Watch window evaluates them directly.

```powershell
# Release build with full PDB and Visual Studio C++ global variable names
npas -O2 -g --debug-static-names cpp App.dpr -o App.exe
```

Relative source paths are recorded under the canonical root `X:\ncp\` (for example `X:\ncp\Hello.dpr`) so identical sources built in different directories produce reproducible PDBs.

#### Delphi options: `-U`, `-I`, `-D`, `-R`, `-E`, and `--past-unit-errors`

The five Delphi-style flags `-U`, `-I`, `-D`, `-R`, and `-E` accept their value either as the next argument (`-U lib`) or joined directly (`-Ulib`, matching `dcc64` scripts):

```powershell
npas -Ulib;..\shared -Iinclude -Rresources -DDEBUG;TRACE -Ebin Main.dpr
npas -U lib -U ..\shared -I include -R resources -D DEBUG -E bin Main.dpr
```

- **`-U` / `--unit-path`:** adds folders searched for `uses` units after the program's folder and other command-line sources' folders, and before `rtl\`. Relative folders are resolved from the current working directory.
- **`-I` / `--include-path`:** adds folders searched for `{$I name}` and `{$INCLUDE name}` after the folder of the file containing the directive.
- **`-R` / `--resource-path`:** adds folders searched for `{$R name}` and `{$RESOURCE name}` after the folder of the file containing the directive and its unit's folder.
- **`-D` / `-d` / `--define`:** defines conditional symbols for `{$IFDEF}`, `{$IFNDEF}`, and `{$IF Defined(...)}` (matched case-insensitively).
- **`--past-unit-errors`:** by default (matching `dcc64`), `npas` stops at the first used unit that fails to compile with semantic errors. With `--past-unit-errors`, `npas` still reports `F2063` and fails the build, but continues compiling subsequent units and the program so you can inspect all errors in one pass. (Syntax errors in a used unit still stop immediately.)

#### Cross-platform targets: `--platform`, `--macos-version`, `--macos-sdk`

`npas` defaults to the host platform and cross-compiles to any supported target:

| `--platform` | Output format | Predefined symbols (in addition to `NATIVEPASCAL`, `UNICODE`, `CONDITIONALEXPRESSIONS`, `DCC`, `VER370`) | Notes |
|---|---|---|---|
| `win-x64` | PE32+ x86-64 (`.exe` / `.dll`) | `MSWINDOWS`, `WIN64`, `CPUX64`, `CPU64BITS` | Windows SEH, `lld-link`, `.pdb`, 67 RTL units |
| `win-arm64` | PE32+ ARM64 (`.exe` / `.dll`) | `MSWINDOWS`, `WIN64`, `CPUARM64`, `CPU64BITS` | Windows ARM64 SEH, `lld-link`, `.pdb`, 67 RTL units (`TOSVersion.Architecture = arARM64`) |
| `win-x86` | PE32 x86 (`pentium4`/SSE2, `.exe` / `.dll`) | `MSWINDOWS`, `WIN32`, `CPU386`, `CPUX86`, `CPU32BITS` | Zero-CRT Win32 `FS:[0]` SEH (`_except_handler3`), `lld-link /machine:x86 /largeaddressaware`, `.pdb`, 67 RTL units in `rtl\win-x86\`, 4-byte pointers (`NativeInt = Integer`, `Extended = Double`), `stdcall`/`cdecl`/`safecall`/`pascal` on imports/exports/COM/callbacks, `TOSVersion.Architecture = arIntelX86`, runs natively via WOW64 on 64-bit Windows |
| `macos-arm64` | Mach-O arm64 | `MACOS`, `MACOS64`, `POSIX`, `CPUARM64`, `CPU64BITS` | Itanium/DWARF EH, `ld64.lld`, ad-hoc codesigned, 41 POSIX RTL units |
| `macos-x64` | Mach-O x86_64 | `MACOS`, `MACOS64`, `POSIX`, `CPUX64`, `CPU64BITS` | Itanium/DWARF EH, `ld64.lld`, 41 POSIX RTL units |
| `macos-universal` | Fat Mach-O (`arm64` + `x86_64`) | Per-slice above | Builds both slices and joins with `llvm-lipo` |
| `linux-x64` | ELF64 x86-64 (PIE / `.so`) | `LINUX`, `LINUX64`, `POSIX`, `POSIX64`, `UNIX`, `CPUX64`, `CPU64BITS` | Itanium/DWARF EH, `ld.lld`, DWARF v4, 41 POSIX RTL units |
| `linux-arm64` | ELF64 aarch64 (PIE / `.so`) | `LINUX`, `LINUX64`, `POSIX`, `POSIX64`, `UNIX`, `CPUARM64`, `CPU64BITS` | Itanium/DWARF EH, `ld.lld`, DWARF v4, 41 POSIX RTL units |

`CONSOLE` is also defined from `{$APPTYPE CONSOLE}` onward.

Examples:

```powershell
# Precompile Win32 RTL once into rtl\win-x86\, then build & run on WOW64
npas --platform win-x86 --build-rtl
npas --platform win-x86 Hello.dpr -o Hello-x86.exe
.\Hello-x86.exe

# Precompile ARM64 RTL once, then cross-compile for Windows ARM64
npas --platform win-arm64 --build-rtl
npas --platform win-arm64 Hello.dpr -o Hello-arm64.exe

# Cross-compile for macOS Apple Silicon from Windows (with staged SDK)
npas --platform macos-arm64 --build-rtl
npas --platform macos-arm64 --macos-version 14.0 `
    --macos-sdk C:\ncp\toolchains\MacOSX.sdk `
    Hello.dpr -o Hello-macos
```

```bash
# On macOS: build a universal binary for both Apple Silicon and Intel Macs
npas --platform macos-arm64 --build-rtl
npas --platform macos-x64 --build-rtl
npas --platform macos-universal --macos-version 13.0 Hello.dpr -o Hello
file Hello
```

`--platform macos-universal` produces executables and dylibs, not `.nlib` files (use `macos-arm64` or `macos-x64` with `--emit-nlib` and `--build-rtl`).

#### Windows GUI apps: `--subsystem`, `--win32-manifest`, `--win32res`

By default, Windows executables use the `console` subsystem (opening a console window if launched from Explorer). For desktop GUI applications, pass `--subsystem windows` and `--win32-manifest default` (which embeds an `RT_MANIFEST` enabling Windows ComCtl32 v6 modern visual styles and Per-Monitor V2 high-DPI awareness). Pass `--win32res <file.res>` (or use `{$R ...}` in source) to embed custom icons or version resources compiled with `rc.exe` or `llvm-rc`.

Native Pascal consumes `Native.UI.Windows.nlib` directly — C# events project as `Add<Event>` / `Remove<Event>` methods, `ref` event structs project as `var` parameters, value-type constructors project as `.Create(...)`, and Pascal reserved words such as `Label` are escaped with `&` (`&Label`).

Example — `GuiHello.dpr` using `Native.UI.Windows`:

```pascal
program GuiHello;

uses
  System.SysUtils,
  Native.UI.Windows,
  Native.UI.Windows.Controls,
  Native.UI.Windows.Drawing;

type
  TMainForm = class(Native.UI.Windows.Form)
  private
    FLabel: Native.UI.Windows.Controls.&Label;
    FInput: Native.UI.Windows.Controls.TextBox;
    FClicks: Integer;
    procedure OnGreetClick(Sender: Native.UI.Windows.Component);
  public
    constructor Create; reintroduce;
  end;

constructor TMainForm.Create;
var
  Stack: Native.UI.Windows.Controls.StackPanel;
  Btn: Native.UI.Windows.Controls.Button;
begin
  inherited Create(nil);
  Text := 'Hello Native.UI.Windows';
  Size := Native.UI.Windows.Drawing.Size.Create(420, 200);
  StartPosition := Native.UI.Windows.FormStartPosition.CenterScreen;
  Padding := Native.UI.Windows.Drawing.Padding.Create(12);

  Stack := Native.UI.Windows.Controls.StackPanel.Create(Self);
  Stack.Dock := Native.UI.Windows.Dock.Fill;
  Stack.Spacing := 8;
  Stack.Parent := Self;

  FLabel := Native.UI.Windows.Controls.&Label.Create(Self);
  FLabel.Text := 'Enter your name:';
  FLabel.Parent := Stack;

  FInput := Native.UI.Windows.Controls.TextBox.Create(Self);
  FInput.PlaceholderText := 'Type here...';
  FInput.Height := 26;
  FInput.Parent := Stack;

  Btn := Native.UI.Windows.Controls.Button.Create(Self);
  Btn.Text := 'Greet';
  Btn.IsDefault := True;
  Btn.AddClick(OnGreetClick);
  Btn.Parent := Stack;
  AcceptButton := Btn;
end;

procedure TMainForm.OnGreetClick(Sender: Native.UI.Windows.Component);
var
  Who: string;
begin
  Inc(FClicks);
  Who := Trim(FInput.Text);
  if Who = '' then Who := 'World';
  FLabel.Text := Format('Hello, %s! (clicks: %d)', [Who, FClicks]);
end;

var
  MainForm: TMainForm;
begin
  MainForm := TMainForm.Create;
  Native.UI.Windows.Application.Run(MainForm);
end.
```

Compile and run it:

```powershell
npas GuiHello.dpr `
    -l Native.UI.Windows.nlib `
    --subsystem windows --win32-manifest default `
    -O2 -o GuiHello.exe
.\GuiHello.exe
```

You can also design forms declaratively in `.nuiform` XML and generate Native Pascal units with `NuiformGen.exe Form.nuiform --lang pas --unit MyFormUnit -o MyFormUnit.pas` (from the separate upcoming `Native.UI` companion repository).

#### Native libraries (`.nlib`): `--emit-nlib`, `-l`, `--reference`, `--library-path`, `--nlib-version`, `--show-nlib`

A Pascal unit (or program) can be compiled once into a portable `.nlib` file (`.nlib` format 7.0) — the NCP equivalent of a Delphi `.dcu`, usable from both `npas` and `ncs`:

```powershell
# Compile a chain of Pascal units into .nlib files
npas Base.pas   --emit-nlib lib\Base.nlib   --nlib-version 1.0
npas Middle.pas --emit-nlib lib\Middle.nlib --nlib-version 1.0 `
    -l lib\Base.nlib

# Build a program against them (deps found via --library-path)
npas Top.dpr -l lib\Middle.nlib --library-path lib -o Top.exe

# Inspect a .nlib's manifest, dependencies, declarations, and Pascal view
npas --show-nlib lib\Middle.nlib
```

Key behaviors:

- **What a unit's `.nlib` stores:** its HNIR code, its exact Pascal `interface` text plus its implementation `uses` clause (preserving overloads, properties, default parameters, and initialization order), its generic routine/method bodies (for instantiation by callers), embedded include files used in the interface, cross-language declarations, and content hashes of every unit it was compiled against.
- **No toolchain required:** `--emit-nlib` emits HNIR and declarations only, without invoking LLVM or the linker. Only a `unit` or `program` can be emitted as a `.nlib` (a `library` or `package` is refused with `NP0001`).
- **Source-free linking:** when you compile a `program` to a `.nlib` (`npas App.dpr --emit-nlib App.nlib`), either `npas` or `ncs` can link the final executable from `.nlib` files alone with no source files on the command line:

```powershell
npas -l App.nlib -l lib\Middle.nlib --library-path lib -o App.exe
```

- **Disambiguating two units with the same name (`--reference NAME=...`):** when two vendors ship units with the same name (`Awesome.Text`), assign each a distinct module name with `--reference` and qualify them (or alias them with `as`) in your `uses` clause:

```powershell
npas App.dpr `
    --reference VendorA=a\Awesome.Text.nlib `
    --reference VendorB=b\Awesome.Text.nlib `
    -o App.exe
```

```pascal
uses
  VendorA.Awesome.Text as TextA,
  VendorB.Awesome.Text as TextB;
begin
  TextA.DoThis;
  TextB.DoThis;
end.
```

You can also name a `.nlib` directly in an `in` clause (`uses Awesome.Text in 'VendorA.nlib' as TextA;`). Referencing an ambiguous unit by its bare name raises `NP0004`; omitting a required module alias for a multi-module dependency raises `NP0008`.

#### Using C# libraries and `NativeCore` from Pascal

Any Native C# `.nlib` (built with `ncs --emit-nlib`) can be passed directly to `npas` with `-l` or `--reference NAME=...`. Each C# namespace appears to Pascal as a unit of that name, and `NativeCore.nlib` is loaded automatically by hash when needed:

```powershell
# Build a C# library with ncs, then consume it from Pascal
ncs --emit-nlib Shapes.nlib Shapes.cs
npas App.dpr -l Shapes.nlib -o App.exe
```

```pascal
program App;

uses
  System.IO,
  Shapes,
  NativeCore.System.Threading as CsThreading;

var
  C: Circle;
begin
  System.Console.WriteLine('Using C# from Native Pascal');
  WriteLn(NativeCore.System.Math.Sqrt(2.0):0:4);
  if &File.Exists('App.dpr') then
    WriteLn('Found source file');

  C := Circle.Create(2.5);
  try
    WriteLn('Area = ', C.Area:0:2);
  finally
    C.Free;
  end;
end.
```

Key interop rules:

- **Pascal units win on name collision:** `System`, `System.Math`, `System.Threading`, and any Pascal unit on `-U` resolve to Pascal first. Prefix with the module name (`NativeCore.System.Math`, `Vendor.Shapes.Circle`) to reach a shadowed C# namespace. Qualified member access also falls through into C#'s namespace when Pascal's unit has no member of that name (`System.Console.WriteLine`).
- **Primitive types unify:** C#'s `string` (`System.&String`), `int` (`Int32`), `bool`, `char`, `byte`, `long`, `ulong`, `float`, `double`, `sbyte`, `short`, `ushort`, `uint`, `nint`, and `nuint` are identical to Pascal's `string`, `Integer`, `Boolean`, `Char`, `Byte`, `Int64`, `UInt64`, `Single`, `Double`, `ShortInt`, `SmallInt`, `Word`, `Cardinal`, `NativeInt`, and `NativeUInt` with zero conversion.
- **Objects, structs, generics, inheritance, and interfaces:** Pascal instantiates C# classes with `.Create(...)` and frees them with `.Free` (running C#'s `~C()`), uses C# structs as records, uses C# generics directly (`List<Integer>`, `Dictionary<string, Integer>`, `Helpers.Echo<Integer>(42)`), derives Pascal classes from C# classes (including constructed C# generics like `TMyBox = class(Box<Integer>)`), and implements C# interfaces without needing `_AddRef`/`_Release`.
- **Unified exceptions:** when C# libraries or `NativeCore` are joined, `System.SysUtils.Exception` and C#'s `System.Exception` unify into a single class hierarchy (`EDivByZero`/`DivideByZeroException`, `EInvalidCast`/`InvalidCastException`, `EAccessViolation`/`NullReferenceException`, etc.) — `on E: Exception do` catches C# exceptions and `raise MyCsError.Create('...')` works across both languages and across DLL boundaries.
- **Inspecting the generated Pascal view:** run `npas --show-nlib Shapes.nlib` to print the exact Pascal unit declarations `npas` synthesizes for any C# `.nlib`. Any C# construct Pascal cannot use (such as `Span<T>` ref structs or generic delegates) is reported cleanly with `NP0007`.

#### Mixed Pascal + C# builds (`ncp`) and using Pascal units from C#

Use the unified **`ncp`** driver to compile Pascal (`.dpr`, `.pas`, `.dpk`), C# (`.cs`), and `.nlib` files in a single command — no manual `.nlib` orchestration needed:

```powershell
# Pascal program calling a C# library
ncp PasApp.dpr CalcLib.cs -o PasApp.exe

# C# program calling a Pascal unit
ncp CSharpApp.cs GeoUnit.pas -o App.exe

# Mixed GUI app using Native.UI.Windows
ncp --subsystem windows --win32-manifest default `
    -l Native.UI.Windows.nlib `
    Helper.pas MainForm.cs -o MixedApp.exe
```

When Pascal provides a `program` or `library`, `ncp` compiles the C# files into a `.nlib` first and builds Pascal against it; when Pascal provides only `unit` files, `ncp` compiles each Pascal unit in `uses` dependency order into `.nlib`s and builds C# against them.

From C#, a Pascal unit `Shapes.Geometry` exposes its types in namespace `Shapes.Geometry` and its routines, variables, and constants on static class `Shapes.Geometry.Unit`. C# can instantiate Pascal classes with `new TShape(2)`, call `Free()`, derive C# classes from Pascal classes, implement Pascal interfaces (on `TInterfacedObject` subclasses), and share dynamic arrays and exceptions natively. See the [ncs User Manual](NCS-User-Manual.md) for C#-side examples.

#### Shared core and library DLLs: `--target library`, `--shared-core`

Use `--target library` to compile a Pascal `unit` into a dynamically loaded **object-ABI library DLL** (or `.dylib` on macOS) that shares `NativeCore.dll` and exports full types, vtables, RTTI, and functions to other Pascal or C# programs:

```powershell
# 1. Pre-build NativeCore.dll once (or use bin\ from a distribution)
ncs --emit-core-dll core\NativeCore.dll

# 2. Build a Pascal unit as a shared-core library DLL
npas --target library --shared-core core `
    Shapes.pas -o lib\Shapes.dll
# Writes Shapes.dll, Shapes.nlib, Shapes.lib, and Shapes.exports in lib\

# 3. Link a Pascal (or C#) executable against it
npas App.dpr --shared-core core -l lib\Shapes.nlib -o out\App.exe
.\out\App.exe
```

- When `--shared-core` is omitted on a `--target library` build or a build referencing a library DLL, `npas` automatically looks for a pre-built `NativeCore.dll` beside `npas.exe` or in `NativeCore.cache` (reporting `NCP1008` if none is found).
- Referenced library DLLs are copied beside the output executable automatically, and their unit finalization sections run in reverse dependency order on exit (`__nc_library_stop`).
- `--target library` requires the first source file to be a `unit`.

#### Standalone C-ABI DLLs / dylibs: `library` and `--target dll`

A Pascal `library` source file compiles into a **self-contained native DLL** (Windows `.dll` + `.lib` import library) or **dylib** (macOS `lib<name>.dylib`) with its own runtime joined inside and zero external NCP DLL dependencies — callable from Delphi, C, C++, Python, Rust, or .NET.

Example — `MathLib.dpr`:

```pascal
library MathLib;

function Add(A, B: Integer): Integer; stdcall;
begin
  Result := A + B;
end;

function Scale(X: Double; Factor: Integer): Double; cdecl;
begin
  Result := X * Factor;
end;

exports
  Add,
  Scale name 'scale_value' index 2;

begin
  { Optional initialization when the library loads }
end.
```

Build it (note `--target dll` is optional because `library` selects it automatically; `--target dll` cannot be combined with `--shared-core`):

```powershell
# Windows: writes MathLib.dll and MathLib.lib
npas MathLib.dpr -o MathLib.dll
```

```bash
# macOS: writes libMathLib.dylib
npas MathLib.dpr -o libMathLib.dylib
```

Call it from Python on Windows:

```python
import ctypes
lib = ctypes.CDLL("./MathLib.dll")
lib.scale_value.argtypes = [ctypes.c_double, ctypes.c_int]
lib.scale_value.restype = ctypes.c_double
print(lib.scale_value(3.5, 4))  # 14.0
```

Unit `initialization` sections and the `library` block run on load (`DLL_PROCESS_ATTACH` / Mach-O initializer), and `DllProc` plus unit `finalization` sections run on unload. Exported routines support integer, character, Boolean, real, enumeration, and pointer parameters/results, including `var` and `out` parameters.

#### RTL options: `--rtl`, `--rtl-sources`, `--build-rtl`

- `--rtl <folder>` selects the folder holding the Pascal RTL units (overriding `rtl\` beside `npas` and `NATIVE_PASCAL_RTL`).
- `--build-rtl` compiles every RTL unit for the current `--platform` into a `.nlib` file beside its `.pas` source (or inside `rtl\<platform>\` for cross-targets) and exits without building a program.
- `--rtl-sources` ignores precompiled RTL `.nlib`s and compiles every used RTL unit directly from its `.pas` source.

See [section 8](#8-the-run-time-library-and-coremath) for full details on RTL `.nlib` caching and cross-target RTL builds.

#### Tuning, diagnostics, and compiler profiling

- `--stack <bytes>`: sets the executable's stack reserve size (default 1 MB = `1048576`). Increase for deeply recursive algorithms (`--stack 8388608` for 8 MB).
- `--partitions <n>`: splits backend LLVM optimization and codegen into `n` parallel partitions. By default `npas` chooses `1` (or more automatically for very large modules).
- `--keep-object`: preserves the intermediate `.obj` (Windows) or `.o` (macOS) files beside the output.
- `--map`: writes `<name>.map` listing every function's link address without changing generated machine code.
- `--trace`: produces a diagnostic build that logs unit initializers and catches double-free and use-after-free bugs immediately with exit code `223` ([section 10.5](#105-diagnosing-memory-bugs-with---trace)), and also writes `<name>.map`.
- `--timings`: prints one summary line with per-stage elapsed seconds ([section 7](#7-the-build-pipeline-and---timings)).
- `--progress`: prints each stage as it starts and finishes with timestamps and committed memory.
- `--regions` / `--no-regions` / `--repeat <n>`: memory-management controls for native Stage 1 `npas` ([section 11.3](#113-region-based-memory-management-in-native-npas)). Note that unlike `ncs` (where `--regions` is on by default), `--no-regions` is the default in `npas`.
- `--emit-hnir <path>`, `--emit-lnir <path>`, `--listings-without-spans`: dump intermediate compiler IR for debugging or bug reports ([section 6.3](#63-listings)).

### 4.4 Command-line parsing rules

- **Case-sensitive options:** `-o` sets output path; `-O0` and `-O2` set optimization level; `-D` and `-d` both define symbols.
- **Joined Delphi values:** `-D`, `-U`, `-I`, `-R`, and `-E` accept either a separate argument (`-U lib`) or a joined value (`-Ulib`, `-DDEBUG;TRACE`, `-Ebin`). All other options take their value as the next argument.
- **`--target` agreement:** `--target` must match the first source file (`program` -> `exe`, `unit` -> `library`, `library` -> `dll`). Passing a conflicting `--target` (such as `npas --target dll Program.dpr`) stops with exit code `2`.
- **Unknown options** stop immediately with exit code `2` before compiling anything (`npas: unknown option --foo (npas --help for the options)`).
- **No wildcard expansion:** `npas` takes literal paths and does not expand `*` itself. In `bash` the shell expands wildcards; in PowerShell use `(Get-ChildItem *.pas).Name` if you want to pass multiple files explicitly (though normally you only pass the `.dpr` file and let `uses` + `-U` find the units).

### 4.5 Response files

Use `@<file>` to keep long argument lists in a text file. Each non-empty line is one argument; lines starting with `#` are ignored as comments, and response files can reference other `@<file>` files.

Because each line is a single argument, paths with spaces need no quotes, and an option and its separate value must go on separate lines (unless using joined Delphi syntax like `-DDEBUG` or `-Iinclude`):

```text
# build.rsp - project options for npas
-U
src\units;..\shared
-Iinclude
-Rresources
-DDEBUG
-O2
-g
-o
build\MyApp.exe
src\MyApp.dpr
```

Run it:

```powershell
# PowerShell: quote @build.rsp so PowerShell does not parse @ as splatting
npas '@build.rsp'
```

```bash
# cmd.exe or bash
npas @build.rsp
```

### 4.6 Complete `--help` reference

```text
npas [options] <program.dpr | unit.pas>...

  -o, --out <file>              output executable, DLL, or .nlib
  -O0, -O2                      unoptimized, or LLVM default<O2> (default)
  -g, --debug, --no-debug       debug info (default at -O0; off at -O2)
  --debug-static-names <dotted|cpp>
                                global variable naming in PDB
  -d, --define <symbols>        conditional symbols, ';' or ',' (repeat)
  -l, --library <file.nlib>     native library to bind and join (repeat)
  --reference [NAME=]<file.nlib>
                                native library under module NAME (repeat)
  --library-path [NAME=]<folder>
                                search folder for transitive .nlib (repeat)
  --emit-nlib <file.nlib>       compile sources to a .nlib and exit
  --nlib-version <version>      version recorded in .nlib manifest (0.0)
  --show-nlib <file.nlib>       inspect .nlib manifest, decls, and view
  --target <exe|library|dll>    verify target kind (must match source)
  --platform <win-x64|win-arm64|macos-arm64|macos-x64|macos-universal>
                                target OS and CPU (default: host)
  --macos-version <ver>         min macOS deployment version (default 13.0)
  --macos-sdk <folder>          path to MacOSX.sdk for macOS linking
  --shared-core <folder>        link against NativeCore.dll in folder
  --emit-hnir <path>            write HNIR and .specialized.hnir listings
  --emit-lnir <path>            write LNIR listing after lifetime lowering
  --listings-without-spans      omit source spans from IR listings
  --partitions <n>              parallel backend codegen partitions
  --stack <bytes>               stack reserve in bytes (default 1 MB)
  --subsystem <console|windows> Windows PE subsystem (default: console)
  --win32res <file.res>         link compiled Win32 .res file (repeat)
  --win32-manifest <file|default>
                                embed Windows RT_MANIFEST XML
  --keep-object                 keep COFF/Mach-O object files
  --map                         write linker map (<name>.map)
  --trace                       diagnostic build for memory bugs + .map
  --timings                     print per-stage timings
  --progress                    print stage start/end and committed memory
  --regions / --no-regions      native stage region cleanup (default: off)
  --repeat <n>                  repeat build n times in one process
  -D <symbols>                  conditional symbols, like -d (joined OK)
  -U, --unit-path <folders>     unit search folders, ';' sep (joined OK)
  -I, --include-path <folders>  include search folders (joined OK)
  -R, --resource-path <folders> {$R} search folders (joined OK)
  -E, --output-folder <folder>  output folder for exe/dll (joined OK)
  --rtl <folder>                RTL folder (default: rtl\ beside npas)
  --rtl-sources                 compile RTL from .pas sources
  --build-rtl                   precompile RTL .nlib units and exit
  --past-unit-errors            continue compiling past failed used units
  @<file>                       read arguments from file, one per line
  --version                     print compiler version and exit
  -h, --help                    print usage help and exit
```

---

## 5. Inputs

### 5.1 Programs, units, and libraries

- **Main source:** the first source file on the command line determines the build kind: `program` builds an executable (or a program `.nlib` with `--emit-nlib`), `unit` builds a `.nlib` with `--emit-nlib` or a shared-core library DLL with `--target library`, and `library` builds a standalone DLL/dylib.
- **Additional source files:** any extra `.pas` files passed on the command line add their parent directories to the unit search path automatically (`npas Main.dpr ..\shared\Tools.pas` finds `Tools` just as `-U ..\shared` does).
- **Encoding:** UTF-8 (with or without BOM) and standard ASCII are supported. Line endings (`CRLF`, `LF`, or `CR`) are handled uniformly.

### 5.2 Unit resolution and scope prefixes

When a `uses` clause names a unit, `npas` resolves it in Delphi's order:

1. **Precompiled `.nlib` (`-l` / `--reference`):** if a `.nlib` on the command line provides that unit, `npas` binds against it directly without searching for `.pas` source even if a `.pas` file sits beside it.
2. **Explicit `in` clause:** `uses Tools in 'lib\Tools.pas';` (or `in 'VendorA.nlib'`) loads the file relative to the program's folder.
3. **Unit search path:** `<UnitName>.pas` is searched in:
   - the main source file's folder,
   - the folders of any other sources listed on the command line,
   - each `-U` folder in the order given,
   - the run-time library's folder (`rtl\`).
4. **Delphi unit scope prefixes:** if not found under its bare name, `npas` tries `System.`, `Winapi.`, and `System.Win.` in order — so `uses SysUtils` finds `System.SysUtils`, `uses Windows` finds `Winapi.Windows`, and `uses ComObj` finds `System.Win.ComObj`.

A missing unit stops the build with `F2613: Unit '<Name>' not found.` A unit whose `unit` header disagrees with its filename reports `E1038`.

The `System` unit is implicitly used by every program, unit, and library without naming it. Compiler intrinsics (`WriteLn`, `Inc`, `SizeOf`, `Length`, etc.) are built in; the remainder lives in `rtl\System.pas` / `System.nlib`.

### 5.3 Include files

`{$I name}` and `{$INCLUDE name}` search first in the folder of the file containing the directive, then in each `-I` folder in the order given. A missing include file is a fatal error (`F1026: File not found: 'Greeting.inc'`).

When compiling a unit to a `.nlib`, any include files used in its `interface` (or generic bodies) are captured inside the `.nlib` so downstream builds do not need the original include files or `-I` folders. (Units whose `implementation` keyword itself lies inside an include file cannot be emitted as `.nlib` — `NP0001`.)

### 5.4 Resources

`{$R name}` and `{$RESOURCE name}` link resources into Windows executables and DLLs, just like Delphi:

- `*` expands to the current source file's base name: `{$R *.dfm}` in `Store.pas` resolves to `Store.dfm`; `{$R *.res}` in `Shop.dpr` resolves to `Shop.res`.
- A name without an extension defaults to `.res` (`{$R Data}` resolves to `Data.res`).
- Search order: the folder of the file containing the directive, then its unit's folder, then `-R` folders in order (not `-U` or `-I`). Missing files report `E1026`.
- **`.dfm` forms:** text or binary Delphi `.dfm` files are converted to binary if needed and linked as `RT_RCDATA` resources under the upper-cased root class name, ready for `InitInheritedComponent`. Malformed `.dfm` files report `NP0005` with the offending line.
- **`.res` files:** compiled 32-bit Win32 `.res` files are linked directly and accessible via `FindResource` and `TResourceStream` (and can also be passed on the command line via `--win32res`).
- **Limits:** compiling `.rc` scripts via `{$R 'name.res' 'name.rc'}` is not supported yet (precompile to `.res` with `rc.exe` or `llvm-rc`), and `.nlib` units do not yet carry embedded `{$R}` resources.

---

## 6. Outputs

### 6.1 Primary outputs

| Build mode | Windows output | macOS output |
|---|---|---|
| Executable (`program`, default) | `<name>.exe` | `<name>` (no extension) |
| Native library (`--emit-nlib <f>`) | `<f>` (`.nlib`) | `<f>` (`.nlib`) |
| Shared-core library (`--target library`) | `<name>.dll`, `<name>.nlib`, `<name>.lib`, `<name>.exports` | `lib<name>.dylib`, `<name>.nlib`, `<name>.exports` |
| Standalone DLL (`library` / `--target dll`) | `<name>.dll`, `<name>.lib` | `lib<name>.dylib` |

### 6.2 Auxiliary and temporary files

- **Debug symbols:** `<name>.pdb` beside the binary on Windows, or `<name>.dSYM` bundle on macOS, when `-g` is active (default at `-O0`).
- **Linker map (`--map` or `--trace`):** `<name>.map` beside the binary.
- **Object files (`--keep-object`):** `<name>.obj` (Windows) or `<name>.o` (macOS) beside the binary; otherwise placed in a temp folder and removed after linking.
- **Shared library DLL copies:** when linking an executable against `--target library` DLLs, `npas` copies the referenced library DLLs beside the output executable automatically.

### 6.3 Listings

Diagnostic flags for inspecting the compiler's intermediate representations:

- **`--emit-hnir <path>`:** writes `<path>` (HNIR right after the Pascal frontend and `.nlib` join) and `<path>.specialized.hnir` (after generic specialization).
- **`--emit-lnir <path>`:** writes `<path>` (LNIR after lifetime lowering, showing every reference-count retain/release and destruction point).
- **`--listings-without-spans`:** strips source file/line annotations from listings for clean diffs across refactors.

```powershell
npas Hello.dpr --emit-hnir out\hello.hnir --emit-lnir out\hello.lnir
```

---

## 7. The build pipeline and `--timings`

Every executable or DLL build runs through six sequential stages:

```text
  Pascal source (.dpr / .pas) + RTL & .nlib files
        │
        ▼  1. Frontend (Aster parser + binder + HNIR lowering)
  HNIR module + joined .nlib code
        │
        ▼  2. Pruning (dead-code & unreachable unit stripping)
  Reachable HNIR
        │
        ▼  3. Specialization (monomorphizing generics — Pascal & C#)
  Specialized HNIR
        │
        ▼  4. Lifetime lowering (strings, arrays, interfaces, records)
  LNIR
        │
        ▼  5. Backend (LLVM 23.1.4 IR -> verify -> optimize -> codegen)
  Native object file(s) (.obj / .o)
        │
        ▼  6. Linking (lld-link on Windows; ld64.lld + llvm-lipo on macOS)
  Native executable or DLL / dylib (+ .pdb / .dSYM)
```

Pass `--timings` to see where build time is spent:

```powershell
npas --timings Hello.dpr
```

```text
npas: frontend 0.2 s, pruning 0.0 s, specialization 0.0 s,
  lifetime lowering 0.0 s, backend: IR 0.0 s,
  backend: LLVM verifies 0.0 s, backend: LLVM optimizes 0.0 s,
  backend: LLVM's code generation 0.0 s, linking 0.1 s
```

The `frontend` time covers Aster parsing, symbol binding, loading RTL/library `.nlib`s (or compiling RTL sources under `--rtl-sources`), and HNIR lowering. Pass `--progress` for live per-stage timestamps and committed memory during large builds.

---

## 8. The run-time library and `CoreMath`

### 8.1 Precompiled RTL `.nlib` units and `--build-rtl`

`npas` ships with its run-time library units (`System`, `System.SysUtils`, `System.Classes`, `System.Generics.Collections`, `System.IOUtils`, `System.JSON`, `Winapi.Windows`, etc.) precompiled into `.nlib` files beside their `.pas` sources in `rtl\`.

When you compile a program, `npas` binds the RTL interfaces and joins only the reachable RTL code from those `.nlib` files — skipping re-parsing and re-lowering `System` and the other RTL units on every build. Whole-program tables (`TypeInfo`, `System.Rtti`, `Supports`, `GetInterface`, and `Free`) unify seamlessly across RTL `.nlib`s and your own code.

To rebuild the RTL `.nlib` files (for instance, after editing an RTL `.pas` file or upgrading the compiler):

```powershell
npas --build-rtl
npas --build-rtl --rtl D:\MyRtl
```

- `--build-rtl` clears existing `.nlib`s in the target RTL folder and compiles all 67 Windows RTL units (about 20 seconds total) in initialization order.
- **Automatic staleness detection:** each RTL `.nlib` records the hash of its `.pas` source and its dependencies. If you edit an RTL `.pas` file without running `--build-rtl`, `npas` detects the mismatch and transparently compiles that unit (and dependents) from source until you run `--build-rtl` again.

### 8.2 Target RTLs for Windows ARM64 and macOS

Cross-target RTL `.nlib`s live in per-platform subfolders beneath `rtl\` (`rtl\win-arm64\`, `rtl\macos-arm64\`, `rtl\macos-x64\`):

| Command | Output folder | Units precompiled |
|---|---|---|
| `npas --build-rtl` (on Windows x64) | `rtl\` | All 67 Windows RTL and `Winapi.*` units |
| `npas --platform win-arm64 --build-rtl` | `rtl\win-arm64\` | All 67 Windows RTL and `Winapi.*` units (`CPUARM64`) |
| `npas --platform macos-arm64 --build-rtl` | `rtl\macos-arm64\` | 41 cross-platform POSIX RTL units (excluding Windows-only `Winapi.*` and `System.Win.*`) |
| `npas --platform macos-x64 --build-rtl` | `rtl\macos-x64\` | 41 cross-platform POSIX RTL units |

### 8.3 Compiling the RTL from source (`--rtl-sources`)

Pass `--rtl-sources` to compile every used RTL unit directly from its `.pas` source instead of reading `.nlib` files:

```powershell
npas Hello.dpr --rtl-sources
```

Output behavior is identical. Note that a user `.nlib` compiled against precompiled RTL `.nlib`s records the RTL interface hashes and will report `F2051` if linked with `--rtl-sources` — build your units and program in the same mode.

### 8.4 The correctly rounded math library (`CoreMath.nlib`)

Transcendental functions (`System.Sin`, `Cos`, `ArcTan`, `Ln`, `Exp`, and `System.Math`'s `Power`, `Tan`, `ArcSin`, `ArcCos`, `ArcTan2`, `Log10`, `Log2`, `Sinh`, `Cosh`, etc.) call `CoreMath.nlib` (based on CORE-MATH), shared with `ncs` so Native Pascal and Native C# produce identical, correctly rounded results.

If `CoreMath.nlib` is missing when running `--build-rtl` (for example, in a fresh checkout before `ncs` has built `NativeCore` and `CoreMath`), `npas` leaves `System.Math` to compile from source and prints a note; run `ncs --emit-core` (or any `ncs` build) and then re-run `npas --build-rtl` to precompile `System.Math.nlib`.

### 8.5 What the RTL includes today

The bundled RTL covers the standard Delphi units used by console, service, library, and desktop applications:

- **Core & utilities:** `System`, `System.SysUtils` (conversions, `Format`, `FormatFloat`, `FormatDateTime`, `TStringBuilder`, `TEncoding`, built-in type helpers for `string`/integers/reals/`Boolean`), `System.Types`, `System.Math`, `System.StrUtils`, `System.Character`, `System.AnsiStrings`, `System.WideStrUtils`, `System.RTLConsts`, `System.SysConst`, `System.Variants`, `System.TypInfo`, `System.Rtti`.
- **Collections & components:** `System.Classes` (`TList`, `TStringList`, `TStream`, `TFileStream`, `TMemoryStream`, `TBytesStream`, `TStringStream`, `TStreamReader`, `TResourceStream`, `TPersistent`, `TComponent`, `TCollection`, class registration), `System.Generics.Collections` (`TList<T>`, `TObjectList<T>`, `TDictionary<K,V>`, `TStack<T>`, `TQueue<T>`, `TArray.Sort<T>`), `System.Generics.Defaults`, `System.Contnrs`.
- **Concurrency:** `System.SyncObjs` (`TCriticalSection`, `TEvent`, `TMutex`, `TSemaphore`, `TInterlocked`, `TSpinLock`, `TCountdownEvent`), `System.Threading` (`TTask`, `IFuture<T>`, `TParallel.For`, `TThreadPool`), plus `TThread` and `TMonitor`.
- **Files, formats & data:** `System.IOUtils` (`TPath`, `TFile`, `TDirectory`), `System.DateUtils`, `System.TimeSpan`, `System.Diagnostics` (`TStopwatch`), `System.Hash` (MD5, SHA-1, SHA-2 family, HMAC, BobJenkins), `System.NetEncoding` (Base64, Base64URL, URL, HTML), `System.IniFiles` (`TIniFile`, `TMemIniFile`), `System.JSON`, `System.RegularExpressions` (`TRegEx`, PCRE syntax), `System.Masks`, `System.MaskUtils`, `System.ZLib`, `System.Zip` (`TZipFile`), `System.ConvUtils`, `System.StdConvs`, `System.Messaging`.
- **UI support & Windows APIs (Windows targets):** `System.UITypes`, `System.UIConsts`, `System.Actions`, `System.ImageList`, `System.HelpIntfs`, `System.Win.Registry`, `System.Win.ComObj`, `System.Win.Taskbar`, `System.Win.TaskbarCore`, `Winapi.Windows`, `Winapi.Messages`, `Winapi.ActiveX`, `Winapi.CommCtrl`, `Winapi.CommDlg`, `Winapi.RichEdit`, `Winapi.ShellAPI`, `Winapi.ShlObj`, `Winapi.UxTheme`, `Winapi.DwmApi`, `Winapi.MultiMon`, `Winapi.ShellScaling`, `Winapi.Wincodec`, `Winapi.WinSpool`, `Winapi.Imm`, `Winapi.MsCTF`, `Winapi.UIAutomation`, and more.

For complete language and RTL details, see the [Native Pascal Language Reference](pascal/Native-Pascal-Language-Reference.md).

---

## 9. Diagnostics and exit codes

### 9.1 Message format

Compiler diagnostics go to standard output in Delphi's standard IDE/editor format:

```text
file(line,column): error CODE: message
file(line,column): warning CODE: message
```

Examples:

```text
Broken.dpr(3,11): error E2003: Undeclared identifier: 'Missing'
Shapes.dpr(9,15): error NP0001: Native Pascal does not lower the System
  routine Ptr yet
Options.dpr(5,3): error F2613: Unit 'Far' not found.
```

Messages from RTL units report their paths under `rtl\`. If a source file can no longer be read when formatting a span, `npas` prints a character offset instead (`Unit.pas(@1234)`). File-read failures print `npas: error: <reason>` and exit with `1`; command-line errors go to stderr and exit with `2`.

### 9.2 Diagnostic codes

| Code | Source | Meaning & action |
|---|---|---|
| `E1012`–`E2xxx`, `W1012`, `W1050` | Aster / frontend | Delphi-compatible errors and warnings using Delphi's own error numbers and wording. |
| `F1026` | Frontend | Include file (`{$I}`) not found. Add its folder with `-I`. |
| `F2047`, `F2048` | Frontend | Circular unit reference (`F2047`) or invalid/incompatible `.nlib` format, wrong HNIR/ABI version, or duplicate `.nlib` for one unit in one module (`F2048`). |
| `F2051` | Frontend | A `.nlib` (or C# library) was compiled against a different version of a dependency or RTL. Rebuild dependent `.nlib`s together. |
| `F2063` | Frontend | Could not compile a used unit. Fix the errors reported in that unit (pass `--past-unit-errors` to inspect downstream errors too). |
| `F2613` | Frontend | Unit (`.pas` or `.nlib`), `CoreMath.nlib`, or a transitive C#/Pascal `.nlib` dependency was not found. Pass `-U`, `-l`, `--reference`, or `--library-path`. |
| `NP0001` | Frontend | Construct not yet supported by Native Pascal (for example `Ptr`, or `--emit-nlib` on a `library`). Rewrite using supported constructs. |
| `NP0002` | Frontend | `SizeOf` applied to a file type. |
| `NP0004` | Frontend | Ambiguous unqualified unit or C# type present in multiple modules (`VendorA`, `VendorB`). Qualify with module prefix or alias with `as`. |
| `NP0005` | Frontend | Malformed `.dfm` form file in `{$R *.dfm}` (reports the failing line). |
| `NP0007` | Frontend | C# library declaration or operation not usable in Native Pascal (e.g. `Span<T>` ref structs, generic delegates, invalid constructor chaining). The message names the declaration and reason. |
| `NP0008` | Frontend | A `.nlib` or C# library depends on one of two same-named C# libraries from distinct modules, and the build did not provide the matching `--reference NAME=file.nlib`. |
| `NP0009` | Frontend (warning) | COM interface listed on a class that an ancestor already lists (shares the ancestor's interface pointer). |
| `NP1xxx` | Aster parser | Parser structural limits (for example `NP1014` for excessive nesting depth). |
| `NCP0001`–`NCP0046` | HNIR verifier | Invalid IR emitted by a frontend (compiler bug). Report it. |
| `NCP1001`–`NCP1004` | Backend | Unsupported HNIR construct, missing LLVM target triple, LLVM IR verification/optimization error, or object write failure. |
| `NCP1005` | Driver | Missing or duplicate entry point (when linking `.nlib`s alone), or `--platform macos-universal` with `--emit-nlib`. |
| `NCP1006` | Linker | `lld-link` or `ld64.lld` failed (for example, output `.exe` is still running or missing `MacOSX.sdk`). Read the linker message that follows. |
| `NCP1007` | Driver | Lifetime lowering produced invalid IR (compiler bug). Report it. |
| `NCP1008` | Driver | Shared-core or library DLL mismatch (missing `NativeCore.dll`, missing `.exports`, or ABI/layout hash mismatch). Rebuild matching DLL + `.nlib`. |
| `NCP1009` | Join | Conflicting or missing symbol/dependency when joining `.nlib` files. |
| `NCP1011` | `ncp` driver | Unsupported file extension or `--emit-nlib`/`--target library` across mixed languages in one `ncp` invocation. |
| `NCP2001`–`NCP2004` | Specializer | Generic specialization failure or infinite recursive generic instantiation (`NCP2002`). |

### 9.3 Compiler exit codes

| Exit code | Meaning |
|---|---|
| `0` | Build succeeded (or `--build-rtl` / `--show-nlib` / `--version` / `--help` completed) |
| `1` | Compilation, RTL build, or linking error, or an input/reference file could not be read |
| `2` | Invalid command line (no sources, unknown option, missing value, conflicting `--target`, invalid `--shared-core`, unreadable `@file`) |

---

## 10. The produced executable

### 10.1 What your binary contains

- **Self-contained native code:** PE32+ executable or DLL on Windows (`win-x64` or `win-arm64`), or Mach-O executable or dylib on macOS (`macos-arm64`, `macos-x64`, or `macos-universal`). No .NET runtime, no JIT, no GC, and no C runtime DLLs (`vcruntime`/`ucrt`).
- **Single-file deployment (default):** a joined executable carries only the reached parts of the RTL (and any joined `.nlib`s) and can be copied anywhere and run directly. Programs built with `--shared-core` or `--target library` ship beside `NativeCore.dll` and their library DLLs.
- **Subsystem:** Windows executables default to console; `--subsystem windows` produces a GUI executable with no console window.

### 10.2 Runtime OS dependencies

Compiled programs import only standard inbox OS libraries (plus any DLLs/dylibs declared via `external`):

- **Windows:** `kernel32.dll` and `ntdll.dll` (every program); `advapi32.dll`, `user32.dll`, `gdi32.dll`, `ole32.dll`, `oleaut32.dll`, `comctl32.dll`, `d2d1.dll`, `dwrite.dll`, `icu.dll`, etc., only when your code uses those APIs (or `Native.UI.Windows`).
- **macOS:** `libSystem.B.dylib` (every program) and system frameworks/libraries only when used.

Inspect Windows imports with `llvm-readobj`:

```powershell
toolchains\LLVM-23.1.4\bin\llvm-readobj --coff-imports Hello.exe
```

### 10.3 Program arguments and runtime exit codes

`ParamCount` and `ParamStr(I)` follow Delphi's argument splitting rules (`ParamStr(0)` is the executable path; quoted arguments stay intact with quotes removed). A program's exit code is `ExitCode` (or `Halt(N)`'s argument) as left after unit `finalization` sections run.

Runtime-generated exit codes:

| Windows exit code | macOS code / signal | Meaning |
|---|---|---|
| `ExitCode` / `Halt(N)` | `ExitCode` / `Halt(N)` | Normal termination (default `0`) |
| `1` | `1` | Unhandled `Exception` when `System.SysUtils` is used (message + stack trace printed to stderr; `finalization` sections run) |
| `217` (or `201`, `210`, `215`, `219`, `228`, I/O code) | Same | Unhandled exception or runtime error when `SysUtils` is not used (prints `Runtime error N`) |
| `0xDF` (223) | `223` | `--trace` build detected a double-free or use-after-free |
| `0xC0000005` / `0xC0000094` / `0xC00000FD` | `139` (`SIGSEGV`) / `136` (`SIGFPE`) | Unhandled hardware access violation, integer divide-by-zero (without `SysUtils`), or stack overflow (fault report printed to stderr) |
| `0xC0000135` | — | Missing imported DLL at startup |

### 10.4 Unhandled exceptions, stack traces, and `NATIVE_PASCAL_VERBOSE`

When `System.SysUtils` is used, an uncaught `Exception` writes Delphi's standard header to stderr followed by a symbolized stack trace (when a matching `.pdb` sits beside the executable — default at `-O0`, or `-O2 -g`):

```text
> npas -O0 Unhandled.dpr
> .\Unhandled.exe
starting
Exception EConfig in module Unhandled.exe at 00000000000066C3.
No settings file app.ini.

   at Unhandled.Load in X:\ncp\Unhandled.dpr:line 29
   at Unhandled.Start in X:\ncp\Unhandled.dpr:line 35
   at $main in X:\ncp\Unhandled.dpr:line 40
   at $start
   at __nc_entry
   at KERNEL32.DLL+0x2DDA7
   at ntdll.dll+0xC9C5C
```

Without a `.pdb` beside the binary (such as a default `-O2` release build), frames print as `module+offset` (`at Unhandled.exe+0x66C8`), which you can symbolize offline against an archived PDB with `llvm-symbolizer` (image base `0x140000000` + offset - 1) or a `--map` file:

```powershell
toolchains\LLVM-23.1.4\bin\llvm-symbolizer --obj=Unhandled.exe 0x1400066C7
```

- At `-O2 -g`, inlined calls still expand into individual frames with their source files and lines.
- Symbol lookup runs lazily via `System32\dbghelp.dll` only when formatting an unhandled exception report, so normal caught exceptions pay no symbol-loading cost.
- **Verbose reports (`NATIVE_PASCAL_VERBOSE`):** set `NATIVE_PASCAL_VERBOSE=1` in the environment to add the thread ID, full executable path, raw `module+offset` alongside every frame, and an explanation whenever symbols could not be loaded (for instance, missing or mismatched `.pdb`).

```powershell
$env:NATIVE_PASCAL_VERBOSE = "1"
.\Unhandled.exe
```

### 10.5 Diagnosing memory bugs with `--trace`

Using a Pascal object after freeing it, or freeing it twice, is undefined behavior in a normal build. Building with `--trace` keeps freed object memory marked and validates objects before each use, immediately reporting the exact routine and terminating with exit code `223` (`0xDF`):

```pascal
program TraceDoubleFree;

type
  TNode = class
    Value: Integer;
  end;

procedure Release(Node: TNode);
begin
  Node.Free;
end;

var
  A, B: TNode;
begin
  A := TNode.Create;
  B := A;
  Release(A);
  WriteLn('freed once');
  Flush(Output);
  Release(B); // bug: double free!
end.
```

```text
> npas --trace -O0 TraceDoubleFree.dpr
> .\TraceDoubleFree.exe
System.$initialization
freed once
Free of an object freed already in TraceDoubleFree.Release
```

`--trace` reports:

| Report | Cause |
|---|---|
| `Free of an object freed already in <routine>` | `Free`, `FreeAndNil`, or `finally` freeing an already-freed object |
| `Field access on an object freed already in <routine>` | Reading or writing a field of a freed object |
| `Method call on an object freed already in <routine>` | Calling a virtual method (including `Destroy`) on a freed object |
| `Interface call on an object freed already in <routine>` | Calling a Pascal interface method on a freed object |
| `Class read on an object freed already in <routine>` | Reading `ClassType` or calling `ClassName` / `InheritsFrom` / `InstanceSize` on a freed object |
| `interface retain / release of an object freed already, from 0x...` | Retaining/releasing an interface reference whose backing object was freed |
| `retain / release of a counted object freed already, from 0x...` | Retaining/releasing a freed string, dynamic array, or anonymous method (resolve hex addresses using the `.map` file `--trace` writes) |
| `retain / release of an object slot whose class object was freed already` | Touching a `System.&Object` slot holding a freed Pascal object |

Notes on `--trace`:

- Comparing references (`=`, `<>`, `Assigned`, `nil`) and `is`/`as` checks do not trigger a `--trace` abort (`is` returns `False`, `as` raises `EInvalidCast`).
- Because `--trace` aborts immediately without running `finally` or flushing buffered redirected stdout, call `Flush(Output)` before suspect code when redirecting output.
- Because `--trace` intentionally retains freed memory, use it only for debugging — never for production binaries.

### 10.6 Hardware fault reports

If a program hits an unrecoverable hardware fault (an unhandled access violation, illegal instruction, or stack overflow), it prints a diagnostic fault report to stderr before terminating — showing symbolized routine/file/line frames when a matching PDB is beside the binary (expanding inlined calls at `-O2 -g`), or `module+offset` RVAs otherwise. Set `NATIVE_COMPILER_FAULT_REPORT=0` in the environment to silence fault reports.

---

## 11. Stage 1: the native `npas` compiler

### 11.1 How native `npas` is built

In the repository, `tests\PascalNative` compiles `npas` (Aster parser, Native Pascal frontend, and shared compiler platform) natively using `ncs` against `NativeCore.dll` and `NativeCompiler.Platform.dll`:

```bash
dotnet run -c Release --project tests/PascalNative
```

This produces a shared-platform native layout (`NativeCore.dll`, `NativeCompiler.Platform.dll`, and thin `npas.exe`) where only `NativeCompiler.Platform.dll` imports `LLVM-C.dll`, and verifies that native `npas` compiles Pascal test programs identically to Stage 0.

### 11.2 What native `npas` needs beside it

The standalone distribution packages ([section 3.1](#31-installing-a-standalone-distribution-package)) lay out every file native `npas` needs:

- `NativeCore.dll` and `NativeCompiler.Platform.dll` (or `.dylib` on macOS, `.so` on Linux)
- `LLVM-C.dll` (`libLLVM.dylib` on macOS, `libLLVM.so` on Linux)
- `rtl\` containing the `.pas` sources and precompiled `.nlib` units
- `NativeCore.nlib` and `CoreMath.nlib`
- `toolchains\LLVM-23.1.4\bin\` (`lld-link.exe` and `llvm-dlltool.exe` on Windows; `ld64.lld`, `llvm-lipo`, `dsymutil` on macOS; `ld.lld`, `llvm-objcopy`, `llvm-dwarfdump`, `llvm-readobj`, `llvm-objdump`, `llvm-symbolizer` on Linux)

### 11.3 Region-based memory management in native `npas`

Unlike `ncs` (which enables `--regions` by default), native `npas` defaults to **`--no-regions`**, keeping stage allocations until the process finishes (or until each iteration ends under `--repeat <n>`). Pass `--regions` to run each compilation stage in its own memory region freed as the stage ends and print committed memory after the build.

### 11.4 Building distribution packages

- **Windows (`win-x64` / `win-arm64`):** `tests\SelfHost\layout.sh` (and `layout.sh --platform win-arm64`) packages native `npas`, `ncs`, `ncp`, the precompiled RTL, and LLVM 23.1.4 into the relocatable `.zip`, WiX 5 `.msi`, `-symbols.zip`, and `check.cmd`.
- **macOS (`macos-arm64` / `macos-x64`):** `tests\SelfHost\layout-macos.sh` packages native `npas`, `ncs`, `ncp`, the 41 precompiled POSIX RTL units, and LLVM 23.1.4 into the relocatable `.tar.gz`, `.pkg`, `-symbols.tar.gz`, and `check-macos.sh`.
- **Linux (`linux-x64` / `linux-arm64`):** `tests\SelfHost\layout-linux.sh` packages native `npas`, `ncs`, the 41 precompiled POSIX RTL units, and LLVM 23.1.4 into the relocatable `.tar.gz`, `.deb`, `.rpm`, `-symbols.tar.gz`, and `check-linux.sh`.

---

## 12. Performance notes

- **Keep RTL `.nlib`s precompiled.** Running `npas --build-rtl` once per target avoids re-parsing and re-lowering `System` and other RTL units on every compile.
- **Precompile stable project units into `.nlib` files.** For large multi-unit applications, compile stable utility units into `.nlib`s with `--emit-nlib` and reference them with `-l` / `--library-path`.
- **Use `--shared-core` and `--target library` for rapid GUI/interop loops.** Linking against pre-built `NativeCore.dll` and `Native.UI.Windows.dll` skips optimizing large framework code on every edit.
- **Use `-O0` during edit-compile-debug cycles.** `-O0` skips LLVM's `-O2` optimization pass and enables PDB / `.dSYM` generation automatically.
- **Parallel partitions for huge programs.** Very large modules automatically split LLVM optimization and codegen across parallel partitions; override manually with `--partitions <n>` if needed.
- **Profile with `--map`, not `--trace`.** `--map` changes zero machine instructions, whereas `--trace` instruments every object access and retains freed memory.

---

## 13. Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| `npas: error: LLVM 23.1.4 was not found in '…'` | Toolchain not fetched, or `NATIVE_COMPILER_LLVM` points to the wrong folder | Run `tools/fetch-toolchains.sh`, or set `NATIVE_COMPILER_LLVM` to the folder containing `bin\` |
| `error F2613: Unit 'X' not found.` | Unit folder not on search path, or missing `.nlib` dependency | Pass `-U <folder>`, use `uses X in '...'`, or pass `-l` / `--library-path` |
| `error F2613: Unit 'System' not found.` | `rtl\` folder not found beside `npas` | Keep `rtl\` beside `npas.exe`, pass `--rtl <folder>`, or set `NATIVE_PASCAL_RTL` |
| `error F2613: Unit 'CoreMath' not found.` | `CoreMath.nlib` missing when calling `Sin`, `Ln`, or `System.Math` | Put `CoreMath.nlib` beside `npas`, pass `-l` / `--library-path`, or generate it with `ncs --emit-core` |
| `error F1026: File not found: 'X.inc'` | Include folder not on search path | Add the folder with `-I <folder>` |
| `error E1026` on `{$R ...}` | Resource file not next to unit or on `-R` path | Pass `-R <folder>` (note: `-U` and `-I` are not searched for `{$R}`) |
| `error F2051: Unit X was compiled with a different version of Y` | Stale `.nlib` or mismatch between RTL `.nlib`s and `--rtl-sources` | Rebuild dependent `.nlib`s together using the same RTL mode |
| `error NP0001: Native Pascal does not lower … yet` | Program reaches an unsupported Pascal/Delphi construct | Rewrite using supported constructs (see [Native Pascal Language Reference](pascal/Native-Pascal-Language-Reference.md)) |
| `error NP0004` or `error NP0008` | Same-named unit or C# library exists in two modules | Give each module a name via `--reference VendorA=...` and qualify or alias (`as`) in `uses` |
| `error NP0007` | Using an unsupported C# construct (e.g. `Span<T>` or generic delegate) from Pascal | Wrap or expose a Pascal-compatible method in the C# library |
| `NCP1006: lld-link failed: … permission denied` | Output `.exe` or `.dll` is still running or locked | Close the running process and rebuild |
| PowerShell error mentioning splatting operator `@` | Unquoted `@build.rsp` in PowerShell | Quote it: `npas '@build.rsp'` |
| `npas: unknown option -o App.exe` from a `.rsp` file | Option and value placed on the same line | Put `-o` on one line and `App.exe` on the next (or use joined `-Ebin`, `-Ulib`, `-DDEBUG`) |
| Console window pops up behind a Windows GUI app | Built with default `--subsystem console` | Rebuild with `--subsystem windows --win32-manifest default` |
| Crash with `0xC0000005` or heap corruption | Double-free, dangling object, or nil dereference | Rebuild with `--trace -O0` to pinpoint the exact routine ([section 10.5](#105-diagnosing-memory-bugs-with---trace)) |

---

## 14. Environment variables at a glance

| Variable | Purpose | Example |
|---|---|---|
| `NATIVE_COMPILER_LLVM` | Root folder of LLVM 23.1.4 | `C:\ncp\toolchains\LLVM-23.1.4` |
| `NATIVE_PASCAL_RTL` | Folder containing the Native Pascal RTL (`rtl\`) | `D:\Tools\ncp-dist\bin\rtl` |
| `NATIVE_COMPILER_LIBRARIES` | Transitive `.nlib` search folders (`;` separated) | `C:\Libs;VendorA=C:\VendorA` |
| `NATIVE_COMPILER_CORE_CACHE` | Cache folder for `CoreMath.nlib` and `NativeCore.nlib`, or `off` | `C:\Temp\ncp-cache` |
| `NATIVE_COMPILER_MACOS_SDK` | Path to Apple `MacOSX.sdk` for macOS linking | `C:\ncp\toolchains\MacOSX.sdk` |
| `NATIVE_COMPILER_LINUX_SYSROOT` | Path to glibc sysroot for Linux ELF cross-linking | `C:\ncp\toolchains\linux-sysroot-x64` |
| `NATIVE_COMPILER_MACOS_HOST` | SSH target for remote macOS test runs | `macbook-pro` |
| `NATIVE_PASCAL_VERBOSE` | Set to `1` for verbose unhandled exception reports at run time | `1` |
| `NATIVE_COMPILER_FAULT_REPORT` | Set to `0` to silence runtime hardware fault reports | `0` |
| `NATIVE_COMPILER_DUMP_IR` | File path to dump pre-optimization LLVM IR | `C:\Temp\hello.ll` |

See [section 3.5](#35-environment-variables) for full defaults and behavior.

---

## 15. Known limitations

As of **2026-12-25**:

- **Target platforms:** Windows (`win-x64`, `win-arm64` preview, `win-x86`), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31) are supported (`win-arm64` is cross-compiled and PE32+ binary-verified on x64 and labeled preview pending real ARM64 hardware testing; `win-x86` is cross-compiled from the 64-bit compiler and verified under WOW64; `linux-arm64` is verified under `qemu-aarch64`). `musl` Linux and a native 32-bit self-hosted compiler are not implemented.
- **No `.dproj` / MSBuild project files yet:** pass sources, unit paths, and options on the command line or via `@response.rsp` files.
- **Resources:** `{$R 'name.res' 'name.rc'}` does not invoke a resource compiler (precompile `.rc` to `.res`), and `.nlib` units do not yet carry embedded `{$R}` resources.
- **`.nlib` edge cases:** a unit whose `implementation` keyword sits inside an include file cannot be written as a `.nlib` (`NP0001`). A unit given as a `.nlib` that shares its name across two modules cannot contain string constants matching its renamed internal identifiers (`NP0001`).
- **C# interop limits from Pascal:** C# `ref struct`s (such as `Span<T>`), generic delegates (`Func<T, TResult>`), overriding C# generic virtual methods, implementing C# interfaces with generic methods, and certain unprojected .NET enums are rejected with `NP0007`. C# events on libraries like `Native.UI.Windows` are subscribed via `Add<Event>` / `Remove<Event>` methods.
- **Language & RTL scope:** `System.Ptr` and Delphi units/routines outside the 67 bundled RTL units are not yet implemented (reported as `NP0001` or `F2613`). `FormatSettings` currently use invariant/US defaults rather than the user's Windows locale. See the [Native Pascal Language Reference](pascal/Native-Pascal-Language-Reference.md) and [Native Pascal Dialect](pascal/Native-Pascal-Dialect.md) for the exact compatibility matrix.

---

## 16. Further reading

- [Getting Started with Native Pascal](pascal/Native-Pascal-Getting-Started.md) — step-by-step tutorial for your first native Pascal project.
- [Native Pascal Language Reference](pascal/Native-Pascal-Language-Reference.md) — full language specification, memory model, RTL coverage, C# interop, and exact differences from Delphi 13.
- [Native Pascal Dialect](pascal/Native-Pascal-Dialect.md) — concise summary of dialect choices and extensions.
- `Native.UI` (separate upcoming companion repository) — building native Windows desktop applications from Native Pascal and Native C# with Direct2D, MVVM, themes, `CodeEditor`, `FormDesigner`, and `.nuiform`.
- [ncs User Manual](NCS-User-Manual.md) — using Native C#, building `NativeCore.nlib` / `NativeCore.dll`, and sharing libraries between C# and Pascal.
- [Free Pascal Compatibility Draft](pascal/free-pascal-compatibility-v1-draft.md) — design notes for future Free Pascal mode support.
