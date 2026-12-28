program ClassRoutineOutsideClass;

{$APPTYPE CONSOLE}

// A class method's implementation outside a class in a program, as dcc64 37.0 reports it: E2003 for its name, its
// body bound; with a directive dcc64 leaves out after it.

uses
  System.SysUtils;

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
