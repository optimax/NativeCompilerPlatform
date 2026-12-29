#!/usr/bin/env bash
# layout.sh [--platform win-x64|win-arm64] OUT [NCS [NPAS]] - lays out the shared-platform native ncs and npas with what they
# need to run on a Windows x64 or Windows ARM64 machine without .NET, Delphi or C# tools, and packages the layout as a zip and
# MSI (TO-DO "Self-Hosting: The Clean-Machine Test (M13)", "Distribution: One Package of ncs and npas", "Platform: One
# Language-Neutral Driver" Question 13(b), and "Target Win-Arm64" Part 5; tests\SelfHost\implementation.md, "The clean-machine layout"):
#   OUT\bin                     thin ncs.exe and npas.exe; NativeCore.dll and NativeCompiler.Platform.dll (shared by both);
#                               LLVM-C.dll, which ONLY NativeCompiler.Platform.dll imports; the native core, NativeCore.nlib,
#                               and the correctly rounded math library it calls, CoreMath.nlib, which the layout's ncs
#                               writes of this checkout's runtime\NativeCore and runtime\CoreMath (ncs --emit-core), so that
#                               they name that ncs; bin\shared\NativeCore.dll and bin\shared\NativeCore.nlib (for
#                               external --shared-core libraries such as Native.UI); the metadata ncs binds programs against (NativeCSharp.Helpers.dll and
#                               NativeCompiler.Helpers.dll, the C# frontend's and the platform's helper libraries, and in
#                               runtime-pack four .NET assemblies of the pinned, MIT-licensed runtime pack
#                               Microsoft.NETCore.App.Runtime.win-x64 with the pack's LICENSE.TXT and THIRD-PARTY-NOTICES.TXT,
#                               the runtime-pack folder beside NCS); and rtl, the Native Pascal run-time library: this
#                               checkout's units with their .nlib files, which the layout's npas writes (npas --build-rtl)
#   OUT\toolchains\LLVM-23.1.4  LLVM-C.dll, lld-link and llvm-dlltool, which ncs and npas run
#   OUT\THIRD-PARTY-NOTICES.md  the repository's third-party notices, which cover what the layout ships
#   OUT\License.txt             the compilers' license, copied from root LICENSE
#   OUT\check.cmd, OUT\programs the clean-machine check (check.cmd's own comment), with the CLR's expected outputs
#   OUT-package\NAME.zip        the package: the layout as the folder NAME, OUT's own name, zipped by Windows' tar.exe
#   OUT-package\NAME-symbols.zip
#                               the symbols archive of the same version: ncs.pdb, npas.pdb, NativeCompiler.Platform.pdb,
#                               NativeCore.pdb, and version.txt, kept out of the distribution package and installer
#                               (question 2's answer (b), Documents\architecture\native-debug-info-v1-draft.md, section 9 parts 8a and 8b)
#   OUT-package\NAME.msi        the installer of the same folder, built by installer\NativeCompiler.Installer.wixproj with
#                               WiX 5.0.2 from NuGet (TO-DO "Distribution: An Installer Made From the Package's Folder"),
#                               version 0.1.<commits of this checkout>; when NCP_SIGNTOOL_ARGUMENTS is set, Authenticode-signs
#                               shipped .exe/.dll binaries before --emit-core (so NativeCore.nlib records the signed compiler
#                               identity) and signs the MSI via the wixproj's SignOutput (override signtool via NCP_SIGNTOOL_PATH)
#   OUT-sandbox.wsb             a Windows Sandbox configuration that extracts the package in the sandbox with tar, runs the
#                               check there, then installs the MSI, checks it (installer\sandbox-msi.cmd) and removes it,
#                               and writes the results to OUT-results
# NCS and NPAS are the shared-platform native compilers to lay out, by default those tests\SelfHost and tests\PascalNative
# built (work\ncs.exe and work\npas.exe, built against the same NativeCore.dll + NativeCompiler.Platform.dll via
# tests\PascalNative -- --platform-dir <SelfHost\work\platform>). The toolchain, the core's source and the run-time
# library's units come from this checkout. The core's .nlib names the compiler by its files' content, the stamps its link
# wrote left out: a copy of the layout, or a zip of it unzipped, need not keep the files' times.
set -euo pipefail
root=$(cd "$(dirname "$0")/../.." && pwd)
platform=""
if [ "${1:-}" = "--platform" ]; then
  platform=${2:?--platform requires win-x64 or win-arm64}
  shift 2
