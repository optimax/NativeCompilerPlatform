program ClassRoutineInInterface;

{$APPTYPE CONSOLE}

// A class method declared outside a class in a used unit's interface, as dcc64 37.0 reports it: E2003 there,
// E2037 at its implementation; then F2063.

uses
  ClassRoutineInInterfaceU;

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
