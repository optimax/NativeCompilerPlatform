program SysInitNames;
{ SysInit's names (TO-DO-PAS "Native Pascal: The SysInit Unit"), which a program and a unit name without a uses clause naming
  SysInit: HInstance, the program's module handle; ModuleIsLib, ModuleIsPackage and ModuleIsCpp, False in a program;
  DllProc and DllProcEx, nil until set, the same variables named so and named SysInit.X; and SysInit's finalization, which
  there is nothing in, called as a procedure. }
{$APPTYPE CONSOLE}
uses
  SysInitNamesUnit;

procedure OnDll(Reason: Integer);
begin
end;

procedure OnDllEx(Reason: Integer; Reserved: Pointer);
begin
end;

var
  Proc: TDLLProcEx;
begin
  WriteLn('HInstance: ', SysInit.HInstance = MainInstance, ' ', SysInit.HInstance <> 0, ' ', HInstance = SysInit.HInstance);
  WriteLn('@HInstance: ', @HInstance = @SysInit.HInstance);
  WriteLn('SysInit.Module: ', SysInit.ModuleIsLib, ' ', SysInit.ModuleIsPackage, ' ', SysInit.ModuleIsCpp);
  WriteLn('Module: ', ModuleIsLib, ' ', ModuleIsPackage, ' ', ModuleIsCpp, ' ', ModuleIsLib = IsLibrary);
  WriteLn('SizeOf: ', SizeOf(SysInit.HInstance), ' ', SizeOf(SysInit.ModuleIsLib), ' ', SizeOf(SysInit.ModuleIsPackage), ' ',
    SizeOf(TDLLProc), ' ', SizeOf(TDLLProcEx));
  WriteLn('Assigned: ', Assigned(SysInit.DllProc), ' ', Assigned(SysInit.DllProcEx), ' ', Assigned(DllProc), ' ', Assigned(DllProcEx));
  SysInit.DllProc := OnDll;
  Proc := OnDllEx;
  SysInit.DllProcEx := Proc;
  WriteLn('set: ', Assigned(DllProc), ' ', Assigned(DllProcEx), ' ', @DllProc = @SysInit.DllProc, ' ', @@DllProcEx = @@SysInit.DllProcEx);
  DllProc := nil;
  DllProcEx := nil;
  WriteLn('cleared: ', Assigned(SysInit.DllProc), ' ', Assigned(SysInit.DllProcEx));
  WriteLn('unit: ', UnitIsLibrary, ' ', UnitInstance = HInstance, ' ', UnitHasDllProc);
  SysInit.finalization;
  WriteLn('SysInit.finalization called');
end.

(* Output:
HInstance: TRUE TRUE TRUE
@HInstance: TRUE
SysInit.Module: FALSE FALSE FALSE
Module: FALSE FALSE FALSE TRUE
SizeOf: 8 1 1 8 8
Assigned: FALSE FALSE FALSE FALSE
set: TRUE TRUE TRUE TRUE
cleared: FALSE FALSE
unit: FALSE TRUE FALSE
SysInit.finalization called
*)
