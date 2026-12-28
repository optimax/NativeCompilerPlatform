# build.sh - CORE-MATH's functions as a DLL without a C runtime, the reference the C# ports are checked against
# (bin\coremath.dll): clang -O2 with the processor's FMA (x86-64-v3) for __builtin_fma, no FMA contraction (CORE-MATH's
# README: "supposed to work with or without FMA contraction"), rounding to nearest.
# Usage: bash build.sh [name...] - binary64 names, each also building its binary32 twin (name + "f"); all 19 by default.
# The sources are upstream\core-math's; the toolchain is toolchains\LLVM-23.1.4 (tools\fetch-toolchains.sh), or $LLVM.
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
SRC="$ROOT/upstream/core-math/src"
LLVM="${LLVM:-$ROOT/toolchains/LLVM-23.1.4/bin}"
OUT="$HERE/bin"
[ -x "$LLVM/clang.exe" ] || { echo "no clang at $LLVM (set LLVM to the toolchain's bin)"; exit 1; }
[ $# -gt 0 ] || set -- acos acosh asin asinh atan atan2 atanh cbrt cos cosh exp log log10 log2 pow sin sinh tan tanh
mkdir -p "$OUT/obj"
objs=""
exports=""
for f in "$@"; do
  for pair in "binary64/$f/$f.c:cr_$f" "binary32/$f/${f}f.c:cr_${f}f"; do
    file="${pair%%:*}"; sym="${pair##*:}"
    [ -f "$SRC/$file" ] || { echo "missing $file"; continue; }
    dir="$(dirname "$file")"
    # C's long as 64 bits, as CORE-MATH assumes (LP64), in copies of the sources
    python -I "$HERE/lp64.py" "$SRC/$dir" "$OUT/src/$dir" || exit 1
    out="$OUT/obj/$(basename "$file" .c).o"
    "$LLVM/clang.exe" --target=x86_64-pc-windows-msvc -O2 -march=x86-64-v3 -ffp-contract=off -fno-math-errno \
      -ffreestanding -fno-builtin-memset -fno-stack-protector -I "$HERE/include" -c "$OUT/src/$file" -o "$out" || exit 1
    objs="$objs $out"
    exports="$exports -export:$sym"
  done
done
"$LLVM/clang.exe" --target=x86_64-pc-windows-msvc -O2 -msse4.1 -ffreestanding -fno-builtin -c "$HERE/crt.c" -o "$OUT/obj/crt.o" || exit 1
objs="$objs $OUT/obj/crt.o"
"$LLVM/lld-link.exe" -dll -noentry -nodefaultlib -machine:x64 -out:"$OUT/coremath.dll" $exports $objs || exit 1
echo "built $OUT/coremath.dll:$exports"
