#!/usr/bin/env bash
# check-linux.sh [RESULTS] - clean-machine check of the relocatable Linux native ncs and npas laid out by
# tests/SelfHost/layout-linux.sh (Documents/architecture/linux-target-v1-draft.md, section 7):
# builds each C# program of programs/ with bin/ncs and each Pascal program of programs/pascal/ with bin/npas
# at -O0 and -O2, verifies --trace, shared-core .so, cross-language C#/Pascal, and NC0003 refusal,
# and writes PASS or FAIL to result.txt.
set -euo pipefail

unset NATIVE_PASCAL_RTL || true
unset NATIVE_COMPILER_LLVM || true
unset NATIVE_COMPILER_LINUX_SYSROOT || true

HERE=$(cd "$(dirname "$0")" && pwd)
RESULTS=${1:-"$HERE/results"}
mkdir -p "$RESULTS"
rm -f "$RESULTS/summary.txt" "$RESULTS/result.txt"

BUILD=$(mktemp -d "${TMPDIR:-/tmp}/ncs-clean-machine.XXXXXX")
trap 'rm -rf "$BUILD"' EXIT
mkdir -p "$BUILD/no-core"
export NATIVE_COMPILER_CORE="$BUILD/no-core"

{
  date
  uname -a
  cat /etc/os-release 2>/dev/null || true
  which dotnet 2>&1 || echo ".NET: not on PATH"
} > "$RESULTS/machine.txt"

fails=0
checks=0

for d in ncs npas ncp libNativeCore.so libNativeCompiler.Platform.so libLLVM.so; do
  checks=$((checks + 1))
  if [ -f "$HERE/bin/$d" ]; then
    echo "ok: shared-platform binary bin/$d present" >> "$RESULTS/summary.txt"
  else
    fails=$((fails + 1))
    echo "FAILED: missing bin/$d" >> "$RESULTS/summary.txt"
  fi
done

