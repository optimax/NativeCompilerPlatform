program ParameterlessOverloadTies;

{ Two overloads of one scope called without arguments (TO-DO-PAS "Native Pascal: E2251 for Two Overloads Called Without
  Arguments"): E2251, as dcc64 37.0 reports it, wherever the call is, as a statement, with parentheses, and where a
  function's name stands alone as a value (assigned, written, given to a parameter, beside an operator, a condition, a
  case's selector, a for loop's bound, Exit's, a typecast's, in parentheses, Result := F and Self.F in a method,
  inherited F, a constructor through its class); given to a procedural type it is no call and no error (F0 := G). }

{$APPTYPE CONSOLE}

type
  TF0 = function: Integer;

  TC = class
    function F: Integer; overload;
    function F(N: Integer = 1): Integer; overload;
    function M: Integer;
  end;

  TD = class(TC)
    function N: Integer;
  end;

  TX = class
    constructor Create; overload;
    constructor Create(N: Integer = 0); overload;
  end;

function G: Integer; overload; begin Result := 1; end;
function G(N: Integer = 1): Integer; overload; begin Result := N; end;
function B: Boolean; overload; begin Result := True; end;
function B(N: Integer = 1): Boolean; overload; begin Result := False; end;
procedure P; overload; begin end;
procedure P(N: Integer = 1); overload; begin end;
procedure Take(X: Integer); begin end;
procedure Ov(X: Integer); overload; begin end;
procedure Ov(const S: string); overload; begin end;

function TC.F: Integer; begin Result := 0; end;
function TC.F(N: Integer): Integer; begin Result := N; end;

function TC.M: Integer;
begin
  Result := F;
  Result := Self.F;
end;

function TD.N: Integer;
begin
  Result := inherited F;
end;

constructor TX.Create; begin end;
constructor TX.Create(N: Integer); begin end;

function H: Integer;
begin
  Exit(G);
end;

var
  I: Integer;
  D: Double;
  F0: TF0;
  C: TC;
  O: TObject;
  Q: Pointer;
begin
  P;
  P();
  I := G;
  WriteLn(G);
  Take(G);
  Ov(G);
  I := G + 1;
  if G = 0 then ;
  I := -G;
  case G of 1: ; end;
  D := G;
  F0 := G;
  I := C.F;
  I := G();
  I := (G);
  O := TX.Create;
  I := Integer(G);
  Q := Pointer(G);
  if B then ;
  while B do ;
  for I := G to 3 do ;
  I := Abs(G);
  I := Ord(B);
end.
