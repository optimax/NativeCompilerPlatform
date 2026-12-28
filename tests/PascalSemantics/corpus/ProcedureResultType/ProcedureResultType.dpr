program ProcedureResultType;

{$APPTYPE CONSOLE}

// A procedure's, a constructor's, a destructor's and a procedural type's result type, as dcc64 37.0 reports it:
// E2025 at each heading, its implementation's too, E2037 where the implementation leaves it out.

type
  TC = class
    constructor Create: Integer;
    destructor Destroy: Integer; override;
    procedure M: Integer;
    procedure N(X: Integer): string;
  end;
  TP = procedure: Integer;
  TQ = procedure(X: Integer): Integer of object;

constructor TC.Create: Integer; begin end;
destructor TC.Destroy: Integer; begin end;
procedure TC.M: Integer; begin end;
procedure TC.N(X: Integer); begin end;

procedure P: Integer;
begin
  Result := 1;
end;

procedure F; forward;
procedure F: Integer; begin end;

procedure G(X: Integer): Gone;
begin
end;

var
  Z: Integer;
  V: procedure: Integer;
begin
  Z := 'z';
end.
