program ClassRoutineOutsideClassInUnit;

{$APPTYPE CONSOLE}

// A class method's implementation outside a class in a used unit's implementation, as dcc64 37.0 reports it: E2003;
// then F2063.

uses
  ClassRoutineOutsideClassU;

class function NoClass: Integer;
begin
  Result := 'a';
end;

class procedure NoProc(X: Integer);
var
  L: Integer;
begin
  L := 'b';
end;

class procedure WithStatic; static;
begin
end;

class function Twice: Integer;
begin
  Result := 0;
end;

procedure Calls;
begin
  NoProc(1);
  WriteLn(NoClass);
end;

var
  Z: Integer;
begin
  Z := 'z';
end.
