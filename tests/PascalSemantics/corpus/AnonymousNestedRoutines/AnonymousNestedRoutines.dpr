program AnonymousNestedRoutines;
{ An anonymous method naming a nested routine of the routine around it, which dcc64 37.0 refuses with E2555 at each name
  (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method Naming a Nested Routine"): a procedure called, a function
  read, a procedure's address, each time it is named; a global routine and the routine around it, a global one, it may
  name. dcc64 reports E2555 only for the first anonymous method that has one, where no error came before it, which this
  program keeps to. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.SysUtils;

procedure Global;
begin
end;

procedure A(var V: Integer);
var
  P: TProc;
  X: Integer;
  Q: Pointer;
  T: TProc;

  procedure Inner;
  begin
  end;

  procedure Plain;
  begin
  end;

  function Value: Integer;
  begin
    Result := 1;
  end;

begin
  P := procedure
    begin
      Inner;
      Plain;
      X := Value;
      Q := @Plain;
      Global;
      A(X);
      X := Value + 1;
      Inner;
    end;
end;

begin
end.
