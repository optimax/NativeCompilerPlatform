#!/usr/bin/env bash
# Downloads the pinned LLVM 23.1.4 (and CMake on Windows x64) into toolchains/ (git-ignored) and unpacks them.
# Supports Windows x64, Windows ARM64 (Git Bash, native or --platform win-arm64), macOS arm64 / x86_64,
# and Linux x64 / arm64 (native Linux shell or --platform linux-x64|linux-arm64).
# Each archive is checked against its pinned SHA-256 by default:
# - win-x64: clang+llvm-23.1.4-x86_64-pc-windows-msvc.tar.xz + cmake-4.4.5-windows-x86_64.zip
# - win-arm64: clang+llvm-23.1.4-aarch64-pc-windows-msvc.tar.xz
# - macos-arm64: LLVM-23.1.4-macOS-ARM64.tar.xz (libLLVM.dylib is linked deterministically with the 8-function zstd stub)
# - macos-x64: official llvmorg-23.1.4 publishes no prebuilt macOS X64 binary archive; pass LLVM_MACOS_URL + LLVM_MACOS_SHA256
#   or build x86_64 from the pinned official source archive llvm-project-23.1.4.src.tar.xz (SHA-256 pinned below).
# - linux-x64: LLVM-23.1.4-Linux-X64.tar.xz (libLLVM.so is linked deterministically with zstd+zlib stubs and LLVM* export script)
# - linux-arm64: LLVM-23.1.4-Linux-ARM64.tar.xz (libLLVM.so is linked deterministically with zstd+zlib stubs and LLVM* export script)
# Run: tools/fetch-toolchains.sh [--platform win-x64|win-arm64|macos-arm64|macos-x64|linux-x64|linux-arm64]
set -euo pipefail

ROOT=$(cd "$(dirname "$0")/.." && pwd)
T=$ROOT/toolchains
mkdir -p "$T/downloads"

PLATFORM=""
while [ $# -gt 0 ]; do
  case "$1" in
    --platform)
      PLATFORM=${2:?--platform requires win-x64, win-arm64, macos-arm64, macos-x64, linux-x64, or linux-arm64}
      shift 2
      ;;
    *)
      echo "usage: tools/fetch-toolchains.sh [--platform win-x64|win-arm64|macos-arm64|macos-x64|linux-x64|linux-arm64]" >&2
      exit 2
      ;;
  esac
done

