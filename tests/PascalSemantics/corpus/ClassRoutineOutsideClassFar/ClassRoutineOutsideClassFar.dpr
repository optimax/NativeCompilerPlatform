program ClassRoutineOutsideClassFar;

{$APPTYPE CONSOLE}

// Class routines outside a class with a directive far along the line, nested in a routine, a class destructor, a
// class var and a class property, as dcc64 37.0 reports them: E2003, E2070 for the directive, E2357.

class procedure V1;              virtual;
begin
end;

class procedure V2;              message 1;
begin
end;

class procedure V3;              static;
begin
end;

class procedure V6;              stdcall;
begin
end;

class destructor Done;
begin
end;

class var CV: Integer;

procedure Outer;
  class procedure Nested;
  begin
  end;
begin
  CV := 'c';
end;

class property P: Integer read CV;

var
  Z: Integer;
begin
  Z := 'z';
end.
