program ClassRoutineOutsideClassDirectives;

{$APPTYPE CONSOLE}

// Class routines outside a class with a method's directive, forward, a parameter's type undeclared, a class
// constructor or operator, as dcc64 37.0 reports them: E2003 for each name, E2037 for the second V4, a class var
// E2357.

uses
  System.SysUtils;

class procedure V1; virtual;
begin
end;

class procedure V2; message 1;
begin
end;

class procedure V3;  abstract;
begin
end;

class procedure V4; forward;

class procedure V4;
begin
end;

class procedure V5(X: Gone);
begin
end;

class constructor Make;
begin
end;

class operator Add(A, B: Integer): Integer;
begin
end;

class var CV: Integer;

var
  Z: Integer;
begin
  Z := 'z';
end.