if [ -z "$PLATFORM" ]; then
  case "$(uname -s)" in
    Darwin)
      if [ "$(uname -m)" = "arm64" ]; then
        PLATFORM="macos-arm64"
      else
        PLATFORM="macos-x64"
      fi
      ;;
    Linux)
      if [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then
        PLATFORM="linux-arm64"
      else
        PLATFORM="linux-x64"
      fi
      ;;
    *)
      if [ "${PROCESSOR_ARCHITECTURE:-}" = "ARM64" ] || [ "${PROCESSOR_ARCHITEW6432:-}" = "ARM64" ] || [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then
        PLATFORM="win-arm64"
      else
        PLATFORM="win-x64"
      fi
      ;;
  esac
fi

sha_check() {  # sha file
  local sha=$1 file=$2
  if command -v sha256sum >/dev/null 2>&1; then
    echo "$sha  $file" | sha256sum -c --status
  else
    echo "$sha  $file" | shasum -a 256 -c --status
  fi
}

sha_print() {  # sha file
  local sha=$1 file=$2
  if command -v sha256sum >/dev/null 2>&1; then
    echo "$sha  $file" | sha256sum -c
  else
    echo "$sha  $file" | shasum -a 256 -c
  fi
}

fetch() {  # url file [sha256]
  local url=$1 file=$2 sha=${3:-}
  if [ -n "$sha" ]; then
    if [ ! -f "$file" ] || ! sha_check "$sha" "$file"; then
      echo "downloading $(basename "$file")"
      curl -fsSL --retry 3 -o "$file" "$url"
    fi
    sha_print "$sha" "$file"
  else
    if [ ! -f "$file" ]; then
      echo "downloading $(basename "$file")"
      curl -fsSL --retry 3 -o "$file" "$url"
    fi
  fi
}

if [ "$PLATFORM" = "win-x64" ]; then
  # CMake 4.4.5
  CM=$T/downloads/cmake-4.4.5-windows-x86_64.zip
  fetch https://github.com/Kitware/CMake/releases/download/v4.4.5/cmake-4.4.5-windows-x86_64.zip "$CM" \
    326c826486d46a23cf9d5a1c9ee3a567d427bdd02c4a34071937a2a675cff004
  if [ ! -x "$T/CMake-4.4.5/bin/cmake.exe" ]; then
    rm -rf "$T/cmake-extract" && mkdir "$T/cmake-extract"
    unzip -q "$CM" -d "$T/cmake-extract"
    mv "$T/cmake-extract/cmake-4.4.5-windows-x86_64" "$T/CMake-4.4.5" && rmdir "$T/cmake-extract"
  fi
  "$T/CMake-4.4.5/bin/cmake.exe" --version | head -1

  # LLVM 23.1.4, the full Windows x64 package (headers, libraries, LLVM-C.dll, clang-cl, lld-link, ld64.lld, llvm-lipo, dsymutil)
  LL=$T/downloads/clang+llvm-23.1.4-x86_64-pc-windows-msvc.tar.xz
  fetch https://github.com/llvm/llvm-project/releases/download/llvmorg-23.1.4/clang%2Bllvm-23.1.4-x86_64-pc-windows-msvc.tar.xz "$LL" \
    854bffcfc84528e0ee92490ff5c178920abd358a79c3e98f053e41e3e8e4c6d2
  if [ ! -x "$T/LLVM-23.1.4/bin/clang-cl.exe" ]; then
    rm -rf "$T/LLVM-23.1.4" && mkdir "$T/LLVM-23.1.4"
    tar -xJf "$LL" -C "$T/LLVM-23.1.4" --strip-components=1
  fi
  "$T/LLVM-23.1.4/bin/clang-cl.exe" --version | head -1
elif [ "$PLATFORM" = "win-arm64" ]; then
  # LLVM 23.1.4, the official Windows ARM64 package (headers, libraries, LLVM-C.dll, clang-cl, lld-link, llvm-dlltool).
  # On a native Windows ARM64 host, unpack into toolchains/LLVM-23.1.4; on another host (for cross-packaging win-arm64
  # installers on Windows x64), unpack beside it into toolchains/LLVM-23.1.4-win-arm64 so the host's x64 LLVM stays intact.
  HOST_IS_WIN_ARM64=0
  case "$(uname -s)" in
    Darwin|Linux) ;;
    *)
      if [ "${PROCESSOR_ARCHITECTURE:-}" = "ARM64" ] || [ "${PROCESSOR_ARCHITEW6432:-}" = "ARM64" ] || [ "$(uname -m)" = "aarch64" ] || [ "$(uname -m)" = "arm64" ]; then
        HOST_IS_WIN_ARM64=1
      fi
      ;;
  esac
  if [ "$HOST_IS_WIN_ARM64" -eq 1 ]; then
    DEST="$T/LLVM-23.1.4"
  else
    DEST="$T/LLVM-23.1.4-win-arm64"
  fi
  LL=$T/downloads/clang+llvm-23.1.4-aarch64-pc-windows-msvc.tar.xz
  fetch https://github.com/llvm/llvm-project/releases/download/llvmorg-23.1.4/clang%2Bllvm-23.1.4-aarch64-pc-windows-msvc.tar.xz "$LL" \
    f0d2e32424850ffb9b6aef190587a8298353d858a8a7260f490c173fe98d6811
  if [ ! -f "$DEST/bin/LLVM-C.dll" ] || [ ! -f "$DEST/bin/lld-link.exe" ] || [ ! -f "$DEST/bin/llvm-dlltool.exe" ]; then
    rm -rf "$DEST" && mkdir -p "$DEST"
    tar -xJf "$LL" -C "$DEST" --strip-components=1
  fi
  for tool in LLVM-C.dll lld-link.exe llvm-dlltool.exe; do
    [ -f "$DEST/bin/$tool" ] || { echo "missing expected LLVM 23.1.4 ARM64 tool: $DEST/bin/$tool" >&2; exit 1; }
  done
  if [ "$HOST_IS_WIN_ARM64" -eq 1 ]; then
    "$DEST/bin/clang-cl.exe" --version | head -1
  elif [ -x "$T/LLVM-23.1.4/bin/llvm-readobj.exe" ]; then
    for tool in LLVM-C.dll lld-link.exe llvm-dlltool.exe; do
      "$T/LLVM-23.1.4/bin/llvm-readobj.exe" --file-headers "$DEST/bin/$tool" | grep -q 'IMAGE_FILE_MACHINE_ARM64' || {
        echo "$DEST/bin/$tool is not IMAGE_FILE_MACHINE_ARM64" >&2; exit 1;
      }
    done
    echo "verified win-arm64 LLVM 23.1.4 tools (IMAGE_FILE_MACHINE_ARM64) in $DEST"
  else
    echo "unpacked win-arm64 LLVM 23.1.4 in $DEST"
  fi
