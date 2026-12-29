@echo off
rem check.cmd [RESULTS] - the clean-machine check of the native ncs and npas laid out by tests\SelfHost\layout.sh (TO-DO
rem "Self-Hosting: The Clean-Machine Test (M13)", "Distribution: One Package of ncs and npas"): builds each C# program of
rem programs\ with the layout's ncs and each Pascal program of programs\pascal\ with its npas, at -O0 and -O2, runs it, and
rem compares its output and exit code with <name>.expected beside it, the CLR's run of it (of the CLR's npas's build for
rem the Pascal programs; a Pascal program's standard output alone, its standard error, where an unhandled exception's line
rem gives the address it was raised at, which differs at -O0 and -O2, kept apart in pascal-<name>-error.txt). It writes
rem each build's and run's output to RESULTS (default: results beside this file), the
rem Pascal ones' as pascal-<name>, what the machine has of .NET to machine.txt, and the verdict, PASS or FAIL, to result.txt
rem and as summary.txt's last line. The layout's core is bin\NativeCore.nlib, with the correctly rounded math library it
rem calls, bin\CoreMath.nlib, and the core's source and the library's beside it are never found, even
rem where the layout is in a checkout that has them (NATIVE_COMPILER_CORE names an empty folder): a build for other symbols,
rem which would need the core lowered again of its source, is refused (NC0003; TO-DO "Modules: The Native Core as a
rem .nlib"). The run-time library npas takes is the layout's bin\rtl, and the toolchain both run the layout's (the
rem variables NATIVE_PASCAL_RTL and NATIVE_COMPILER_LLVM cleared). Returns the number of checks that failed or disagree.
setlocal EnableDelayedExpansion
set "NATIVE_PASCAL_RTL="
set "NATIVE_COMPILER_LLVM="
set "HERE=%~dp0"
set "RESULTS=%~1"
if "%RESULTS%"=="" set "RESULTS=%HERE%results"
if not exist "%RESULTS%" mkdir "%RESULTS%"
if exist "%RESULTS%\summary.txt" del "%RESULTS%\summary.txt"
if exist "%RESULTS%\result.txt" del "%RESULTS%\result.txt"
set "BUILD=%TEMP%\ncs-clean-machine"
if exist "%BUILD%" rmdir /s /q "%BUILD%"
mkdir "%BUILD%"
mkdir "%BUILD%\no-core"
set "NATIVE_COMPILER_CORE=%BUILD%\no-core"
> "%RESULTS%\machine.txt" echo %DATE% %TIME% on %COMPUTERNAME%
>> "%RESULTS%\machine.txt" ver
>> "%RESULTS%\machine.txt" 2>&1 where dotnet
if exist "%ProgramFiles%\dotnet\dotnet.exe" (>> "%RESULTS%\machine.txt" echo .NET: %ProgramFiles%\dotnet\dotnet.exe is there) else (>> "%RESULTS%\machine.txt" echo .NET: none in %ProgramFiles%\dotnet)
set fails=0
set checks=0
for %%d in (ncs.exe npas.exe ncp.exe NativeCore.dll NativeCompiler.Platform.dll LLVM-C.dll shared\NativeCore.dll shared\NativeCore.nlib) do (
  set /a checks+=1
  if exist "%HERE%bin\%%d" (
    >> "%RESULTS%\summary.txt" echo ok: binary bin\%%d present
  ) else (
    set /a fails+=1
    >> "%RESULTS%\summary.txt" echo FAILED: missing bin\%%d
  )
)
for %%p in ("%HERE%programs\*.cs") do (
  for %%o in (O0 O2) do (
    set /a checks+=1
    set "name=%%~np-%%o"
    mkdir "%BUILD%\!name!"
    "%HERE%bin\ncs.exe" "%%~fp" -%%o -o "%BUILD%\!name!\%%~np.exe" > "%RESULTS%\!name!-build.txt" 2>&1
    if errorlevel 1 (
      set /a fails+=1
      >> "%RESULTS%\summary.txt" echo FAILED: !name!: ncs failed, see !name!-build.txt
    ) else (
      "%BUILD%\!name!\%%~np.exe" > "%RESULTS%\!name!.txt" 2>&1
      >> "%RESULTS%\!name!.txt" echo exit !errorlevel!
      fc /b "%RESULTS%\!name!.txt" "%HERE%programs\%%~np.expected" > nul
      if errorlevel 1 (
        set /a fails+=1
        >> "%RESULTS%\summary.txt" echo FAILED: !name!: its output and exit code differ from %%~np.expected, see !name!.txt
      ) else (
        >> "%RESULTS%\summary.txt" echo ok: !name!
      )
    )
  )
)
for %%p in ("%HERE%programs\pascal\*.dpr") do (
  for %%o in (O0 O2) do (
    set /a checks+=1
    set "name=pascal-%%~np-%%o"
    mkdir "%BUILD%\!name!"
    "%HERE%bin\npas.exe" "%%~fp" -%%o -o "%BUILD%\!name!\%%~np.exe" > "%RESULTS%\!name!-build.txt" 2>&1
    if errorlevel 1 (
      set /a fails+=1
      >> "%RESULTS%\summary.txt" echo FAILED: !name!: npas failed, see !name!-build.txt
    ) else (
      "%BUILD%\!name!\%%~np.exe" > "%RESULTS%\!name!.txt" 2> "%RESULTS%\!name!-error.txt"
      >> "%RESULTS%\!name!.txt" echo exit !errorlevel!
      fc /b "%RESULTS%\!name!.txt" "%HERE%programs\pascal\%%~np.expected" > nul
      if errorlevel 1 (
        set /a fails+=1
        >> "%RESULTS%\summary.txt" echo FAILED: !name!: its output and exit code differ from pascal\%%~np.expected, see !name!.txt
      ) else (
        >> "%RESULTS%\summary.txt" echo ok: !name!
      )
    )
  )
)
if exist "%HERE%bin\win-x86\NativeCore.nlib" (
  for %%d in (win-x86\NativeCore.nlib shared\win-x86\NativeCore.dll shared\win-x86\NativeCore.nlib rtl\win-x86\System.nlib) do (
    set /a checks+=1
    if exist "%HERE%bin\%%d" (
      >> "%RESULTS%\summary.txt" echo ok: win-x86 prebuilt bin\%%d present
    ) else (
      set /a fails+=1
      >> "%RESULTS%\summary.txt" echo FAILED: missing win-x86 prebuilt bin\%%d
    )
  )
  for %%p in (words exceptions) do (
    for %%o in (O0 O2) do (
      set /a checks+=1
      set "name=win-x86-%%p-%%o"
      mkdir "%BUILD%\!name!"
      "%HERE%bin\ncs.exe" --platform win-x86 "%HERE%programs\%%p.cs" -%%o -o "%BUILD%\!name!\%%p.exe" > "%RESULTS%\!name!-build.txt" 2>&1
      if errorlevel 1 (
        set /a fails+=1
        >> "%RESULTS%\summary.txt" echo FAILED: !name!: ncs --platform win-x86 failed, see !name!-build.txt
      ) else (
        "%BUILD%\!name!\%%p.exe" > "%RESULTS%\!name!.txt" 2>&1
        >> "%RESULTS%\!name!.txt" echo exit !errorlevel!
        fc /b "%RESULTS%\!name!.txt" "%HERE%programs\%%p.expected" > nul
        if errorlevel 1 (
          set /a fails+=1
          >> "%RESULTS%\summary.txt" echo FAILED: !name!: its output and exit code differ from %%p.expected, see !name!.txt
        ) else (
          >> "%RESULTS%\summary.txt" echo ok: !name!
        )
      )
    )
  )
  for %%o in (O0 O2) do (
    set /a checks+=1
    set "name=win-x86-pascal-Exceptions-%%o"
    mkdir "%BUILD%\!name!"
    "%HERE%bin\npas.exe" --platform win-x86 "%HERE%programs\pascal\Exceptions.dpr" -%%o -o "%BUILD%\!name!\Exceptions.exe" > "%RESULTS%\!name!-build.txt" 2>&1
    if errorlevel 1 (
      set /a fails+=1
      >> "%RESULTS%\summary.txt" echo FAILED: !name!: npas --platform win-x86 failed, see !name!-build.txt
    ) else (
      "%BUILD%\!name!\Exceptions.exe" > "%RESULTS%\!name!.txt" 2> "%RESULTS%\!name!-error.txt"
      >> "%RESULTS%\!name!.txt" echo exit !errorlevel!
      fc /b "%RESULTS%\!name!.txt" "%HERE%programs\pascal\Exceptions.expected" > nul
      if errorlevel 1 (
        set /a fails+=1
        >> "%RESULTS%\summary.txt" echo FAILED: !name!: its output and exit code differ from pascal\Exceptions.expected, see !name!.txt
      ) else (
        >> "%RESULTS%\summary.txt" echo ok: !name!
      )
    )
  )
)
set /a checks+=1
"%HERE%bin\ncp.exe" --version > "%RESULTS%\ncp-version.txt" 2>&1
if errorlevel 1 (
  set /a fails+=1
  >> "%RESULTS%\summary.txt" echo FAILED: ncp --version failed, see ncp-version.txt
) else (
  findstr /c:"Native Compiler Platform" "%RESULTS%\ncp-version.txt" > nul
  if errorlevel 1 (
    set /a fails+=1
    >> "%RESULTS%\summary.txt" echo FAILED: ncp --version output unexpected, see ncp-version.txt
  ) else (
    >> "%RESULTS%\summary.txt" echo ok: ncp --version
  )
)
mkdir "%BUILD%\ncp-mixed"
> "%BUILD%\ncp-mixed\PasLib.pas" (
  echo unit PasLib;
  echo interface
  echo function AddAndScale(A, B: Integer^): Integer;
  echo implementation
  echo function AddAndScale(A, B: Integer^): Integer;
  echo begin
  echo   Result := (A + B^) * 3;
  echo end;
  echo end.
)
> "%BUILD%\ncp-mixed\UsePas.cs" (
  echo using System;
  echo class Program {
  echo     static int Main(^) {
  echo         int r = PasLib.Unit.AddAndScale(5, 9^);
  echo         Console.WriteLine("ACROSS=" + r^);
  echo         return r == 42 ? 0 : 1;
  echo     }
  echo }
)
for %%o in (O0 O2) do (
  set /a checks+=1
  set "name=ncp-mixed-%%o"
  mkdir "%BUILD%\!name!"
  "%HERE%bin\ncp.exe" "%BUILD%\ncp-mixed\UsePas.cs" "%BUILD%\ncp-mixed\PasLib.pas" -%%o -o "%BUILD%\!name!\UsePas.exe" > "%RESULTS%\!name!-build.txt" 2>&1
  if errorlevel 1 (
    set /a fails+=1
    >> "%RESULTS%\summary.txt" echo FAILED: !name!: ncp mixed C# + Pascal failed, see !name!-build.txt
  ) else (
    "%BUILD%\!name!\UsePas.exe" > "%RESULTS%\!name!.txt" 2>&1
    if errorlevel 1 (
      set /a fails+=1
      >> "%RESULTS%\summary.txt" echo FAILED: !name!: mixed exe exited non-zero, see !name!.txt
    ) else (
      findstr /c:"ACROSS=42" "%RESULTS%\!name!.txt" > nul
      if errorlevel 1 (
        set /a fails+=1
        >> "%RESULTS%\summary.txt" echo FAILED: !name!: unexpected output, see !name!.txt
      ) else (
        >> "%RESULTS%\summary.txt" echo ok: !name! (C# + Pascal via ncp^)
      )
    )
  )
)
set /a checks+=1
mkdir "%BUILD%\refused"
"%HERE%bin\ncs.exe" "%HERE%programs\words.cs" -d OTHER -o "%BUILD%\refused\words.exe" > "%RESULTS%\refused-build.txt" 2>&1
if errorlevel 1 (
  findstr /c:"NC0003" "%RESULTS%\refused-build.txt" > nul
  if errorlevel 1 (
    set /a fails+=1
    >> "%RESULTS%\summary.txt" echo FAILED: refused: ncs failed for other symbols without NC0003, see refused-build.txt
  ) else (
    >> "%RESULTS%\summary.txt" echo ok: refused: a build for other symbols, without the core's source, is NC0003
  )
) else (
  set /a fails+=1
  >> "%RESULTS%\summary.txt" echo FAILED: refused: ncs built for other symbols without the core's source
)
if %fails%==0 (set "verdict=PASS: the %checks% checks of this layout's ncs, npas and ncp agree with the CLR and the refusal") else (set "verdict=FAIL: %fails% of %checks% checks failed or disagree")
>> "%RESULTS%\summary.txt" echo !verdict!
> "%RESULTS%\result.txt" echo !verdict!
type "%RESULTS%\summary.txt"
exit /b %fails%
