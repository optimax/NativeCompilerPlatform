# Native Compiler Platform 0.1 — Technical Preview Release Notes

**Release tier:** `0.1` Technical Preview  
**Platform versions:** HNIR format 44, `.nlib` format 7.0, Object ABI 9, LLVM 23.1.4, Roslyn 5.9.0 (C# 14), Delphi 13 dialect (Aster)

The Native Compiler Platform (NCP) compiles **Native C#** (`ncs`), **Native Pascal** (`npas`), and mixed C#/Pascal projects (`ncp`) ahead of time to standalone native executables and dynamic libraries with no .NET runtime, CLR, garbage collector, JIT, or external Windows C runtime.

---

## Important Preview Notices

- **Technical preview status:** `0.1` is an early-adopter preview intended for testing, evaluation, and feedback.
- **No ABI or `.nlib` freeze before `1.0` GA:** Per project policy, Object ABI, HNIR, and `.nlib` formats are intentionally unfrozen throughout `0.x` releases so footprint optimizations (such as canonical reference-type generic sharing) can land cleanly. Recompile `.nlib` libraries and shared libraries when upgrading between `0.x` builds.
- **`win-arm64` is labeled preview:** Windows ARM64 binaries and installers are cross-compiled and PE32+ header-verified on Windows x64, but have not yet been executed on physical Windows ARM64 hardware.
- **Linux requires glibc >= 2.31:** `linux-x64` and `linux-arm64` target GNU/Linux (glibc >= 2.31). `musl` Linux (such as Alpine) is not supported yet.
- **CLI and `@response.rsp` workflow:** Pass source files, `.nlib` references, and compiler flags on the command line or via `@response.rsp` files. `.csproj`, `.dproj`, and MSBuild integration are not implemented yet.
- **Win32 (`win-x86`) is a cross-compilation target:** The 64-bit Windows x64 installer bundles prebuilt `win-x86` `NativeCore` and Pascal RTL `.nlib` libraries (`--platform win-x86`). A native 32-bit self-hosted compiler is not planned.

---

## Supported Targets

| Target | Output Format & EH | Status |
|---|---|---|
| `win-x64` | PE32+ x86-64 / Windows SEH / CodeView PDB + Natvis | Supported (host + target, Stage 1/2/3 self-hosted) |
| `win-x86` | PE32 x86 (`pentium4` SSE2) / zero-CRT `FS:[0]` SEH / CodeView PDB | Supported (cross-target from `win-x64`, verified under WOW64) |
| `win-arm64` | PE32+ ARM64 / Windows SEH / CodeView PDB | **Preview** (cross-compiled & binary-verified; awaiting hardware test) |
| `macos-arm64` | Mach-O arm64 / Itanium DWARF EH / `.dSYM` | Supported (host + target, Stage 1/2 self-hosted) |
| `macos-x64` | Mach-O x86_64 / Itanium DWARF EH / `.dSYM` | Supported (host + target, Rosetta 2 verified) |
| `macos-universal` | Fat Mach-O (`arm64` + `x86_64` via `llvm-lipo`) | Supported |
| `linux-x64` | ELF64 PIE & `.so` / Itanium DWARF EH / DWARF v4 | Supported (host + target, Stage 1/2/3 self-hosted) |
| `linux-arm64` | ELF64 PIE & `.so` / Itanium DWARF EH / DWARF v4 | Supported (host + target, `qemu-aarch64` verified) |

---

## Quickstart Installation

Download the package for your host platform along with `SHA256SUMS.txt` from the release page.

### Verify Checksums First

Windows (PowerShell):

```powershell
Get-FileHash ncp-dist-win-x64-*.msi -Algorithm SHA256
```

macOS / Linux:

```bash
sha256sum -c SHA256SUMS.txt --ignore-missing
```

### Windows (`win-x64`, `win-arm64` preview)

1. Run `ncp-dist-win-x64-<version>.msi` (adds `bin\` to `PATH` automatically), or extract `ncp-dist-win-x64-<version>.zip` and add its `bin\` folder to `PATH`.
2. Open a new terminal and verify:

```powershell
ncs --version
npas --version
ncp --version
```

3. Build and run your first Native C# or Native Pascal program:

```powershell
ncs hello.cs -o hello.exe
.\hello.exe
ncs --platform win-x86 hello.cs -o hello-x86.exe
npas Hello.dpr -o Hello.exe
```

### macOS (`macos-arm64`, `macos-x64`)

1. Install `ncp-dist-macos-arm64-<version>.pkg` (or `macos-x64`), or extract the `.tar.gz` archive and add `bin/` to `PATH`.
2. Because `0.1` packages are ad-hoc signed, see [macOS Gatekeeper](#macos-gatekeeper-ad-hoc-signed-01-preview) below if macOS blocks the download.
3. Verify and build:

```bash
ncs --version
npas --version
ncp --version
ncs hello.cs -o hello && ./hello
ncs --platform macos-universal hello.cs -o hello-universal
```

### Linux (`linux-x64`, `linux-arm64`, glibc >= 2.31)

Debian / Ubuntu (`.deb`):

```bash
sudo dpkg -i ncp-dist-linux-x64-<version>.deb
ncs --version
npas --version
ncp --version
```

Fedora / RHEL / openSUSE (`.rpm`):

```bash
sudo rpm -Uvh ncp-dist-linux-x64-<version>.rpm
ncs --version
npas --version
ncp --version
```

Relocatable archive (`.tar.gz`, no root required):

```bash
tar -xzf ncp-dist-linux-x64-<version>.tar.gz
export PATH="$PWD/ncp-dist-linux-x64/bin:$PATH"
ncs hello.cs -o hello && ./hello
```

---

## OS Trust and Security Guidance (0.1 Preview)

`0.1` preview distributions ship **unsigned on Windows** and **ad-hoc signed (`-`) on macOS**. Full Windows Authenticode signing and Apple Developer ID signing + notarization hooks are already wired into the build pipeline and are scheduled for `1.0` GA.

### Windows SmartScreen (Unsigned 0.1 Preview)

When running `ncp-dist-win-x64-*.msi` or an extracted `.exe` downloaded from the internet, Windows Defender SmartScreen may display **"Windows protected your PC"**:

1. Verify the file's SHA-256 hash against `SHA256SUMS.txt` first.
2. In the SmartScreen dialog, click **More info**, then click **Run anyway**.
3. If you extracted the `.zip` archive via Windows Explorer and Windows blocks execution, unblock the archive before extracting:

```powershell
Unblock-File .\ncp-dist-win-x64-*.zip
```

### macOS Gatekeeper (Ad-Hoc Signed 0.1 Preview)

Because `0.1` macOS packages are ad-hoc signed and not yet Apple-notarized, Gatekeeper will block `.pkg` installers or extracted binaries carrying the browser quarantine flag with *"Apple could not verify..."* or *"cannot be opened because the developer cannot be verified"*:

1. Verify the SHA-256 checksum against `SHA256SUMS.txt` first.
2. Remove the quarantine attribute before opening or installing:

```bash
# For a .pkg installer:
xattr -d com.apple.quarantine ncp-dist-macos-arm64-*.pkg
sudo installer -pkg ncp-dist-macos-arm64-*.pkg -target /

# Or for an extracted .tar.gz directory:
xattr -dr com.apple.quarantine ./ncp-dist-macos-arm64
```

Alternatively, right-click the `.pkg` in Finder → **Open**, or approve it under **System Settings → Privacy & Security**.

---

## Documentation and Notices

- **Native C#:** [Getting Started](Native-CSharp-Getting-Started.md), [NCS User Manual](NCS-User-Manual.md), [Native C# Language Reference](Native-CSharp-Language-Reference.md).
- **Native Pascal:** [Getting Started](pascal/Native-Pascal-Getting-Started.md), [NPAS User Manual](NPAS-User-Manual.md), [Native Pascal Language Reference](pascal/Native-Pascal-Language-Reference.md), [Dialect Specification](pascal/Native-Pascal-Dialect.md).
- **Licensing & Third-Party Notices:** MIT License with Compiled-Program Exception ([LICENSE](../LICENSE)) and [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) (bundled in every distribution package).