elif [ "$PLATFORM" = "macos-arm64" ] || [ "$PLATFORM" = "macos-x64" ]; then
  # Official llvmorg-23.1.4 SHA-256 pins (from GitHub release API):
  LLVM_MACOS_ARM64_SHA256="5d3179db39adeca5b17a34d82708fe976bc60e055b05fe557878fb3fb64d39ef"
  LLVM_SRC_SHA256="819ecf7351f1a66f76b2d701d8942faaf5faeb324cb90c9d5b090de142434bb2"
  if [ "$PLATFORM" = "macos-arm64" ]; then
    ARCHIVE="LLVM-23.1.4-macOS-ARM64.tar.xz"
    URL="${LLVM_MACOS_URL:-https://github.com/llvm/llvm-project/releases/download/llvmorg-23.1.4/${ARCHIVE}}"
    SHA="${LLVM_MACOS_SHA256:-$LLVM_MACOS_ARM64_SHA256}"
  else
    # Official llvmorg-23.1.4 does not publish a prebuilt macOS X64 binary archive; macOS X64 LLVM 23.1.4
    # is built from llvm-project-23.1.4.src.tar.xz (pinned SHA-256 above) with -DLLVM_BUILD_LLVM_DYLIB=ON
    # -DLLVM_LINK_LLVM_DYLIB=ON -DLLVM_ENABLE_ZSTD=OFF, or supplied via LLVM_MACOS_URL + LLVM_MACOS_SHA256.
    if [ -z "${LLVM_MACOS_URL:-}" ] || [ -z "${LLVM_MACOS_SHA256:-}" ]; then
      echo "error: official llvmorg-23.1.4 publishes no prebuilt macOS-X64 binary archive." >&2
      echo "Build x86_64 from pinned llvm-project-23.1.4.src.tar.xz (SHA-256: $LLVM_SRC_SHA256)," >&2
      echo "or pass both LLVM_MACOS_URL and LLVM_MACOS_SHA256 for a verified macOS-X64 archive." >&2
      exit 2
    fi
    ARCHIVE="LLVM-23.1.4-macOS-X64.tar.xz"
    URL="$LLVM_MACOS_URL"
    SHA="$LLVM_MACOS_SHA256"
  fi
  LL="$T/downloads/$ARCHIVE"
  DEST="$T/LLVM-23.1.4"
  fetch "$URL" "$LL" "$SHA"
  if [ ! -x "$DEST/bin/ld64.lld" ]; then
    rm -rf "$DEST" && mkdir -p "$DEST"
    tar -xJf "$LL" -C "$DEST" --strip-components=1
  fi
  for tool in ld64.lld llvm-lipo dsymutil llvm-objdump; do
    [ -x "$DEST/bin/$tool" ] || { echo "missing expected LLVM 23.1.4 tool: $DEST/bin/$tool" >&2; exit 1; }
  done
  if [ ! -f "$DEST/lib/libLLVM.dylib" ] && [ ! -f "$DEST/bin/libLLVM.dylib" ]; then
    echo "building libLLVM.dylib deterministically from LLVM 23.1.4 static archives (with zstd stub)"
    SDK=$(xcrun --sdk macosx --show-sdk-path)
    if [ "$PLATFORM" = "macos-arm64" ]; then
      LINK_ARCH="arm64"
    else
      LINK_ARCH="x86_64"
    fi
    LIBS=$("$DEST/bin/llvm-config" --libfiles core bitreader bitwriter irreader linker analysis passes target aarch64 x86)
    # Always link with the 8-function zstd stub rather than probing Homebrew's unpinned libzstd.a,
    # so libLLVM.dylib is identical on every machine and links only LLVM static archives + macOS system dylibs.
    ZSTD_TMP=$(mktemp -d)
    cat > "$ZSTD_TMP/zstd_stub.c" <<'EOF'
