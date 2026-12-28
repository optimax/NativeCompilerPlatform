program SysInitTypes;
{ The types of SysInit's names. }

procedure OnDll(Reason: Integer; Extra: Integer);
begin
end;

var
  P: Pointer;

begin
  ModuleIsLib := 1;
  SysInit.ModuleIsPackage := nil;
  SysInit.HInstance := 'x';
  P := SysInit.HInstance;
  DllProc := OnDll;
  SysInit.DllProcEx := 3;
  SysInit.Nothing := 0;
  SysInit := 1;
  WriteLn(SysInit);
end.
