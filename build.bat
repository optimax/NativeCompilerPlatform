@echo off
setlocal EnableExtensions

rem build.bat [INSTALLERS_DIR [PUBLISH_DIR]]
rem Builds all native Native Compiler Platform distribution artifacts from a
rem fresh checkout on Windows x64 without hardcoding any paths:
rem   1. Fetches the pinned LLVM 23.1.4 toolchain if missing
rem   2. Initializes required git submodules (upstream\roslyn, sparse upstream\runtime) if missing
rem   3. Builds DevTools.slnx in Release (Stage 0)
rem   4. Runs the Roslyn extraction audit if upstream\roslyn\artifacts\devtools\compiler-extracted is missing
rem   5. Builds shared-platform native ncs.exe, ncp.exe, NativeCore.dll, and NativeCompiler.Platform.dll (tests\SelfHost)
rem   6. Builds matching shared-platform native npas.exe against SelfHost's platform DLLs (tests\PascalNative)
rem   7. Stages the portable layout, builds the ZIP, symbols ZIP, and WiX 5.0.2 MSI (layout.sh),
rem      stages the distributables into INSTALLERS_DIR (default: <repo>\installers), and publishes
rem      them to PUBLISH_DIR (default: %OPTIMAX_PUBLISH_DRIVE%\Software\DevTools, the folder on
rem      the publishing drive; pass "none" to skip). Without PUBLISH_DIR, NCP_PUBLISH_DIR and
rem      OPTIMAX_PUBLISH_DRIVE the script stops before it builds anything.
rem
rem Prerequisites on a new Windows x64 machine:
rem   - .NET 10+ SDK (dotnet on PATH)
rem   - Git for Windows (git on PATH, with Git Bash installed)
rem   - Python 3 on PATH (only needed on a fresh machine to run the first-time Roslyn extraction audit)
rem   - Optional: set NCP_SIGNTOOL_ARGUMENTS to sign the MSI with signtool

if "%~1"=="/?" goto :usage
if /I "%~1"=="-h" goto :usage
if /I "%~1"=="--help" goto :usage

for %%I in ("%~dp0.") do set "ROOT=%%~fI"

set "STAGE_DIR=%ROOT%\artifacts\ncp-dist"
set "STAGE_NAME=ncp-dist"
if "%~1"=="" (
    set "INSTALLERS_DIR=%ROOT%\installers"
) else (
    for %%I in ("%~1") do set "INSTALLERS_DIR=%%~fI"
)
if not "%~2"=="" (
    set "PUBLISH_DIR=%~2"
) else if defined NCP_PUBLISH_DIR (
    set "PUBLISH_DIR=%NCP_PUBLISH_DIR%"
) else if defined OPTIMAX_PUBLISH_DRIVE (
    if not exist "%OPTIMAX_PUBLISH_DRIVE%\" goto :no_publish_drive
    set "PUBLISH_DIR=%OPTIMAX_PUBLISH_DRIVE%\Software\DevTools"
) else (
    goto :publish_drive_not_set
)
if /I not "%PUBLISH_DIR%"=="none" (
    for %%I in ("%PUBLISH_DIR%") do set "PUBLISH_DIR=%%~fI"
)

echo ============================================================================
echo Native Compiler Platform - Distribution Build
echo   Repository     : %ROOT%
echo   Staging dir    : %STAGE_DIR%
echo   Installers dir : %INSTALLERS_DIR%
echo   Publish dir    : %PUBLISH_DIR%
echo ============================================================================

pushd "%ROOT%"
if errorlevel 1 (
    echo ERROR: could not switch working directory to %ROOT%. >&2
    exit /b 1
)

rem --- Locate required tools without hardcoded installation paths ---
where dotnet >nul 2>&1
if errorlevel 1 (
    echo ERROR: dotnet SDK not found on PATH. Install the .NET 10+ SDK and retry. >&2
    goto :fail
)