#include <stddef.h>
void *ZSTD_createCCtx(void) { return NULL; }
size_t ZSTD_freeCCtx(void *c) { (void)c; return 0; }
size_t ZSTD_CCtx_setParameter(void *c, int p, int v) { (void)c; (void)p; (void)v; return (size_t)-1; }
size_t ZSTD_compressBound(size_t n) { return n; }
size_t ZSTD_compress2(void *c, void *d, size_t dc, const void *s, size_t sc) { (void)c; (void)d; (void)dc; (void)s; (void)sc; return (size_t)-1; }
size_t ZSTD_decompress(void *d, size_t dc, const void *s, size_t sc) { (void)d; (void)dc; (void)s; (void)sc; return (size_t)-1; }
unsigned ZSTD_isError(size_t code) { return code == (size_t)-1; }
const char *ZSTD_getErrorName(size_t code) { (void)code; return "zstd unavailable"; }
EOF
    "$DEST/bin/clang" -c -arch "$LINK_ARCH" -mmacosx-version-min=14.0 -isysroot "$SDK" "$ZSTD_TMP/zstd_stub.c" -o "$ZSTD_TMP/zstd_stub.o"
    "$DEST/bin/clang++" -shared -arch "$LINK_ARCH" -mmacosx-version-min=14.0 -isysroot "$SDK" -fuse-ld=lld \
      -Wl,-install_name,@rpath/libLLVM.dylib -Wl,-exported_symbol,'_LLVM*' -Wl,-dead_strip \
      -Wl,-all_load $LIBS "$ZSTD_TMP/zstd_stub.o" -lz -lcurses -lxml2 -lm -o "$DEST/lib/libLLVM.dylib"
    rm -rf "$ZSTD_TMP"
  fi
  if [ ! -f "$DEST/lib/libLLVM.dylib" ] && [ ! -f "$DEST/bin/libLLVM.dylib" ]; then
    echo "missing libLLVM.dylib in $DEST/lib or $DEST/bin" >&2
    exit 1
  fi
  "$DEST/bin/ld64.lld" --version | head -1
elif [ "$PLATFORM" = "linux-x64" ] || [ "$PLATFORM" = "linux-arm64" ]; then
  # Official llvmorg-23.1.4 Linux release archive SHA-256 pins (from GitHub release API):
  LLVM_LINUX_X64_SHA256="25d814fda50d5fb0084b42be09605d8b1595d49d5e2e03a3345d7e112ff6f9f3"
  LLVM_LINUX_ARM64_SHA256="9b27cf263d711aa6ebfd4045ab241d947bd09b3cd19ffa5728f48a80c9eb3a91"
  if [ "$PLATFORM" = "linux-arm64" ]; then
    ARCHIVE="LLVM-23.1.4-Linux-ARM64.tar.xz"
    SHA="$LLVM_LINUX_ARM64_SHA256"
    TRIPLE="aarch64-unknown-linux-gnu"
    LD_EMUL="aarch64linux"
    MULTIARCH="aarch64-linux-gnu"
  else
    ARCHIVE="LLVM-23.1.4-Linux-X64.tar.xz"
    SHA="$LLVM_LINUX_X64_SHA256"
    TRIPLE="x86_64-unknown-linux-gnu"
    LD_EMUL="elf_x86_64"
    MULTIARCH="x86_64-linux-gnu"
  fi
  URL="https://github.com/llvm/llvm-project/releases/download/llvmorg-23.1.4/${ARCHIVE}"
  LL="$T/downloads/$ARCHIVE"
  fetch "$URL" "$LL" "$SHA"

  HOST_MATCHES=0
  if [ "$(uname -s)" = "Linux" ]; then
    HOST_ARCH=$(uname -m)
    if [ "$PLATFORM" = "linux-x64" ] && [ "$HOST_ARCH" = "x86_64" ]; then HOST_MATCHES=1; fi
    if [ "$PLATFORM" = "linux-arm64" ] && { [ "$HOST_ARCH" = "aarch64" ] || [ "$HOST_ARCH" = "arm64" ]; }; then HOST_MATCHES=1; fi
  fi
  if [ "$HOST_MATCHES" -eq 1 ]; then
    DEST="$T/LLVM-23.1.4"
  else
    DEST="$T/LLVM-23.1.4-$PLATFORM"
  fi

  if [ ! -x "$DEST/bin/ld.lld" ]; then
    rm -rf "$DEST" && mkdir -p "$DEST"
    tar -xJf "$LL" -C "$DEST" --strip-components=1
  fi
  for tool in ld.lld llvm-objcopy llvm-dwarfdump llvm-readobj llvm-objdump llvm-symbolizer; do
    [ -f "$DEST/bin/$tool" ] || { echo "missing expected LLVM 23.1.4 Linux tool: $DEST/bin/$tool" >&2; exit 1; }
  done
  if [ ! -f "$DEST/lib/libLLVM.so" ] && [ "$HOST_MATCHES" -eq 1 ]; then
    echo "building libLLVM.so deterministically from LLVM 23.1.4 static archives (with zstd+zlib stubs)"
    STUB_TMP=$(mktemp -d)
    cat > "$STUB_TMP/stubs.c" <<'EOF'