fi
out=${1:?usage: layout.sh [--platform win-x64|win-arm64] OUT [NCS [NPAS [NCP]]]}
ncs=${2:-$root/tests/SelfHost/bin/Release/net10.0/work/ncs.exe}
npas=${3:-$root/tests/PascalNative/bin/Release/net10.0/work/npas.exe}
work=$(dirname "$ncs")
ncp=${4:-$work/ncp.exe}
ncs_pdb=${ncs%.exe}.pdb
npas_pdb=${npas%.exe}.pdb
ncp_pdb=${ncp%.exe}.pdb
npas_work=$(dirname "$npas")
core_dll=$work/NativeCore.dll
core_pdb=$work/NativeCore.pdb
platform_dll=$work/NativeCompiler.Platform.dll
platform_pdb=$work/NativeCompiler.Platform.pdb
host_is_arm64=0
if [ "${PROCESSOR_ARCHITECTURE:-}" = "ARM64" ] || [ "${PROCESSOR_ARCHITEW6432:-}" = "ARM64" ] || [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then
  host_is_arm64=1
fi
if [ -n "${NATIVE_COMPILER_LLVM:-}" ]; then
  host_llvm=$NATIVE_COMPILER_LLVM/bin
elif [ -f "$root/toolchains/LLVM-23.1.4/bin/LLVM-C.dll" ]; then
  host_llvm=$root/toolchains/LLVM-23.1.4/bin
else
  host_llvm=$root/../../toolchains/LLVM-23.1.4/bin
fi
[ -f "$ncs" ] || { echo "no native ncs at $ncs: run tests/SelfHost first"; exit 1; }
if [ -z "$platform" ]; then
  if [ -x "$host_llvm/llvm-readobj.exe" ] && "$host_llvm/llvm-readobj.exe" --file-headers "$ncs" 2>/dev/null | grep -q 'IMAGE_FILE_MACHINE_ARM64'; then
    platform="win-arm64"
  else
    platform="win-x64"
  fi
fi
case "$platform" in
  win-x64)
    expected_machine="IMAGE_FILE_MACHINE_AMD64"
    msi_platform="x64"
    llvm="$host_llvm"
    ;;
  win-arm64)
    expected_machine="IMAGE_FILE_MACHINE_ARM64"
    msi_platform="arm64"
    if [ -n "${NATIVE_COMPILER_LLVM_ARM64:-}" ]; then
      llvm=$NATIVE_COMPILER_LLVM_ARM64/bin
    elif [ "$host_is_arm64" -eq 1 ]; then
      llvm="$host_llvm"
    elif [ -f "$root/toolchains/LLVM-23.1.4-win-arm64/bin/LLVM-C.dll" ]; then
      llvm=$root/toolchains/LLVM-23.1.4-win-arm64/bin
    else
      llvm=$root/../../toolchains/LLVM-23.1.4-win-arm64/bin
    fi
    ;;
  *)
    echo "unsupported --platform: $platform (expected win-x64 or win-arm64)" >&2
    exit 2
    ;;
esac
cross_pack=0
if [ "$platform" = "win-arm64" ] && [ "$host_is_arm64" -eq 0 ]; then
  cross_pack=1
fi
units=$root/src/frontends/pascal/NativePascal.Helpers/Units
tar=/c/Windows/System32/tar.exe
[ -f "$ncs_pdb" ] || { echo "no $ncs_pdb beside $ncs: run tests/SelfHost with debug information"; exit 1; }
[ -f "$core_dll" ] || { echo "no $core_dll beside $ncs: run tests/SelfHost (shared-platform default)"; exit 1; }
[ -f "$core_pdb" ] || { echo "no $core_pdb beside $ncs: run tests/SelfHost with debug information"; exit 1; }
[ -f "$platform_dll" ] || { echo "no $platform_dll beside $ncs: run tests/SelfHost (shared-platform default)"; exit 1; }
[ -f "$platform_pdb" ] || { echo "no $platform_pdb beside $ncs: run tests/SelfHost with debug information"; exit 1; }
[ -f "$npas" ] || { echo "no native npas at $npas: run tests/PascalNative first"; exit 1; }
[ -f "$npas_pdb" ] || { echo "no $npas_pdb beside $npas: run tests/PascalNative with debug information"; exit 1; }
[ -f "$ncp" ] || { echo "no native ncp at $ncp: run tests/SelfHost first"; exit 1; }
[ -f "$ncp_pdb" ] || { echo "no $ncp_pdb beside $ncp: run tests/SelfHost with debug information"; exit 1; }
[ -f "$npas_work/NativeCore.dll" ] || { echo "no NativeCore.dll beside $npas: run tests/PascalNative (shared-platform default)"; exit 1; }
[ -f "$npas_work/NativeCompiler.Platform.dll" ] || { echo "no NativeCompiler.Platform.dll beside $npas: run tests/PascalNative (shared-platform default)"; exit 1; }
if ! cmp -s "$core_dll" "$npas_work/NativeCore.dll" || ! cmp -s "$platform_dll" "$npas_work/NativeCompiler.Platform.dll"; then
  echo "NativeCore.dll or NativeCompiler.Platform.dll beside $ncs and $npas differ:"
  echo "  rebuild npas against ncs's platform DLL with: dotnet run -c Release --project tests/PascalNative -- --platform-dir $(cygpath -w "$work/platform")"
  exit 1
