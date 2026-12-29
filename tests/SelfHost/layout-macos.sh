#!/usr/bin/env bash
# layout-macos.sh OUT [NCS [NPAS]] - lays out the relocatable macOS shared-platform native ncs and npas
# (Documents/architecture/macos-target-v1-draft.md, section 12):
#   OUT/bin/ncs, OUT/bin/npas                     thin native frontends importing @rpath/libNativeCompiler.Platform.dylib and @rpath/libNativeCore.dylib
#   OUT/bin/libNativeCore.dylib                   shared native core runtime dylib
#   OUT/bin/libNativeCompiler.Platform.dylib      shared platform dylib (the ONLY image linking libLLVM.dylib)
#   OUT/bin/libLLVM.dylib                         LLVM 23.1.4 shared library loaded via @loader_path
#   OUT/bin/NativeCore.nlib, OUT/bin/CoreMath.nlib, OUT/bin/runtime-pack/*, OUT/bin/rtl/*
#   OUT/toolchains/LLVM-23.1.4/bin/{ld64.lld,llvm-lipo,dsymutil,llvm-objdump}
#   OUT/THIRD-PARTY-NOTICES.md, OUT/License.txt, OUT/check.sh, OUT/programs/
#   OUT-package/NAME.tar.gz                       relocatable macOS archive
#   OUT-package/NAME-symbols.tar.gz               .dSYM bundles (ncs, npas, libNativeCompiler.Platform.dylib, libNativeCore.dylib) + version.txt
#   OUT-package/NAME.pkg                          macOS installer package (when pkgbuild and productbuild are available on macOS)
# Optional signing & notarization environment variables (on Darwin; off by default when unset):
#   NCP_APPLE_SIGN_IDENTITY                       Developer ID Application identity for codesign (--options runtime --timestamp),
#                                                 applied BEFORE --emit-core so NativeCore.nlib records the signed binary identity
#   NCP_APPLE_INSTALLER_IDENTITY                  Developer ID Installer identity passed to productbuild --sign
#   NCP_APPLE_NOTARY_PROFILE                      xcrun notarytool keychain profile to notarize and staple the .pkg (and notarize
#                                                 a temporary zip of the portable archive so its binaries have notarized tickets)
set -euo pipefail

root=$(cd "$(dirname "$0")/../.." && pwd)
out=${1:?usage: layout-macos.sh OUT [NCS [NPAS [NCP]]]}
ncs=${2:-$root/tests/SelfHost/bin/Release/net10.0/work/ncs}
npas=${3:-$root/tests/PascalNative/bin/Release/net10.0/work/npas}
work=$(dirname "$ncs")
ncp=${4:-$work/ncp}
npas_work=$(dirname "$npas")

core_dylib=$work/libNativeCore.dylib
platform_dylib=$work/libNativeCompiler.Platform.dylib
ncs_dsym=${ncs}.dSYM
npas_dsym=${npas}.dSYM
ncp_dsym=${ncp}.dSYM
core_dsym=${core_dylib}.dSYM
platform_dsym=${platform_dylib}.dSYM

if [ -n "${NATIVE_COMPILER_LLVM:-}" ]; then
  llvm_root=$NATIVE_COMPILER_LLVM
elif [ -d "$root/toolchains/LLVM-23.1.4" ]; then
  llvm_root=$root/toolchains/LLVM-23.1.4
else
  llvm_root=$root/../../toolchains/LLVM-23.1.4
fi
llvm_bin=$llvm_root/bin
llvm_lib=$llvm_root/lib
llvm_dylib="$llvm_lib/libLLVM.dylib"
[ -f "$llvm_dylib" ] || llvm_dylib="$llvm_bin/libLLVM.dylib"

units=$root/src/frontends/pascal/NativePascal.Helpers/Units

for req in "$ncs" "$npas" "$ncp" "$core_dylib" "$platform_dylib" "$llvm_dylib"; do
  [ -f "$req" ] || { echo "missing required macOS binary: $req" >&2; exit 1; }
done
if ! cmp -s "$core_dylib" "$npas_work/libNativeCore.dylib" || ! cmp -s "$platform_dylib" "$npas_work/libNativeCompiler.Platform.dylib"; then
  echo "libNativeCore.dylib or libNativeCompiler.Platform.dylib beside $ncs and $npas differ" >&2
  exit 1
fi

pack_files="System.Private.CoreLib.dll System.Runtime.dll System.Linq.dll System.Security.Cryptography.dll LICENSE.TXT THIRD-PARTY-NOTICES.TXT"
for f in NativeCSharp.Helpers.dll NativeCompiler.Helpers.dll; do
  [ -f "$work/$f" ] || { echo "missing $f beside $ncs" >&2; exit 1; }
