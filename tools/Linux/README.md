# Linux Cross-Compilation Tool & WSL2 Execution Harness

`tools/Linux` validates local Linux glibc sysroots and the pinned LLVM 23.1.4 ELF cross-tools (`ld.lld`, `llvm-objcopy`, `llvm-readelf`, `llvm-dwarfdump`), and runs cross-compiled `linux-x64` (native) and `linux-arm64` (`qemu-aarch64`) ELF binaries inside WSL2.

## Commands

```text
dotnet run --project tools/Linux -c Release -- check-sysroot
dotnet run --project tools/Linux -c Release -- check-wsl
dotnet run --project tools/Linux -c Release -- run --arch x64 path/to/app
dotnet run --project tools/Linux -c Release -- run --arch arm64 path/to/app
dotnet run --project tools/Linux -c Release -- self-test
```

## Environment Variables

- `NATIVE_COMPILER_LINUX_SYSROOT`: explicit path to a Linux sysroot (overrides `toolchains/linux-sysroot-<arch>`).
- `NATIVE_COMPILER_WSL_DISTRO`: WSL2 distribution name (default: `Ubuntu-24.04`).
- `NATIVE_COMPILER_LLVM`: explicit path to LLVM 23.1.4 root (default: `toolchains/LLVM-23.1.4`).
