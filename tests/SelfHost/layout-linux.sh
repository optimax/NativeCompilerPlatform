#!/usr/bin/env bash
# layout-linux.sh OUT [NCS [NPAS]] [--arch x64|arm64] - lays out the relocatable Linux shared-platform native ncs and npas
# (Documents/architecture/linux-target-v1-draft.md, sections 7 and 10 Q4):
#   OUT/bin/ncs, OUT/bin/npas                   thin native frontends importing libNativeCompiler.Platform.so and libNativeCore.so ($ORIGIN rpath)
#   OUT/bin/libNativeCore.so                    shared native core runtime ELF .so
#   OUT/bin/libNativeCompiler.Platform.so       shared platform ELF .so (the ONLY image linking libLLVM.so)
#   OUT/bin/libLLVM.so                          LLVM 23.1.4 shared library loaded via $ORIGIN
#   OUT/bin/NativeCore.nlib, OUT/bin/CoreMath.nlib, OUT/bin/runtime-pack/*, OUT/bin/rtl/*
#   OUT/toolchains/LLVM-23.1.4/bin/{ld.lld,llvm-objcopy,llvm-dwarfdump,llvm-readobj,llvm-objdump,llvm-symbolizer}
#   OUT/toolchains/LLVM-23.1.4/lib/libLLVM.so
#   OUT/THIRD-PARTY-NOTICES.md, OUT/License.txt, OUT/check.sh, OUT/programs/
#   OUT-package/NAME.tar.gz                     relocatable Linux archive
#   OUT-package/NAME-symbols.tar.gz             split .debug files (ncs, npas, libNativeCompiler.Platform.so, libNativeCore.so) + version.txt
#   OUT-package/NAME.deb                        Debian/Ubuntu package (when dpkg-deb is available)
#   OUT-package/NAME.rpm                        RPM package (when rpmbuild is available)
set -euo pipefail

root=$(cd "$(dirname "$0")/../.." && pwd)
out=""
ncs=""
npas=""
ncp=""
arch=""

while [ $# -gt 0 ]; do
  case "$1" in
    --arch)
      arch=${2:?--arch requires x64 or arm64}
      shift 2
      ;;
    *)
      if [ -z "$out" ]; then out=$1
      elif [ -z "$ncs" ]; then ncs=$1
      elif [ -z "$npas" ]; then npas=$1
      elif [ -z "$ncp" ]; then ncp=$1
      else echo "usage: layout-linux.sh OUT [NCS [NPAS [NCP]]] [--arch x64|arm64]" >&2; exit 2
      fi
      shift
      ;;
  esac
done

[ -n "$out" ] || { echo "usage: layout-linux.sh OUT [NCS [NPAS [NCP]]] [--arch x64|arm64]" >&2; exit 2; }
ncs=${ncs:-$root/tests/SelfHost/bin/Release/net10.0/work/ncs}
npas=${npas:-$root/tests/PascalNative/bin/Release/net10.0/work/npas}
work=$(dirname "$ncs")
ncp=${ncp:-$work/ncp}
npas_work=$(dirname "$npas")