done
for f in $pack_files; do
  [ -f "$work/runtime-pack/$f" ] || { echo "missing runtime-pack/$f beside $ncs" >&2; exit 1; }
done

name=$(basename "$out")
rm -rf "$out" "$out-package"
mkdir -p "$out/bin/rtl" "$out/bin/runtime-pack" "$out/toolchains/LLVM-23.1.4/bin" "$out/toolchains/LLVM-23.1.4/lib" "$out-package"

cp "$ncs" "$out/bin/ncs"
cp "$npas" "$out/bin/npas"
cp "$ncp" "$out/bin/ncp"
chmod +x "$out/bin/ncs" "$out/bin/npas" "$out/bin/ncp"
cp "$core_dylib" "$out/bin/libNativeCore.dylib"
cp "$platform_dylib" "$out/bin/libNativeCompiler.Platform.dylib"
cp "$llvm_dylib" "$out/bin/libLLVM.dylib"
cp "$llvm_dylib" "$out/toolchains/LLVM-23.1.4/lib/libLLVM.dylib"
cp "$work/NativeCSharp.Helpers.dll" "$work/NativeCompiler.Helpers.dll" "$out/bin/"
for f in $pack_files; do cp "$work/runtime-pack/$f" "$out/bin/runtime-pack/"; done
for tool in ld64.lld llvm-lipo dsymutil llvm-objdump; do
  [ -x "$llvm_bin/$tool" ] || { echo "missing LLVM tool: $llvm_bin/$tool" >&2; exit 1; }
  cp "$llvm_bin/$tool" "$out/toolchains/LLVM-23.1.4/bin/$tool"