fi
[ -f "$llvm/LLVM-C.dll" ] || { echo "no LLVM 23.1.4 ($platform) at $llvm: run tools/fetch-toolchains.sh --platform $platform"; exit 1; }
[ -x "$host_llvm/llvm-readobj.exe" ] || { echo "no host llvm-readobj.exe at $host_llvm"; exit 1; }
[ -f "$tar" ] || { echo "no Windows tar.exe at $tar"; exit 1; }
# The .NET assemblies ncs binds against, in runtime-pack beside it, where tests/SelfHost copies them from Stage 0's: the
# pinned runtime pack's (RuntimePackVersion in the C# frontend's project), with its license and notices, under the
# package's MIT license rather than an installed runtime's terms.
pack_files="System.Private.CoreLib.dll System.Runtime.dll System.Linq.dll System.Security.Cryptography.dll LICENSE.TXT THIRD-PARTY-NOTICES.TXT"
for f in NativeCSharp.Helpers.dll NativeCompiler.Helpers.dll; do
  [ -f "$work/$f" ] || { echo "no $f beside $ncs: tests/SelfHost puts it there"; exit 1; }
done
for f in $pack_files; do
  [ -f "$work/runtime-pack/$f" ] || { echo "no runtime-pack/$f beside $ncs: tests/SelfHost puts it there"; exit 1; }
