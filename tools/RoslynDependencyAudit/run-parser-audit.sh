#!/usr/bin/env bash
# Reproduces the M2 parser audit from the pinned submodule (Git Bash, from any folder):
#   1. installs the SDK that Roslyn's global.json names into upstream/roslyn/.dotnet, if missing;
#   2. builds Roslyn's C# compiler (and the core assembly) in Release with that SDK;
#   3. has MSBuild evaluate both projects' compile items, references and compiler settings for net10.0;
#   4. ParserClosure: the type-level closure of the parser   -> reports/parser-closure.{json,md}
#   5. the parser harness against the source-built assemblies (must equal the baseline);
#   6. the harness published trimmed by ILLink (TrimMode=full), run (must equal the baseline);
#   7. TrimReport: what the trimming kept, by source area    -> reports/parser-trimmed.{json,md}
#   8. ParserExtract: the parser as reduced source, compiled  -> reports/parser-extraction.md
#   9. the harness against the reduced assemblies (must equal the baseline).
# Then the same measurement for the binder (M6's question), rooted at CSharpCompilation.GetDiagnostics:
#  10. the binder harness with the package and with the source-built assemblies (must agree);
#  11. the binder harness published trimmed by ILLink, run (must agree again);
#  12. TrimReport --name binder: what binding keeps          -> reports/binder-trimmed.{json,md}
# And the binder as source, as steps 8 and 9 did for the parser:
#  13. ParserExtract --name binder: the binder as reduced source, compiled -> reports/binder-extraction.md
#  14. the binder harness against the reduced assemblies (must agree with the package).
# Intermediate files go to upstream/roslyn/artifacts/devtools, which Roslyn's .gitignore excludes.
# A rehearsal of another Roslyn (TO-DO "Self-Hosting: A Roslyn Upgrade Rehearsal (M14)"): where upstream/roslyn-pin.json names no
# package (packageVersion ""), no package was made of the revision, so its source-built snapshots are the reference that the
# trimmed and reduced ones must equal, instead of 5.9.0's baseline and package, and what changed from those is reported:
#   reports/upgrade-parser.md (the parser's syntax) and reports/upgrade-binder.md (the binder's diagnostics).
set -euo pipefail

ROOT=$(cd "$(dirname "$0")/../.." && pwd)
R=$ROOT/upstream/roslyn
W=$R/artifacts/devtools
O=$R/artifacts/obj
B=$R/artifacts/bin
REPORTS=$ROOT/tools/RoslynDependencyAudit/reports
BASELINE=$ROOT/tests/Parser/baseline/upstream-syntax-5.9.0.json
HARNESS=$ROOT/tests/Parser/ParserCompatibility
CORPUS=$ROOT/tests/Parser/corpus
DOTNET=$R/.dotnet/dotnet.exe
win() { cygpath -w "$1"; }
same_as_baseline() { cmp -s "$1" "$BASELINE" && echo "  $2: identical to the baseline" || { echo "  $2: DIFFERS from the baseline"; exit 1; }; }
same_as() { cmp -s "$1" "$2" && echo "  $3: identical" || { echo "  $3: DIFFERS"; exit 1; }; }
PACKAGE=$(python -c "import json, sys; print(json.load(open(sys.argv[1], encoding='utf-8')).get('packageVersion', ''))" "$(cygpath -w "$ROOT/upstream/roslyn-pin.json")")
changed() { python "$(cygpath -w "$ROOT/tools/RoslynDependencyAudit/snapshot-diff.py")" "$(cygpath -w "$1")" "$(cygpath -w "$2")" "$3" "$(cygpath -w "$4")"; }

# System32 first: an SDK that comes as a .tar.gz (SDK 11's) is extracted by the first tar on the PATH, and Git's GNU tar takes
# the archive's C:\ path for a remote host's, failing the install.
if [ ! -x "$DOTNET" ]; then
  (cd "$R" && PATH="/c/Windows/System32:$PATH" powershell.exe -NoProfile -Command '$ci = $false; . .\eng\common\tools.ps1; InitializeDotNetCli -install:$true | Out-Null')
fi