where git >nul 2>&1
if errorlevel 1 (
    echo ERROR: git not found on PATH. Install Git for Windows and retry. >&2
    goto :fail
)

set "GIT_BASH="
call :find_git_bash
if not defined GIT_BASH (
    echo ERROR: Git Bash ^(bash.exe^) could not be located. Install Git for Windows and retry. >&2
    goto :fail
)
echo Using Git Bash: %GIT_BASH%

rem --- Step 1: Ensure pinned LLVM 23.1.4 toolchain is available ---
echo.
set "HAS_LLVM="
if defined NATIVE_COMPILER_LLVM if exist "%NATIVE_COMPILER_LLVM%\bin\LLVM-C.dll" set "HAS_LLVM=1"
if not defined HAS_LLVM if exist "%ROOT%\toolchains\LLVM-23.1.4\bin\LLVM-C.dll" set "HAS_LLVM=1"
if defined HAS_LLVM goto :step1_ok
echo [1/7] Fetching pinned LLVM 23.1.4 toolchain...
call :run_bash_script "%ROOT%\tools\fetch-toolchains.sh"
if errorlevel 1 (
    echo ERROR: tools\fetch-toolchains.sh failed. >&2
    goto :fail
)
goto :step2
:step1_ok
echo [1/7] LLVM 23.1.4 toolchain already present.

rem --- Step 2: Ensure required git submodules are initialized ---
:step2
echo.
echo [2/7] Checking required git submodules...
if exist "%ROOT%\upstream\roslyn\src\Compilers\CSharp\Portable\Microsoft.CodeAnalysis.CSharp.csproj" goto :step2_runtime
echo Initializing shallow submodule upstream\roslyn...
git -C "%ROOT%" -c core.longpaths=true submodule update --init --depth 1 upstream/roslyn
if errorlevel 1 (
    echo ERROR: failed to initialize upstream\roslyn submodule. >&2
    goto :fail
)

:step2_runtime
if exist "%ROOT%\upstream\runtime\src\libraries\System.Reflection.Metadata" goto :step3
echo Initializing sparse shallow checkout of upstream\runtime from upstream\runtime-pin.json...
call :init_runtime
if errorlevel 1 (
    echo ERROR: failed to initialize sparse upstream\runtime checkout. >&2
    goto :fail
)

rem --- Step 3: Build DevTools.slnx in Release (Stage 0) ---
:step3
echo.
echo [3/7] Building DevTools.slnx ^(Release^)...
dotnet build "%ROOT%\DevTools.slnx" -c Release -m
if errorlevel 1 (
    echo ERROR: dotnet build DevTools.slnx failed. >&2
    goto :fail
)

rem --- Step 4: Ensure Roslyn's extracted compiler source exists ---
echo.
if exist "%ROOT%\upstream\roslyn\artifacts\devtools\compiler-extracted" goto :step4_ok
echo [4/7] Extracting Roslyn compiler source ^(first-time setup on this machine^)...
call :check_python3
if errorlevel 1 (
    echo ERROR: Python 3 is required on PATH for the first-time Roslyn extraction audit. >&2
    goto :fail
)
if not exist "%ROOT%\upstream\roslyn\artifacts\devtools\source-built\Microsoft.CodeAnalysis.dll" (
    call :run_bash_script "%ROOT%\tools\RoslynDependencyAudit\run-parser-audit.sh"
    if errorlevel 1 (
        echo ERROR: run-parser-audit.sh failed. >&2
        goto :fail
    )
)
call :run_bash_script "%ROOT%\tools\RoslynDependencyAudit\run-compiler-audit.sh"
if errorlevel 1 (
    echo ERROR: run-compiler-audit.sh failed. >&2
    goto :fail
)
goto :step5
:step4_ok
echo [4/7] Roslyn compiler extraction already present.

