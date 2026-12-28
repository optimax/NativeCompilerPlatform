program SysInitLoader;
{ A library's SysInit names (TO-DO-PAS "Native Pascal: The SysInit Unit"): SysInitLib, loaded by LoadLibrary, says
  ModuleIsLib and its own HInstance, and its DllProcEx is called when a thread starts and ends and when it is unloaded, its
  DllProc not; the program's ModuleIsLib is False. }
{$APPTYPE CONSOLE}
uses
  Winapi.Windows;

type
  TFlags = function: Integer;

function ThreadMain(Parameter: Pointer): Integer;
begin
  Result := 0;
end;

var
  Handle: HMODULE;
  Flags: TFlags;
  Thread: THandle;
  Id: Cardinal;
begin
  WriteLn('program: loading, ModuleIsLib ', ModuleIsLib);
  Flush(Output);
  Handle := LoadLibrary('SysInitLib.dll');
  Flags := TFlags(GetProcAddress(Handle, 'Flags'));
  WriteLn('program: flags ', Flags());
  Flush(Output);
  Thread := BeginThread(nil, 0, ThreadMain, nil, 0, Id);
  WaitForSingleObject(Thread, INFINITE);
  CloseHandle(Thread);
  WriteLn('program: freeing');
  Flush(Output);
  FreeLibrary(Handle);
  WriteLn('program: ended');
end.

(* DLLs: SysInitLib *)
(* Output:
program: loading, ModuleIsLib FALSE
SysInitLib: loaded, ModuleIsLib TRUE, HInstance set TRUE
program: flags 25
SysInitLib: DllProcEx 2 TRUE
SysInitLib: DllProcEx 3 TRUE
program: freeing
SysInitLib: DllProcEx 0 TRUE
program: ended
*)
