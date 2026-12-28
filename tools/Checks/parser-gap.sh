#!/usr/bin/env bash
# parser-gap.sh ROOT - ParserNative, then the gap report of the parser and of the compiler, one verdict line each; exits
# with the number that failed, and stops at a gap report that fails (its last line says why). Each one's output goes to
# ROOT/artifacts/logs/check-<name>.log. main-checks.ps1 and worktree-checks.ps1 run it by Git's bash.
root=$1
cd "$root" || exit 2
mkdir -p artifacts/logs
date +%T
dotnet build tests/ParserNative/ParserNative.csproj -c Release -nologo -v q 2>&1 | grep -E "Warning\(s\)|Error\(s\)" | tr '\n' ' '; echo
dotnet build tools/FrontendGapReport/FrontendGapReport.csproj -c Release -nologo -v q 2>&1 | grep -E "Warning\(s\)|Error\(s\)" | tr '\n' ' '; echo
fails=0
run() {
  local name=$1; shift
  local start=$(date +%s)
  dotnet run -c Release --no-build --project "$@" > "artifacts/logs/check-$name.log" 2>&1
  local rc=$?
  echo "check $name rc=$rc $(( $(date +%s) - start ))s: $(grep -v '^\s*$' "artifacts/logs/check-$name.log" | tail -1 | cut -c1-300)"
  [ $rc -ne 0 ] && fails=$((fails+1))
  return $rc
}
run ParserNative tests/ParserNative
run gap-parser tools/FrontendGapReport && run gap-compiler tools/FrontendGapReport -- --compiler
date +%T
echo "exit $fails"
exit $fails
