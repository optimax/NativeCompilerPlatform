unit SysInitNamesUnit;
{ SysInit's names in a unit, which names them so and qualified, without a uses clause naming SysInit (SysInitNames). }

interface

function UnitIsLibrary: Boolean;
function UnitInstance: HINST;
function UnitHasDllProc: Boolean;

implementation

function UnitIsLibrary: Boolean;
begin
  Result := ModuleIsLib or SysInit.ModuleIsPackage or ModuleIsCpp;
end;

function UnitInstance: HINST;
begin
  Result := SysInit.HInstance;
end;

function UnitHasDllProc: Boolean;
begin
  Result := Assigned(SysInit.DllProc) or Assigned(DllProcEx);
end;

end.