done
name=$(basename "$out")
rm -rf "$out" "$out-results" "$out-package"
mkdir -p "$out/bin/rtl" "$out/bin/runtime-pack" "$out/toolchains/LLVM-23.1.4/bin" "$out-results" "$out-package"
cp "$ncs" "$out/bin/ncs.exe"
cp "$npas" "$out/bin/npas.exe"
cp "$ncp" "$out/bin/ncp.exe"
cp "$core_dll" "$out/bin/NativeCore.dll"
cp "$platform_dll" "$out/bin/NativeCompiler.Platform.dll"
cp "$work/NativeCSharp.Helpers.dll" "$work/NativeCompiler.Helpers.dll" "$out/bin/"
for f in $pack_files; do cp "$work/runtime-pack/$f" "$out/bin/runtime-pack/"; done
cp "$llvm/LLVM-C.dll" "$out/bin/"
for f in LLVM-C.dll lld-link.exe llvm-dlltool.exe; do cp "$llvm/$f" "$out/toolchains/LLVM-23.1.4/bin/"; done
cp "$root/THIRD-PARTY-NOTICES.md" "$out/"
cp "$root/LICENSE" "$out/License.txt"
cp "$units"/*.pas "$out/bin/rtl/"
# Verify PE machine type and shared-platform import isolation: every native image matches $platform,
# both thin executables import NativeCompiler.Platform.dll and NativeCore.dll (not LLVM-C.dll),
# and ONLY NativeCompiler.Platform.dll imports LLVM-C.dll.
check_machine() {
  "$host_llvm/llvm-readobj.exe" --file-headers "$1" | grep -q "$expected_machine" || {
    echo "$1 does not have expected PE machine $expected_machine (for $platform)"; exit 1;
  }
}
for bin_check in "$out/bin/ncs.exe" "$out/bin/npas.exe" "$out/bin/ncp.exe" "$out/bin/NativeCore.dll" "$out/bin/NativeCompiler.Platform.dll" \
    "$out/bin/LLVM-C.dll" "$out/toolchains/LLVM-23.1.4/bin/LLVM-C.dll" "$out/toolchains/LLVM-23.1.4/bin/lld-link.exe" \
    "$out/toolchains/LLVM-23.1.4/bin/llvm-dlltool.exe"; do
  check_machine "$bin_check"
done
imports_of() {
  "$host_llvm/llvm-readobj.exe" --coff-imports "$1" | sed -n 's/^[[:space:]]*Name:[[:space:]]*\([^[:space:]]*\)[[:space:]]*$/\1/p' | tr '[:upper:]' '[:lower:]' | sort -u
}
core_imports=$(imports_of "$out/bin/NativeCore.dll")
plat_imports=$(imports_of "$out/bin/NativeCompiler.Platform.dll")
ncs_imports=$(imports_of "$out/bin/ncs.exe")
npas_imports=$(imports_of "$out/bin/npas.exe")
ncp_imports=$(imports_of "$out/bin/ncp.exe")
if echo "$core_imports" | grep -qx 'llvm-c\.dll'; then echo "unexpected LLVM-C.dll import in NativeCore.dll"; exit 1; fi
echo "$plat_imports" | grep -qx 'nativecore\.dll' || { echo "NativeCompiler.Platform.dll does not import NativeCore.dll"; exit 1; }
echo "$plat_imports" | grep -qx 'llvm-c\.dll' || { echo "NativeCompiler.Platform.dll does not import LLVM-C.dll"; exit 1; }
for bin_name in ncs.exe npas.exe ncp.exe; do
  case "$bin_name" in
    ncs.exe) bin_imports="$ncs_imports" ;;
    npas.exe) bin_imports="$npas_imports" ;;
    ncp.exe) bin_imports="$ncp_imports" ;;
  esac
  echo "$bin_imports" | grep -qx 'nativecompiler\.platform\.dll' || { echo "$bin_name does not import NativeCompiler.Platform.dll"; exit 1; }
  echo "$bin_imports" | grep -qx 'nativecore\.dll' || { echo "$bin_name does not import NativeCore.dll"; exit 1; }
  if echo "$bin_imports" | grep -qx 'llvm-c\.dll'; then echo "$bin_name must not import LLVM-C.dll directly"; exit 1; fi
done
# Optional Authenticode signing of shipped PE binaries (off by default unless NCP_SIGNTOOL_ARGUMENTS is set).
# Signed BEFORE ncs --emit-core so NativeCore.nlib and CoreMath.nlib record the exact post-signing compiler identity.
sign_pe() {
  [ -n "${NCP_SIGNTOOL_ARGUMENTS:-}" ] || return 0
  local st="${NCP_SIGNTOOL_PATH:-signtool.exe}"
  command -v "$st" >/dev/null 2>&1 || [ -x "$st" ] || { echo "NCP_SIGNTOOL_ARGUMENTS is set but signtool not found at '$st' (set NCP_SIGNTOOL_PATH)" >&2; exit 1; }
  local win_file
  win_file=$(cygpath -w "$1")
  eval "MSYS_NO_PATHCONV=1 \"\$st\" sign $NCP_SIGNTOOL_ARGUMENTS \"\$win_file\""
}
for pe in "$out/bin/NativeCore.dll" "$out/bin/NativeCompiler.Platform.dll" "$out/bin/ncs.exe" "$out/bin/npas.exe" "$out/bin/ncp.exe"; do
  sign_pe "$pe"
done
# The core and the correctly rounded math library it calls first, so that bin\CoreMath.nlib is there when the run-time
# library's units are built (Documents\architecture\core-math-library-v1-draft.md, section 8.3).
# When cross-packaging win-arm64 on a Windows x64 host, run Stage 0 host ncs/npas with --platform win-arm64 and
# --for-compiler "$out/bin/ncs.exe" so NativeCore.nlib and CoreMath.nlib carry the shipped ARM64 compiler's exact identity.
if [ "$cross_pack" -eq 1 ]; then
  host_ncs="$root/src/frontends/csharp/NativeCSharp.Compiler/bin/Release/net10.0/ncs.exe"
  host_npas="$root/src/frontends/pascal/NativePascal.Compiler/bin/Release/net10.0/npas.exe"
  [ -x "$host_ncs" ] || { echo "no Stage 0 host ncs at $host_ncs: run dotnet build DevTools.slnx -c Release first"; exit 1; }
  [ -x "$host_npas" ] || { echo "no Stage 0 host npas at $host_npas: run dotnet build DevTools.slnx -c Release first"; exit 1; }
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$host_ncs" --platform "$platform" --emit-core "$out/bin/NativeCore.nlib" --for-compiler "$out/bin/ncs.exe"
else
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$out/bin/ncs.exe" --emit-core "$out/bin/NativeCore.nlib"
fi
[ -f "$out/bin/CoreMath.nlib" ] || { echo "ncs --emit-core wrote no CoreMath.nlib beside NativeCore.nlib"; exit 1; }
# Build shared NativeCore.dll + NativeCore.nlib under bin/shared/ for external --shared-core libraries (such as Native.UI).
mkdir -p "$out/bin/shared"
if [ "$cross_pack" -eq 1 ]; then
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$host_ncs" --platform "$platform" --emit-core-dll "$out/bin/shared/NativeCore.dll"
  [ -f "$out/bin/shared/NativeCore.dll" ] || { echo "ncs --emit-core-dll wrote no NativeCore.dll in bin/shared"; exit 1; }
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$host_ncs" --platform "$platform" --emit-core "$out/bin/shared/NativeCore.nlib" --for-compiler "$out/bin/ncs.exe"
else
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$out/bin/ncs.exe" --emit-core-dll "$out/bin/shared/NativeCore.dll"
  [ -f "$out/bin/shared/NativeCore.dll" ] || { echo "ncs --emit-core-dll wrote no NativeCore.dll in bin/shared"; exit 1; }
fi
check_machine "$out/bin/shared/NativeCore.dll"
rm -f "$out/bin/shared/NativeCore.pdb"
sign_pe "$out/bin/shared/NativeCore.dll"
if [ "$cross_pack" -eq 1 ]; then
  NATIVE_PASCAL_RTL= "$host_npas" --platform "$platform" --build-rtl --rtl "$out/bin/rtl" --library-path "$out/bin"
else
  NATIVE_PASCAL_RTL= "$out/bin/npas.exe" --build-rtl --rtl "$out/bin/rtl"
fi
if [ "$platform" = "win-x64" ]; then
  rtl_nlib_dir="$out/bin/rtl"
else
  rtl_nlib_dir="$out/bin/rtl/$platform"
fi
written=$(ls "$rtl_nlib_dir"/*.nlib | wc -l)
sources=$(ls "$out/bin/rtl"/*.pas | wc -l)
[ "$written" -eq "$sources" ] || { echo "npas --build-rtl wrote $written .nlib files in $rtl_nlib_dir for $sources units"; exit 1; }
# For win-x64 layouts, also pre-build win-x86 (Win32) NativeCore.nlib, shared NativeCore.dll, and Pascal RTL .nlib units
# so installed win-x64 distributions support --platform win-x86 without requiring core or RTL source trees.
if [ "$platform" = "win-x64" ]; then
  mkdir -p "$out/bin/win-x86" "$out/bin/shared/win-x86"
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$out/bin/ncs.exe" --platform win-x86 --emit-core "$out/bin/win-x86/NativeCore.nlib"
  [ -f "$out/bin/win-x86/NativeCore.nlib" ] || { echo "ncs --platform win-x86 --emit-core wrote no NativeCore.nlib"; exit 1; }
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$out/bin/ncs.exe" --platform win-x86 --emit-core-dll "$out/bin/shared/win-x86/NativeCore.dll"
  [ -f "$out/bin/shared/win-x86/NativeCore.dll" ] || { echo "ncs --platform win-x86 --emit-core-dll wrote no NativeCore.dll"; exit 1; }
  "$host_llvm/llvm-readobj.exe" --file-headers "$out/bin/shared/win-x86/NativeCore.dll" | grep -q "IMAGE_FILE_MACHINE_I386" || {
    echo "$out/bin/shared/win-x86/NativeCore.dll does not have expected PE machine IMAGE_FILE_MACHINE_I386"; exit 1;
  }
  rm -f "$out/bin/shared/win-x86/NativeCore.pdb"
  sign_pe "$out/bin/shared/win-x86/NativeCore.dll"
  NATIVE_PASCAL_RTL= "$out/bin/npas.exe" --platform win-x86 --build-rtl --rtl "$out/bin/rtl"
  win32_written=$(ls "$out/bin/rtl/win-x86"/*.nlib | wc -l)
  [ "$win32_written" -eq "$sources" ] || { echo "npas --platform win-x86 --build-rtl wrote $win32_written .nlib files for $sources units"; exit 1; }
fi
cp "$root/tests/SelfHost/clean-machine/check.cmd" "$out/"
cp -r "$root/tests/SelfHost/clean-machine/programs" "$out/programs"
layout=$(cygpath -w "$(cd "$out" && pwd)")
parent=$(cygpath -w "$(cd "$out/.." && pwd)")
package=$(cygpath -w "$(cd "$out-package" && pwd)")
results=$(cygpath -w "$(cd "$out-results" && pwd)")
MSYS_NO_PATHCONV=1 "$tar" -a -c -f "$package\\$name.zip" -C "$parent" "$name"
version=0.1.$(git -C "$root" rev-list --count HEAD)
# Symbols archive of the same version (question 2's answer (b)): PDBs kept out of the distribution package and installer.
symbols_stage="$out-package/$name-symbols"
mkdir -p "$symbols_stage"
cp "$ncs_pdb" "$symbols_stage/ncs.pdb"
cp "$npas_pdb" "$symbols_stage/npas.pdb"
cp "$ncp_pdb" "$symbols_stage/ncp.pdb"
cp "$platform_pdb" "$symbols_stage/NativeCompiler.Platform.pdb"
cp "$core_pdb" "$symbols_stage/NativeCore.pdb"
printf '%s\n' "$version" > "$symbols_stage/version.txt"
MSYS_NO_PATHCONV=1 "$tar" -a -c -f "$package\\$name-symbols.zip" -C "$package" "$name-symbols"
rm -rf "$symbols_stage"
sign=()
if [ -n "${NCP_SIGNTOOL_ARGUMENTS:-}" ]; then
  sign=(-p:SignOutput=true "-p:SignToolArguments=$NCP_SIGNTOOL_ARGUMENTS")
  [ -z "${NCP_SIGNTOOL_PATH:-}" ] || sign+=("-p:SignToolPath=$NCP_SIGNTOOL_PATH")
fi
MSYS_NO_PATHCONV=1 dotnet build "$(cygpath -w "$root/tests/SelfHost/installer/NativeCompiler.Installer.wixproj")" -c Release --no-incremental \
  -nologo -v:minimal "-p:LayoutFolder=$layout" "-p:PackageName=$name" "-p:ProductVersion=$version" "-p:InstallerPlatform=$msi_platform" -o "$package" "${sign[@]}"
rm -f "$out-package/$name.wixpdb"
cp "$root/tests/SelfHost/installer/sandbox-msi.cmd" "$out-package/"
cat > "$out-sandbox.wsb" <<EOF
<Configuration>
  <Networking>Disable</Networking>
  <MappedFolders>
    <MappedFolder>
      <HostFolder>$package</HostFolder>
      <SandboxFolder>C:\ncs-package</SandboxFolder>
      <ReadOnly>true</ReadOnly>
    </MappedFolder>
    <MappedFolder>
      <HostFolder>$results</HostFolder>
      <SandboxFolder>C:\ncs-results</SandboxFolder>
      <ReadOnly>false</ReadOnly>
    </MappedFolder>
  </MappedFolders>
  <LogonCommand>
    <Command>cmd.exe /c "mkdir C:\ncs &amp; C:\Windows\System32\tar.exe -x -f C:\ncs-package\\$name.zip -C C:\ncs &gt; C:\ncs-results\extract.txt 2&gt;&amp;1 &amp; call C:\ncs\\$name\check.cmd C:\ncs-results &amp; call C:\ncs-package\sandbox-msi.cmd C:\ncs-package\\$name.msi C:\ncs-results\msi"</Command>
  </LogonCommand>
</Configuration>
EOF
echo "laid out $(du -sh "$out" | cut -f1) in $layout; the package: $package\\$name.zip, $(du -sh "$out-package/$name.zip" | cut -f1); the symbols: $package\\$name-symbols.zip, $(du -sh "$out-package/$name-symbols.zip" | cut -f1); the installer: $package\\$name.msi, $(du -sh "$out-package/$name.msi" | cut -f1), version $version; the check: $layout\\check.cmd; in Windows Sandbox: $(cygpath -w "$out-sandbox.wsb"), results in $results"
