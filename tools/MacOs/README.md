# tools\MacOs — macOS Sysroot Validator and MacBook Pro Remote Runner

Part 1 of TO-DO "Target the Mac" (`Documents\architecture\macos-target-v1-draft.md`, section 13). This tool validates a local Xcode `MacOSX.sdk` sysroot and the pinned LLVM 23.1.4 Mach-O cross-compilation tools on Windows, and runs cross-compiled `arm64` and `x86_64` macOS binaries on a MacBook Pro over OpenSSH.

## Staging `MacOSX.sdk` (Never Commit to Git)

Copy `MacOSX.sdk` from your MacBook Pro into the git-ignored `toolchains\MacOSX.sdk` directory (or any local directory pointed to by `NATIVE_COMPILER_MACOS_SDK`). On the MacBook Pro, `xcrun --sdk macosx --show-sdk-path` prints the SDK path. Only `SDKSettings.json` and the `.tbd` stubs under `usr/lib` and `System/Library/Frameworks` are needed for cross-linking.

## Commands

```text
dotnet run -c Release --project tools\MacOs -- self-test
dotnet run -c Release --project tools\MacOs -- check-sdk
dotnet run -c Release --project tools\MacOs -- check-remote --host <ssh>
dotnet run -c Release --project tools\MacOs -- run --host <ssh> \
  --arch arm64 path\to\hello -- arg1
```

## Environment Variables

- `NATIVE_COMPILER_MACOS_SDK`: path to `MacOSX.sdk` (defaults to `toolchains\MacOSX.sdk`).
- `NATIVE_COMPILER_MACOS_HOST`: SSH host or `~/.ssh/config` alias for the MacBook Pro.
- `NATIVE_COMPILER_MACOS_PORT`: optional SSH port.
- `NATIVE_COMPILER_MACOS_KEY`: optional SSH private key path.
- `NATIVE_COMPILER_LLVM`: path to pinned LLVM 23.1.4 (defaults to `toolchains\LLVM-23.1.4`).