if [ -z "$arch" ]; then
  case "$(basename "$out")" in
    *arm64*|*aarch64*) arch="arm64" ;;
    *x64*|*x86_64*|*amd64*) arch="x64" ;;
    *)
      if [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then arch="arm64"; else arch="x64"; fi
      ;;
  esac
fi

core_so=$work/libNativeCore.so
platform_so=$work/libNativeCompiler.Platform.so
ncs_debug=${ncs}.debug
npas_debug=${npas}.debug
ncp_debug=${ncp}.debug
core_debug=${core_so}.debug
platform_debug=${platform_so}.debug

# Locate target Linux LLVM 23.1.4 toolchain.
if [ -n "${NATIVE_COMPILER_LINUX_LLVM:-}" ]; then
  llvm_root=$NATIVE_COMPILER_LINUX_LLVM
elif [ -d "$root/toolchains/LLVM-23.1.4-linux-$arch" ]; then
  llvm_root=$root/toolchains/LLVM-23.1.4-linux-$arch
elif [ -d "$root/../../toolchains/LLVM-23.1.4-linux-$arch" ]; then
  llvm_root=$root/../../toolchains/LLVM-23.1.4-linux-$arch
elif [ -n "${NATIVE_COMPILER_LLVM:-}" ]; then
  llvm_root=$NATIVE_COMPILER_LLVM
elif [ -d "$root/toolchains/LLVM-23.1.4" ]; then
  llvm_root=$root/toolchains/LLVM-23.1.4
else
  llvm_root=$root/../../toolchains/LLVM-23.1.4
fi
llvm_bin=$llvm_root/bin
llvm_lib=$llvm_root/lib
llvm_so="$llvm_lib/libLLVM.so"
[ -f "$llvm_so" ] || llvm_so="$llvm_bin/libLLVM.so"

units=$root/src/frontends/pascal/NativePascal.Helpers/Units

for req in "$ncs" "$npas" "$ncp" "$core_so" "$platform_so" "$llvm_so"; do
  [ -f "$req" ] || { echo "missing required Linux binary: $req" >&2; exit 1; }
done
if ! cmp -s "$core_so" "$npas_work/libNativeCore.so" || ! cmp -s "$platform_so" "$npas_work/libNativeCompiler.Platform.so"; then
  echo "libNativeCore.so or libNativeCompiler.Platform.so beside $ncs and $npas differ" >&2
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

cp -L "$ncs" "$out/bin/ncs"
cp -L "$npas" "$out/bin/npas"
cp -L "$ncp" "$out/bin/ncp"
chmod +x "$out/bin/ncs" "$out/bin/npas" "$out/bin/ncp"
cp -L "$core_so" "$out/bin/libNativeCore.so"
cp -L "$platform_so" "$out/bin/libNativeCompiler.Platform.so"
cp -L "$llvm_so" "$out/bin/libLLVM.so"
cp -L "$llvm_so" "$out/toolchains/LLVM-23.1.4/lib/libLLVM.so"
chmod +x "$out/bin/libNativeCore.so" "$out/bin/libNativeCompiler.Platform.so" "$out/bin/libLLVM.so" "$out/toolchains/LLVM-23.1.4/lib/libLLVM.so"
cp "$work/NativeCSharp.Helpers.dll" "$work/NativeCompiler.Helpers.dll" "$out/bin/"
for f in $pack_files; do cp "$work/runtime-pack/$f" "$out/bin/runtime-pack/"; done
for tool in ld.lld llvm-objcopy llvm-dwarfdump llvm-readobj llvm-objdump llvm-symbolizer; do
  [ -f "$llvm_bin/$tool" ] || { echo "missing Linux LLVM tool: $llvm_bin/$tool" >&2; exit 1; }
  cp -L "$llvm_bin/$tool" "$out/toolchains/LLVM-23.1.4/bin/$tool"
  chmod +x "$out/toolchains/LLVM-23.1.4/bin/$tool"
done
cp "$root/THIRD-PARTY-NOTICES.md" "$out/"
cp "$root/LICENSE" "$out/License.txt"
cp "$units"/*.pas "$out/bin/rtl/"

# Verify shared-platform ELF DT_NEEDED import isolation:
# - libNativeCore.so must NOT link libLLVM.so
# - libNativeCompiler.Platform.so links libNativeCore.so and libLLVM.so
# - thin ncs and npas link libNativeCompiler.Platform.so and libNativeCore.so, NOT libLLVM.so
needed_of() {
  if command -v readelf >/dev/null 2>&1; then
    readelf -d "$1" | grep '(NEEDED)' || true
  else
    "$llvm_bin/llvm-readobj" --needed-libs "$1"
  fi
}

core_deps=$(needed_of "$out/bin/libNativeCore.so")
plat_deps=$(needed_of "$out/bin/libNativeCompiler.Platform.so")
ncs_deps=$(needed_of "$out/bin/ncs")
npas_deps=$(needed_of "$out/bin/npas")
ncp_deps=$(needed_of "$out/bin/ncp")

if echo "$core_deps" | grep -qi 'libLLVM'; then echo "unexpected libLLVM dependency in libNativeCore.so" >&2; exit 1; fi
echo "$plat_deps" | grep -qi 'libNativeCore\.so' || { echo "libNativeCompiler.Platform.so missing libNativeCore.so" >&2; exit 1; }
echo "$plat_deps" | grep -qi 'libLLVM' || { echo "libNativeCompiler.Platform.so missing libLLVM" >&2; exit 1; }
for bin_name in ncs npas ncp; do
  case "$bin_name" in
    ncs) deps="$ncs_deps" ;;
    npas) deps="$npas_deps" ;;
    ncp) deps="$ncp_deps" ;;
  esac
  echo "$deps" | grep -qi 'libNativeCompiler\.Platform\.so' || { echo "$bin_name missing libNativeCompiler.Platform.so" >&2; exit 1; }
  echo "$deps" | grep -qi 'libNativeCore\.so' || { echo "$bin_name missing libNativeCore.so" >&2; exit 1; }
  if echo "$deps" | grep -qi 'libLLVM'; then echo "$bin_name must not link libLLVM directly" >&2; exit 1; fi
done

# Emit NativeCore.nlib + CoreMath.nlib and build Linux Pascal RTL .nlibs.
host_matches=0
if [ "$(uname -s)" = "Linux" ]; then
  host_m=$(uname -m)
  if [ "$arch" = "x64" ] && [ "$host_m" = "x86_64" ]; then host_matches=1; fi
  if [ "$arch" = "arm64" ] && { [ "$host_m" = "aarch64" ] || [ "$host_m" = "arm64" ]; }; then host_matches=1; fi
fi

if [ "$host_matches" -eq 1 ]; then
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$out/bin/ncs" --emit-core "$out/bin/NativeCore.nlib"
  [ -f "$out/bin/CoreMath.nlib" ] || { echo "ncs --emit-core wrote no CoreMath.nlib beside NativeCore.nlib" >&2; exit 1; }
  NATIVE_PASCAL_RTL= "$out/bin/npas" --build-rtl --rtl "$out/bin/rtl"
elif [ -n "${NATIVE_COMPILER_EMIT_NCS:-}" ] && [ -n "${NATIVE_COMPILER_EMIT_NPAS:-}" ]; then
  NATIVE_COMPILER_CORE="$root/runtime/NativeCore" "$NATIVE_COMPILER_EMIT_NCS" --platform "linux-$arch" --emit-core "$out/bin/NativeCore.nlib" --for-compiler "$out/bin/ncs"
  [ -f "$out/bin/CoreMath.nlib" ] || { echo "cross ncs --emit-core wrote no CoreMath.nlib beside NativeCore.nlib" >&2; exit 1; }
  NATIVE_PASCAL_RTL= "$NATIVE_COMPILER_EMIT_NPAS" --platform "linux-$arch" --build-rtl --rtl "$out/bin/rtl" --library-path "$out/bin"
elif [ -n "${NATIVE_COMPILER_PREBUILT_NLIBS:-}" ]; then
  cp "$NATIVE_COMPILER_PREBUILT_NLIBS/NativeCore.nlib" "$NATIVE_COMPILER_PREBUILT_NLIBS/CoreMath.nlib" "$out/bin/"
  mkdir -p "$out/bin/rtl/linux-$arch"
  cp "$NATIVE_COMPILER_PREBUILT_NLIBS/rtl/linux-$arch/"*.nlib "$out/bin/rtl/linux-$arch/"
fi

cp "$root/tests/SelfHost/clean-machine/check-linux.sh" "$out/check.sh"
chmod +x "$out/check.sh"
cp -r "$root/tests/SelfHost/clean-machine/programs" "$out/programs"

parent=$(cd "$out/.." && pwd)
version=${NCP_VERSION:-0.1.$(git -C "$root" rev-list --count HEAD 2>/dev/null || echo 0)}

# 1. Relocatable portable tarball
tar -czf "$out-package/$name.tar.gz" -C "$parent" "$name"

# 2. Split DWARF symbols archive (.debug sidecars kept out of the distribution packages)
symbols_stage="$out-package/$name-symbols"
mkdir -p "$symbols_stage"
for dbg in "$ncs_debug" "$npas_debug" "$ncp_debug" "$platform_debug" "$core_debug"; do
  [ -f "$dbg" ] && cp "$dbg" "$symbols_stage/"
done
printf '%s\n' "$version" > "$symbols_stage/version.txt"
tar -czf "$out-package/$name-symbols.tar.gz" -C "$out-package" "$name-symbols"
rm -rf "$symbols_stage"

pkg_notes=""

# 3. Debian/Ubuntu .deb package
if command -v dpkg-deb >/dev/null 2>&1; then
  deb_arch=$([ "$arch" = "arm64" ] && echo "arm64" || echo "amd64")
  deb_stage="$out-package/deb-root"
  mkdir -p "$deb_stage/DEBIAN" "$deb_stage/usr/lib/optimax-ncp" "$deb_stage/usr/bin"
  cp -a "$out"/* "$deb_stage/usr/lib/optimax-ncp/"
  ln -s ../lib/optimax-ncp/bin/ncs "$deb_stage/usr/bin/ncs"
  ln -s ../lib/optimax-ncp/bin/npas "$deb_stage/usr/bin/npas"
  ln -s ../lib/optimax-ncp/bin/ncp "$deb_stage/usr/bin/ncp"
  installed_kb=$(du -sk "$deb_stage/usr" | awk '{print $1}')
  cat > "$deb_stage/DEBIAN/control" <<EOF
Package: optimax-ncp
Version: ${version}
Section: devel
Priority: optional
Architecture: ${deb_arch}
Installed-Size: ${installed_kb}
Depends: libc6 (>= 2.31), libc6-dev, libstdc++6, libgcc-s1
Maintainer: Optimax <support@optimax.dev>
Description: Native Compiler Platform (ncs, npas, and ncp) for Linux (${arch})
 Native C# (ncs), Native Pascal (npas), and unified mixed-language (ncp)
 ahead-of-time compilers with shared NativeCore runtime, LLVM 23.1.4 backend,
 and standard libraries.
EOF
  chmod 0755 "$deb_stage/DEBIAN"
  chmod 0644 "$deb_stage/DEBIAN/control"
  dpkg-deb --build --root-owner-group "$deb_stage" "$out-package/$name.deb" >/dev/null
  rm -rf "$deb_stage"
  pkg_notes="${pkg_notes}; deb: $out-package/$name.deb"
fi

# 4. RPM package
if command -v rpmbuild >/dev/null 2>&1; then
  rpm_arch=$([ "$arch" = "arm64" ] && echo "aarch64" || echo "x86_64")
  rpm_top="$out-package/rpmbuild"
  mkdir -p "$rpm_top"/{BUILD,RPMS,SOURCES,SPECS,SRPMS}
  cat > "$rpm_top/SPECS/optimax-ncp.spec" <<EOF
%define debug_package %{nil}
%define _build_id_links none
%global __os_install_post %{nil}
AutoReqProv: no

Name: optimax-ncp
Version: ${version}
Release: 1
Summary: Native Compiler Platform (ncs, npas, and ncp) for Linux (${arch})
License: Proprietary
Requires: glibc >= 2.31, glibc-devel, libstdc++, libgcc

%description
Native C# (ncs), Native Pascal (npas), and unified mixed-language (ncp)
ahead-of-time compilers with shared NativeCore runtime, LLVM 23.1.4 backend,
and standard libraries.

%install
mkdir -p %{buildroot}/usr/lib/optimax-ncp %{buildroot}/usr/bin
cp -a "${out}"/* %{buildroot}/usr/lib/optimax-ncp/
ln -s ../lib/optimax-ncp/bin/ncs %{buildroot}/usr/bin/ncs
ln -s ../lib/optimax-ncp/bin/npas %{buildroot}/usr/bin/npas
ln -s ../lib/optimax-ncp/bin/ncp %{buildroot}/usr/bin/ncp

%files
/usr/lib/optimax-ncp
/usr/bin/ncs
/usr/bin/npas
/usr/bin/ncp
EOF
  rpmbuild --quiet --target "$rpm_arch" \
    --define "_topdir $rpm_top" \
    --define "_binary_payload w2.xzdio" \
    -bb "$rpm_top/SPECS/optimax-ncp.spec"
  built_rpm=$(find "$rpm_top/RPMS" -name '*.rpm' | head -n 1)
  [ -f "$built_rpm" ] || { echo "rpmbuild produced no .rpm file" >&2; exit 1; }
  cp "$built_rpm" "$out-package/$name.rpm"
  rm -rf "$rpm_top"
  pkg_notes="${pkg_notes}; rpm: $out-package/$name.rpm"
fi

echo "laid out Linux ($arch) package in $out; archive: $out-package/$name.tar.gz; symbols: $out-package/$name-symbols.tar.gz; version $version${pkg_notes}"
