unit NlibProceduralCodesUnit;

{ NlibProceduralCodes' unit (TO-DO-PAS "Native Pascal: A Procedural Value of a .nlib Unit's Routine as Its Code"): plain
  procedural values of routines of its implementation, made in the unit and given to the program, which takes none of
  their codes nor names the routines; CodeOf, the code of a value the program makes of a routine of its own, the only
  code the unit takes. }

interface

type
  TFunc1 = function(X: Integer): Integer;
  TProc0 = procedure;
  TCmp = function(A, B: Pointer): Integer; cdecl;

function GetF: TFunc1;
function GetP: TProc0;
function Comparer: TCmp;
function CodeOf(F: TFunc1): Pointer;

var
  Table: array[0..1] of TFunc1;

implementation

function Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

function Thrice(X: Integer): Integer;
begin
  Result := X * 3;
end;

procedure Hidden;
begin
  WriteLn('Hidden');
end;

function Descending(A, B: Pointer): Integer; cdecl;
begin
  Result := PInteger(B)^ - PInteger(A)^;
end;

function GetF: TFunc1;
begin
  Result := Twice;
end;

function GetP: TProc0;
begin
  Result := Hidden;
end;

function Comparer: TCmp;
begin
  Result := Descending;
end;

function CodeOf(F: TFunc1): Pointer;
begin
  Result := @F;
end;

initialization
  Table[0] := Twice;
  Table[1] := Thrice;
end.