rem --- Step 5: Build native shared-platform ncs.exe + platform DLLs ---
:step5
echo.
echo [5/7] Building shared-platform native ncs.exe, NativeCore.dll, and NativeCompiler.Platform.dll...
dotnet run -c Release --no-build --project "%ROOT%\tests\SelfHost"
if errorlevel 1 (
    echo ERROR: tests\SelfHost failed. >&2
    goto :fail
)

rem --- Step 6: Build matching native shared-platform npas.exe ---
echo.
echo [6/7] Building matching shared-platform native npas.exe...
set "PLATFORM_DIR=%ROOT%\tests\SelfHost\bin\Release\net10.0\work\platform"
dotnet run -c Release --no-build --project "%ROOT%\tests\PascalNative" -- --platform-dir "%PLATFORM_DIR%"
if errorlevel 1 (
    echo ERROR: tests\PascalNative failed. >&2
    goto :fail
)

rem --- Step 7: Stage layout, build ZIP/symbols/MSI, and move distributables into installers ---
echo.
echo [7/7] Packaging layout, ZIP, symbols ZIP, and WiX MSI installer...
call :run_bash_script_with_path "%ROOT%\tests\SelfHost\layout.sh" "%STAGE_DIR%"
if errorlevel 1 (
    echo ERROR: tests\SelfHost\layout.sh failed. >&2
    goto :fail
)

if not exist "%INSTALLERS_DIR%" mkdir "%INSTALLERS_DIR%"
if errorlevel 1 (
    echo ERROR: could not create %INSTALLERS_DIR%. >&2
    goto :fail
)
for %%F in ("%STAGE_NAME%.msi" "%STAGE_NAME%.zip" "%STAGE_NAME%-symbols.zip") do (
    move /Y "%STAGE_DIR%-package\%%~F" "%INSTALLERS_DIR%\%%~F" >nul
    if errorlevel 1 (
        echo ERROR: failed to move %%~F to %INSTALLERS_DIR%. >&2
        goto :fail
    )
)

echo.
echo Running pre-deployment distribution check ^(win-x64: ncs, npas, ncp^)...
powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%\tools\Checks\check-distributions.ps1" -InstallersDir "%INSTALLERS_DIR%" -Platforms win-x64 -SkipChecksums
if errorlevel 1 (
    echo ERROR: pre-deployment distribution check failed; aborting publish. >&2
    goto :fail
)

if /I not "%PUBLISH_DIR%"=="none" (
    if /I not "%PUBLISH_DIR%"=="%INSTALLERS_DIR%" (
        if not exist "%PUBLISH_DIR%" mkdir "%PUBLISH_DIR%"
        if errorlevel 1 (
            echo ERROR: could not create %PUBLISH_DIR%. >&2
            goto :fail
        )
        for %%F in ("%STAGE_NAME%.msi" "%STAGE_NAME%.zip" "%STAGE_NAME%-symbols.zip") do (
            copy /Y "%INSTALLERS_DIR%\%%~F" "%PUBLISH_DIR%\%%~F" >nul
            if errorlevel 1 (
                echo ERROR: failed to publish %%~F to %PUBLISH_DIR%. >&2
                goto :fail
            )
        )
    )
)

echo.
echo ============================================================================
echo Build complete!
echo   MSI installer: %INSTALLERS_DIR%\%STAGE_NAME%.msi
echo   Portable ZIP : %INSTALLERS_DIR%\%STAGE_NAME%.zip
echo   Symbols ZIP  : %INSTALLERS_DIR%\%STAGE_NAME%-symbols.zip
if /I not "%PUBLISH_DIR%"=="none" echo   Published to : %PUBLISH_DIR%
echo   Staged layout: %STAGE_DIR%
echo   Sandbox WSB  : %STAGE_DIR%-sandbox.wsb
echo ============================================================================
popd
exit /b 0

:fail
popd
exit /b 1