echo "== build Roslyn from the pinned source"
# EmitCompilerGeneratedFiles: the core's source-generator output (its [GeneratedRegex]) is one of the compile inputs
# below, written to obj/Microsoft.CodeAnalysis/Release/net10.0/generated; Roslyn's own build asks for it only in the
# C# project. Without the property a new machine's build leaves that folder out, and ParserClosure fails.
(cd "$R" && DOTNET_ROOT=$R/.dotnet DOTNET_MULTILEVEL_LOOKUP=0 "$DOTNET" build src/Compilers/CSharp/Portable/Microsoft.CodeAnalysis.CSharp.csproj -c Release -nologo -v q \
  -p:EmitCompilerGeneratedFiles=true)
[ -d "$O/Microsoft.CodeAnalysis/Release/net10.0/generated" ] || { echo "the core's generated sources are missing"; exit 1; }

echo "== evaluate the compile inputs"
mkdir -p "$W"
for p in Core/Portable/Microsoft.CodeAnalysis CSharp/Portable/Microsoft.CodeAnalysis.CSharp; do
  n=$(basename "$p")
  (cd "$R" && DOTNET_ROOT=$R/.dotnet DOTNET_MULTILEVEL_LOOKUP=0 "$DOTNET" msbuild "src/Compilers/$p.csproj" -nologo \
    -p:Configuration=Release -p:TargetFramework=net10.0 \
    "-t:ResolveReferences;FindReferenceAssembliesForReferences;AddImplicitDefineConstants" \
    -getItem:Compile -getItem:ReferencePathWithRefAssemblies \
    -getProperty:DefineConstants -getProperty:LangVersion -getProperty:Nullable -getProperty:NoWarn) > "$W/msbuild-$n.json"
done

# What the build adds beside the evaluated Compile items: generator output, resource classes, assembly attributes.
# The real InternalsVisibleTo carries a public key; the tools supply an unsigned one instead.
CO=$O/Microsoft.CodeAnalysis/Release/net10.0
CS=$O/Microsoft.CodeAnalysis.CSharp/Release/net10.0
INPUTS=(--roslyn "$(win "$R")"
  --core "$(win "$W/msbuild-Microsoft.CodeAnalysis.json")"
  --core-generated "$(win "$CO/generated");$(win "$CO/Microsoft.CodeAnalysis.CodeAnalysisResources.cs");$(win "$CO/Microsoft.CodeAnalysis.AssemblyInfo.cs")"
  --csharp "$(win "$W/msbuild-Microsoft.CodeAnalysis.CSharp.json")"
  --csharp-generated "$(win "$R/src/Compilers/CSharp/Portable/Generated/CSharpSyntaxGenerator");$(win "$CS/Microsoft.CodeAnalysis.CSharp.CSharpResources.cs");$(win "$CS/Microsoft.CodeAnalysis.CSharp.AssemblyInfo.cs")")

echo "== type-level closure"
dotnet run -c Release --project "$(win "$ROOT/tools/RoslynDependencyAudit/ParserClosure")" -- "${INPUTS[@]}" --out "$(win "$REPORTS")"

echo "== harness against the source-built assemblies"
mkdir -p "$W/source-built"
cp "$B/Microsoft.CodeAnalysis/Release/net10.0/Microsoft.CodeAnalysis.dll" "$B/Microsoft.CodeAnalysis.CSharp/Release/net10.0/Microsoft.CodeAnalysis.CSharp.dll" "$W/source-built/"
dotnet run -c Release --project "$(win "$HARNESS")" -p:RoslynBinDir="$(win "$W/source-built")" -- "$(win "$CORPUS")" "$(win "$W/source-built-syntax.json")"
if [ -z "$PACKAGE" ]; then
  changed "$BASELINE" "$W/source-built-syntax.json" "the parser's syntax, 5.9.0's baseline then this revision's" "$REPORTS/upgrade-parser.md"
  BASELINE=$W/source-built-syntax.json
else
  same_as_baseline "$W/source-built-syntax.json" "source-built"
fi

echo "== harness trimmed by ILLink"
dotnet publish "$(win "$HARNESS")" -c Release -r win-x64 --self-contained -p:PublishTrimmed=true -p:TrimMode=full \
  -p:RoslynBinDir="$(win "$W/source-built")" -o "$(win "$W/trimmed")" -nologo -v q
"$W/trimmed/ParserCompatibility.exe" "$(win "$CORPUS")" "$(win "$W/trimmed-syntax.json")"
same_as_baseline "$W/trimmed-syntax.json" "trimmed"

