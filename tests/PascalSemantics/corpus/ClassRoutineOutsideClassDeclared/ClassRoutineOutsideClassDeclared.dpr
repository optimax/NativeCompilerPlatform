program ClassRoutineOutsideClassDeclared;

{$APPTYPE CONSOLE}

// Class routines outside a class named after a constant, a routine, a forward routine or a System routine, as
// dcc64 37.0 reports them: E2004, E2267, E2003.

const
  K = 1;

procedure Done;
begin
end;

procedure Later; forward;

class procedure K;
begin
end;

class procedure Done;
begin
end;

class procedure Later(X: Integer);
begin
end;

class function WriteLn: Integer;
begin
end;

procedure Later;
begin
end;

var
  Z: Integer;
begin
  Z := 'z';
end.