done
cp "$root/THIRD-PARTY-NOTICES.md" "$out/"
cp "$root/LICENSE" "$out/License.txt"
cp "$units"/*.pas "$out/bin/rtl/"

# Verify shared-platform Mach-O import isolation:
# - libNativeCore.dylib must NOT link libLLVM.dylib
# - libNativeCompiler.Platform.dylib links libNativeCore.dylib and libLLVM.dylib
# - thin ncs and npas link libNativeCompiler.Platform.dylib and libNativeCore.dylib, NOT libLLVM.dylib
dylibs_of() {
  if command -v otool >/dev/null 2>&1; then
    otool -L "$1" | tail -n +2 | awk '{print $1}'
  else
    "$llvm_bin/llvm-objdump" --macho --dylibs-used "$1" | tail -n +2 | awk '{print $1}'
  fi
}

core_deps=$(dylibs_of "$out/bin/libNativeCore.dylib")
plat_deps=$(dylibs_of "$out/bin/libNativeCompiler.Platform.dylib")
ncs_deps=$(dylibs_of "$out/bin/ncs")
npas_deps=$(dylibs_of "$out/bin/npas")
ncp_deps=$(dylibs_of "$out/bin/ncp")

if echo "$core_deps" | grep -qi 'libLLVM'; then echo "unexpected libLLVM dependency in libNativeCore.dylib" >&2; exit 1; fi
echo "$plat_deps" | grep -qi 'libNativeCore\.dylib' || { echo "libNativeCompiler.Platform.dylib missing libNativeCore.dylib" >&2; exit 1; }
echo "$plat_deps" | grep -qi 'libLLVM' || { echo "libNativeCompiler.Platform.dylib missing libLLVM" >&2; exit 1; }
for bin_name in ncs npas ncp; do
  case "$bin_name" in
    ncs) deps="$ncs_deps" ;;
    npas) deps="$npas_deps" ;;
    ncp) deps="$ncp_deps" ;;
  esac
  echo "$deps" | grep -qi 'libNativeCompiler\.Platform\.dylib' || { echo "$bin_name missing libNativeCompiler.Platform.dylib" >&2; exit 1; }
  echo "$deps" | grep -qi 'libNativeCore\.dylib' || { echo "$bin_name missing libNativeCore.dylib" >&2; exit 1; }
  if echo "$deps" | grep -qi 'libLLVM'; then echo "$bin_name must not link libLLVM directly" >&2; exit 1; fi
done

# Optional Developer ID signing (hardened runtime + timestamp) BEFORE --emit-core so NativeCore.nlib stamps signed binaries.
if [ "$(uname -s)" = "Darwin" ] && [ -n "${NCP_APPLE_SIGN_IDENTITY:-}" ]; then
  sign_macho() {
    codesign --force --options runtime --timestamp --sign "$NCP_APPLE_SIGN_IDENTITY" "$1"
    codesign --verify --strict "$1"
  }
  for macho in "$out/bin/libLLVM.dylib" "$out/bin/libNativeCore.dylib" "$out/bin/libNativeCompiler.Platform.dylib" \
      "$out/bin/ncs" "$out/bin/npas" "$out/bin/ncp" "$out/toolchains/LLVM-23.1.4/lib/libLLVM.dylib" \
      "$out/toolchains/LLVM-23.1.4/bin/ld64.lld" "$out/toolchains/LLVM-23.1.4/bin/llvm-lipo" \
      "$out/toolchains/LLVM-23.1.4/bin/dsymutil" "$out/toolchains/LLVM-23.1.4/bin/llvm-objdump"; do
    sign_macho "$macho"
  done
fi

# Emit NativeCore.nlib + CoreMath.nlib and build macOS Pascal RTL .nlibs when running natively on macOS.
if [ "$(uname -s)" = "Darwin" ]; then
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$out/bin/ncs" --emit-core "$out/bin/NativeCore.nlib"
  [ -f "$out/bin/CoreMath.nlib" ] || { echo "ncs --emit-core wrote no CoreMath.nlib beside NativeCore.nlib" >&2; exit 1; }
  NATIVE_PASCAL_RTL= "$out/bin/npas" --build-rtl --rtl "$out/bin/rtl"
fi

cp "$root/tests/SelfHost/clean-machine/check-macos.sh" "$out/check.sh"
chmod +x "$out/check.sh"
cp -r "$root/tests/SelfHost/clean-machine/programs" "$out/programs"

parent=$(cd "$out/.." && pwd)
version=${NCP_VERSION:-0.1.$(git -C "$root" rev-list --count HEAD 2>/dev/null || echo 0)}

tar -czf "$out-package/$name.tar.gz" -C "$parent" "$name"

# Symbols archive (.dSYM bundles kept out of the distribution tarball and .pkg installer).
symbols_stage="$out-package/$name-symbols"
mkdir -p "$symbols_stage"
for dsym in "$ncs_dsym" "$npas_dsym" "$ncp_dsym" "$platform_dsym" "$core_dsym"; do
  [ -d "$dsym" ] && cp -r "$dsym" "$symbols_stage/"
done
printf '%s\n' "$version" > "$symbols_stage/version.txt"
tar -czf "$out-package/$name-symbols.tar.gz" -C "$out-package" "$name-symbols"
rm -rf "$symbols_stage"

pkg_note=""
if [ "$(uname -s)" = "Darwin" ] && command -v pkgbuild >/dev/null 2>&1 && command -v productbuild >/dev/null 2>&1; then
  pkg_root="$out-package/pkg-root"
  mkdir -p "$pkg_root/usr/local/lib/optimax-ncp" "$pkg_root/etc/paths.d"
  cp -r "$out"/* "$pkg_root/usr/local/lib/optimax-ncp/"
  printf '%s\n' "/usr/local/lib/optimax-ncp/bin" > "$pkg_root/etc/paths.d/optimax-ncp"
  pkgbuild --root "$pkg_root" --identifier "com.optimax.ncp" --version "$version" \
    --install-location "/" "$out-package/$name-component.pkg"
  if [ -n "${NCP_APPLE_INSTALLER_IDENTITY:-}" ]; then
    productbuild --sign "$NCP_APPLE_INSTALLER_IDENTITY" --package "$out-package/$name-component.pkg" "$out-package/$name.pkg"
  else
    productbuild --package "$out-package/$name-component.pkg" "$out-package/$name.pkg"
  fi
  rm -rf "$pkg_root" "$out-package/$name-component.pkg"
  if [ -n "${NCP_APPLE_NOTARY_PROFILE:-}" ]; then
    xcrun notarytool submit "$out-package/$name.pkg" --keychain-profile "$NCP_APPLE_NOTARY_PROFILE" --wait
    xcrun stapler staple "$out-package/$name.pkg"
    xcrun stapler validate "$out-package/$name.pkg"
    notary_zip="$out-package/$name-notarize.zip"
    ditto -c -k --keepParent "$out" "$notary_zip"
    xcrun notarytool submit "$notary_zip" --keychain-profile "$NCP_APPLE_NOTARY_PROFILE" --wait
    rm -f "$notary_zip"
  fi
  pkg_note="; installer: $out-package/$name.pkg"
fi

echo "laid out macOS package in $out; archive: $out-package/$name.tar.gz; symbols: $out-package/$name-symbols.tar.gz; version $version${pkg_note}"
