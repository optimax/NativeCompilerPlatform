program Redeclared;
{ E2004 and E2252, names declared twice in one scope (TO-DO-PAS "Native Pascal: Symbols, Scopes and Units"): a unit used
  twice, a constant and a variable, two variables, two fields, overloads with the same parameters, two methods (E2254), a
  local and a parameter, two routines without overload; dcc64 37.0's lines. Written for these checks. }

uses
  Shapes, Shapes;

const
  Limit = 10;

var
  Limit: Integer;
  Total: Integer;
  Total: Double;

type
  TPair = record
    Key: string;
    Key: Integer;
  end;

  TCounter = class
    procedure Add(Value: Integer); overload;
    procedure Add(Value: Integer); overload;
    procedure Reset;
    procedure Reset;
  end;

procedure TCounter.Add(Value: Integer);
begin
end;

procedure TCounter.Reset;
begin
end;

procedure Twice(A: Integer);
var
  A: string;
begin
end;

procedure Twice(B: Integer);
begin
end;

begin
  Draw;
end.
