#!/usr/bin/env bash
# The Roslyn the compiler reaches (TO-DO "Self-Hosting: Roslyn for the Compiler, Extracted"), measured and extracted as
# run-parser-audit.sh does the parser's and the binder's, from ncs, the compiler's command line
# (src/frontends/csharp/NativeCSharp.Compiler), whose frontend takes another Roslyn through -p:RoslynBinDir:
#  15. ncs built against the source-built assemblies;
#  16. ncs published trimmed by ILLink (TrimMode=full), self-contained;
#  17. TrimReport --name compiler: what the compiler keeps                     -> reports/compiler-trimmed.{json,md}
#  18. ParserExtract --name compiler: that Roslyn as reduced source, compiled   -> reports/compiler-extraction.md
#  19. ncs built against the reduced assemblies.
# Each ncs builds the parser's harness (tests/ParserNative --compiler), which must pass: the native snapshots equal the
# baseline, and the frontend's listing equals the one the Roslyn package's frontend writes in the check's process.
# Run run-parser-audit.sh first: this uses its source-built assemblies, compile inputs and extracted parser. The ncs
# builds keep their own artifacts under upstream/roslyn/artifacts/devtools, apart from the solution's.
set -euo pipefail

ROOT=$(cd "$(dirname "$0")/../.." && pwd)
R=$ROOT/upstream/roslyn
W=$R/artifacts/devtools
O=$R/artifacts/obj
REPORTS=$ROOT/tools/RoslynDependencyAudit/reports
NCS=$ROOT/src/frontends/csharp/NativeCSharp.Compiler
win() { cygpath -w "$1"; }
# The parser's harness built through an ncs; ParserNative's verdict, its output kept beside the ncs.
check() {
  if dotnet run -c Release --project "$(win "$ROOT/tests/ParserNative")" -- --compiler "$(win "$1/ncs.exe")" > "$1.check.log" 2>&1; then
    echo "  $2: $(tail -1 "$1.check.log")"
  else
    tail -5 "$1.check.log"; echo "  $2: FAILS"; exit 1
  fi
}

echo "== compiler: ncs against the source-built assemblies"
dotnet build "$(win "$NCS")" -c Release -p:RoslynBinDir="$(win "$W/source-built")" -o "$(win "$W/compiler-source-built")" \
  --artifacts-path "$(win "$W/compiler-source-built-build")" -nologo -v q
check "$W/compiler-source-built" source-built

echo "== compiler: ncs trimmed by ILLink"
rm -rf "$W/compiler-trimmed"
dotnet publish "$(win "$NCS")" -c Release -r win-x64 --self-contained -p:PublishTrimmed=true -p:TrimMode=full \
  -p:RoslynBinDir="$(win "$W/source-built")" -o "$(win "$W/compiler-trimmed")" --artifacts-path "$(win "$W/compiler-trimmed-build")" -nologo -v q
check "$W/compiler-trimmed" trimmed

echo "== compiler: what the trimming kept"
dotnet run -c Release --project "$(win "$ROOT/tools/RoslynDependencyAudit/TrimReport")" -- --name compiler --roslyn "$(win "$R")" \
  --full "$(win "$W/source-built")" --trimmed "$(win "$W/compiler-trimmed")" \
  --assemblies Microsoft.CodeAnalysis,Microsoft.CodeAnalysis.CSharp --out "$(win "$REPORTS")" --kept-out "$(win "$W/compiler-kept")"

echo "== compiler: Roslyn for the compiler as extracted source"
CO=$O/Microsoft.CodeAnalysis/Release/net10.0
CS=$O/Microsoft.CodeAnalysis.CSharp/Release/net10.0
INPUTS=(--roslyn "$(win "$R")"
  --core "$(win "$W/msbuild-Microsoft.CodeAnalysis.json")"
  --core-generated "$(win "$CO/generated");$(win "$CO/Microsoft.CodeAnalysis.CodeAnalysisResources.cs");$(win "$CO/Microsoft.CodeAnalysis.AssemblyInfo.cs")"
  --csharp "$(win "$W/msbuild-Microsoft.CodeAnalysis.CSharp.json")"
  --csharp-generated "$(win "$R/src/Compilers/CSharp/Portable/Generated/CSharpSyntaxGenerator");$(win "$CS/Microsoft.CodeAnalysis.CSharp.CSharpResources.cs");$(win "$CS/Microsoft.CodeAnalysis.CSharp.AssemblyInfo.cs")")
dotnet run -c Release --project "$(win "$ROOT/tools/RoslynDependencyAudit/ParserExtract")" -- "${INPUTS[@]}" --name compiler \
  --kept "$(win "$W/compiler-kept")" --core-resources "$(win "$CO")" --csharp-resources "$(win "$CS")" \
  --out-bin "$(win "$W/compiler-reduced")" --out-src "$(win "$W/compiler-extracted")" --report "$(win "$REPORTS")"

echo "== compiler: ncs against the reduced assemblies"
dotnet build "$(win "$NCS")" -c Release -p:RoslynBinDir="$(win "$W/compiler-reduced")" -o "$(win "$W/compiler-reduced-ncs")" \
  --artifacts-path "$(win "$W/compiler-reduced-build")" -nologo -v q
check "$W/compiler-reduced-ncs" reduced
