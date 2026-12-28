program ProcedureResultTypeInUnit;

{$APPTYPE CONSOLE}

// A procedure with a result type in a used unit, as dcc64 37.0 reports it: E2025 at both headings; then F2063.

uses
  ProcedureResultTypeU;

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