:publish_drive_not_set
echo ERROR: OPTIMAX_PUBLISH_DRIVE is not set, so there is no folder to publish to. >&2
echo Set it to the publishing drive's letter, as O:, or pass "none" to skip publishing: >&2
echo   %~nx0 "" none >&2
exit /b 1

:no_publish_drive
echo ERROR: the publishing drive %OPTIMAX_PUBLISH_DRIVE% ^(OPTIMAX_PUBLISH_DRIVE^) is not available. >&2
echo Connect it, or pass "none" to skip publishing: %~nx0 "" none >&2
exit /b 1

:run_bash_script
"%GIT_BASH%" -c "s=$(cygpath -u \"$1\"); exec \"$s\"" _ "%~1"
exit /b %ERRORLEVEL%

:run_bash_script_with_path
"%GIT_BASH%" -c "s=$(cygpath -u \"$1\"); p=$(cygpath -u \"$2\"); exec \"$s\" \"$p\"" _ "%~1" "%~2"
exit /b %ERRORLEVEL%

:check_python3
python -c "import sys; assert sys.version_info[0] >= 3" >nul 2>&1
exit /b %ERRORLEVEL%

:init_runtime
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference='Stop'; $root=$env:ROOT; $pin=Get-Content (Join-Path $root 'upstream\runtime-pin.json') -Raw | ConvertFrom-Json; $dst=Join-Path $root 'upstream\runtime'; if (Test-Path $dst) { if ((Get-ChildItem -Force $dst | Measure-Object).Count -eq 0) { Remove-Item -Force $dst } }; if (-not (Test-Path (Join-Path $dst '.git'))) { git -c core.longpaths=true clone --filter=blob:none --no-checkout --depth 1 --branch $pin.tag $pin.repository $dst; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE } }; git -C $dst sparse-checkout set --cone @($pin.sparseCheckout); if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }; git -C $dst checkout $pin.tag; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }"
exit /b %ERRORLEVEL%

:find_git_bash
for /f "delims=" %%G in ('where git 2^>nul') do (
    if not defined GIT_BASH call :try_bash "%%~dpG..\bin\bash.exe"
    if not defined GIT_BASH call :try_bash "%%~dpG..\usr\bin\bash.exe"
    if not defined GIT_BASH call :try_bash "%%~dpGbash.exe"
)
if not defined GIT_BASH if defined ProgramFiles call :try_bash "%ProgramFiles%\Git\bin\bash.exe"
if not defined GIT_BASH if defined ProgramFiles(x86) call :try_bash "%ProgramFiles(x86)%\Git\bin\bash.exe"
if not defined GIT_BASH if defined LocalAppData call :try_bash "%LocalAppData%\Programs\Git\bin\bash.exe"
exit /b 0

:try_bash
if exist "%~1" for %%B in ("%~1") do set "GIT_BASH=%%~fB"
exit /b 0

:usage
echo Usage: %~nx0 [INSTALLERS_DIR [PUBLISH_DIR]]
echo.
echo Builds all native Native Compiler Platform distribution artifacts, stages
echo them in INSTALLERS_DIR ^(default: ^<repo^>\installers^), and publishes them
echo to PUBLISH_DIR ^(default: Software\DevTools on the publishing drive that
echo OPTIMAX_PUBLISH_DRIVE names; pass "none" to skip publishing^):
echo   - ncp-dist.msi         ^(WiX 5.0.2 installer^)
echo   - ncp-dist.zip         ^(portable archive^)
echo   - ncp-dist-symbols.zip ^(optional PDB symbols archive^)
echo.
echo Optional environment variables:
echo   NATIVE_COMPILER_LLVM   Use an existing LLVM 23.1.4 directory instead of toolchains\
echo   OPTIMAX_PUBLISH_DRIVE  The publishing drive's letter, as O:
echo   NCP_PUBLISH_DIR        Override the final installer publish directory ^(or "none"^)
echo   NCP_SIGNTOOL_ARGUMENTS Pass signing arguments to signtool when building the MSI
exit /b 0