#include <stddef.h>
void *ZSTD_createCCtx(void) { return NULL; }
size_t ZSTD_freeCCtx(void *c) { (void)c; return 0; }
size_t ZSTD_CCtx_setParameter(void *c, int p, int v) { (void)c; (void)p; (void)v; return (size_t)-1; }
size_t ZSTD_compressBound(size_t n) { return n; }
size_t ZSTD_compress2(void *c, void *d, size_t dc, const void *s, size_t sc) { (void)c; (void)d; (void)dc; (void)s; (void)sc; return (size_t)-1; }
size_t ZSTD_decompress(void *d, size_t dc, const void *s, size_t sc) { (void)d; (void)dc; (void)s; (void)sc; return (size_t)-1; }
unsigned ZSTD_isError(size_t code) { return code == (size_t)-1; }
const char *ZSTD_getErrorName(size_t code) { (void)code; return "zstd unavailable"; }
unsigned long compressBound(unsigned long n) { return n; }
int compress2(void *d, unsigned long *dl, const void *s, unsigned long sl, int lvl) { (void)d; (void)dl; (void)s; (void)sl; (void)lvl; return -2; }
int uncompress(void *d, unsigned long *dl, const void *s, unsigned long sl) { (void)d; (void)dl; (void)s; (void)sl; return -2; }
unsigned long crc32(unsigned long crc, const unsigned char *buf, unsigned int len) { (void)buf; (void)len; return crc; }
EOF
    cat > "$STUB_TMP/llvm.ver" <<'EOF'
{
  global:
    LLVM*;
  local:
    *;
};
EOF
    "$DEST/bin/clang" --target="$TRIPLE" -fPIC -c "$STUB_TMP/stubs.c" -o "$STUB_TMP/stubs.o"
    LIBS=$("$DEST/bin/llvm-config" --libfiles core bitreader bitwriter irreader linker analysis passes target aarch64 x86)
    LIBSTDCXX=""
    for cand in "/usr/lib/$MULTIARCH/libstdc++.so.6" "/usr/lib64/libstdc++.so.6" "/usr/lib/libstdc++.so.6"; do
      if [ -f "$cand" ]; then LIBSTDCXX="$cand"; break; fi
    done
    [ -n "$LIBSTDCXX" ] || { echo "libstdc++.so.6 not found on Linux host" >&2; rm -rf "$STUB_TMP"; exit 1; }
    CRTI=""
    CRTN=""
    for dir in "/usr/lib/$MULTIARCH" "/usr/lib64" "/usr/lib"; do
      if [ -f "$dir/crti.o" ] && [ -f "$dir/crtn.o" ]; then CRTI="$dir/crti.o"; CRTN="$dir/crtn.o"; break; fi
    done
    [ -n "$CRTI" ] || { echo "crti.o/crtn.o not found (install libc6-dev / glibc-devel)" >&2; rm -rf "$STUB_TMP"; exit 1; }
    LIBGCC=""
    for cand in "/usr/lib/$MULTIARCH/libgcc_s.so.1" "/lib/$MULTIARCH/libgcc_s.so.1" "/usr/lib64/libgcc_s.so.1" "/lib64/libgcc_s.so.1"; do
      if [ -f "$cand" ]; then LIBGCC="$cand"; break; fi
    done
    "$DEST/bin/ld.lld" -shared -m "$LD_EMUL" \
      -L"/usr/lib/$MULTIARCH" -L"/lib/$MULTIARCH" -L/usr/lib64 -L/usr/lib \
      -soname libLLVM.so \
      --version-script="$STUB_TMP/llvm.ver" \
      --gc-sections --as-needed \
      "$CRTI" \
      --whole-archive $LIBS --no-whole-archive \
      "$STUB_TMP/stubs.o" \
      "$LIBSTDCXX" "${LIBGCC:--lgcc_s}" -lm -lpthread -ldl -lc \
      "$CRTN" \
      -o "$DEST/lib/libLLVM.so"
    rm -rf "$STUB_TMP"
  fi
  if [ "$HOST_MATCHES" -eq 1 ]; then
    "$DEST/bin/ld.lld" --version | head -1
  else
    echo "unpacked $PLATFORM LLVM 23.1.4 in $DEST"
  fi
else
  echo "unsupported --platform: $PLATFORM (expected win-x64, win-arm64, macos-arm64, macos-x64, linux-x64, or linux-arm64)" >&2
  exit 2
fi
