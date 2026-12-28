program SysInitInUses;
{ SysInit named in a uses clause. }
uses
  SysInit;

var
  ModuleIsCpp: Integer;

begin
  ModuleIsCpp := 1;
  WriteLn(SysInit.ModuleIsCpp, ModuleIsCpp);
end.
