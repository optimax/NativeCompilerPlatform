program ForVariableScopes;

{ A for or a for-in loop's variable that is no simple local variable, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal:
  E1019 for a For-Loop Variable Another Unit Declares"), at the token after the variable: another unit's variable, thread
  variable or typed constant, a thread variable, a typed or a true constant, an absolute variable, a field, a class var or
  a property named alone, a local or a parameter of the routine around, a var, an out or a const [Ref] parameter, a
  function's name E1019, its bounds checked after it as an assignment's values; a global of the program in a routine or an
  anonymous method, and the main block's inline variable in an anonymous method, W1019; a const parameter E2064 (E2032 of
  a type that is not ordinal), written from then on, as after its E1019 in a routine inside its own; a local, a value
  parameter, Result, and a global or an inline variable in the main block nothing. }

{$APPTYPE CONSOLE}
{$HINTS OFF}

uses
  ForVariableScopesUnit;

type
  TProc = reference to procedure;
  TC = class
    FX: Integer;
    class var CV: Integer;
    property Prop: Integer read FX write FX;
    procedure M;
    class procedure CM;
  end;
  TR = record
    RX: Integer;
    procedure RM;
  end;

const
  K = 1;
{$J+}
  TG: Integer = 0;
{$J-}

var
  G: Integer;
  GS: string;
  AbsG: Integer absolute G;
  P: TProc;

threadvar
  TV: Integer;

procedure TC.M;
begin
  for FX := 1 to 2 do ;
  for CV := 1 to 2 do ;
  for Prop := 1 to 2 do ;
  for FX in [1, 2] do ;
end;

class procedure TC.CM;
begin
  for CV := 1 to 2 do ;
end;

procedure TR.RM;
begin
  for RX := 1 to 2 do ;
end;

procedure WithRecord;
var
  R: TR;
begin
  with R do
    for RX := 1 to 2 do ;
end;

procedure OtherUnit;
begin
  for UI := 1 to 2 do ;
  for UC in 'ab' do ;
  for UT := 1 to 2 do ;
  for UV := 1 to 2 do ;
  for UD := 1 to 2 do ;
end;

procedure Globals;
var
  L: Integer;

  procedure Inner;
  begin
    for G := 1 to 2 do ;
    for L := 1 to 2 do ;
  end;

begin
  for L := 1 to 2 do ;
  for G := 1 to 2 do ;
  for G in [1, 2] do ;
  for TV := 1 to 2 do ;
  for TG := 1 to 2 do ;
  for AbsG := 1 to 2 do ;
  for K := 1 to 2 do ;
  Inner;
end;

procedure Params(V: Integer; var R: Integer; out O: Integer; const C: Integer; const [Ref] CR: Integer);

  procedure Inner;
  begin
    for V := 1 to 2 do ;
    for C in [1, 2] do ;
  end;

begin
  for V := 1 to 2 do ;
  for V in [1, 2] do ;
  for R := 1 to 2 do ;
  for O in [1, 2] do ;
  for C := 1 to 2 do ;
  for C in [1, 2] do ;
  for CR := 1 to 2 do ;
  for CR in [1, 2] do ;
  Inner;
end;

procedure ConstParams(const C: Integer; const D: Integer; const S: string);
begin
  D := 5;
  for D := 1 to 2 do ;
  for C in [1, 2] do ;
  C := 5;
  for C := 1 to 2 do ;
  for S := 1 to 2 do ;
end;

function F: Integer;
begin
  for Result := 1 to 2 do ;
  for F := 1 to 2 do ;
end;

procedure Anonymous;
var
  L: Integer;
begin
  P := procedure
    var
      AL: Integer;
    begin
      for AL := 1 to 2 do ;
      for L := 1 to 2 do ;
      for G := 1 to 2 do ;
    end;
  var IL: Integer;
  for IL := 1 to 2 do ;
end;

procedure Bounds;
begin
  for UI := 'a' to 'b' do ;
  for UI := 1 to 'b' do ;
  for UI := 'a' to 2 do ;
  for G := GS to 2 do ;
  for GS := 1 to 2 do ;
  for
    UI
    :=
    1
    to
    2
    do ;
end;

begin
  for G := 1 to 2 do ;
  for UI := 1 to 2 do ;
  for UB := False to True do ;
  for TV := 1 to 2 do ;
  for TG := 1 to 2 do ;
  for AbsG := 1 to 2 do ;
  var IM: Integer;
  for IM := 1 to 2 do ;
  P := procedure
    begin
      for IM := 1 to 2 do ;
      for G := 1 to 2 do ;
    end;
  for UI := 1 to 2 do
    Writeln(UI);
end.
