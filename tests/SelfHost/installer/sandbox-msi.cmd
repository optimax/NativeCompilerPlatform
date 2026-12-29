@echo off
rem sandbox-msi.cmd MSI RESULTS - the installer's check in Windows Sandbox, which OUT-sandbox.wsb (tests\SelfHost\layout.sh)
rem runs after the package's: installs MSI for the machine without its pages, checks that Windows lists it among the installed
rem apps and that its bin is on the system PATH, runs the installed check.cmd and, through that PATH, ncs and npas; then removes
rem it and checks that its folder, its PATH entry and its entry among the installed apps are gone (TO-DO "Distribution: An
rem Installer Made From the Package's Folder"). It writes each step's output and msiexec's logs to RESULTS, and the verdict,
rem PASS or FAIL, to result.txt and as summary.txt's last line. Returns the number of steps that failed.
setlocal EnableDelayedExpansion
set "MSI=%~1"
set "RESULTS=%~2"
set "FOLDER=%ProgramFiles%\Optimax\Native Compiler Platform"
set "ENVKEY=HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Environment"
set "APPS=HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"
if not exist "%RESULTS%" mkdir "%RESULTS%"
if exist "%RESULTS%\summary.txt" del "%RESULTS%\summary.txt"
set fails=0
rem msiexec's exit codes: 0, or 3010 where Windows asks for a restart, are success.
start "" /wait msiexec /i "%MSI%" /qn /l*v "%RESULTS%\install.log"
set "code=!errorlevel!"
if "!code!"=="3010" set "code=0"
if not "!code!"=="0" (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: install: msiexec /i exit !code!, see install.log) else (>> "%RESULTS%\summary.txt" echo ok: install)
reg query "%APPS%" /s /f "Native Compiler Platform" /d > "%RESULTS%\apps-installed.txt" 2>&1
if errorlevel 1 (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: listed: not among the installed apps) else (>> "%RESULTS%\summary.txt" echo ok: listed among the installed apps)
reg query "%ENVKEY%" /v Path > "%RESULTS%\path-installed.txt" 2>&1
findstr /i /c:"%FOLDER%\bin" "%RESULTS%\path-installed.txt" > nul
if errorlevel 1 (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: path: %FOLDER%\bin is not on the system PATH) else (>> "%RESULTS%\summary.txt" echo ok: path: %FOLDER%\bin on the system PATH)
rem ncs and npas by the system PATH as a new process gets it: the registry's value, its variables expanded.
for /f "tokens=2,*" %%a in ('reg query "%ENVKEY%" /v Path ^| findstr /i "REG_"') do call set "MACHINEPATH=%%b"
(set "PATH=!MACHINEPATH!" & where ncs npas ncp) > "%RESULTS%\where.txt" 2>&1
if errorlevel 1 (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: where: ncs, npas or ncp not found by the system PATH, see where.txt) else (>> "%RESULTS%\summary.txt" echo ok: where: ncs, npas and ncp found by the system PATH)
call "%FOLDER%\check.cmd" "%RESULTS%\check" > "%RESULTS%\check.txt" 2>&1
if errorlevel 1 (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: check: the installed check.cmd, see check\summary.txt) else (>> "%RESULTS%\summary.txt" echo ok: check: the installed check.cmd passes)
start "" /wait msiexec /x "%MSI%" /qn /l*v "%RESULTS%\remove.log"
set "code=!errorlevel!"
if "!code!"=="3010" set "code=0"
if not "!code!"=="0" (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: remove: msiexec /x exit !code!, see remove.log) else (>> "%RESULTS%\summary.txt" echo ok: remove)
if exist "%FOLDER%" (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: removed: %FOLDER% is still there) else (>> "%RESULTS%\summary.txt" echo ok: removed: no %FOLDER%)
reg query "%ENVKEY%" /v Path > "%RESULTS%\path-removed.txt" 2>&1
findstr /i /c:"%FOLDER%\bin" "%RESULTS%\path-removed.txt" > nul
if errorlevel 1 (>> "%RESULTS%\summary.txt" echo ok: path removed) else (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: path: %FOLDER%\bin still on the system PATH)
reg query "%APPS%" /s /f "Native Compiler Platform" /d > "%RESULTS%\apps-removed.txt" 2>&1
if errorlevel 1 (>> "%RESULTS%\summary.txt" echo ok: no longer among the installed apps) else (set /a fails+=1 & >> "%RESULTS%\summary.txt" echo FAILED: still among the installed apps)
if %fails%==0 (set "verdict=PASS: the MSI installs, checks and removes cleanly") else (set "verdict=FAIL: %fails% steps of the MSI's check failed")
>> "%RESULTS%\summary.txt" echo !verdict!
> "%RESULTS%\result.txt" echo !verdict!
type "%RESULTS%\summary.txt"
exit /b %fails%
