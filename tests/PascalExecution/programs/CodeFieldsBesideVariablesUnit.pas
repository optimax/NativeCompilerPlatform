unit CodeFieldsBesideVariablesUnit;
{ A unit's routines of CodeFieldsBesideVariables (TO-DO-PAS "Native Pascal: Procedural Variables Beside Code Pointers"). }

interface

uses
  System.SysUtils;

type
  TUnitHook = function(X: Integer): Integer; stdcall;
  TUnitRec = record
    Hook: TUnitHook;
  end;

function UnitTimes(X: Integer): Integer; stdcall;
procedure UnitSet(var H: TUnitHook);
function UnitCall(var R: TUnitRec; X: Integer): string;

implementation

function UnitTimes(X: Integer): Integer; stdcall;
begin
  if X < 0 then
    raise EArgumentException.Create('unit negative');
  Result := X * 10;
end;

procedure UnitSet(var H: TUnitHook);
begin
  H := UnitTimes;
end;

function UnitCall(var R: TUnitRec; X: Integer): string;
begin
  try
    Result := IntToStr(R.Hook(X));
  except
    on E: Exception do Result := E.ClassName + ' ' + E.Message;
  end;
end;

end.
