# Native Compiler Platform (NCP)

The **Native Compiler Platform (NCP)** is a shared ahead-of-time compiler infrastructure for multiple languages that builds standalone native executables and dynamic libraries for Windows (`win-x64`, `win-x86`, and `win-arm64` **preview**), macOS (`macos-arm64`, `macos-x64`, `macos-universal`), and Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31) with no .NET runtime, CLR, garbage collector, JIT, or external Windows C runtime.

- **Native C# (`ncs`):** C# 14 syntax and mainstream semantics built on pinned Roslyn 5.9.0 source over an LLVM 23.1.4 backend, with deterministic `Free`/`using` class lifetime, reference-counted strings/arrays/delegates/boxes/tasks, `--trace` memory diagnostics, and byte-identical Stage 1/2/3 self-hosting.
- **Native Pascal (`npas`):** Delphi 13–dialect Object Pascal (plus approved extensions including multi-file partial units/classes/methods) parsed by Aster over the same shared `NativeCompiler.Platform` library (`NativeCompiler.Platform.dll` / `libNativeCompiler.Platform.dylib` / `libNativeCompiler.Platform.so`).
- **Mixed-language builds (`ncp`) & `.nlib` interop:** Compile C# and Pascal sources together in one command and exchange `.nlib` libraries and shared libraries (`.dll`/`.dylib`/`.so`) across languages in both directions, including generics and cross-image exceptions (HNIR format 44, `.nlib` 7.0, Object ABI 9).

---

## Install Prebuilt Binaries (0.1 Technical Preview)

Standalone self-hosted `0.1` preview installers and archives require no .NET runtime, C compiler, or Delphi installation:

- **Windows (`win-x64`, `win-arm64` preview):** `.msi` installer or relocatable `.zip` (`win-x64` packages also pre-bundle `win-x86` Win32 core and Pascal RTL `.nlib`s).
- **macOS (`macos-arm64`, `macos-x64`):** `.pkg` installer or `.tar.gz` archive (builds `macos-arm64`, `macos-x64`, and `macos-universal` binaries).
- **Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31):** `.deb`, `.rpm`, or relocatable `.tar.gz` archive.

See [Documents/Release-Notes-0.1.md](Documents/Release-Notes-0.1.md) and [CHANGELOG.md](CHANGELOG.md) for checksum verification (`SHA256SUMS.txt`), quickstart commands, preview caveats (pre-`1.0` unfrozen ABI, `win-arm64` preview status), and OS trust instructions for unsigned Windows SmartScreen / ad-hoc-signed macOS Gatekeeper prompts.

```bash
ncs hello.cs -o hello && ./hello
npas Hello.dpr -o Hello && ./Hello
```

Each compiler (`ncs`, `npas`, `ncp`) accepts `--platform <win-x64|win-arm64|win-x86|macos-arm64|macos-x64|macos-universal|linux-x64|linux-arm64>` and `--help`.

---

## Documentation

- **Native C#:** [Getting Started](Documents/Native-CSharp-Getting-Started.md), [NCS User Manual](Documents/NCS-User-Manual.md), and [Native C# Language Reference](Documents/Native-CSharp-Language-Reference.md).
- **Native Pascal:** [Getting Started](Documents/pascal/Native-Pascal-Getting-Started.md), [NPAS User Manual](Documents/NPAS-User-Manual.md), [Native Pascal Language Reference](Documents/pascal/Native-Pascal-Language-Reference.md), and [Dialect Specification](Documents/pascal/Native-Pascal-Dialect.md).
- **Release Notes & Architecture:** [CHANGELOG.md](CHANGELOG.md), [0.1 Preview Release Notes](Documents/Release-Notes-0.1.md), [Project Goals](Documents/DevTools-Project-Goals.md), [Implementation Plan](Documents/NativeCSharp-Comprehensive-Implementation-Plan.md), and [Decision Records](Documents/decisions/README.md).

Native GUI libraries (`Native.UI.Windows`), `FormDesigner`, and `NuiformGen` are developed in a separate companion repository (`Native.UI`), planned for its own public release under the same license.

---

## Repository Layout

| Folder | What |
|---|---|
| `Documents/` | Release notes, user manuals, tutorials, language references, architecture specs, and decision records |
| `src/` | Shared platform (`src/core`), Native C# and Native Pascal frontends and drivers (`src/frontends`), and the combined mixed-source driver `ncp` (`src/NativeCompiler.Compiler`) |
| `runtime/` | The native core library (`runtime/NativeCore`, .NET's types in Native C#) and the shared correctly rounded math library (`runtime/CoreMath`, ported from CORE-MATH) |
| `tools/` | Roslyn audit, check scripts (`tools/Checks`), code generators (`AsterSyntax`, `HnirBinary`, `FrameworkAssemblies`, `UnicodeData`, `WinapiGenerator`), `DecisionInventory`, `MacOs` / `Linux` harnesses, `release.ps1`, and `fetch-toolchains.sh` |
| `tests/` | Executable test suites (`NativeExecution`, `PascalExecution`, `FrontendContract`, `PlatformDrivers`, `SelfHost`, `PascalNative`, `PascalParser`, `PascalSemantics`, etc.) |
| `upstream/` | Roslyn (`upstream/roslyn`), dotnet/runtime (`upstream/runtime`), and CORE-MATH (`upstream/core-math`) shallow git submodules at pinned revisions |
| `toolchains/` | Pinned LLVM 23.1.4, CMake 4.4.5, and local cross-compilation sysroots (git-ignored) |
| `build.bat`, `installers/` | Distribution packaging script and staged `ncp-dist` packages (`installers/` is git-ignored) |
| `Archives/` | Early design session archives, as received |

---

## Building From Source (Stage 0)

Requirements: Git (with Git Bash on Windows), the .NET 10 SDK or .NET 11 SDK (`DevTools.slnx` targets `net10.0`), and Python 3.10 or later. No C runtime or Visual Studio C++ Build Tools are required.

```bash
git clone https://github.com/optimax/NativeCompilerPlatform.git
cd NativeCompilerPlatform
git -c core.longpaths=true submodule update --init --depth 1 \
  upstream/roslyn
git -c core.longpaths=true clone --filter=blob:none --no-checkout \
  --depth 1 --branch v10.0.9 https://github.com/dotnet/runtime.git \
  upstream/runtime
git -C upstream/runtime sparse-checkout set --cone \
  src/libraries/System.Reflection.Metadata \
  src/libraries/Common/src \
  src/libraries/System.Text.RegularExpressions
git -C upstream/runtime checkout v10.0.9
tools/fetch-toolchains.sh
dotnet build DevTools.slnx -c Release
```

`tools/fetch-toolchains.sh` downloads and SHA-256-verifies LLVM 23.1.4 into `toolchains/` (pass `--platform win-x64`, `--platform win-arm64`, `--platform linux-x64`, `--platform linux-arm64`, or `--platform macos-arm64` to fetch a specific platform's toolchain). Run `build.bat` (or `tools/release.ps1` for multi-platform builds with `SHA256SUMS.txt`) to package standalone `ncp-dist` distributions into `installers/`. Both then publish the packages to the maintainers' publishing drive and stop where there is none, so pass `none` to skip that: `build.bat "" none`, `tools/release.ps1 -PublishDir none`.

---

## License

Native Compiler Platform is licensed under the **MIT License with Compiled-Program Exception** — see [LICENSE](LICENSE). Third-party component licenses (Roslyn, .NET Runtime, LLVM/lld, CORE-MATH, Unicode, WiX, and others) are reproduced in full in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
