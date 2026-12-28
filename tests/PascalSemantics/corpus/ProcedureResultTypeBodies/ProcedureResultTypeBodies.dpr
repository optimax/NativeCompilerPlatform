program ProcedureResultTypeBodies;

{$APPTYPE CONSOLE}

// The bodies of procedures declared with a result type, as dcc64 37.0 binds them: E2025, Result of that type.

uses
  System.SysUtils;

type
  TC = class
    constructor Create: Integer;
    procedure M: string;
  end;

constructor TC.Create: Integer;
begin
  Result := 'a';
end;

procedure TC.M: string;
begin
  Result := 1;
end;

procedure P: Integer;
begin
  Exit(2);
end;

procedure Q:               Integer;
begin
  Result := 'q';
  WriteLn(Q);
end;

var
  Z: Integer;
begin
  Z := P;
end.
