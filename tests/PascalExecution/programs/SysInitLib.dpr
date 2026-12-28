library SysInitLib;
{ SysInit's names in a library (TO-DO-PAS "Native Pascal: The SysInit Unit"), which SysInitLoader loads: ModuleIsLib True,
  HInstance the library's own handle, and DllProcEx, which is called instead of DllProc where both are set, with the reason,
  a thread's start (2) and end (3) and the unloading (0), and a reserved pointer, nil. }

procedure OnDll(Reason: Integer);
begin
  WriteLn('SysInitLib: DllProc ', Reason);
  Flush(Output);
end;

procedure OnDllEx(Reason: Integer; Reserved: Pointer);
begin
  WriteLn('SysInitLib: DllProcEx ', Reason, ' ', Reserved = nil);
  Flush(Output);
end;

function Flags: Integer;
begin
  Result := Ord(ModuleIsLib) + 2 * Ord(ModuleIsPackage) + 4 * Ord(ModuleIsCpp) + 8 * Ord(IsLibrary)
    + 16 * Ord(SysInit.HInstance <> MainInstance);
end;

exports
  Flags;

begin
  WriteLn('SysInitLib: loaded, ModuleIsLib ', SysInit.ModuleIsLib, ', HInstance set ', HInstance <> 0);
  Flush(Output);
  DllProc := OnDll;
  SysInit.DllProcEx := OnDllEx;
end.