echo "== what the trimming kept"
dotnet run -c Release --project "$(win "$ROOT/tools/RoslynDependencyAudit/TrimReport")" -- --roslyn "$(win "$R")" \
  --full "$(win "$W/source-built")" --trimmed "$(win "$W/trimmed")" \
  --assemblies Microsoft.CodeAnalysis,Microsoft.CodeAnalysis.CSharp --out "$(win "$REPORTS")" --kept-out "$(win "$W")"

echo "== the parser as extracted source"
dotnet run -c Release --project "$(win "$ROOT/tools/RoslynDependencyAudit/ParserExtract")" -- "${INPUTS[@]}" \
  --kept "$(win "$W")" --core-resources "$(win "$CO")" --csharp-resources "$(win "$CS")" \
  --out-bin "$(win "$W/reduced")" --out-src "$(win "$W/extracted")" --report "$(win "$REPORTS")"

echo "== harness against the reduced assemblies"
dotnet run -c Release --project "$(win "$HARNESS")" -p:RoslynBinDir="$(win "$W/reduced")" -- "$(win "$CORPUS")" "$(win "$W/reduced-syntax.json")"
same_as_baseline "$W/reduced-syntax.json" "reduced"

# The binder compiles each corpus file against the .NET 10 reference assemblies of the SDK running this script.
BINDER=$ROOT/tests/Binder/BinderCompatibility
REFS=$(ls -d "$(dirname "$(command -v dotnet)")"/packs/Microsoft.NETCore.App.Ref/10.0.*/ref/net10.0 | sort -V | tail -1)
echo "== binder: the package and the source-built assemblies (references: $REFS)"
dotnet run -c Release --project "$(win "$BINDER")" -- "$(win "$CORPUS")" "$(win "$REFS")" "$(win "$W/binder-package.json")"
dotnet run -c Release --project "$(win "$BINDER")" -p:RoslynBinDir="$(win "$W/source-built")" -- "$(win "$CORPUS")" "$(win "$REFS")" "$(win "$W/binder-source-built.json")"
if [ -z "$PACKAGE" ]; then
  changed "$W/binder-package.json" "$W/binder-source-built.json" "the binder's diagnostics, 5.9.0's package then this revision's" "$REPORTS/upgrade-binder.md"
  BINDER_REFERENCE=$W/binder-source-built.json BINDER_NAME="this revision's source build"
else
  same_as "$W/binder-source-built.json" "$W/binder-package.json" "binder, source-built and package"
  BINDER_REFERENCE=$W/binder-package.json BINDER_NAME=package
fi

echo "== binder: harness trimmed by ILLink"
dotnet publish "$(win "$BINDER")" -c Release -r win-x64 --self-contained -p:PublishTrimmed=true -p:TrimMode=full \
  -p:RoslynBinDir="$(win "$W/source-built")" -o "$(win "$W/binder-trimmed")" -nologo -v q
"$W/binder-trimmed/BinderCompatibility.exe" "$(win "$CORPUS")" "$(win "$REFS")" "$(win "$W/binder-trimmed.json")"
same_as "$W/binder-trimmed.json" "$BINDER_REFERENCE" "binder, trimmed and $BINDER_NAME"

echo "== binder: what the trimming kept"
dotnet run -c Release --project "$(win "$ROOT/tools/RoslynDependencyAudit/TrimReport")" -- --name binder --roslyn "$(win "$R")" \
  --full "$(win "$W/source-built")" --trimmed "$(win "$W/binder-trimmed")" \
  --assemblies Microsoft.CodeAnalysis,Microsoft.CodeAnalysis.CSharp --out "$(win "$REPORTS")" --kept-out "$(win "$W/binder-kept")"

echo "== the binder as extracted source"
dotnet run -c Release --project "$(win "$ROOT/tools/RoslynDependencyAudit/ParserExtract")" -- "${INPUTS[@]}" --name binder \
  --kept "$(win "$W/binder-kept")" --core-resources "$(win "$CO")" --csharp-resources "$(win "$CS")" \
  --out-bin "$(win "$W/binder-reduced")" --out-src "$(win "$W/binder-extracted")" --report "$(win "$REPORTS")"

echo "== binder: harness against the reduced assemblies"
dotnet run -c Release --project "$(win "$BINDER")" -p:RoslynBinDir="$(win "$W/binder-reduced")" -- "$(win "$CORPUS")" "$(win "$REFS")" "$(win "$W/binder-reduced.json")"
same_as "$W/binder-reduced.json" "$BINDER_REFERENCE" "binder, reduced and $BINDER_NAME"