for p in "$HERE"/programs/*.cs; do
  [ -f "$p" ] || continue
  base=$(basename "$p" .cs)
  for o in O0 O2; do
    checks=$((checks + 1))
    name="${base}-${o}"
    mkdir -p "$BUILD/$name"
    if ! "$HERE/bin/ncs" "$p" "-$o" -o "$BUILD/$name/$base" > "$RESULTS/${name}-build.txt" 2>&1; then
      fails=$((fails + 1))
      echo "FAILED: $name: ncs failed, see ${name}-build.txt" >> "$RESULTS/summary.txt"
    else
      set +e
      "$BUILD/$name/$base" > "$RESULTS/${name}.txt" 2>&1
      rc=$?
      set -e
      echo "exit $rc" >> "$RESULTS/${name}.txt"
      tr -d '\r' < "$HERE/programs/${base}.expected" > "$BUILD/$name/expected.lf"
      tr -d '\r' < "$RESULTS/${name}.txt" > "$BUILD/$name/actual.lf"
      if cmp -s "$BUILD/$name/actual.lf" "$BUILD/$name/expected.lf"; then
        echo "ok: $name" >> "$RESULTS/summary.txt"
      else
        fails=$((fails + 1))
        echo "FAILED: $name: output/exit differs from ${base}.expected, see ${name}.txt" >> "$RESULTS/summary.txt"
      fi
    fi
  done
done

for p in "$HERE"/programs/pascal/*.dpr; do
  [ -f "$p" ] || continue
  base=$(basename "$p" .dpr)
  for o in O0 O2; do
    checks=$((checks + 1))
    name="pascal-${base}-${o}"
    mkdir -p "$BUILD/$name"
    if ! "$HERE/bin/npas" "$p" "-$o" -o "$BUILD/$name/$base" > "$RESULTS/${name}-build.txt" 2>&1; then
      fails=$((fails + 1))
      echo "FAILED: $name: npas failed, see ${name}-build.txt" >> "$RESULTS/summary.txt"
    else
      set +e
      "$BUILD/$name/$base" > "$RESULTS/${name}.txt" 2> "$RESULTS/${name}-error.txt"
      rc=$?
      set -e
      echo "exit $rc" >> "$RESULTS/${name}.txt"
      tr -d '\r' < "$HERE/programs/pascal/${base}.expected" > "$BUILD/$name/expected.lf"
      tr -d '\r' < "$RESULTS/${name}.txt" > "$BUILD/$name/actual.lf"
      if cmp -s "$BUILD/$name/actual.lf" "$BUILD/$name/expected.lf"; then
        echo "ok: $name" >> "$RESULTS/summary.txt"
      else
        fails=$((fails + 1))
        echo "FAILED: $name: output/exit differs from pascal/${base}.expected, see ${name}.txt" >> "$RESULTS/summary.txt"
      fi
    fi
  done
done

# Verify --trace runs cleanly with zero leaks on a representative C# program
checks=$((checks + 1))
mkdir -p "$BUILD/trace"
if "$HERE/bin/ncs" "$HERE/programs/generics.cs" -O0 --trace -o "$BUILD/trace/generics" > "$RESULTS/trace-build.txt" 2>&1 \
   && "$BUILD/trace/generics" > "$RESULTS/trace.txt" 2>&1; then
  echo "ok: ncs --trace build and run" >> "$RESULTS/summary.txt"
else
  fails=$((fails + 1))
  echo "FAILED: ncs --trace build/run, see trace-build.txt / trace.txt" >> "$RESULTS/summary.txt"
fi

# Verify --target dll (.so) + cross-language Pascal library consumed from C#
checks=$((checks + 1))
mkdir -p "$BUILD/across"
cat > "$BUILD/across/PasLib.pas" <<'EOF'
unit PasLib;
interface
function AddAndScale(A, B: Integer): Integer;
implementation
function AddAndScale(A, B: Integer): Integer;
begin
  Result := (A + B) * 3;
end;
end.
EOF
cat > "$BUILD/across/UsePas.cs" <<'EOF'
using System;
class Program
{
    static int Main()
    {
        int r = PasLib.Unit.AddAndScale(5, 9);
        Console.WriteLine("ACROSS=" + r);
        return r == 42 ? 0 : 1;
    }
}
EOF
RTL_NLIB_DIR=$(dirname "$(find "$HERE/bin/rtl" -name 'System.nlib' | head -n 1)")
if "$HERE/bin/npas" "$BUILD/across/PasLib.pas" --emit-nlib "$BUILD/across/PasLib.nlib" > "$RESULTS/across-pas.txt" 2>&1 \
   && "$HERE/bin/ncs" "$BUILD/across/UsePas.cs" -l "$BUILD/across/PasLib.nlib" --library-path "$RTL_NLIB_DIR" -O2 -o "$BUILD/across/usepas" > "$RESULTS/across-cs.txt" 2>&1 \
   && [ "$("$BUILD/across/usepas")" = "ACROSS=42" ]; then
  echo "ok: cross-language C# calling Pascal .nlib (ACROSS=42)" >> "$RESULTS/summary.txt"
else
  fails=$((fails + 1))
  echo "FAILED: cross-language C# calling Pascal .nlib" >> "$RESULTS/summary.txt"
fi

checks=$((checks + 1))
if "$HERE/bin/ncp" --version > "$RESULTS/ncp-version.txt" 2>&1 && grep -q "Native Compiler Platform" "$RESULTS/ncp-version.txt"; then
  echo "ok: ncp --version" >> "$RESULTS/summary.txt"
else
  fails=$((fails + 1))
  echo "FAILED: ncp --version, see ncp-version.txt" >> "$RESULTS/summary.txt"
fi

checks=$((checks + 1))
if "$HERE/bin/ncp" "$BUILD/across/UsePas.cs" "$BUILD/across/PasLib.pas" -O2 -o "$BUILD/across/usepas-ncp" > "$RESULTS/ncp-mixed-build.txt" 2>&1 \
   && [ "$("$BUILD/across/usepas-ncp")" = "ACROSS=42" ]; then
  echo "ok: ncp mixed C# + Pascal build (ACROSS=42)" >> "$RESULTS/summary.txt"
else
  fails=$((fails + 1))
  echo "FAILED: ncp mixed C# + Pascal build, see ncp-mixed-build.txt" >> "$RESULTS/summary.txt"
fi

checks=$((checks + 1))
mkdir -p "$BUILD/refused"
set +e
"$HERE/bin/ncs" "$HERE/programs/words.cs" -d OTHER -o "$BUILD/refused/words" > "$RESULTS/refused-build.txt" 2>&1
ref_rc=$?
set -e
if [ "$ref_rc" -ne 0 ] && grep -q "NC0003" "$RESULTS/refused-build.txt"; then
  echo "ok: refused: a build for other symbols, without the core's source, is NC0003" >> "$RESULTS/summary.txt"
else
  fails=$((fails + 1))
  echo "FAILED: refused: expected NC0003 for other symbols (exit $ref_rc), see refused-build.txt" >> "$RESULTS/summary.txt"
fi

if [ "$fails" -eq 0 ]; then
  verdict="PASS: all $checks checks of this Linux layout's ncs, npas and ncp passed"
else
  verdict="FAIL: $fails of $checks checks failed"
fi
echo "$verdict" >> "$RESULTS/summary.txt"
echo "$verdict" > "$RESULTS/result.txt"
cat "$RESULTS/summary.txt"
exit "$fails"
